using System;
using System.Collections.Generic;
using UnityEngine;
namespace NineWeave {
 public sealed partial class LocalActor {
  // Sample the installed player's own root track at 60 Hz. It is stored in
  // scene units while the atlas uses eight pixels per scene unit.
  internal float Displacement(string name,float frame,bool vertical){
   Clip clip;if(!clips.TryGetValue(name,out clip))return 0;
   foreach(var t in clip.tracks){
    if(t.node!=0||t.kind!="position"||t.width<2||t.values==null)continue;
    int axis=vertical?1:0, end=t.values.Length/t.width-1;
    if(end<1)return 0;
    float at=Mathf.Clamp(frame,0,end);
    int a=(int)at,b=Math.Min(end,a+1);
    return Mathf.Lerp(t.values[a*t.width+axis],t.values[b*t.width+axis],at-a)-t.values[axis];
   }
   return 0;
  }
  string lastTravel;
  float travelAt;
  Sprite capeArt,needleArt;
  SpriteRenderer capeView,needleView;

  static bool OnWallClip(string name){
   switch(name){
    case "WallSlide":case "WallSlideStart":case "WallRun":case "WallRunStart":
    case "WallGrabLedge":case "WallStick":case "WallAttack":case "WallAttack 2":
    case "AttackChargedWall":case "Wall Parry":return true;
   }
   return false;
  }
  static bool PlayingNeedle(string name){
   switch(name){
    case "下弦织忆":case "起弦":case "收弦":case "演奏":case "拨弦转身":
    case "唤兽曲":case "高音织弦":case "低音织弦":return true;
   }
   return false;
  }
  int TravelFrame(string pose,string host,Clip clip,int frame,float phase){
   float time=Time.time-travelAt;
   switch(pose){
    case "转向远处":case "转回正面":
     frame=host.EndsWith("Loop")?clip.frames-1:Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "撑起":frame=Mathf.RoundToInt(phase*(clip.frames-1)*.76f);break;
    // The grounded, one-knee pause is midway through GetUp. Keep adjacent
    // start, hold, speech and end tracks on that same cel at their joins.
    case "单膝":frame=10;break;
    case "跪下":frame=Mathf.RoundToInt(Mathf.Lerp(clip.frames-1,10,phase));break;
    case "跪起":frame=Mathf.RoundToInt(Mathf.Lerp(10,clip.frames-1,phase));break;
    case "俯卧":frame=Mathf.RoundToInt(10*(1-phase));break;
    case "滑行":frame=Mathf.Min(clip.frames-1,(int)(time*60));break;
    case "背身跪下":frame=host=="Abyss Kneel Turn Back"?clip.frames-1:Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "打开地图":case "收起地图":case "回到侧身":case "出门":case "进门":
    case "掷出":case "迎击突进":case "收势":case "下击起势":case "抬头":
    case "虚弱起身":case "强撑":case "谈话示意":
     frame=Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "查看地图":frame=clip.frames-1;break;
    case "背身":frame=clip.frames-1;break;
    case "侧身应答":frame=Mathf.Min(14,(int)(time*55));break;
    case "对话":
     // Listening has a quiet pose. Make a single gesture when speaking.
     frame=host.StartsWith("Talking",StringComparison.Ordinal)?Mathf.Min(clip.frames-1,(int)(time*48)):0;
     break;
    case "挑战":frame=Mathf.Min(clip.frames-1,(int)(time*60));break;
    case "挑战收势":case "收回仰视":case "收回视线":
     frame=Mathf.RoundToInt((1-phase)*(clip.frames-1));break;
    case "起手结印":case "蓄力":frame=Mathf.Min(14,Mathf.RoundToInt(phase*(clip.frames-1)));break;
    case "起立":case "倒下":case "仰起":case "翻跌":case "脱身翻越":
    case "回首":case "摆弄":case "借力跃起":case "挣脱":case "迎战":
     frame=Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "笼中左倾":case "笼中右倾":frame=Mathf.RoundToInt(Mathf.Clamp01(phase)*13);break;
    case "笼中挣动":case "随笼坠落":case "破笼倒地":case "破笼起身":
    case "虚弱空翻":case "虚弱翻滚":case "寄生松手":
     frame=Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "寄生收身":frame=Mathf.RoundToInt(phase*12);break;
    case "寄生抱元":frame=clip.frames-1;break;
    case "泡蛆噬丝":frame=(int)(time*60);break;
    case "钩索起手":frame=Mathf.Min(10,Mathf.FloorToInt(time*60));break;
    case "钩索出手":frame=10+Mathf.Min(12,Mathf.FloorToInt(time*80));break;
    case "钩索接环":case "钩索":frame=Mathf.Min(19,Mathf.FloorToInt(time*104));break;
    case "钩索收势":frame=Mathf.Min(20,15+Mathf.FloorToInt(time*45));break;
    case "抱元守一":
     // Hold the original closed-eye hand seal. Do not enter the pointing
     // pose at frame 17, or replay the opening at each new statue loop.
     frame=Mathf.Min(14,(int)(time*42));break;
    case "收元":frame=30+Mathf.RoundToInt(phase*27);break;
    case "起弦":frame=host.Contains("Prompted")?12:Mathf.RoundToInt(phase*16);break;
    case "收弦":frame=Mathf.RoundToInt(16*(1-phase));break;
    case "唤兽曲":frame=phase<.2f?(int)(phase*85):phase>.8f?(int)((1-phase)*85):16;break;
    case "高音织弦":frame=16;break;
    case "低音织弦":frame=11;break;
    case "拨弦转身":case "演奏":frame=phase<.45f?13:16;break;
    case "上冲蓄势":frame=host=="Super Jump Antic"?Mathf.Min(13,(int)(time*60)):13;break;
    case "下弦织忆":
     frame=host.EndsWith("Start")?Mathf.RoundToInt(13*phase):host.EndsWith("End")?Mathf.RoundToInt(13*(1-phase)):Mathf.Sin(time*8)>.25f?13:10;break;
    case "上冲起跃":frame=host=="Super Jump Jump Antic"?(int)(phase*6):0;break;
    case "上冲飞升":frame=6+(int)Mathf.Repeat(time*60,14);break;
    case "上冲触顶":case "上冲收势":case "攀墙起势":case "攀越":case "蹬墙跳":
     frame=Mathf.RoundToInt(phase*(clip.frames-1));break;
    case "紧贴墙面":case "滑墙":case "爬墙":frame=(int)Mathf.Repeat(time*60,clip.frames-1);break;
   }
   return Mathf.Clamp(frame,0,clip.frames-1);
  }
  SpriteRenderer Accessory(string name,Sprite sprite){
   var go=new GameObject(name);
   go.layer=renderers[bodyIndex].gameObject.layer;
   go.transform.SetParent(root.transform,false);
   var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;
   r.sortingLayerID=renderers[bodyIndex].sortingLayerID;
   r.sortingOrder=renderers[bodyIndex].sortingOrder+1;
   return r;
  }
  void PresentTravel(HeroController h,string pose,string key,string host,float phase,Vector3 foot,bool face){
   if(bodyIndex<0)return;
   var body=renderers[bodyIndex];
   bool tune=PlayingNeedle(pose);
   bool lift=pose=="乘风升空";
   bool cape=lift||pose=="展斗篷"||pose=="收斗篷"||pose=="斗篷滑翔";
   if(needleView)needleView.enabled=tune;
   if(capeView)capeView.enabled=cape;
   if(pose=="单膝"||pose=="跪坐"||pose=="跪下"||pose=="跪起"||pose=="背身跪下"||
      pose=="查看地图"||pose=="对话"||pose=="背身"||pose=="侧身应答"||pose=="休息"){
    if(pose!="跪下"&&pose!="跪起"&&pose!="背身跪下")
     root.transform.localScale+=Vector3.up*(scale*.008f*Mathf.Sin((Time.time-travelAt)*3.6f));
    if(body.sprite&&h.cState.onGround)root.transform.position+=Vector3.up*(foot.y-body.bounds.min.y);
    return;
   }
   if(OnWallClip(key)){
    // Wall clips were authored facing away, with the hand against the
    // contact side. Mirror only their atlas pose. Keep the player's aim.
    var box=h.GetComponent<Collider2D>();
    if(box&&box.enabled&&body.sprite){
     var b=box.bounds;
     float end=face?body.bounds.max.x:body.bounds.min.x;
     float x=face?b.max.x:b.min.x;
     var hit=Physics2D.Raycast(b.center,face?Vector2.right:Vector2.left,b.extents.x+.35f,1<<(int)GlobalEnums.PhysLayers.TERRAIN);
     if(hit.collider&&hit.distance>.05f)x=hit.point.x;
     root.transform.position+=Vector3.right*Mathf.Clamp(x-end,-.95f,.95f);
    }
    return;
   }
   float age=Time.time-travelAt;
   if(pose=="抱元守一"){
    float breath=Mathf.Sin(Mathf.Max(0,age-.35f)*3.8f);
    root.transform.localScale+=Vector3.up*(scale*.009f*breath);
    return;
   }
   if(pose=="收元"){body.color=baseColor[bodyIndex];return;}
   if(pose=="上冲飞升"||pose=="上冲起跃"){
    // Rotate around the character, not the sprite pivot at the feet.
    float a=pose=="上冲飞升"?90f:host=="Super Jump Jump Antic"?Mathf.Lerp(12,90,phase):12;
    root.transform.rotation=Quaternion.Euler(0,0,(face?1:-1)*a);
    var center=foot+Vector3.up*(1.65f*scale);
    root.transform.position+=center-body.bounds.center;
    return;
   }
   if(cape){
    if(!capeView)capeView=Accessory("羿的浮风斗篷",capeArt);
    float t=pose=="展斗篷"?(host=="Umbrella Inflate Antic"?.18f*phase:.18f+.82f*phase):pose=="收斗篷"?1-phase:1;
    float sway=Mathf.Sin(Time.time*(lift?9.5f:6.85f));
    float turn=host=="Umbrella Turn"||host=="Updraft Rise Turn"?Mathf.Sin(Mathf.PI*phase):0;
    capeView.enabled=t>.04f;
    var tr=capeView.transform;
    tr.localScale=new Vector3((.52f+t*.48f)*.72f*(1+.025f*sway),(.26f+.74f*t)*.76f*(1-.045f*sway),1);
    tr.localPosition=new Vector3(-.19f,1.43f+sway*.026f+.11f*(1-t),-.01f);
    if(lift){
     tr.localScale=Vector3.Scale(tr.localScale,new Vector3(.96f,1.12f,1));
     tr.localPosition+=new Vector3(.05f*sway,.10f+.035f*sway,0);
    }
    tr.localRotation=Quaternion.Euler(0,0,(lift?1:-4)+2*sway+7*turn);
    root.transform.rotation=Quaternion.Euler(0,0,(face?1:-1)*(-3+2*sway+4*turn));
    return;
   }
   if(tune){
    if(!needleView)needleView=Accessory("羿的弦针",needleArt);
    if(pose=="下弦织忆"){
     float raise=host.EndsWith("Start")?phase:host.EndsWith("End")?1-phase:1;
     float pulse=Mathf.Sin((Time.time-travelAt)*8f);
     var instrument=needleView.transform;
     needleView.enabled=raise>.05f;
     instrument.localScale=Vector3.one*(.78f+.18f*raise);
     instrument.localPosition=new Vector3(.44f+.61f*raise,1.44f+.27f*raise+.08f*pulse,-.01f);
     instrument.localRotation=Quaternion.Euler(0,0,-99+22*raise+8*pulse);
     return;
    }
    float vol=pose=="起弦"&&!host.Contains("Prompted")?phase:pose=="收弦"?1-phase:pose=="唤兽曲"?Mathf.Clamp01(Mathf.Min(phase,1-phase)*5):1;
    bool high=pose=="高音织弦",low=pose=="低音织弦";
    float beat=Mathf.Sin(phase*2*Mathf.PI);
    float angle=high?12:low?53:pose=="唤兽曲"?28:24;
    if(host.Contains("Transition"))angle=Mathf.Lerp(24,angle,phase);
    var tr=needleView.transform;
    needleView.enabled=vol>.25f;
    tr.localPosition=new Vector3(Mathf.Lerp(.39f,shownFrame>=16?1.30f:1.15f,vol),
       Mathf.Lerp(1.12f,1.86f,vol)+.05f*beat,-.01f);
    tr.localScale=Vector3.one*(.7f+.3f*vol);
    tr.localRotation=Quaternion.Euler(0,0,-angle-48*(1-vol)+beat*(high?6:4));
   }
  }

  // Small original costume and needle drawings in the rig's pixel coordinates.
  // Rasterize the two outlines once when the local actor is loaded.
  sealed class Ink {
   readonly Color32[] pixels;
   readonly int w,h;
   readonly List<Vector2> path=new List<Vector2>(90);
   readonly List<float> cuts=new List<float>(12);
   public Ink(int width,int height){w=width;h=height;pixels=new Color32[w*h];}
   public Ink Start(int x,int y){path.Clear();return To(x,y);}
   public Ink To(int x,int y){path.Add(new Vector2(x,y));return this;}
   public Ink Curve(int cx,int cy,int x,int y){
    var p=path[path.Count-1];var c=new Vector2(cx,cy);var q=new Vector2(x,y);
    for(int i=1;i<=16;i++){
     float t=i/16f;path.Add((1-t)*(1-t)*p+(2*(1-t)*t)*c+t*t*q);
    }
    return this;
   }
   public void Fill(int rgb){
    var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    for(int y=0;y<h;y++){
     float scan=y+.5f;cuts.Clear();
     Vector2 a=path[path.Count-1];
     foreach(var b in path){
      if((a.y>scan)!=(b.y>scan))cuts.Add(a.x+(b.x-a.x)*(scan-a.y)/(b.y-a.y));
      a=b;
     }
     cuts.Sort();
     for(int i=1;i<cuts.Count;i+=2){
      int hi=Mathf.Min(w,Mathf.RoundToInt(cuts[i]));
      for(int x=Mathf.Max(0,Mathf.RoundToInt(cuts[i-1]));x<hi;x++)pixels[(h-1-y)*w+x]=color;
     }
    }
   }
   public void Oval(int x,int y,int rx,int ry,int rgb){
    Start(x,y-ry).Curve(x+rx,y-ry,x+rx,y).Curve(x+rx,y+ry,x,y+ry).Curve(x-rx,y+ry,x-rx,y).Curve(x-rx,y-ry,x,y-ry).Fill(rgb);
   }
   public Sprite Finish(string name,List<UnityEngine.Object> owned){
    var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
    texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
    texture.SetPixels32(pixels);texture.Apply(false,true);
    var sp=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
    sp.name=name;owned.Add(texture);owned.Add(sp);return sp;
   }
  }
  void DrawTravelArt(){
   const int dark=0x181811,gold=0xe5ad30,rim=0x3b3421;
   var a=new Ink(364,182);
   a.Start(6,144).Curve(4,35,151,11).Curve(179,26,207,10).Curve(342,19,357,133).Curve(300,177,190,172).Curve(60,175,6,144).Fill(dark);
   a.Start(13,142).Curve(70,121,172,123).Curve(302,119,349,135).Curve(312,166,235,166).To(211,135).To(203,168).To(87,163).To(84,141).To(70,160).Curve(30,154,13,142).Fill(0x89621c);
   a.Start(10,141).Curve(6,40,152,15).Curve(181,30,207,14).Curve(338,21,353,132).Curve(259,108,170,116).Curve(58,117,10,141).Fill(rim);
   a.Start(11,130).Curve(18,35,152,15).Curve(176,31,207,14).Curve(338,21,351,120).Curve(274,99,169,105).Curve(58,106,11,130).Fill(gold);
   a.Start(51,70).Curve(78,28,149,19).Curve(111,28,92,53).Curve(64,56,51,70).Fill(0xffcf58);
   a.Start(94,110).Curve(83,78,140,30).Curve(88,81,99,109).Fill(0xaa7522);
   a.Start(253,106).Curve(268,54,220,24).Curve(276,53,258,106).Fill(0xb97d20);
   a.Start(161,21).Curve(178,30,200,18).Curve(183,50,161,21).Fill(dark);
   a.Oval(182,32,10,10,0x45d6a3);a.Oval(182,32,6,6,0x184b38);
   a.Start(37,86).To(60,78).To(58,83).To(36,91).Fill(0x806025);
   a.Start(35,94).To(57,86).To(56,91).To(34,99).Fill(0x806025);
   capeArt=a.Finish("Wind Mantle",owned);
   var b=new Ink(86,390);
   b.Start(37,41).To(48,41).To(52,253).To(43,387).To(35,254).Fill(0x151a21);
   b.Start(40,38).To(45,38).To(48,259).To(43,365).To(39,262).Fill(0xadc8cf);
   b.Start(41,41).To(43,43).To(42,323).To(39,261).Fill(0xfbf5dc);
   b.Oval(43,25,16,20,0x13191d);b.Oval(43,25,13,17,0xc2d6db);
   b.Oval(43,25,9,13,0x1e262c);b.Oval(43,25,6,10,0x5d7075);
   b.Start(47,23).Curve(89,156,52,304).Curve(82,155,45,25).Fill(0xf3e6b6);
   b.Start(49,22).Curve(61,130,51,296).Curve(57,140,47,25).Fill(0xfffed4);
   b.Start(34,178).To(51,178).To(51,207).To(34,207).Fill(dark);
   for(int i=0;i<4;i++)b.Start(36,181+6*i).To(49,178+6*i).To(49,183+6*i).To(36,186+6*i).Fill(i==1?0x40c593:0xd4ab56);
   needleArt=b.Finish("Silk string",owned);
  }
 }
}
