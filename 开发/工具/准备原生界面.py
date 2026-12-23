"""按九日实机导出的原生布局准备本机菜单缓存。"""
import argparse,base64,json,zlib
from pathlib import Path
from 读取九日资源 import Archive,Segment,UnityPy,EndianBinaryReader
from PIL import Image

def prepare(game,layout,output):
 output.mkdir(parents=True,exist_ok=True)
 rows=[s.split('\t') for s in layout.read_text(encoding='utf-8-sig').splitlines()]
 rects={int(r[1]):r for r in rows if r[0]=='R'}
 names={i:base64.b64decode(r[3]).decode('utf-8') for i,r in rects.items()}
 roots={i for i,n in names.items() if n.startswith('[經絡]') or n.startswith('[Jade 玉]')}
 if len(roots)!=2:raise ValueError('原生界面根节点不匹配')
 jade_root=next(i for i in roots if names[i].startswith('[Jade 玉]'))
 def under_jade(i):
  seen=set()
  while i in rects and i not in seen:
   if i==jade_root:return True
   seen.add(i);i=int(rects[i][2])
  return False
 jade_layout=layout.with_name('原生玉石布局.tsv')
 if jade_layout.exists():
  active=[s.split('\t') for s in jade_layout.read_text(encoding='utf-8-sig').splitlines()]
  # The source game parks inactive panels outside the viewport.
  rows=[r for r in rows if r[0] not in ('R','I','T') or not under_jade(int(r[1]))]
  rows.extend(r for r in active if r[0] in ('R','I','T') and under_jade(int(r[1])))
  rows.sort(key=lambda r:(0 if r[0]=='NW-UI-1' else 1 if r[0]=='META' else 2 if r[0]=='R' else 3,int(r[1]) if r[0] in ('R','I','T') else 0))
  rects={int(r[1]):r for r in rows if r[0]=='R'}
 keep=set(roots)
 selection=layout.with_name('原生菜单选择.tsv')
 if not selection.exists():raise ValueError('缺少原作选中动画采样')
 selection_rows=[r.split('\t') for r in selection.read_text(encoding='utf-8-sig').splitlines()]
 cursor_roots={int(r[3]) for r in selection_rows if r[0]=='C' and int(r[3])>=0}
 keep.update(cursor_roots)
 for i,r in rects.items():
  seen=set();cursor=i
  while cursor in rects and cursor not in seen:
   if cursor in roots|cursor_roots:keep.add(i);break
   seen.add(cursor);cursor=int(rects[cursor][2])
 for i in list(keep):
  cursor=int(rects[i][2]);seen=set()
  while cursor in rects and cursor not in seen:
   keep.add(cursor);seen.add(cursor)
   if cursor==0:break
   cursor=int(rects[cursor][2])
 needed={base64.b64decode(r[2]).decode('utf-8') for r in rows if r[0]=='I' and int(r[1]) in keep}
 needed.discard('')
 archive=Archive(game/'NineSols_Data/data.unity3d');env=UnityPy.Environment();env.path=str(game/'NineSols_Data')
 for name,(_,_,kind) in archive.entries.items():
  if kind&4:
   if name in ('resources.assets','sharedassets0.assets'):env.load_file(Segment(archive,name),name=name)
  else:env.register_cab(name,EndianBinaryReader(Segment(archive,name)))
 # Some native skill previews are addressable sprites rather than built-in resources.
 for bundle in (game/'NineSols_Data/StreamingAssets/aa/StandaloneWindows64').glob('defaultlocalgroup*.bundle'):
  extra=Archive(bundle)
  for name,(_,_,kind) in extra.entries.items():
   if kind&4:env.load_file(Segment(extra,name),name=name)
   else:env.register_cab(name,EndianBinaryReader(Segment(extra,name)))
 found={};assets=[]
 for obj in env.objects:
  if obj.type.name!='Sprite':continue
  name=obj.peek_name()
  if name not in needed or name in found:continue
  sprite=obj.read();image=sprite.image;data=sprite.m_RD
  if sprite.m_SpriteAtlas:
   atlas=sprite.m_SpriteAtlas.read();data=next(v for k,v in atlas.m_RenderDataMap if k==sprite.m_RenderDataKey)
  canvas=Image.new('RGBA',(round(sprite.m_Rect.width),round(sprite.m_Rect.height)))
  canvas.paste(image,(round(data.textureRectOffset.x),canvas.height-round(data.textureRectOffset.y)-image.height))
  filename=f'界面_{zlib.crc32(name.encode()):08x}.png';canvas.save(output/filename)
  found[name]=filename;b=sprite.m_Border
  assets.append(['A',base64.b64encode(name.encode()).decode(),filename,*map(str,(b.x,b.y,b.z,b.w))])
 final=[]
 for r in rows:
  if r[0] in ('R','I','T') and int(r[1]) not in keep:continue
  if r[0]=='R' and r[1]=='0':r[2]='-1'
  final.append('\t'.join(r))
 final.extend('\t'.join(r) for r in assets)
 bindings=layout.with_name('原生菜单绑定.tsv')
 if bindings.exists():
  final.extend(bindings.read_text(encoding='utf-8-sig').splitlines())
 final.extend('\t'.join(r) for r in selection_rows if r[0] in ('C','K','V'))
 (output/'原生菜单.tsv').write_text('\n'.join(final),encoding='utf-8')
 result={'rects':len(keep),'images':len(found),'missing':sorted(needed-found.keys()),'selectionFrames':sum(r[0]=='K' for r in selection_rows),'skillStates':sorted({r[1] for r in selection_rows if r[0]=='V'}),'cursorRoots':sorted(cursor_roots),
         'roots':{names[i]:i for i in roots}}
 (output/'界面准备记录.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(result,ensure_ascii=False))

if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('game',type=Path);p.add_argument('layout',type=Path);p.add_argument('output',type=Path)
 a=p.parse_args();prepare(a.game,a.layout,a.output)
