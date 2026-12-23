from 准备弓箭美术 import Exporter,Path
import sys
folder=Path(sys.argv[2])
ex=Exporter(Path(sys.argv[1]),folder)
lines=[]
for i,channel in [(1768,850496168),(2323,1832943978),(2324,1832943978)]:
    anim=ex.clips[ex.animation(ex.file.objects[i])]
    track=next(t for t in anim['sprite_tracks'] if t['path_crc32']==channel)
    for frame in track['frames']:
        im=ex.images[frame['sprite']]
        lines.append('\t'.join(map(str,[i,anim['duration'],frame['time'],im['file'],*im['cropped_pivot_normalized']])))
(folder/'轨道.tsv').write_text('\n'.join(lines),encoding='utf-8')
print(len(lines))
