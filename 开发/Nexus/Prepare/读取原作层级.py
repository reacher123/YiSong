"""只读导出主角 SpriteHolder 下的原作精灵层级和动画曲线。"""
import bisect
import io
import json
import math
import struct
import sys
import zlib
from pathlib import Path
from 读取九日资源 import Archive, Segment, UnityPy, EndianBinaryReader


def export_layers(env, folder):
    folder = Path(folder)
    folder.mkdir(parents=True, exist_ok=True)
    controller = next(o.read() for o in env.objects if o.type.name == 'AnimatorController' and o.peek_name() == 'PlayerSpriteHolder')
    candidates = []
    for obj in env.objects:
        if obj.type.name != 'GameObject' or obj.peek_name() != 'PlayerSprite':
            continue
        go = obj.read()
        transform = next((p.component.read() for p in go.m_Component if p.component.deref().type.name == 'Transform'), None)
        if transform and transform.m_Father and transform.m_Father.read().m_GameObject.read().m_Name == 'SpriteHolder':
            parent = transform.m_Father.read()
            if parent.m_Father and parent.m_Father.read().m_GameObject.read().m_Name == 'RotateProxy':
                candidates.append(parent)
    if len(candidates) != 1:
        raise ValueError(f'主角显示根节点不唯一 {len(candidates)}')
    root = candidates[0]
    nodes, paths, images, image_lookup = [], {}, [], {}

    def sprite_file(ptr):
        if not ptr:
            return None
        obj = ptr.deref()
        if obj.type.name != 'Sprite':
            return None
        identity = (obj.assets_file.name, obj.path_id)
        if identity in image_lookup:
            return image_lookup[identity]
        sprite = ptr.read()
        filename = f'原层_{zlib.crc32(identity[0].encode()):08x}_{identity[1]}.png'
        image = sprite.image
        image.save(folder / filename)
        data = sprite.m_RD
        if sprite.m_SpriteAtlas:
            atlas = sprite.m_SpriteAtlas.read()
            data = next(v for k, v in atlas.m_RenderDataMap if k == sprite.m_RenderDataKey)
        offset = data.textureRectOffset
        images.append({'file': filename, 'width': image.width, 'height': image.height, 'ppu': sprite.m_PixelsToUnits,
                       'x': offset.x - sprite.m_Pivot.x * sprite.m_Rect.width,
                       'y': offset.y - sprite.m_Pivot.y * sprite.m_Rect.height})
        image_lookup[identity] = filename
        return filename

    def vector(v, keys):
        return [getattr(v, k) for k in keys]

    def visit(t, path, parent):
        go = t.m_GameObject.read()
        index = len(nodes)
        record = {'path': path, 'parent': parent, 'active': bool(go.m_IsActive),
                  'position': vector(t.m_LocalPosition, 'xyz'), 'rotation': vector(t.m_LocalRotation, 'xyzw'),
                  'scale': vector(t.m_LocalScale, 'xyz'), 'sprite': None, 'enabled': False,
                  'color': [1, 1, 1, 1], 'order': 0, 'boxes': [], 'polygons': [], 'flipX': False, 'flipY': False}
        for item in go.m_Component:
            obj = item.component.deref()
            if obj.type.name == 'SpriteRenderer':
                r = item.component.read()
                record.update(sprite=sprite_file(r.m_Sprite), enabled=bool(r.m_Enabled),
                              color=vector(r.m_Color, 'rgba'), order=r.m_SortingOrder, flipX=bool(r.m_FlipX), flipY=bool(r.m_FlipY))
            elif obj.type.name == 'BoxCollider2D':
                r = obj.read_typetree()
                record['boxes'].append({'x': r['m_Offset']['x'], 'y': r['m_Offset']['y'],
                                        'w': r['m_Size']['x'], 'h': r['m_Size']['y'],
                                        'enabled': bool(r['m_Enabled']), 'trigger': bool(r['m_IsTrigger'])})
            elif obj.type.name == 'PolygonCollider2D':
                r = obj.read_typetree()
                record['polygons'].append({'x': r['m_Offset']['x'], 'y': r['m_Offset']['y'],
                    'enabled': bool(r['m_Enabled']), 'trigger': bool(r['m_IsTrigger']),
                    'points': [{'x': p['x'], 'y': p['y']} for path_points in r['m_Points']['m_Paths'] for p in path_points]})
        nodes.append(record)
        paths[zlib.crc32(path.encode())] = index
        for child in t.m_Children:
            c = child.read()
            visit(c, path + '/' + c.m_GameObject.read().m_Name if path else c.m_GameObject.read().m_Name, index)

    visit(root, '', -1)
    clips, missing, seen = [], set(), set()
    # Impacts run on separate effect animators, not the actor's controller.
    contacts = [o for o in env.objects if o.type.name == 'AnimationClip' and
                o.peek_name() in ('YeeAttackHitEnemy','YeeAttackHitEnemy 1','FooAttackHit','JumpKickHit Enemy','AirJumpEffect','AirJumpAfterImageEffect','YeeParrySpark','YeeParryNot Accurate')]
    explosions=next(o.read() for o in env.objects if o.type.name=='AnimatorController' and o.peek_name()=='Foo Explode Animator Controller')
    burst_paths={}
    # The projectile has its own Animator, separate from PlayerSpriteHolder.
    # Its first sprite track belongs to the resting drone. The flying sprite
    # and hit flash must use the other tracks even if their order changes.
    grapple = next(o.read() for o in env.objects if o.type.name=='AnimatorController' and o.peek_name()=='grapple')
    for ref in grapple.m_AnimationClips:
        name=ref.read().m_Name
        if name not in ('GrappleFlying','GrappleHitHookSpin'):continue
        parts=('HackDrone/animator/SpriteHolder_Fishfly','HackDrone/animator/Light')
        burst_paths[name]={zlib.crc32(path.encode()):i for i,path in enumerate(parts)}
        contacts.append(ref.deref())
    for obj in env.objects:
        if obj.type.name!='AnimationClip':continue
        name=obj.peek_name()
        if name in ('FoocharmSprite_stick','FoocharmSprite_loop'):
            parts=['Effect_Foo/FOO','Effect_Foo/FOO/Effect_Foo']
        elif name=='FooDot':
            parts=['JENG/Ball','JENG','Ring','']
        else:continue
        burst_paths[name]={zlib.crc32(path.encode()):i for i,path in enumerate(parts)}
        contacts.append(obj)
    for ref in explosions.m_AnimationClips:
        name=ref.read().m_Name
        if name not in ('Lv1','Lv2','Lv3','Lv4','Lv5'):continue
        root_name=name if name=='Lv5' else name.upper()
        burst_paths[name]={zlib.crc32((root_name+'/SpriteHolder'+suffix).encode()):idx for idx,suffix in enumerate(('', '/WhiteLine'))}
        contacts.append(ref.deref())
    charge_controller = next(o.read() for o in env.objects if o.type.name == 'AnimatorController' and o.peek_name() == 'ChargeAttackParticle')
    charge = [p for p in charge_controller.m_AnimationClips if p.read().m_Name in ('Charging','JustCharged','Charged','Released','ExtraCharge')]
    charge_paths = {zlib.crc32(n['path'][len('ChargeAttackParticle/'):].encode()):i for i,n in enumerate(nodes) if n['path'].startswith('ChargeAttackParticle/')}
    charge_paths[0] = paths[zlib.crc32(b'ChargeAttackParticle')]
    for pointer in list(controller.m_AnimationClips)+contacts+charge:
        sword = pointer in charge
        contact = pointer in contacts
        identity = (pointer.assets_file.name, pointer.path_id) if contact else (pointer.m_FileID, pointer.m_PathID)
        if identity in seen:
            continue
        seen.add(identity)
        clip = pointer.read()
        data = clip.m_MuscleClip.m_Clip.data
        streamed = data.m_StreamedClip
        raw = io.BytesIO(struct.pack('<' + 'I' * len(streamed.data), *streamed.data))
        channels = {}
        while raw.tell() < len(streamed.data) * 4:
            at, count = struct.unpack('<fi', raw.read(8))
            if count < 0 or count > 10000:
                raise ValueError('动画关键帧数量异常')
            for _ in range(count):
                channel, a, b, c, v = struct.unpack('<i4f', raw.read(20))
                if math.isfinite(at):
                    channels.setdefault(channel, []).append((at, (a, b, c, v)))
        dense, constant = data.m_DenseClip, data.m_ConstantClip.data
        # Unity counts stepped curves separately although they share the same
        # streamed key buffer and channel indices.
        stream_count = streamed.curveCount + getattr(streamed, 'discreteCurveCount', 0)

        def sample(channel, at, discrete=False):
            if channel < stream_count:
                keys = channels.get(channel, [])
                if not keys:
                    raise ValueError(f'{clip.m_Name} 通道 {channel} 没有关键帧')
                k = bisect.bisect_right(keys, at, key=lambda x: x[0]) - 1
                moment, coeff = keys[max(0, k)]
                a, b, c, value = coeff
                if discrete or not all(math.isfinite(x) for x in coeff):
                    return value
                dt = max(0, at - moment)
                return ((a * dt + b) * dt + c) * dt + value
            channel -= stream_count
            if channel < dense.m_CurveCount:
                frame = max(0, min(dense.m_FrameCount - 1, (at - dense.m_BeginTime) * dense.m_SampleRate))
                before = int(frame)
                after = min(dense.m_FrameCount - 1, before + 1)
                a = dense.m_SampleArray[before * dense.m_CurveCount + channel]
                b = dense.m_SampleArray[after * dense.m_CurveCount + channel]
                return a if discrete else a + (b - a) * (frame - before)
            index = channel - dense.m_CurveCount
            if index >= len(constant):
                raise ValueError(f'{clip.m_Name} 曲线越界 cursor={cursor} channel={channel + stream_count} binding={binding} streamed={stream_count} dense={dense.m_CurveCount} constant={len(constant)}')
            return constant[index]

        duration = clip.m_MuscleClip.m_StopTime - clip.m_MuscleClip.m_StartTime
        count = int(math.ceil(duration * 60)) + 1
        row = {'name': clip.m_Name, 'duration': duration, 'loop': bool(clip.m_MuscleClip.m_LoopTime),
               'frames': count, 'tracks': [], 'sprites': []}
        cursor = 0
        for binding in clip.m_ClipBindingConstant.genericBindings:
            width = (4 if binding.attribute == 2 else 3) if binding.typeID == 4 and binding.attribute in (1, 2, 3, 4) else 1
            node = (0 if binding.path == 0 else 1) if contact else (charge_paths if sword else paths).get(binding.path)
            kind = None
            if binding.typeID == 4:
                kind = {1: 'position', 2: 'rotation', 3: 'scale', 4: 'euler'}.get(binding.attribute)
            elif binding.typeID == 1 and binding.attribute == zlib.crc32(b'm_IsActive'):
                kind = 'active'
            elif binding.typeID == 212:
                if binding.isPPtrCurve:
                    kind = 'sprite'
                elif binding.attribute == zlib.crc32(b'm_Enabled'):
                    kind = 'enabled'
                elif binding.attribute == zlib.crc32(b'm_FlipX'):
                    kind = 'flipX'
                elif binding.attribute == zlib.crc32(b'm_FlipY'):
                    kind = 'flipY'
                else:
                    for part in 'rgba':
                        if binding.attribute == zlib.crc32(('m_Color.' + part).encode()):
                            kind = 'color_' + part
            elif binding.typeID in (60, 61) and binding.attribute == zlib.crc32(b'm_Enabled'):
                kind = 'colliderEnabled'
            # Other children belong to particle emitters, not to the second sprite.
            if contact and clip.m_Name in burst_paths:
                node=burst_paths[clip.m_Name].get(binding.path)
                if node is None or not kind:
                    cursor+=width
                    continue
            elif contact and (not kind or binding.path not in (0,zlib.crc32(b'Effect_HoHoYee_AirJump0'),zlib.crc32(b'sprite'),zlib.crc32(b'Effect_FooAttackHit'),zlib.crc32(b'ParrySparkAccurate0'))):
                cursor += width
                continue
            if node is not None and kind:
                discrete = kind in ('sprite', 'active', 'enabled', 'flipX', 'flipY', 'colliderEnabled')
                values = [sample(cursor + component, min(duration, f / 60), discrete)
                          for f in range(count) for component in range(width)]
                if not all(math.isfinite(v) for v in values):
                    raise ValueError(f'{clip.m_Name} 的 {kind} 含非有限值')
                row['tracks'].append({'node': node, 'kind': kind, 'width': width, 'values': values})
            elif binding.typeID in (1, 4, 212):
                missing.add((clip.m_Name, binding.path, binding.typeID, binding.attribute))
            cursor += width
        if cursor != stream_count + dense.m_CurveCount + len(constant):
            raise ValueError(f'{clip.m_Name} 的绑定宽度与曲线总数不一致 {cursor} != {stream_count + dense.m_CurveCount + len(constant)}')
        if any(t['kind'] == 'sprite' for t in row['tracks']):
            row['sprites'] = [sprite_file(p) for p in clip.m_ClipBindingConstant.pptrCurveMapping]
        if contact:
            row['name']='Contact/'+clip.m_Name
        if sword:
            row['name']='SwordCharge/'+clip.m_Name
        clips.append(row)
    # The corpse bag in Nine Sols owns the head and flower, separately from the enemy marker.
    bag=next(o.read() for o in env.objects if o.type.name=='GameObject' and o.peek_name()=='DropPickable PlayerDeathBag DeadRecord')
    remains=[]
    def record_remains(t):
        go=t.m_GameObject.read()
        if go.m_Name in ('Head','Flower') and t.m_Father.read().m_GameObject.read().m_Name=='SpriteHolder':
            r=next(x.component.read() for x in go.m_Component if x.component.type.name=='SpriteRenderer')
            remains.append(dict(file=sprite_file(r.m_Sprite),order=r.m_SortingOrder,
                                x=t.m_LocalPosition.x,y=t.m_LocalPosition.y,light=r.m_Color.r))
        else:
            for child in t.m_Children:record_remains(child.read())
    record_remains(bag.m_Component[0].component.read())
    if len(remains)!=2:raise ValueError("死亡遗物层级不完整")
    body = next(n for n in nodes if n['path'] == 'PlayerSprite')
    body_image = next(i for i in images if i['file'] == body['sprite'])
    result = {'schema': 2, 'rate': 60, 'referenceHeight': body_image['height'],
              'floorOffset': body_image['y'], 'remains':remains, 'nodes': nodes, 'images': images, 'clips': clips}
    (folder / '原作动作层级.json').write_text(json.dumps(result, ensure_ascii=False, separators=(',', ':')), encoding='utf-8')
    report = {'nodes': len(nodes), 'images': len(images), 'clips': len(clips),
              'unhandled': sorted(missing), 'collisionNodes': [n['path'] for n in nodes if n['boxes'] or n['polygons']]}
    (folder / '原作层级读取记录.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f'原作层级读取完成 {len(nodes)} 节点、{len(images)} 图像、{len(clips)} 片段', flush=True)


if __name__ == '__main__':
    archive = Archive(Path(sys.argv[1]))
    env = UnityPy.Environment()
    env.path = str(Path(sys.argv[1]).parent)
    for name, (_, _, kind) in archive.entries.items():
        if kind & 4:
            if name in ('resources.assets', 'sharedassets0.assets'):
                env.load_file(Segment(archive, name), name=name)
        else:
            env.register_cab(name, EndianBinaryReader(Segment(archive, name)))
    export_layers(env, Path(sys.argv[2]))
