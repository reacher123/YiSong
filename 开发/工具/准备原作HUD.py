"""从本机九日归档转换实机导出的 HUD 精灵，不下载或生成替代美术。"""
import argparse,base64,json,zlib
from pathlib import Path
from 读取九日资源 import Archive,Segment,UnityPy,EndianBinaryReader
from PIL import Image

def prepare(game,layout,output):
 rows=[s.split('\t') for s in layout.read_text(encoding='utf-8-sig').splitlines()]
 needed={base64.b64decode(r[2]).decode() for r in rows if r[0]=='P'}
 archive=Archive(game/'NineSols_Data/data.unity3d')
 env=UnityPy.Environment();env.path=str(game/'NineSols_Data')
 for name,(_,_,kind) in archive.entries.items():
  if kind&4:
   if name in ('resources.assets','sharedassets0.assets'):env.load_file(Segment(archive,name),name=name)
  else:env.register_cab(name,EndianBinaryReader(Segment(archive,name)))
 found={};assets=[];output.mkdir(parents=True,exist_ok=True)
 for obj in env.objects:
  if obj.type.name!='Sprite':continue
  name=obj.peek_name()
  if name not in needed or name in found:continue
  sprite=obj.read();im=sprite.image;data=sprite.m_RD
  if sprite.m_SpriteAtlas:
   atlas=sprite.m_SpriteAtlas.read();data=next(v for k,v in atlas.m_RenderDataMap if k==sprite.m_RenderDataKey)
  canvas=Image.new('RGBA',(round(sprite.m_Rect.width),round(sprite.m_Rect.height)))
  canvas.paste(im,(round(data.textureRectOffset.x),canvas.height-round(data.textureRectOffset.y)-im.height))
  filename=f'HUD_{zlib.crc32(name.encode()):08x}.png';canvas.save(output/filename)
  found[name]=filename;assets.append(['A',base64.b64encode(name.encode()).decode(),filename])
 missing=sorted(needed-found.keys())
 (output/'原作HUD.tsv').write_text('\n'.join('\t'.join(r) for r in rows+assets),encoding='utf-8')
 report={'精灵数量':len(found),'缺失精灵':missing}
 (output/'HUD准备记录.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(report,ensure_ascii=False))
 for r in rows:
  if r[0]=='P':print(base64.b64decode(r[1]).decode(),base64.b64decode(r[2]).decode(),*r[3:])

if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('game',type=Path);p.add_argument('layout',type=Path);p.add_argument('output',type=Path)
 a=p.parse_args();prepare(a.game,a.layout,a.output)
