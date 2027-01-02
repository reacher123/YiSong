"""只读九日实际射手/弹体引用，导出原作Sprite与动画。缓存不含重绘或替代图。"""
import argparse, io, json, math, os, struct, sys, zlib
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
sys.path[:0]=[str(Path(os.environ['TEMP'])/'NineWeaveBowRead'),str(ROOT/'开发'/'工具')]
from 读取九日资源 import Archive,Segment,UnityPy,EndianBinaryReader
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from UnityPy.classes.PPtr import PPtr


class Exporter:
 def __init__(self,game,output):
  self.out=output;output.mkdir(parents=True,exist_ok=True)
  self.archive=Archive(game/'NineSols_Data/data.unity3d')
  self.env=UnityPy.Environment();self.env.path=str(game/'NineSols_Data')
  g=TypeTreeGenerator(self.archive.engine);g.load_local_dll_folder(str(game/'NineSols_Data/Managed'))
  self.env.typetree_generator=g
  for n,(_,_,kind) in self.archive.entries.items():
   if kind&4:
    if n in ('resources.assets','sharedassets0.assets','globalgamemanagers.assets'):self.env.load_file(Segment(self.archive,n),name=n)
   else:self.env.register_cab(n,EndianBinaryReader(Segment(self.archive,n)))
  self.file=next(f for f in self.env.files.values() if f.name=='resources.assets')
  self.images={};self.clips={};self.notes=[]
 def ref(self,d,file):
  return PPtr(m_FileID=d['m_FileID'],m_PathID=d['m_PathID'],assetsfile=file).deref() if d['m_PathID'] else None
 def key(self,o):return o.assets_file.name+':'+str(o.path_id)
 def sprite(self,o):
  key=self.key(o)
  if key in self.images:return key
  s=o.read();im=s.image;filename='精灵_'+str(o.path_id)+'_'+format(zlib.crc32(o.assets_file.name.encode()),'08x')+'.png'
  im.save(self.out/filename)
  rd=s.m_RD
  if s.m_SpriteAtlas:
   atlas=s.m_SpriteAtlas.read();rd=next(v for k,v in atlas.m_RenderDataMap if k==s.m_RenderDataKey)
  offset=rd.textureRectOffset
  pivot=[s.m_Pivot.x*s.m_Rect.width-offset.x,s.m_Pivot.y*s.m_Rect.height-offset.y]
  self.images[key]={'key':key,'name':s.m_Name,'file':filename,'width':im.width,'height':im.height,
   'ppu':s.m_PixelsToUnits,'source_rect':{k:getattr(s.m_Rect,k) for k in ('x','y','width','height')},
   'source_pivot':[s.m_Pivot.x,s.m_Pivot.y],'texture_rect_offset':[offset.x,offset.y],
   'cropped_pivot_pixels':pivot,'cropped_pivot_normalized':[pivot[0]/im.width,pivot[1]/im.height],
   'packing_rotation':str(rd.settingsRaw),'offset_from_source_pivot_pixels':[-pivot[0],-pivot[1]]}
  return key
 def animation(self,o):
  key=self.key(o)
  if key in self.clips:return key
  c=o.read();row={'key':key,'name':c.m_Name,'sample_rate':c.m_SampleRate,
   'start':c.m_MuscleClip.m_StartTime,'stop':c.m_MuscleClip.m_StopTime,
   'duration':c.m_MuscleClip.m_StopTime-c.m_MuscleClip.m_StartTime,'loop':bool(c.m_MuscleClip.m_LoopTime),
   'bindings':[],'sprite_mapping':[],'streamed_keys':[],'sprite_tracks':[]}
  self.clips[key]=row
  for p in c.m_ClipBindingConstant.pptrCurveMapping:
   if not p:row['sprite_mapping'].append(None);continue
   obj=p.deref();row['sprite_mapping'].append(self.sprite(obj) if obj.type.name=='Sprite' else {'object':self.key(obj),'type':obj.type.name})
  channel=0
  for b in c.m_ClipBindingConstant.genericBindings:
   row['bindings'].append({'channel':channel,'path_crc32':b.path,'attribute':b.attribute,'type_id':b.typeID,'is_pointer':bool(b.isPPtrCurve)})
   channel+=(4 if b.attribute==2 else 3) if b.typeID==4 and b.attribute in (1,2,3,4) else 1
  stream=c.m_MuscleClip.m_Clip.data.m_StreamedClip
  raw=io.BytesIO(struct.pack('<'+'I'*len(stream.data),*stream.data))
  while raw.tell()<len(stream.data)*4:
   time,count=struct.unpack('<fi',raw.read(8));values=[]
   if count<0 or count>100000:raise ValueError('动画流损坏')
   for _ in range(count):
    ch,a,b,d,v=struct.unpack('<i4f',raw.read(20));values.append({'channel':ch,'coefficients':[a,b,d,v]})
   if math.isfinite(time):row['streamed_keys'].append({'time':time,'values':values})
  for binding in row['bindings']:
   if not binding['is_pointer'] or binding['type_id']!=212:continue
   merged={}
   for frame in row['streamed_keys']:
    for value in frame['values']:
     if value['channel']!=binding['channel']:continue
     index=int(round(value['coefficients'][3]))
     if index<0 or index>=len(row['sprite_mapping']):raise ValueError('精灵曲线映射越界')
     sprite=row['sprite_mapping'][index]
     if isinstance(sprite,str):merged[max(0,frame['time'])]={'time':max(0,frame['time']),'sprite':sprite}
   row['sprite_tracks'].append({'channel':binding['channel'],'path_crc32':binding['path_crc32'],'frames':[merged[t] for t in sorted(merged)]})
  # Dense/constant channels are kept verbatim so unsupported timing is never guessed.
  data=c.m_MuscleClip.m_Clip.data
  row['dense']={'frame_count':data.m_DenseClip.m_FrameCount,'curve_count':data.m_DenseClip.m_CurveCount,
   'sample_rate':data.m_DenseClip.m_SampleRate,'begin_time':data.m_DenseClip.m_BeginTime,'samples':list(data.m_DenseClip.m_SampleArray)}
  row['constant_values']=list(data.m_ConstantClip.data)
  return key
 def controller(self,o,seen=None):
  if seen is None:seen=set()
  key=self.key(o)
  if key in seen:return []
  seen.add(key);d=o.read_typetree();clips=[]
  def refs(value):
   if isinstance(value,dict):
    if 'm_FileID'in value and 'm_PathID'in value:
     if value['m_PathID']:
      obj=self.ref(value,o.assets_file)
      if obj.type.name=='AnimationClip':clips.append(self.animation(obj))
      elif obj.type.name in ('AnimatorController','AnimatorOverrideController'):clips.extend(self.controller(obj,seen))
    else:
     for v in value.values():refs(v)
   elif isinstance(value,list):
    for v in value:refs(v)
  refs(d);return list(dict.fromkeys(clips))
 def mode(self,name,asset_id,main_sprite_name):
  ability=self.file.objects[asset_id].read_typetree();pool=self.ref(ability['weaponPrefab'],self.file)
  row={'name':name,'source_ability':asset_id,'source_pool':self.key(pool),'renderers':[],'animators':[],'emit_edges':[],'mesh_renderers':[],'nodes':[]}
  seen=set()
  def walk(go,path,chain):
   if self.key(go) in seen:return
   seen.add(self.key(go));d=go.read_typetree();path=path+'/'+d['m_Name'];local=None
   components=[self.ref(c['component'],go.assets_file) for c in d['m_Component']]
   for component in components:
    if component.type.name in ('Transform','RectTransform'):
     td=component.read_typetree();local={k:td.get(k) for k in ('m_LocalPosition','m_LocalRotation','m_LocalScale')}
   node={'game_object':self.key(go),'path':path,'active_self':bool(d['m_IsActive']),'local_transform':local,'parent_chain':chain}
   row['nodes'].append(node)
   for component in components:
    typ=component.type.name
    if typ in ('Transform','RectTransform'):
     for ch in component.read().m_Children:walk(ch.read().m_GameObject.deref(),path,chain+[local])
    elif typ=='SpriteRenderer':
     r=component.read();p=r.m_Sprite
     if p:row['renderers'].append({'component':self.key(component),'path':path,'sprite':self.sprite(p.deref()),
      'enabled':bool(r.m_Enabled),'color':{k:getattr(r.m_Color,k) for k in ('r','g','b','a')},
      'flip_x':bool(r.m_FlipX),'flip_y':bool(r.m_FlipY),'local_transform':local,'parent_chain':chain})
    elif typ=='Animator':
     r=component.read()
     if r.m_Controller:row['animators'].append({'path':path,'controller':self.key(r.m_Controller.deref()),'clips':self.controller(r.m_Controller.deref())})
    elif typ=='MeshRenderer':row['mesh_renderers'].append({'path':path,'component':self.key(component),'note':'网格与shader未烘焙为替代图'})
    elif typ=='MonoBehaviour':
     md=component.read_typetree()
     for field in ('EmitPoolObject','BlastAttack','BlastHitEffect'):
      if field not in md or not md[field]['m_PathID']:continue
      emitted=self.ref(md[field],component.assets_file);ed=emitted.read_typetree()
      row['emit_edges'].append({'from':self.key(component),'field':field,'to':self.key(emitted),'path':path})
      emitted_go=emitted if emitted.type.name=='GameObject' else self.ref(ed['m_GameObject'],emitted.assets_file)
      if emitted_go:walk(emitted_go,path+'/[发射引用]',[])
  pd=pool.read_typetree();walk(self.ref(pd['m_GameObject'],pool.assets_file),'',[])
  candidates=[r for r in row['renderers'] if self.images[r['sprite']]['name']==main_sprite_name]
  if not candidates:raise ValueError(name+'实际引用未找到主图 '+main_sprite_name)
  candidates.sort(key=lambda r:('light' in r['path'].rsplit('/',1)[-1].lower(),len(r['path'])))
  row['main_sprite']=candidates[0]['sprite'];row['main_renderer']=candidates[0]
  row['orientation']={'source_basis':'+X为弹体Projectile.dir/AutoRotateAlign前向；2026-12-15直接查看本脚本导出三张主PNG，箭身均水平朝右',
   'host_rotation_offset_degrees':0,'note':'直接显示主图并令宿主根节点按飞行角度旋转时偏移0；完整复用层级时另保留各local_transform'}
  return row


def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('--game',type=Path,default=Path(os.environ.get('ProgramFiles(x86)',r'C:\Program Files (x86)'))/'Steam/steamapps/common/Nine Sols')
 p.add_argument('--output',type=Path,default=Path(os.environ['LOCALAPPDATA'])/'NineWeave/资源验证/本机九日/弓箭')
 args=p.parse_args();ex=Exporter(args.game,args.output)
 modes=[ex.mode('Cloud',62307,'NormalArrow'),ex.mode('Explosion',62310,'ExplodingArrow O_0'),ex.mode('Tracking',62313,'ChasingArrow_0')]
 result={'schema':1,'source':'Nine Sols local data.unity3d references','modes':modes,'images':list(ex.images.values()),'clips':list(ex.clips.values()),
  'limitations':['导出原始Sprite贴图及曲线，不模拟原作材质、网格、粒子、混合与FSM状态选择','引用树含inactive复用节点；这些不代表实际发射时全部同时显示','sprite_tracks解析流式精灵帧；dense/constant原始数据保留，未臆造时长','主图是明确沿prefab找到的实际Sprite，不是完整材质合成效果']}
 (args.output/'弓箭资源.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps({'output':str(args.output),'images':len(ex.images),'clips':len(ex.clips),'modes':[{ 'name':m['name'],'main':ex.images[m['main_sprite']]['file'],'renderers':len(m['renderers']),'animations':len(m['animators'])} for m in modes]},ensure_ascii=True))

if __name__=='__main__':main()
