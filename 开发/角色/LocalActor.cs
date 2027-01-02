using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using Object=UnityEngine.Object;
namespace NineWeave {
 public sealed partial class LocalActor : IDisposable {
  [Serializable] public class Image { public string file; public int width,height; public float x,y,ppu; }
  [Serializable] public class Box { public float x,y,w,h; public bool enabled,trigger; }
  [Serializable] public class Point { public float x,y; }
  [Serializable] public class Polygon { public float x,y; public bool enabled,trigger; public Point[] points; }
  [Serializable] public class Node { public string path; public int parent; public bool active,enabled,flipX,flipY; public float[] position,rotation,scale,color; public int order; public string sprite; public Box[] boxes; public Polygon[] polygons; }
  [Serializable] public class Track { public int node,width; public string kind; public float[] values; }
  [Serializable] public class Clip { public string name; public float duration; public bool loop; public int frames; public Track[] tracks; public string[] sprites; }
  [Serializable] public class Remain { public string file;public int order;public float x,y,light; }
  [Serializable] public class Catalog { public Remain[] remains; public int schema,rate; public float referenceHeight,floorOffset; public Node[] nodes; public Image[] images; public Clip[] clips; }
  readonly Dictionary<string,Image> images=new Dictionary<string,Image>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,Sprite> loaded=new Dictionary<string,Sprite>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,Sprite> silhouettes=new Dictionary<string,Sprite>(StringComparer.OrdinalIgnoreCase);
  readonly List<Object> owned=new List<Object>();
  readonly List<Collider2D> overlap=new List<Collider2D>(), targets=new List<Collider2D>();
  public string LastHitDiagnostic {get;private set;}
  public float ActorScale { get { return scale>0?scale:1f; } }
  Catalog catalog; string folder,lastKey; float began,scale; GameObject root; GameObject[] parts; SpriteRenderer[] renderers; Collider2D[][] hitShapes;
  Vector3[] basePos,baseScale; Quaternion[] baseRot; Color[] baseColor; bool[] baseActive;
  public int Count { get { return clips.Count; } }
  public string SourceClip { get; private set; } public string SourceFrame { get; private set; }
  public Renderer Renderer { get { if(renderers==null||catalog==null)return null;for(int i=0;i<renderers.Length;i++)if(renderers[i]&&catalog.nodes[i].path=="PlayerSprite")return renderers[i];return null; } }
  public void Load(string path) {
   string json=Path.Combine(path,"原作动作层级.json"); if(!File.Exists(json))return;
   if(new FileInfo(json).Length>128*1024*1024)throw new InvalidDataException("原作动作缓存过大");
   catalog=JsonConvert.DeserializeObject<Catalog>(File.ReadAllText(json));
   if(catalog==null||catalog.schema!=2||catalog.nodes==null||catalog.images==null||catalog.clips==null)throw new InvalidDataException("原作动作缓存版本不符 schema="+(catalog==null?"null":catalog.schema.ToString())+" nodes="+(catalog==null||catalog.nodes==null?"null":catalog.nodes.Length.ToString())+" images="+(catalog==null||catalog.images==null?"null":catalog.images.Length.ToString())+" clips="+(catalog==null||catalog.clips==null?"null":catalog.clips.Length.ToString()));
   folder=path;
   foreach(Image x in catalog.images){if(x==null||String.IsNullOrEmpty(x.file)||Path.GetFileName(x.file)!=x.file||x.width<1||x.height<1)throw new InvalidDataException("原作图像索引无效");images[x.file]=x;}
   foreach(Clip x in catalog.clips)if(x!=null&&!String.IsNullOrEmpty(x.name)&&x.duration>0&&x.frames>0&&x.tracks!=null)clips[x.name]=x;
   if(!clips.ContainsKey("Idle"))throw new InvalidDataException("缺少原作待机动作");
   DrawTravelArt();
   foreach(string hook in new[]{"GrabHookStart","GrabHookFlying"}){
    Clip rig;if(clips.TryGetValue(hook,out rig)&&rig.sprites!=null)foreach(string file in rig.sprites)LoadSprite(file);
   }
   PrepareHookArt();
   // Load common movement frames before control is handed to the player.
   foreach(string name in new[]{"Idle","RunStart","Run","RunBreak","TurnAround","Jump_2_Fall","ParryDeflect_0","ParryDeflect_1","ParryDeflect_2","ParryAirSpinNormalHit","ParryCounterDeflectAttack","ParryCounterDefense","ParryCounterPrepare","5_FooAttackInitDash","5_FooAttackHit","Jump_1_Jump","Jump_3_FallLoop","Jump_4_FallToGround","AirAttack","AirAttack2","Attack","Attack2","Parry_0","Parry Air"}){
    Clip move;if(clips.TryGetValue(name,out move)&&move.sprites!=null)foreach(string file in move.sprites)LoadSprite(file);
   }
  }
  string Resolve(string key,bool air) {
   switch(key){
    case "连击1":case "平斩":return air?"AirAttack":"Attack";case "连击2":case "反手斩":return air?"AirAttack2":"Attack2";case "连击3":return PoweredThird?"Attack3 Charged":air?"AirAttack3":"Attack3";
    case "入水":return "Jump_2_Fall";case "浮水":case "游水":case "疾泳":return "Jump_3_FallLoop";
    case "待机":return "Idle";case "虚弱落地":return "Jump_4_FallToGround_Weak";case "虚弱行走":return "Run_Weak";case "虚弱待机":return "Idle_Weak";case "奔跑":return "Run";case "疾跑":return "FastRun";case "行走":case "查看地图行走":return "Walk";
    case "打开地图":case "查看地图":return "YeeHackDrone";
    case "收起地图":return "YeeHackDroneExit";
    case "对话":case "谈话示意":return "Interact";
    case "侧身应答":case "背身":return "ZInteract";
    case "回到侧身":return "ZToIdle";
    case "进门":return "ZEnter";case "出门":return "ZExit";
    case "抬头":case "收回仰视":return "LookingUp";
    case "收回视线":return "LookingDown";
    case "水中受力":return "HurtInAirKnockBack";
    case "挑战":case "挑战收势":case "蓄满":return "Stand";
    case "空中蓄势":return "Jump_2_Fall";
    case "起手结印":case "蓄力":return air?"Jump_2_Fall":"Hacking";
    case "下击起势":return "ShieldBreakAttackStart";
    case "掷出":return air?"ThrowBomb":"Interact";
    case "迎击突进":return "BackStabDash";
    case "收势":return air?"Jump_2_Fall":"Stand";
    case "强撑":return "HurtCoughBloodWeak";
    case "虚弱起身":return "Jump_4_FallToGround_Weak";
    case "起跑":return "RunStart";case "停步":return "RunBreak";case "转身":return "TurnAround";case "起跳":case "高跳":return "Jump_1_Jump";case "下落":return "Jump_3_FallLoop";case "落地":return "Jump_4_FallToGround";case "速落":return "FastFall";case "重落地":return "FastFallToGround";case "二段跳":return "AirJump";
    case "冲刺斩":return "DodgeAttack";case "冲刺收势":return "RunBreak";case "冲刺":case "后撤":return "DashRollDodge";case "空中冲刺":return "DashRollDodgeInAir";case "格挡":return "Parry_0";case "空中格挡":return "Parry Air";case "地面化解":return "ParryDeflect_"+deflectIndex;case "踢化解":return "ParryAirSpinNormalHit";case "空防接触":return "Parry Air";case "精准格挡":return air?"ParryAirSpinNormalHit":"ParryDeflect_0";
    case "无量防御":return "ParryCounterDefense";case "蓄力反击":return "ParryCounterDeflectAttack";case "无量准备":case "无量蓄满":return "ParryCounterPrepare";case "蓄力斩":return air?"AirChargeAttack":"AttackCharged";case "贴中":return "5_FooAttackHit";case "贴符":return air?"5_FooAttack_Air":"5_FooAttackInitDash";case "引爆":return "5_FooExplodeAll_一氣貫通";case "踢颅击":return "JumpSpinKick";case "踢中":return "JumpSpinKickNormalHitted";case "上斩":return "AirAttackUp";case "下斩":return "ShieldBreakAttack_DropLoop";
    case "拉弓":return air?"Shoot In Air Prepare":"1_Shoot Normal Arrow Prepare";
    // The legacy Shoot clips have no live bow hierarchy. Share the release rig only.
    case "爆破放箭":case "放箭":case "蓄力放箭":return air?"Shoot In Air Charged Release":"1_Shoot Normal Arrow Charged Release";
    case "注气":return "5_FooCharging 收放自如";case "蓄气引爆":return "5_FooChargeExplode";
    case "一气送气":return "5_FooExplodeAll_一氣貫通";
    case "符咒收势":return air?"FooExplodeRecoveryInAir":"FooExplodeRecovery";
    case "被抓":return "HurtGrabbed";case "钩索起手":case "钩索出手":return "GrabHookStart";
    case "钩索收势":case "钩索接环":return "GrabHookFlying";
    case "悬环":return "Rope_Idle";case "转环":return "Rope_TurnAround";case "脱环":return "Jump_1_Jump";
    case "单膝":case "跪下":case "跪起":case "俯卧":return "GetUp";
    case "跪坐":return "SavePointStay";case "背身跪下":return "SavePointEnter";
    case "滑行":return "Crouch";
    case "起立":return "Stand";
    case "倒下":return "LieDownFromAir";
    case "伏地":return "LieDownLoop";
    case "仰起":case "撑起":return "GetUp";
    case "负伤":return "HurtNotMove";
    case "翻跌":return "HurtLargeFallStart_空中被打後翻";
    case "脱身翻越":return "DashRollDodgeInAir";
    case "转向远处":return "ZInteract";case "转回正面":return "ZExit";
    case "回首":return "TurnAround";
    case "俯行":return "Run_Weak";
    case "摆弄":return "Interact";case "借力跃起":return "Jump_1_Jump";
    case "挣脱":return "ParriedKnockback";case "迎战":return "Parry_0";
    case "笼中蜷身":case "笼中左倾":case "笼中右倾":return "Crouch";
    case "笼中挣动":return "HurtGrabbed";case "随笼坠落":return "HurtGrabbedFromTop";
    case "破笼翻落":return "2_HurtInAirFallLoop";case "破笼倒地":return "LieDownFromAir";
    case "破笼伏地":return "LieDownLoop";case "破笼起身":return "GetUp";
    case "泡蛆噬丝":case "寄生收身":case "寄生抱元":return "HurtNotMove";
    case "寄生松手":return "Jump_4_FallToGround_Weak";
    case "虚弱起步":return "RunStart Weak";case "虚弱停步":return "RunBreak Weak";
    case "虚弱翻滚":return "DashRollDodge_Weak";case "虚弱空翻":return "DashRollDodgeInAir_Weak";
    case "虚弱仰视":return "LookedUpLoop";case "虚弱俯视":return "LookedDownLoop";
    case "上冲蓄势":return "LookingUp";case "上冲起跃":return "GrabHookFlying";case "上冲飞升":return "GrabHookFlying";
    case "上冲收势":return "Jump_2_Fall";case "上冲触顶":return "HurtInAirKnockBack";
    case "乘风升空":case "展斗篷":case "收斗篷":case "斗篷滑翔":return "HangInAir";
    case "抱元守一":return "Hacking";case "收元":return "ChargingFishBallEnd";
    case "入梦打坐":return "SavePointStay";
    case "下弦织忆":return "Absorbing";
    case "起弦":case "收弦":case "拨弦转身":case "演奏":case "低音织弦":case "高音织弦":case "唤兽曲":return "Absorbing";
    case "攀墙起势":return "WallRunStart";case "紧贴墙面":return "WallStick";case "贴墙二剑":return "WallAttack 2";case "贴墙出剑":return "WallAttack";
    case "蹬墙跳":return "WallJump";case "滑墙":return "WallSlide";case "爬墙":return "WallRun";case "挂边":return "WallGrabLedge";case "攀越":return "WallRunUpLedge";case "受击":case "硬直":return air?"HurtInAirKnockBack":"HurtOnGroundKnockBack";
    case "死亡":case "落入危险":case "触刺":return "Die";case "死亡结束":return "DyingLoop";case "复活":case "复位":return "RespawnGetUp";case "起身":case "苏醒":return "SavePointExit";case "坐下":return "SavePointEnter";case "休息":case "入睡":return "SavePointStay";
    case "拾取":case "进入房间":return "Interact";case "治疗":case "治疗准备":case "治疗完成":case "治疗中断":return "Heal";case "钩索":return "GrabHookFlying";case "投掷":return "Shoot";case "仰视":return "LookedUpLoop";case "俯视":return "LookedDownLoop";default:return null;
   }
  }
  static Vector3 V(float[] a,Vector3 d){return a!=null&&a.Length>=3?new Vector3(a[0],a[1],a[2]):d;}
  static Quaternion Q(float[] a){return a!=null&&a.Length>=4?new Quaternion(a[0],a[1],a[2],a[3]):Quaternion.identity;}
  static Color C(float[] a){return a!=null&&a.Length>=4?new Color(a[0],a[1],a[2],a[3]):Color.white;}
  public Vector3 SpriteOffset(Sprite s){
   Image im;
   if(!s||!images.TryGetValue(s.name,out im))return Vector3.zero;
   return new Vector3(im.x,im.y,0)*.01f;
  }
  SpriteRenderer nocked,bowGlow;
  public void ShowNocked(Sprite arrow){
   if(!arrow||parts==null||shownFrame<10){if(nocked)nocked.enabled=false;if(bowGlow)bowGlow.enabled=false;return;}
   if(!nocked){
    int index=Array.FindIndex(catalog.nodes,n=>n.path=="PlayerSprite/Yee_Skill/HoHoYee_Archery/ShootPos");
    if(index<0)return;
    var go=new GameObject("弓上原作箭");go.layer=parts[index].layer;
    go.transform.SetParent(parts[index].transform,false);
    nocked=go.AddComponent<SpriteRenderer>();
    nocked.sortingLayerID=renderers[bodyIndex].sortingLayerID;
    nocked.sortingOrder=renderers[bodyIndex].sortingOrder+2;
    var glow=EffectSprite("ChargeAttackParticle for Arrow/Glow");
    if(glow){
     var light=new GameObject("拉弓蓄光");light.layer=go.layer;
     light.transform.SetParent(go.transform,false);
     light.transform.localScale=Vector3.one*.36f;
     light.transform.localPosition=-glow.bounds.center*.36f;
     bowGlow=light.AddComponent<SpriteRenderer>();bowGlow.sprite=glow;
     bowGlow.sortingLayerID=nocked.sortingLayerID;bowGlow.sortingOrder=nocked.sortingOrder-1;
    }
   }
   nocked.sprite=arrow;nocked.enabled=true;
   if(bowGlow){
    bowGlow.enabled=true;
    bowGlow.color=new Color(.5803922f,.9867215f,1,.74f*Mathf.Clamp01((shownFrame-12)/32f));
   }
   nocked.color=new Color(1,1,1,Mathf.Clamp01((shownFrame-9)/5f));
  }
  public Vector3 DotPosition(int index){
   if(parts==null||bodyIndex<0)return Vector3.zero;
   string path="PlayerSprite/Effect_Foo/FooDots/D"+(index+1);
   int i=Array.FindIndex(catalog.nodes,n=>n.path==path);
   if(i<0)return parts[bodyIndex].transform.position;
   return parts[i].transform.position;
  }
  public struct ContactFrame {
   public Sprite sprite;
   public Vector3 position,scale;
   public Color color;
   public float angle;
  }
  public ContactFrame Contact(string name,float age,int layer){
   Clip clip;clips.TryGetValue("Contact/"+name,out clip);
   return Contact(clip,name,age,layer);
  }
  ContactFrame Contact(Clip clip,string name,float age,int layer){
   var result=new ContactFrame{scale=Vector3.one,color=Color.white};
   if(clip==null||age>=clip.duration)return result;
   int frame=(int)(age*60);
   foreach(var t in clip.tracks){
    if(t.node!=layer||t.values.Length<t.width||t.width<1)continue;
    int k=Mathf.Clamp(frame,0,t.values.Length/t.width-1)*t.width;
    float v=t.values[k];
    switch(t.kind){
     case "enabled":
      // The ordinary receiver has no child sprite. Gate its spark by actual impact.
      if(v<.5f&&name!="YeeParryNot Accurate")return new ContactFrame();break;
     case "active":if(v<.5f)return new ContactFrame();break;
     case "sprite":
      int ix=Mathf.RoundToInt(v);
      if(ix>=0&&ix<clip.sprites.Length)result.sprite=LoadSprite(clip.sprites[ix]);break;
     case "color_r":result.color.r=v;break;
     case "color_g":result.color.g=v;break;
     case "color_b":result.color.b=v;break;
     case "color_a":result.color.a=v;break;
     case "scale":result.scale=new Vector3(v,t.values[k+1],1);break;
     case "position":result.position=new Vector3(v,t.values[k+1],0)*units[bodyIndex];break;
     case "euler":result.angle=t.values[k+2];break;
    }
   }
   return result;
  }
  public Sprite EffectSprite(string path,int frame=-1){
   if(catalog==null)return null;
   int node=Array.FindIndex(catalog.nodes,n=>n.path==path);
   if(node<0)return null;
   Clip clip;
   if(frame>=0&&clips.TryGetValue("5_FooAttackInitDash",out clip)){
    foreach(var t in clip.tracks)if(t.node==node&&t.kind=="sprite"&&t.values.Length>0){
     for(int f=Mathf.Min(frame,t.values.Length-1);f>=0;f--){
      int ix=Mathf.RoundToInt(t.values[f]);
      if(ix>=0&&ix<clip.sprites.Length&&!String.IsNullOrEmpty(clip.sprites[ix]))return LoadSprite(clip.sprites[ix]);
     }
    }
   }
   return LoadSprite(catalog.nodes[node].sprite);
  }
  // Split each original frame at the waterline. Cache cropped views of the existing frames,
  // and leave the player's transform, hitboxes and the host's ripples alone.
  SpriteRenderer submerged;
  Sprite swimOriginal;
  Vector3 swimOrigin;
  void RestoreSwimFrame(){
   if(submerged)submerged.enabled=false;
   if(swimOriginal&&bodyIndex>=0&&renderers!=null&&renderers[bodyIndex]){
    renderers[bodyIndex].sprite=swimOriginal;
    renderers[bodyIndex].transform.localPosition=swimOrigin;
   }
   swimOriginal=null;
  }
  void SurfaceFrame(HeroController hero){
   if(bodyIndex<0)return;
   var sr=renderers[bodyIndex];if(!sr||!sr.sprite)return;
   swimOriginal=sr.sprite;swimOrigin=sr.transform.localPosition;
   var tex=swimOriginal.texture;int cut=Mathf.RoundToInt(tex.height*.43f);
   string id="surface/"+swimOriginal.name;Sprite head;
   if(!loaded.TryGetValue(id,out head)){
    head=Sprite.Create(tex,new Rect(0,cut,tex.width,tex.height-cut),Vector2.zero,100,0,SpriteMeshType.FullRect);
    head.name=swimOriginal.name;owned.Add(head);loaded[id]=head;
   }
   Sprite legs;
   string lower="submerged/"+swimOriginal.name;
   if(!loaded.TryGetValue(lower,out legs)){
    legs=Sprite.Create(tex,new Rect(0,0,tex.width,cut),Vector2.zero,100,0,SpriteMeshType.FullRect);
    legs.name=lower;owned.Add(legs);loaded[lower]=legs;
   }
   if(!submerged){
    var part=new GameObject("水下身体");part.layer=sr.gameObject.layer;
    part.transform.SetParent(sr.transform,false);submerged=part.AddComponent<SpriteRenderer>();
    submerged.sharedMaterial=sr.sharedMaterial;
   }
   submerged.sprite=legs;submerged.sortingLayerID=sr.sortingLayerID;submerged.sortingOrder=sr.sortingOrder;
   submerged.flipX=sr.flipX;submerged.transform.localPosition=Vector3.down*(cut*.01f);
   submerged.color=sr.color*new Color(.78f,.91f,1f,.52f);submerged.enabled=sr.enabled;
   sr.sprite=head;
   sr.transform.localPosition=swimOrigin+Vector3.up*(cut*.01f*sr.transform.localScale.y);
   root.transform.position+=Vector3.up*(hero.transform.position.y-.42f-sr.bounds.min.y);
  }
  Sprite LoadSprite(string file){return LoadSprite(file,false);}
  Sprite LoadSprite(string file,bool white){
   var cache=white?silhouettes:loaded;
   if(String.IsNullOrEmpty(file))return null;Sprite s;if(cache.TryGetValue(file,out s))return s;Image info;if(!images.TryGetValue(file,out info))return null;
   FileInfo f=new FileInfo(Path.Combine(folder,file));if(!f.Exists||f.Length>16*1024*1024)return null;Texture2D t=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(t);
   if(!ImageConversion.LoadImage(t,File.ReadAllBytes(f.FullName),!white))return null;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
   if(white){
    // The memory finish is a white cutout. Only its few body frames need an
    // alpha mask. Release CPU pixels immediately and leave the live actor intact.
    var px=t.GetPixels32();
    for(int i=0;i<px.Length;i++)px[i]=new Color32(255,255,255,px[i].a);
    t.SetPixels32(px);t.Apply(false,true);
   }
   s=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.zero,100,0,SpriteMeshType.FullRect);s.name=file;cache[file]=s;owned.Add(s);return s;
  }
  float[] units;
  Vector3[] originCorrection;
  static float SourceUnit(Image im){return im!=null&&im.ppu>0?im.ppu*.01f:.08f;}
  void Build(HeroController hero,Renderer basis){
   units=new float[catalog.nodes.Length];originCorrection=new Vector3[units.Length];
   var body=Array.Find(catalog.nodes,n=>n.path=="PlayerSprite");
   Image reference;images.TryGetValue(body.sprite,out reference);
   float sceneUnit=SourceUnit(reference);
   for(int i=0;i<units.Length;i++){
    var path=catalog.nodes[i].path??"";
    // Bones and trigger geometry use the same source coordinates as the sword artwork.
    units[i]=path==""?.01f:sceneUnit;
    if(catalog.nodes[i].parent==0)
     originCorrection[i]=Vector3.up*(-V(body.position,Vector3.zero).y*sceneUnit-V(catalog.nodes[0].position,Vector3.zero).y*.01f);
   }
   root=new GameObject("羿 · 原作层级动画");parts=new GameObject[catalog.nodes.Length];renderers=new SpriteRenderer[parts.Length];hitShapes=new Collider2D[parts.Length][];basePos=new Vector3[parts.Length];baseScale=new Vector3[parts.Length];baseRot=new Quaternion[parts.Length];baseColor=new Color[parts.Length];baseActive=new bool[parts.Length];
   for(int i=0;i<parts.Length;i++){Node n=catalog.nodes[i];parts[i]=new GameObject(String.IsNullOrEmpty(n.path)?"SpriteHolder":Path.GetFileName(n.path));parts[i].transform.SetParent(n.parent>=0?parts[n.parent].transform:root.transform,false);parts[i].transform.localPosition=basePos[i]=V(n.position,Vector3.zero)*units[i]+originCorrection[i];parts[i].transform.localRotation=baseRot[i]=Q(n.rotation);parts[i].transform.localScale=baseScale[i]=V(n.scale,Vector3.one);baseColor[i]=C(n.color);baseActive[i]=n.active;if(!String.IsNullOrEmpty(n.sprite)&&(n.path??"").IndexOf("LightMask",StringComparison.OrdinalIgnoreCase)<0){var surface=new GameObject("原作图像");surface.transform.SetParent(parts[i].transform,false);SpriteRenderer r=surface.AddComponent<SpriteRenderer>();renderers[i]=r;r.sprite=n.active?LoadSprite(n.sprite):null;r.enabled=n.enabled;r.color=baseColor[i];r.sortingLayerID=basis.sortingLayerID;r.sortingOrder=basis.sortingOrder+n.order;r.flipX=n.flipX;r.flipY=n.flipY;r.gameObject.layer=basis.gameObject.layer;}
    if(n.path=="Effect_Attack")bladeArt=i;
    if(n.path=="HitBoxManager")bladeShape=i;
    if(n.path=="HitBoxManager/JumpSpinKick"){
     // The installed rig uses a radius 22 circle on both kick objects. Older indexes only kept polygons.
     var circle=parts[i].AddComponent<CircleCollider2D>();circle.radius=22f*units[i];circle.isTrigger=true;circle.enabled=false;
     hitShapes[i]=new Collider2D[]{circle};
    }
    if(n.path=="HitBoxManager/AttackTop"||n.path=="HitBoxManager/AttackFront"||n.path=="HitBoxManager/Third Attack"||n.path=="HitBoxManager/ChargedAttackFront"){
     var shapes=new List<Collider2D>();if(n.boxes!=null)foreach(Box b in n.boxes){var c=parts[i].AddComponent<BoxCollider2D>();c.offset=new Vector2(b.x*units[i],b.y*units[i]);c.size=new Vector2(b.w*units[i],b.h*units[i]);c.isTrigger=b.trigger;c.enabled=false;shapes.Add(c);}
     if(n.polygons!=null)foreach(Polygon p in n.polygons){var c=parts[i].AddComponent<PolygonCollider2D>();c.offset=new Vector2(p.x*units[i],p.y*units[i]);c.isTrigger=p.trigger;c.enabled=false;if(p.points!=null&&p.points.Length>=3){var points=new Vector2[p.points.Length];for(int q=0;q<points.Length;q++)points[q]=new Vector2(p.points[q].x*units[i],p.points[q].y*units[i]);c.points=points;}shapes.Add(c);}
     hitShapes[i]=shapes.ToArray();
    }
   }
   var box=hero.GetComponent<Collider2D>();var height=box?box.bounds.size.y:0f;
   scale=(height>.2f?height:2f)*100f/Mathf.Max(1,catalog.referenceHeight)*1.08f;
  }
  bool[] explicitEnabled,animatedSprite;
  readonly HashSet<int> dirtyNodes=new HashSet<int>();
  bool initializedPose;
  int chargedImage=-1;
  public bool PoweredThird,PoweredBlade,Confiscated;
  int bladeArt=-1,bladeShape=-1;
  bool shortSword;
  void ShortenBlade(int index){
   if(index<0)return;
   var s=baseScale[index];
   parts[index].transform.localScale=new Vector3(s.x*Rules.PrisonReach,s.y*Rules.PrisonReach,s.z);
   dirtyNodes.Add(index);
  }
  bool swingAir;
  int deflectIndex=-1;
  float deflectPhase;
  bool deflecting;
  string swingName;
  float lastSwingPhase;
  // Restore only the transforms modified by the previous pose.
  void ResetNode(int i){
   var tr=parts[i].transform;
   tr.localPosition=basePos[i];tr.localRotation=baseRot[i];tr.localScale=baseScale[i];
   if(parts[i].activeSelf!=baseActive[i])parts[i].SetActive(baseActive[i]);
  }
  int bodyIndex=-1,shownFrame=-1;
  public int ActiveLayers {get;private set;}
  float recoveryAt=-100,internalAt=-100;
  int lastRecovery=-1,lastInternal=-1;
  public bool HealVisible {get;private set;}
  public void Recover(bool injury){
   if(injury)internalAt=Time.time;else recoveryAt=Time.time;
  }
  int EffectFrame(string key,float at,out Clip effect){
   if(!clips.TryGetValue(key,out effect))return -1;
   var time=Time.time-at;
   return time>=0&&time<effect.duration?Mathf.Min(effect.frames-1,(int)(time*60)):-1;
  }
  void Apply(Clip clip,int frame){
   if(explicitEnabled==null||explicitEnabled.Length!=parts.Length){explicitEnabled=new bool[parts.Length];animatedSprite=new bool[parts.Length];}
   Array.Clear(explicitEnabled,0,parts.Length);Array.Clear(animatedSprite,0,parts.Length);
   if(!initializedPose){for(int i=0;i<parts.Length;i++)ResetNode(i);initializedPose=true;}
   else foreach(int i in dirtyNodes)ResetNode(i);
   dirtyNodes.Clear();
   for(int i=0;i<parts.Length;i++){if(renderers[i]){
    if(i!=bodyIndex&&renderers[i].enabled&&renderers[i].sprite&&renderers[i].sprite.name!=catalog.nodes[i].sprite)renderers[i].sprite=LoadSprite(catalog.nodes[i].sprite);
    renderers[i].color=baseColor[i];renderers[i].flipX=catalog.nodes[i].flipX;renderers[i].flipY=catalog.nodes[i].flipY;
    bool body=catalog.nodes[i].path=="PlayerSprite";if(body)bodyIndex=i;renderers[i].enabled=body;}}
   Blend(clip,frame);
  }
  bool SceneOnly(string path){
   return path.Contains("/預覽/")||path.EndsWith("/BlinkLight")||path=="Effect_Attack/ChargeAttack/Glow"||
          path.Contains("/Light/LM")||path.EndsWith("/ShootArrowLM")||path.Contains("C 劍氣玉/");
  }
  void Blend(Clip clip,int frame){
   if(clip.tracks==null)return;
   bool needleOnly=clip.name=="Absorbing";
   foreach(Track t in clip.tracks){if(t==null||t.node<0||t.node>=parts.Length||t.values==null||t.values.Length==0)continue;if(needleOnly&&t.node!=bodyIndex)continue;int w=Mathf.Max(1,t.width),k=Mathf.Clamp(frame,0,t.values.Length/w-1)*w;GameObject go=parts[t.node];dirtyNodes.Add(t.node);SpriteRenderer r=renderers[t.node];if(r&&(t.kind=="position"||t.kind=="scale"||t.kind=="rotation")&&catalog.nodes[t.node].enabled)animatedSprite[t.node]=true;
    if(t.kind=="position"){
     // Root X is already applied to the body by Advance/Lunge. Keep the local Y of the clip.
     bool moved=t.node==0&&((KeyConfig.SolDash&&(clip.name=="DashRollDodge"||clip.name=="DashRollDodgeInAir"))||((clip.name=="Attack"||clip.name=="Attack2"||clip.name=="Attack3"||clip.name=="Attack3 Charged"||clip.name=="AirAttack"||clip.name=="AirAttack2"||clip.name=="AirAttack3"))||clip.name=="5_FooAttack_Air"||clip.name=="5_FooAttackInitDash"||clip.name=="5_FooAttackHit"||clip.name=="AttackCharged"||clip.name=="AirChargeAttack"||clip.name=="DodgeAttack");
     go.transform.localPosition=new Vector3(moved?0:t.values[k],KeyConfig.SolDash&&t.node==0&&clip.name=="FastFall"?t.values[1]:w>1?t.values[k+1]:0,w>2?t.values[k+2]:0)*units[t.node]+originCorrection[t.node];
    }
    else if(t.kind=="scale")go.transform.localScale=new Vector3(t.values[k],w>1?t.values[k+1]:1,w>2?t.values[k+2]:1);
    else if(t.kind=="euler"&&w==3)go.transform.localRotation=Quaternion.Euler(t.values[k],t.values[k+1],t.values[k+2]);
    else if(t.kind=="rotation")go.transform.localRotation=new Quaternion(t.values[k],w>1?t.values[k+1]:0,w>2?t.values[k+2]:0,w>3?t.values[k+3]:1);
    else if(t.kind=="active"){bool on=t.values[k]>.5f;if(on&&r&&!r.sprite)r.sprite=LoadSprite(catalog.nodes[t.node].sprite);go.SetActive(on);}else if(t.kind=="enabled"&&r){r.enabled=t.values[k]>.5f;explicitEnabled[t.node]=true;}else if(t.kind=="flipX"&&r)r.flipX=t.values[k]>.5f;else if(t.kind=="flipY"&&r)r.flipY=t.values[k]>.5f;
    else if(t.kind.StartsWith("color_")&&r){animatedSprite[t.node]=true;Color c=r.color;float v=t.values[k];if(t.kind=="color_r")c.r=v;else if(t.kind=="color_g")c.g=v;else if(t.kind=="color_b")c.b=v;else c.a=v;r.color=c;}
    else if(t.kind=="sprite"&&r&&clip.sprites!=null&&clip.sprites.Length>0){animatedSprite[t.node]=true;int ix=Mathf.Clamp(Mathf.RoundToInt(t.values[k]),0,clip.sprites.Length-1);string file=clip.sprites[ix];r.sprite=LoadSprite(file);}
   }
   if(!needleOnly)foreach(Track t in clip.tracks)if(t!=null&&t.kind=="active"&&t.node>=0&&t.node<parts.Length&&t.values!=null&&t.values.Length>0&&t.values[Mathf.Clamp(frame,0,t.values.Length-1)]>.5f){
    for(int i=0;i<parts.Length;i++)if(renderers[i]&&!explicitEnabled[i]&&catalog.nodes[i].enabled&&IsDescendant(i,t.node)){
     if(!animatedSprite[i]&&!renderers[i].sprite)renderers[i].sprite=LoadSprite(catalog.nodes[i].sprite);
     renderers[i].enabled=true;
    }
   }
   for(int i=0;i<parts.Length;i++){
    var r=renderers[i];if(!r)continue;
    if(animatedSprite[i]&&!explicitEnabled[i])r.enabled=true;
    if(i==bodyIndex&&OnWallClip(clip.name))r.flipX=false;
    // The ground clip turns off the wind-up group on frame 11. Keep the
    // outgoing blade visible through its authored alpha fade, without reactivating the impact.
    if((clip.name=="AttackCharged"||clip.name=="AirChargeAttack")&&frame>=11&&catalog.nodes[i].path=="Effect_Attack/ChargeAttack/ChargeAttackSprite"){
     dirtyNodes.Add(catalog.nodes[i].parent);parts[i].transform.parent.gameObject.SetActive(true);
     var impact=parts[i].transform.parent.Find("Impact");
     if(impact){impact.gameObject.SetActive(false);int ix=Array.IndexOf(parts,impact.gameObject);if(ix>=0)dirtyNodes.Add(ix);}
    }
    if(!r.enabled)continue;
    var n=catalog.nodes[i];string path=n.path??"";
    if(SceneOnly(path)||path.EndsWith("/Slash_Sprite")||
       ((clip.name=="AirAttack"||clip.name=="Attack")&&path=="Effect_Attack/A"&&frame>=19)){r.enabled=false;continue;}
    // Atlas trimming belongs to the image only. Descendants stay on the
    // original bone even when the next frame has a different crop or pivot.
    Image im;if(!r.sprite||!images.TryGetValue(r.sprite.name,out im))continue;
    float ratio=units[i]/SourceUnit(im);
    float x=r.flipX?-im.x:im.x,y=r.flipY?-im.y:im.y;
    if(path=="Effect_Attack/ChargeAttack/ChargeAttackSprite")chargedImage=i;
    r.transform.localScale=Vector3.one*ratio;
    r.transform.localRotation=Quaternion.identity;
    r.transform.localPosition=new Vector3(x,y,0)*(.01f*ratio);
    if(path=="PlayerSprite/Effect_Foo/FOO"&&(clip.name=="5_FooAttack_Air"||clip.name=="5_FooAttackInitDash")){
     // The paper is skinned, with a detached sprite pivot. Reconstruct the paper axis
     // from the authored grip and tip, in FOO space (the root already mirrors left).
     var grip=parts[i].transform.Find("Foo1");
     var tip=grip?grip.Find("Foo2/Foo3/Foo4"):null;
     if(tip){
      Vector3 rootPoint=grip.localPosition;
      Vector3 axis=parts[i].transform.InverseTransformPoint(tip.position)-rootPoint;
      if(axis.sqrMagnitude>.0001f){
       var turn=Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg-90);
       r.transform.localRotation=turn;
       r.transform.localPosition=rootPoint+turn*new Vector3(-im.width*.5f,-3,0)*(.01f*ratio);
      }
     }
    }
   }
  }
  bool IsDescendant(int node,int ancestor){for(int p=node;p>=0;p=catalog.nodes[p].parent)if(p==ancestor)return true;return false;}
  readonly Dictionary<Collider2D,Vector3> bladePoints=new Dictionary<Collider2D,Vector3>();
  public Vector3 BladePoint(Collider2D box){
   Vector3 point;
   return bladePoints.TryGetValue(box,out point)?point:box.bounds.center;
  }
  readonly List<Collider2D> railFaces=new List<Collider2D>();
  void TouchRailAbove(Collider2D blade){
   // An airborne front swing has a lower top edge than a nail upstroke.
   // Bridge only the last part of the head-to-rail gap. Never enlarge
   // the combat shape or reach around a corner to a different crate.
   const float tolerance=.40f;
   var bounds=blade.bounds;
   var filter=new ContactFilter2D();filter.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.INTERACTIVE_OBJECT);filter.useTriggers=true;
   railFaces.Clear();
   Physics2D.OverlapBox(new Vector2(bounds.center.x,bounds.max.y+tolerance*.5f),new Vector2(bounds.size.x,tolerance),0f,filter,railFaces);
   foreach(var face in railFaces){
    if(!face||overlap.Contains(face)||!face.GetComponent<TinkEffect>()||!face.GetComponentInParent<HitSlidePlatform>())continue;
    if(face.name!="Tinker"||face.bounds.min.y<=bounds.center.y)continue;
    var separation=blade.Distance(face);
    if(separation.isValid&&separation.distance<=tolerance&&separation.normal.y<-.65f)overlap.Add(face);
   }
  }
  public IList<Collider2D> HitTargets(int combo){
   bladePoints.Clear();targets.Clear();LastHitDiagnostic="角色层级未就绪";if(root==null||!root.activeInHierarchy||catalog==null)return targets;
   string required=combo==4?"HitBoxManager/AttackTop":combo==5?"HitBoxManager/JumpSpinKick":combo==0?"HitBoxManager/ChargedAttackFront":combo==3?"HitBoxManager/Third Attack":"HitBoxManager/AttackFront";
   var filter=new ContactFilter2D();filter.SetLayerMask((1<<(int)GlobalEnums.PhysLayers.ENEMIES) |
       (combo==4?0:(combo==5?1<<(int)GlobalEnums.PhysLayers.BOUNCER:0)|(1<<0)|(1<<8)|(1<<12)|(1<<16)|(1<<17)|(1<<19)|(1<<21)|(1<<25)|(1<<26)|(1<<31)));filter.useTriggers=true;
   for(int i=0;i<hitShapes.Length;i++)if(hitShapes[i]!=null&&catalog.nodes[i].path==required&&parts[i].activeInHierarchy){
    foreach(Collider2D c in hitShapes[i]){if(!c)continue;c.enabled=true;Physics2D.SyncTransforms();overlap.Clear();int count=c.Overlap(filter,overlap);
     if(swingAir&&combo>=1&&combo<=3){TouchRailAbove(c);count=overlap.Count;}
     var charged=combo==0&&chargedImage>=0?renderers[chargedImage]:null;
     if(charged&&charged.enabled&&charged.sprite&&charged.gameObject.activeInHierarchy){
      // The paid blade lengthens the image, not the authored trigger. Retain
      // its active frames and height while testing the rendered horizontal span.
      var artBounds=charged.bounds;
      var strip=new Vector2(artBounds.center.x,c.bounds.center.y);
      overlap.Clear();
      count=Physics2D.OverlapBox(strip,new Vector2(artBounds.size.x,c.bounds.size.y),0,filter,overlap);
     }
     LastHitDiagnostic=parts[i].name+" active="+parts[i].activeInHierarchy+" layer="+c.gameObject.layer+" bounds="+c.bounds+" powered="+PoweredBlade+" art="+(charged?charged.bounds.ToString():"-")+" overlaps="+count+" targets="+string.Join(",",overlap.Select(x=>x.name+":"+x.gameObject.layer));foreach(Collider2D target in overlap)if(target&&target!=c&&!target.transform.IsChildOf(root.transform)&&!targets.Contains(target)){
      if(combo!=5&&target.gameObject.layer==17&&!target.GetComponent<TinkEffect>()&&!target.GetComponent<HitRigidbody2D>()&&!Fight.TendrilSensor(target))continue;
      var b=c.bounds;var other=target.bounds;
      if(combo==0&&chargedImage>=0){
       var art=renderers[chargedImage];
       if(art&&art.enabled&&art.sprite&&art.gameObject.activeInHierarchy){
        var edge=art.bounds;
        if(root.transform.localScale.x>0?other.max.x<root.transform.position.x-.1f:other.min.x>root.transform.position.x+.1f)continue;
        if(other.min.x>edge.max.x+.04f||other.max.x<edge.min.x-.04f)continue;
        b.SetMinMax(new Vector3(edge.min.x,b.min.y,b.min.z),new Vector3(edge.max.x,b.max.y,b.max.z));
       }
      }
      Vector3 mid=(Vector3.Max(b.min,other.min)+Vector3.Min(b.max,other.max))*.5f;
      // Ordinary attacks already passed the animated collider overlap. A second
      // 2.5-unit clip discarded the tip of both the standing and airborne arcs.

      bladePoints[target]=target.ClosestPoint(mid);targets.Add(target);
     }
     c.enabled=false;}
   }
   return targets;
  }
  public string HitDiagnostics(int combo){
   if(parts==null||catalog==null)return "角色层级未就绪";
   string required=combo==4?"HitBoxManager/AttackTop":combo==5?"HitBoxManager/JumpSpinKick":combo==0?"HitBoxManager/ChargedAttackFront":combo==3?"HitBoxManager/Third Attack":"HitBoxManager/AttackFront";
   var rows=new List<string>();
   for(int i=0;i<parts.Length;i++)if(hitShapes[i]!=null&&catalog.nodes[i].path==required){
    foreach(var c in hitShapes[i])if(c){
     c.enabled=true;Physics2D.SyncTransforms();overlap.Clear();
     var filter=new ContactFilter2D();filter.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.ENEMIES);filter.useTriggers=true;
     int count=c.Overlap(filter,overlap);rows.Add(parts[i].name+" active="+parts[i].activeInHierarchy+" layer="+c.gameObject.layer+" bounds="+c.bounds+" overlaps="+count+" targets="+string.Join(",",overlap.Select(x=>x.name+":"+x.gameObject.layer)));
     c.enabled=false;
    }
   }
   return rows.Count==0?"无匹配攻击形状 "+required:string.Join(" | ",rows);
  }
  string swordState;
  int previousSwordFrame=-1;
  float swordAt;
  public string SwordEffect {get;private set;}
  SpriteRenderer cagedBody;
  int bodyLayer,bodyOrder;
  internal void LeaveCage(){
   if(cagedBody){cagedBody.sortingLayerID=bodyLayer;cagedBody.sortingOrder=bodyOrder;}
   cagedBody=null;
  }
  internal bool ShowInCage(HeroController hero,Renderer basis,Renderer dummy,string pose,string host,float phase){
   Vector3 foot=dummy.transform.TransformPoint(new Vector3(0,-.99f,.025f));
   if(!Show(hero,null,pose,host,phase,false,basis,foot))return false;
   if(bodyIndex<0||!renderers[bodyIndex])return false;
   if(!cagedBody){
    cagedBody=renderers[bodyIndex];bodyLayer=cagedBody.sortingLayerID;bodyOrder=cagedBody.sortingOrder;
    // The player normally renders above props. Here the front grille must
    // occlude him and the rear grille must remain behind him.
    cagedBody.sortingLayerID=dummy.sortingLayerID;cagedBody.sortingOrder=dummy.sortingOrder;
   }
   // Follow the swinging cage, with the feet just above the bottom bar.
   var joint=root.transform;
   joint.rotation=dummy.transform.rotation;
   joint.localScale*=.94f;
   joint.position=foot-joint.up*(catalog.floorOffset*.01f*scale*.94f);
   return true;
  }
  public bool Show(HeroController hero,string special,string category,string host,float phase,bool restart,Renderer basis,Vector3 foot,bool? facingOverride=null){
   if(catalog==null||!hero||!basis)return false;bool air=!hero.cState.onGround;
   // Ground contact during a swing must not switch clips at the same normalized frame.
   if(special=="连击1"||special=="连击2"||special=="连击3"||special=="蓄力斩"){
    if(swingName!=special||phase<lastSwingPhase)swingAir=air;
    swingName=special;lastSwingPhase=phase;air=swingAir;
   }else swingName=null;
   if(special=="地面化解"){
    if(!deflecting||phase<deflectPhase)deflectIndex=(deflectIndex+1)%3;
    deflectPhase=phase;deflecting=true;
   }else deflecting=false;
   RestoreSwimFrame();
   string key=Resolve(special,air)??Resolve(category,air)??"Idle";Clip clip;if(!clips.TryGetValue(key,out clip)){key="Idle";clip=clips[key];}
   if(root==null)Build(hero,basis);if(key!=lastKey||(restart&&special!=null)){began=Time.time;lastKey=key;shownFrame=-1;}
   float elapsed=(Time.time-began)/Mathf.Max(.001f,clip.duration);
   string travel=special??category;
   if(travel!=lastTravel){travelAt=Time.time;lastTravel=travel;}
   if(special==null&&category=="浮水")elapsed*=.35f;
   if(special==null&&category=="疾泳")elapsed*=1.55f;
   bool charging=special=="剑蓄力"||special=="剑蓄满";
   string state=charging?special:special=="蓄力斩"?"松手":null;
   bool changed=swordState!=state;
   if(changed){swordState=state;swordAt=Time.time;}
   float age=Time.time-swordAt;
   Clip fx=null;
   int sf=-1;
   string stage=state=="剑蓄力"?"Charging":state=="剑蓄满"?(age<25f/60?"JustCharged":"Charged"):state=="松手"&&age<.5f?"Released":null;
   if(stage!=null&&clips.TryGetValue("SwordCharge/"+stage,out fx)){
    float time=stage=="Charged"?Mathf.Repeat(age-25f/60,fx.duration):age;
    sf=stage=="Charging"?Mathf.RoundToInt(phase*(fx.frames-1)):Mathf.Min(fx.frames-1,(int)(time*60));
   }
   bool once=key=="TurnAround"||key=="RunBreak"||key=="RunStart"||key=="RunStart Weak"||key=="RunBreak Weak";
   float ratio=!charging&&special!=null&&phase>=0?Mathf.Clamp01(phase):clip.loop&&!once?Mathf.Repeat(elapsed,1):Mathf.Clamp01(elapsed);
   int frame=Mathf.Clamp(Mathf.FloorToInt(ratio*Mathf.Max(0,clip.frames-1)+.0001f),0,Mathf.Max(0,clip.frames-1));
   // Both bow preparations reach their held pose at frame 70. The long tail is a hold and exit.
   // The paper group exists only on frames 0..11. Keep its grip while
   // travel starts immediately, then enter the airborne follow-through.
   frame=TravelFrame(travel,host,clip,frame,phase);
   if(key=="5_FooAttack_Air")frame=ratio<.20f?Mathf.Min(11,Mathf.FloorToInt(ratio*60)):Mathf.Min(clip.frames-1,14+Mathf.RoundToInt((ratio-.20f)*32));
   if(special=="拉弓")frame=Mathf.Min(clip.frames-1,Mathf.RoundToInt(ratio*45));

   Clip healEffect,internalEffect;
   int recovery=EffectFrame("0_Effect Player Healing",recoveryAt,out healEffect);
   int injury=EffectFrame("0_Effect_Internal Heal 恢復內傷",internalAt,out internalEffect);
   bool shortened=Confiscated&&(special=="连击1"||special=="连击2"||special=="连击3"||special=="蓄力斩"||special=="冲刺斩"||
       travel=="贴墙出剑"||travel=="贴墙二剑"||travel=="平斩"||travel=="反手斩");
   if(changed||shortened!=shortSword||sf!=previousSwordFrame||frame!=shownFrame||recovery!=lastRecovery||injury!=lastInternal){
    previousSwordFrame=sf;SwordEffect=null;
    Apply(clip,frame);shownFrame=frame;
    shortSword=shortened;
    if(shortened){
     // Both root groups share the same hand pivot in the source rig.
     // Leave the body, root motion, talisman, kick and travel unchanged.
     ShortenBlade(bladeShape);ShortenBlade(bladeArt);
    }
    // AirAttack2 activates B without a sprite curve. Only borrow B's own
    // matching 20-frame sequence, never the ground body or attack collider.
    Clip second;
    if(key=="AirAttack2"&&clips.TryGetValue("Attack2",out second)){
     foreach(var t in second.tracks)if(t.kind=="sprite"&&catalog.nodes[t.node].path=="Effect_Attack/B"){
      int i=t.node;var sr=renderers[i];if(!sr)break;
      int index=Mathf.RoundToInt(t.values[Mathf.Min(frame,t.values.Length-1)]);
      sr.sprite=LoadSprite(second.sprites[index]);sr.enabled=frame<19&&sr.sprite;
      dirtyNodes.Add(i);
      Image im;if(sr.sprite&&images.TryGetValue(sr.sprite.name,out im)){
       float spriteScale=units[i]/SourceUnit(im);
       sr.transform.localScale=Vector3.one*spriteScale;
       sr.transform.localPosition=new Vector3(sr.flipX?-im.x:im.x,sr.flipY?-im.y:im.y,0)*(.01f*spriteScale);
      }
      break;
     }
    }
   if(key.Contains("Foo"))for(int i=0;i<parts.Length;i++){
    string path=catalog.nodes[i].path;
    bool hand=key=="5_FooAttack_Air"||key=="5_FooAttackInitDash";
    if(path==(hand?"PlayerSprite/Effect_Foo/FooDots":"PlayerSprite/Effect_Foo")||path=="Foo Endure Jade"){dirtyNodes.Add(i);parts[i].SetActive(false);}
   }
    if(sf>=0){
     Blend(fx,sf);
     foreach(var track in fx.tracks){
      int i=track.node;
      if(catalog.nodes[i].path=="ChargeAttackParticle/Glow"&&renderers[i]&&renderers[i].sprite&&renderers[i].enabled&&parts[i].activeInHierarchy&&renderers[i].color.a>.01f)
       SwordEffect=stage;
     }
    }
    lastRecovery=recovery;lastInternal=injury;HealVisible=false;
    if(injury>=0)Blend(internalEffect,injury);
    if(recovery>=0){
     Blend(healEffect,recovery);
     foreach(var track in healEffect.tracks){
      int i=track.node;
      if(i>=0&&i<parts.Length&&catalog.nodes[i].path=="PlayerSprite/回血特效/Glow"&&renderers[i]&&renderers[i].sprite&&renderers[i].enabled&&parts[i].activeInHierarchy&&renderers[i].color.a>.01f)HealVisible=true;
     }
    }
    // Apply once after every overlay, in blade-local space. The socket stays at the hand.
    if(PoweredBlade&&chargedImage>=0&&(key=="AttackCharged"||key=="AirChargeAttack")&&frame>=12){
     var joint=parts[chargedImage].transform;
     var size=joint.localScale;size.x*=6f/3.2f;joint.localScale=size;
    }
    ActiveLayers=0;
    for(int i=0;i<renderers.Length;i++)if(i!=bodyIndex&&renderers[i]&&renderers[i].enabled&&renderers[i].sprite&&renderers[i].color.a>.01f&&parts[i].activeInHierarchy)ActiveLayers++;
   }
   bool face=facingOverride??hero.cState.facingRight;
   if(travel=="笼中左倾"||travel=="笼中右倾")face=travel=="笼中右倾";
   if(!facingOverride.HasValue&&OnWallClip(key)&&hero.touchingWallL!=hero.touchingWallR)face=hero.touchingWallR;
   root.transform.position=foot-new Vector3(0,catalog.floorOffset*.01f*scale,0);
   root.transform.localScale=new Vector3(face?scale:-scale,scale,scale);
   root.transform.localRotation=Quaternion.identity;root.SetActive(true);
   PresentTravel(hero,travel,key,host,phase,foot,face);
   PresentHook(hero,travel,host,face,frame);
   if(special==null&&(category=="浮水"||category=="游水"||category=="疾泳"||category=="入水"))SurfaceFrame(hero);
   SourceClip=key;SourceFrame=bodyIndex>=0&&renderers[bodyIndex].sprite?renderers[bodyIndex].sprite.name:null;return true;
  }
  GameObject corpseView;
  Collider2D corpseBox;
  float findCorpseAt;
  readonly Dictionary<Renderer,bool> corpseRenderers=new Dictionary<Renderer,bool>();
  void RestoreCorpse(){
   foreach(var pair in corpseRenderers)if(pair.Key)pair.Key.forceRenderingOff=pair.Value;
   corpseRenderers.Clear();
   if(corpseView){corpseView.SetActive(false);Object.Destroy(corpseView);}
   corpseView=null;corpseBox=null;
  }
  GameObject collected;
  float collectTime;
  Vector3 collectionPoint;
  readonly List<Renderer> shellBursts=new List<Renderer>();
  void FilterShell(){
   for(int i=shellBursts.Count-1;i>=0;i--){
    var r=shellBursts[i];if(r&&r.gameObject.activeInHierarchy)continue;
    if(r)r.forceRenderingOff=false;shellBursts.RemoveAt(i);
   }
   if(!collected||Time.time-collectTime>.32f)return;
   foreach(var rr in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
    if(!rr||rr.forceRenderingOff||!rr.enabled)continue;
    var root=rr.transform.root;
    if((root.position-collectionPoint).sqrMagnitude>25)continue;
    switch(root.name){
     case "Strike Nail R(Clone)":case "Strike Nail L(Clone)":case "Hit Lines Generic(Clone)":
     case "ThreadedEnemy Hit Pt(Clone)":case "Bind_Fail_Burst(Clone)":
      rr.forceRenderingOff=true;shellBursts.Add(rr);break;
    }
   }
  }
  void CollectRemains(){
   if(!corpseView)return;
   if(collected)Object.Destroy(collected);
   collected=corpseView;corpseView=null;collected.name="遗物归身";
   collectionPoint=collected.transform.position;collectTime=Time.time;FilterShell();Object.Destroy(collected,.42f);
   // The spent shell can still run its payout FSM. Never re-enable its old visual.
   corpseRenderers.Clear();corpseBox=null;
  }
  public void ShowCorpse(Renderer basis){
   if(collected||shellBursts.Count>0)FilterShell();
   if(collected){
    float u=Mathf.Clamp01((Time.time-collectTime)/.42f);
    collected.transform.position=Vector3.Lerp(collected.transform.position,basis.bounds.center,Mathf.Clamp01(Time.deltaTime*14));
    foreach(var sr in collected.GetComponentsInChildren<SpriteRenderer>()){
     var color=sr.color;color.a=1-u*u;sr.color=color;
    }
   }
   if(catalog==null||catalog.remains==null||catalog.remains.Length!=2)return;
   var d=PlayerData.instance;
   if(d==null||d.HeroCorpseScene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name){
    if(corpseView)CollectRemains();return;
   }
   if(!corpseBox||!corpseBox.gameObject.activeInHierarchy){
    if(corpseView||corpseRenderers.Count!=0)RestoreCorpse();
    if(Time.time<findCorpseAt)return;
    findCorpseAt=Time.time+.4f;
    var obj=GameObject.Find("Hornet Cocoon Corpse(Clone)");
    if(!obj||!obj.GetComponent<HitResponse>())return;
    corpseBox=obj.GetComponent<Collider2D>();
    if(!corpseBox)return;
   }
   if(!corpseBox.enabled){CollectRemains();return;}
   if(!corpseView){
    foreach(var part in catalog.remains)if(!LoadSprite(part.file))return;
    corpseView=new GameObject("羿原作死亡遗物");
    foreach(var part in catalog.remains){
     Sprite sprite=LoadSprite(part.file);
     var go=new GameObject(part.file);go.layer=basis.gameObject.layer;
     go.transform.SetParent(corpseView.transform,false);
     go.transform.localPosition=SpriteOffset(sprite)+new Vector3(part.x,part.y,0)*.08f;
     var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;
     sr.sortingLayerID=basis.sortingLayerID;sr.sortingOrder=basis.sortingOrder+part.order-14;
     sr.color=new Color(part.light,part.light,part.light,1);
    }
    foreach(var r in corpseBox.GetComponentsInChildren<Renderer>(true)){
     corpseRenderers[r]=r.forceRenderingOff;r.forceRenderingOff=true;
    }
   }
   corpseView.transform.position=corpseBox.bounds.center;
   corpseView.transform.localScale=Vector3.one*scale;
  }
  public void Hide(){EndHook(false);foreach(var sr in shellBursts)if(sr)sr.forceRenderingOff=false;shellBursts.Clear();if(collected)Object.Destroy(collected);deflecting=false;deflectIndex=-1;RestoreCorpse();swordState=SwordEffect=null;HealVisible=false;recoveryAt=internalAt=-100;if(root)root.SetActive(false);SourceClip=SourceFrame=lastKey=null;shownFrame=-1;ActiveLayers=0;}
  public void Detach(){EndHook(true);lastTravel=null;capeView=needleView=null;RestoreSwimFrame();RestoreCorpse();dirtyNodes.Clear();initializedPose=false;nocked=null;if(root)Object.Destroy(root);root=null;bodyIndex=shownFrame=-1;parts=null;renderers=null;hitShapes=null;lastKey=null;targets.Clear();overlap.Clear();}
  public void Dispose(){Detach();foreach(Object o in owned)if(o)Object.Destroy(o);owned.Clear();loaded.Clear();silhouettes.Clear();images.Clear();clips.Clear();catalog=null;}
 }
}




