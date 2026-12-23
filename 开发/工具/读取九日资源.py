"""按块只读 UnityFS，避免一次解压整个游戏。素材缓存置于项目以外。"""
import argparse
import bisect
import io
import json
import math
import struct
import sys
import zlib
from collections import OrderedDict, Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / '临时' / '读库'))
import UnityPy
from UnityPy.helpers.CompressionHelper import decompress_lz4, decompress_lzma
from UnityPy.streams import EndianBinaryReader

def decode(data, size, flags):
    mode = flags & 63
    if mode == 0:
        result = data
    elif mode == 1:
        result = decompress_lzma(data)
    elif mode in (2, 3):
        result = decompress_lz4(data, size)
    else:
        raise ValueError(f'不支持的压缩方式 {mode}')
    if len(result) != size:
        raise ValueError('解压长度不一致')
    return result

class Archive:
    def __init__(self, path):
        self.file = open(path, 'rb')
        r = EndianBinaryReader(self.file)
        if r.read_string_to_null() != 'UnityFS':
            raise ValueError('不是 UnityFS 文件')
        version = r.read_u_int()
        self.player = r.read_string_to_null()
        self.engine = r.read_string_to_null()
        length, compressed, size, flags = r.read_long(), r.read_u_int(), r.read_u_int(), r.read_u_int()
        if length != Path(path).stat().st_size or flags & 0x1400:
            raise ValueError('文件长度不一致或采用特殊加密格式')
        if version >= 7:
            r.align_stream(16)
        start = r.Position
        if flags & 128:
            r.Position = length - compressed
        blockdata = decode(r.read_bytes(compressed), size, flags)
        data_start = start if flags & 128 else start + compressed
        if flags & 512:
            data_start = (data_start + 15) & ~15
        h = EndianBinaryReader(blockdata)
        h.read_bytes(16)
        self.blocks, self.starts = [], []
        logical, physical = 0, data_start
        for _ in range(h.read_int()):
            unpacked, packed, mode = h.read_u_int(), h.read_u_int(), h.read_u_short()
            self.starts.append(logical)
            self.blocks.append((physical, packed, unpacked, mode))
            logical += unpacked
            physical += packed
        self.length = logical
        self.entries = {}
        for _ in range(h.read_int()):
            offset, size, kind = h.read_long(), h.read_long(), h.read_u_int()
            name = h.read_string_to_null()
            if offset < 0 or size < 0 or offset + size > logical:
                raise ValueError('资源区间越界')
            self.entries[name] = (offset, size, kind)
        self.cache = OrderedDict()

    def block(self, index):
        if index not in self.cache:
            offset, packed, unpacked, mode = self.blocks[index]
            self.file.seek(offset)
            self.cache[index] = decode(self.file.read(packed), unpacked, mode)
        self.cache.move_to_end(index)
        while len(self.cache) > 8:
            self.cache.popitem(last=False)
        return self.cache[index]

    def read(self, offset, size):
        end, parts = offset + size, []
        if offset < 0 or end > self.length:
            raise ValueError('读取越界')
        while offset < end:
            index = bisect.bisect_right(self.starts, offset) - 1
            data = self.block(index)
            local = offset - self.starts[index]
            part = data[local:local + end - offset]
            if not part:
                raise ValueError('空块')
            parts.append(part)
            offset += len(part)
        return b''.join(parts)

class Segment(io.BufferedIOBase):
    def __init__(self, archive, name):
        self.archive = archive
        self.name = name
        self.start, self.length, _ = archive.entries[name]
        self.position = 0
    def readable(self): return True
    def seekable(self): return True
    def tell(self): return self.position
    def seek(self, offset, whence=0):
        value = offset + (0 if whence == 0 else self.position if whence == 1 else self.length)
        if value < 0:
            raise ValueError('负位置')
        self.position = value
        return value
    def read(self, size=-1):
        size = max(0, self.length - self.position) if size < 0 else max(0, min(size, self.length - self.position))
        result = self.archive.read(self.start + self.position, size)
        self.position += len(result)
        return result

def export_player(env, folder, names):
    folder.mkdir(parents=True, exist_ok=True)
    controllers = [o for o in env.objects if o.type.name == 'AnimatorController' and o.peek_name() == 'PlayerSpriteHolder']
    if len(controllers) != 1:
        raise ValueError('未唯一找到主角动画控制器')
    controller = controllers[0].read()
    clips, seen, imported, images = [], set(), [], {}
    for pointer in controller.m_AnimationClips:
        key = (pointer.m_FileID, pointer.m_PathID)
        if key in seen:
            continue
        seen.add(key)
        clip = pointer.read()
        row = {'name': clip.m_Name, 'id': pointer.m_PathID, 'sample_rate': clip.m_SampleRate,
               'start': clip.m_MuscleClip.m_StartTime, 'stop': clip.m_MuscleClip.m_StopTime,
               'events': len(clip.m_Events), 'exported': False}
        clips.append(row)
        if '*' not in names and clip.m_Name not in names:
            continue
        channel = 0
        body_channel = None
        for binding in clip.m_ClipBindingConstant.genericBindings:
            if binding.isPPtrCurve and binding.path == zlib.crc32(b'PlayerSprite') and binding.typeID == 212:
                body_channel = channel
            channel += (4 if binding.attribute == 2 else 3) if binding.typeID == 4 and binding.attribute in (1,2,3,4) else 1
        if body_channel is None:
            row['skip_reason'] = '没有主角主体精灵曲线'
            continue
        mapping = clip.m_ClipBindingConstant.pptrCurveMapping
        sprites = []
        for item in mapping:
            if not item:
                sprites.append(None)
                continue
            source = item.deref()
            if source.type.name != 'Sprite':
                raise ValueError('动作含非精灵对象引用，需单独适配')
            sprite = source.read()
            filename = f'{item.m_FileID}_{item.m_PathID}.png'
            image = sprite.image
            if filename not in images:
                image.save(folder / filename)
                atlas_data = sprite.m_RD
                if sprite.m_SpriteAtlas:
                    atlas = sprite.m_SpriteAtlas.read()
                    atlas_data = next(v for k,v in atlas.m_RenderDataMap if k == sprite.m_RenderDataKey)
                offset = atlas_data.textureRectOffset
                images[filename] = {'file':filename,'width':image.width,'height':image.height,
                    'x':offset.x - sprite.m_Pivot.x * sprite.m_Rect.width,
                    'y':offset.y - sprite.m_Pivot.y * sprite.m_Rect.height}
            sprites.append({'file': filename, 'name': sprite.m_Name, 'size': image.size,
                'ppu': sprite.m_PixelsToUnits, 'rect': {k:getattr(sprite.m_Rect,k) for k in ('x','y','width','height')},
                'pivot': {'x': sprite.m_Pivot.x, 'y': sprite.m_Pivot.y}})
        streamed = clip.m_MuscleClip.m_Clip.data.m_StreamedClip
        raw = io.BytesIO(struct.pack('<' + 'I' * len(streamed.data), *streamed.data))
        keys = []
        while raw.tell() < len(streamed.data) * 4:
            moment, count = struct.unpack('<fi', raw.read(8))
            if count < 0 or count > 10000:
                raise ValueError('动画关键帧数量异常')
            values = []
            for _ in range(count):
                channel, a, b, c, value = struct.unpack('<i4f', raw.read(20))
                values.append({'channel': channel, 'coefficients': [a,b,c,value]})
            if math.isfinite(moment):
                keys.append({'time': moment, 'values': values})
        row.update(exported=True, sprites=sprites, streamed_keys=keys)
        frames = []
        for keyframe in keys:
            for value in keyframe['values']:
                if value['channel'] != body_channel:
                    continue
                index = int(round(value['coefficients'][3]))
                if index < 0 or index >= len(sprites):
                    raise ValueError(f'{clip.m_Name} 的主体精灵索引越界 {index}')
                if sprites[index]:
                    frames.append({'time':max(0,keyframe['time']), 'file':sprites[index]['file']})
        if not frames:
            row['skip_reason']='主体没有流式关键帧，需继续解析常量或密集曲线'
            continue
        # 初始哨兵和零秒帧可能重合，保留同一时刻最终状态。
        merged = {x['time']:x for x in frames}
        imported.append({'name':clip.m_Name, 'duration':row['stop']-row['start'],
            'loop':bool(clip.m_MuscleClip.m_LoopTime), 'frames':[merged[t] for t in sorted(merged)]})
    result = {'controller': controller.m_Name, 'clips': clips}
    (folder / '角色动画.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
    idle = next(x for x in imported if x['name']=='Idle')
    first = images[idle['frames'][0]['file']]
    runtime = {'schema':1,'images':list(images.values()),'clips':imported,
               'referenceHeight':first['height'],'floorOffset':first['y']}
    (folder / '角色适配.json').write_text(json.dumps(runtime,ensure_ascii=False),encoding='utf-8')
    lines=['NW-ACTOR-1',f'REF\t{runtime["referenceHeight"]}\t{runtime["floorOffset"]}']
    for image in runtime['images']:
        lines.append('\t'.join(map(str,['I',image['file'],image['width'],image['height'],image['x'],image['y']])))
    for clip in imported:
        lines.append('\t'.join(map(str,['C',clip['name'],clip['duration'],int(clip['loop'])])))
        lines.extend('\t'.join(map(str,['F',frame['time'],frame['file']])) for frame in clip['frames'])
    (folder/'角色适配.tsv').write_text('\n'.join(lines),encoding='utf-8')
    print(f'角色控制器确认，{len(clips)} 个独立动画，已读取 {sum(x["exported"] for x in clips)} 个动作的原作图像', flush=True)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('file', type=Path)
    parser.add_argument('--assets', action='store_true')
    parser.add_argument('--entry', action='append', help='仅检查指定的内部文件')
    parser.add_argument('--player-cache', type=Path)
    parser.add_argument('--clip', action='append', default=[])
    parser.add_argument('--icons', type=Path, help='读取本机玉石原作图标到缓存')
    parser.add_argument('--out', type=Path)
    args = parser.parse_args()
    archive = Archive(args.file)
    report = {'engine': archive.engine, 'blocks': len(archive.blocks), 'bytes': archive.length,
              'entries': archive.entries}
    if args.assets:
        env = UnityPy.Environment()
        env.path = str(args.file.parent)
        for name, (_, _, kind) in archive.entries.items():
            if kind & 4:
                if args.entry and name not in args.entry:
                    continue
                asset = env.load_file(Segment(archive, name), name=name)
                print(name, len(asset.objects), flush=True)
            else:
                env.register_cab(name, EndianBinaryReader(Segment(archive, name)))
        report['types'] = dict(Counter(o.type.name for o in env.objects))
        report['objects'] = []
        for obj in env.objects:
            if obj.type.name in ('AnimationClip', 'AnimatorController', 'Sprite', 'Texture2D', 'AudioClip', 'GameObject'):
                name = obj.peek_name()
                report['objects'].append({'file': obj.assets_file.name, 'id': obj.path_id,
                    'type': obj.type.name, 'name': name})
        print(report['types'], flush=True)
        if args.icons:
            args.icons.mkdir(parents=True,exist_ok=True)
            icons=[]
            for obj in env.objects:
                if obj.type.name!='Sprite':continue
                name=obj.peek_name()
                if not name or not name.startswith('Jade_'):continue
                filename='图标_'+name[5:]+'.png'
                sprite=obj.read();sprite.image.save(args.icons/filename)
                icons.append({'name':name,'file':filename,'source':obj.assets_file.name,'id':obj.path_id})
            (args.icons/'图标来源.json').write_text(json.dumps(icons,ensure_ascii=False,indent=2),encoding='utf-8')
            print(f'已读取 {len(icons)} 枚原作玉石图标',flush=True)
        if args.player_cache:
            export_player(env, args.player_cache, args.clip or ['Idle'])
    if args.out:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    else:
        print(json.dumps(report, ensure_ascii=False, indent=2))

if __name__ == '__main__':
    main()
