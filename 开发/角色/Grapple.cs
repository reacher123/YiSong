using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Object=UnityEngine.Object;

namespace NineWeave {
 public sealed partial class LocalActor {
  // Read-only view of the host's needle. The FSM remains the only writer of
  // the target, travel curve, collision, silk cost, damage and cancel windows.
  sealed class HookView {
   internal GameObject root;
   internal HeroController hero;
   internal PlayMakerFSM fsm;
   internal HutongGames.PlayMaker.FsmBool hitWall;
   internal Transform needle;
   internal Renderer needleArt;
   internal Transform ringParent;
   internal int fixedCount;
   internal readonly List<Renderer> native=new List<Renderer>();
   internal readonly List<Renderer> muted=new List<Renderer>();
   internal LineRenderer edge,cord,flare,spoke,upper,lower;
   internal SpriteRenderer butterfly,flash;
   internal Vector3 impact;
   internal Transform anchor;
   internal float launch=-10,lit=-10;
   internal bool drawn;
   internal void StopFlash(){
    if(flash)flash.enabled=false;
    anchor=null;lit=-10;
   }
   internal void Restore(){
    foreach(var r in muted)if(r)r.forceRenderingOff=false;
    muted.Clear();
    if(native.Count>fixedCount)native.RemoveRange(fixedCount,native.Count-fixedCount);
    ringParent=null;
    if(root&&root.activeSelf)root.SetActive(false);
    launch=-10;drawn=false;
   }
   internal void Mask(){
    foreach(var r in native)if(r&&r.enabled&&r.gameObject.activeInHierarchy&&!r.forceRenderingOff){
     if(!muted.Contains(r))muted.Add(r);
     r.forceRenderingOff=true;
    }
   }
   internal Transform Source(string name){
    var v=fsm.FsmVariables.FindFsmGameObject(name);
    return v!=null&&v.Value?v.Value.transform:null;
   }
   internal void Collect(Transform parent){
    if(!parent)return;
    foreach(var r in parent.GetComponentsInChildren<Renderer>(true))
     if(!native.Contains(r))native.Add(r);
   }
   internal void ConnectRing(Transform point){
    if(!point||!point.parent||point.parent==ringParent)return;
    ringParent=point.parent;
    foreach(var r in ringParent.GetComponentsInChildren<MeshRenderer>(true))
     if(r.name.StartsWith("Harpoon Connect",StringComparison.Ordinal)&&!native.Contains(r))native.Add(r);
    Collect(Source("Harpoon Thread Ring"));
   }
  }
  HookView hook;
  Material hookInk;
  Clip hookFlight,hookImpact;
  Sprite hookLight;
  internal bool HasButterfly {get{return hookLight&&hookFlight!=null&&hookImpact!=null;}}
  void PrepareHookArt(){
   // Older caches have GrabHookStart and GrabHookFlying but no projectile controller.
   hookLight=null;
   if(!clips.TryGetValue("Contact/GrappleFlying",out hookFlight)||hookFlight.sprites==null||
      !clips.TryGetValue("Contact/GrappleHitHookSpin",out hookImpact))return;
   foreach(var t in hookFlight.tracks)if(t.node==0&&t.kind=="sprite"){
    int prior=-1;
    foreach(float raw in t.values){
     int ix=Mathf.RoundToInt(raw);
     if(ix==prior)continue;
     if(ix<0||ix>=hookFlight.sprites.Length||!LoadSprite(hookFlight.sprites[ix]))return;
     prior=ix;
    }
    // Same Light sprite as the player's charge glow, at the drone's own pivot.
    hookLight=EffectSprite("ChargeAttackParticle/Glow");
    return;
   }
  }
  SpriteRenderer HookSprite(GameObject parent,SpriteRenderer body,string name,int order){
   var obj=new GameObject(name){layer=body.gameObject.layer};
   obj.transform.SetParent(parent.transform,false);
   var sr=obj.AddComponent<SpriteRenderer>();sr.sharedMaterial=hookInk;
   sr.sortingLayerID=body.sortingLayerID;sr.sortingOrder=body.sortingOrder+order;
   sr.enabled=false;
   return sr;
  }
  LineRenderer Stroke(GameObject parent,SpriteRenderer body,string name,Color tint,float thick,float tip,int count,int order){
   GameObject go=new GameObject(name){layer=body.gameObject.layer};
   go.transform.SetParent(parent.transform,false);
   var line=go.AddComponent<LineRenderer>();
   line.useWorldSpace=true;line.positionCount=count;line.sharedMaterial=hookInk;
   line.startColor=tint;line.endColor=tint;line.startWidth=thick;line.endWidth=tip;
   line.numCapVertices=2;line.numCornerVertices=1;
   line.sortingLayerID=body.sortingLayerID;line.sortingOrder=body.sortingOrder+order;
   line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
   return line;
  }
  bool HookRig(HeroController hero,SpriteRenderer body){
   if(hook!=null&&hook.hero==hero&&hook.root&&hook.fsm&&hook.needle)return true;
   EndHook(true);
   var f=Mod.HookController(hero);
   if(!f||f.FsmVariables==null)return false;
   var h=new HookView{hero=hero,fsm=f};
   h.hitWall=f.FsmVariables.FindFsmBool("Hit Wall");
   h.needle=h.Source("Needle");if(!h.needle)return false;
   h.needleArt=h.needle.GetComponent<Renderer>();
   if(!h.needleArt)return false;
   if(!hookInk){
    var shader=Shader.Find("Sprites/Default");
    if(!shader&&body.sharedMaterial)shader=body.sharedMaterial.shader;
    if(!shader)return false;
    hookInk=new Material(shader){name="羿 · 索光"};owned.Add(hookInk);
   }
   h.Collect(h.needle);
   foreach(var n in new[]{"Thread","Throw Effect","Grab Effect","Dash Effect"})h.Collect(h.Source(n));
   h.fixedCount=h.native.Count;
   h.root=new GameObject("羿 · 钩索");h.root.transform.SetParent(root.transform,false);
   h.root.SetActive(false);
   h.edge=Stroke(h.root,body,"墨线",new Color(.026f,.12f,.12f,.97f),.097f,.069f,2,1);
   h.cord=Stroke(h.root,body,"索芯",new Color(.72f,1,.81f,1),.041f,.032f,2,2);
   h.flare=Stroke(h.root,body,"回光",new Color(.20f,1,.72f,.27f),.018f,.147f,2,3);
   if(hookLight){
    h.butterfly=HookSprite(h.root,body,"蝶形索头",4);
    h.butterfly.flipX=true;
    // A confirmed contact can outlive the cable during the bounce.
    h.flash=HookSprite(root,body,"钩索接触光",3);h.flash.sprite=hookLight;
   }else{
    h.spoke=Stroke(h.root,body,"钩芯",new Color(1,.93f,.56f),.12f,.012f,2,4);
    h.upper=Stroke(h.root,body,"弧上",new Color(.48f,1,.80f),.117f,.008f,11,3);
    h.lower=Stroke(h.root,body,"弧下",new Color(.60f,1,.85f),.117f,.008f,11,3);
   }
   hook=h;
   return true;
  }
  void EndHook(bool release,bool finishFlash=false){
   var h=hook;if(h==null)return;
   if(!finishFlash&&h.lit>=0)h.StopFlash();
   if(release||h.drawn||h.muted.Count!=0||h.launch>=0)h.Restore();
   if(release){if(h.root)Object.Destroy(h.root);if(h.flash)Object.Destroy(h.flash.gameObject);hook=null;}
  }
  void HookFlash(HookView h){
   if(h.lit<0||!h.flash)return;
   float age=Time.time-h.lit;
   if(age<0||age>=hookImpact.duration||!h.fsm||!h.fsm.isActiveAndEnabled||
      h.fsm.ActiveStateName=="Cancel All"||h.hero!=HeroController.UnsafeInstance){
    h.StopFlash();return;
   }
   // In HitHookSpin layer zero is intentionally invisible. Layer one pulses twice.
   var f=Contact(hookImpact,"GrappleHitHookSpin",age,1);
   var sr=h.flash;sr.enabled=f.color.a>.001f;
   if(!sr.enabled)return;
   if(h.anchor&&h.anchor.gameObject.activeInHierarchy){var pos=h.anchor.position;pos.z=h.impact.z;h.impact=pos;}
   sr.color=f.color;
   sr.transform.localScale=f.scale;
   sr.transform.localPosition=root.transform.InverseTransformPoint(h.impact)-Vector3.Scale(f.scale,hookLight.bounds.center);
  }
  void HookButterfly(HookView h,Vector3 end,Vector3 dir,float travel){
   // The native throw lasts 150 ms. Sample the full flight track on that clock.
   var sr=h.butterfly;
   if(h.lit>=0){sr.enabled=false;return;}
   float at=Mathf.Min(hookFlight.duration-.001f,travel*hookFlight.duration);
   var sample=Contact(hookFlight,"GrappleFlying",at,0);
   Image im;
   if(!sample.sprite||!images.TryGetValue(sample.sprite.name,out im)){sr.enabled=false;return;}
   var parent=h.root.transform;
   var ray=parent.worldToLocalMatrix.MultiplyVector(dir);
   var rot=Quaternion.Euler(0,0,Mathf.Atan2(ray.y,ray.x)*Mathf.Rad2Deg);
   sr.sprite=sample.sprite;sr.color=sample.color;
   sr.transform.localRotation=rot;sr.transform.localScale=sample.scale;
   sr.transform.localPosition=parent.InverseTransformPoint(end)+rot*Vector3.Scale(new Vector3(-im.x,im.y,0)*.01f,sample.scale);
   sr.enabled=true;
  }
  static void Pair(LineRenderer line,Vector3 from,Vector3 to){
   line.SetPosition(0,from);line.SetPosition(1,to);
  }
  static void HookClaw(LineRenderer line,Vector3 tip,Vector3 dir,Vector3 side,float spin,float scale){
   for(int j=0;j<11;j++){
    float t=j*.1f,angle=spin+t*3.75f;
    float r=scale*(.085f+t*.229f);
    var pos=tip+(dir*Mathf.Cos(angle)+side*Mathf.Sin(angle))*r;
    line.SetPosition(j,pos);
   }
  }
  void PresentHook(HeroController hero,string pose,string host,bool face,int frame){
   bool aim=pose=="钩索起手",cast=pose=="钩索出手",fly=pose=="钩索"||pose=="钩索接环",catching=pose=="钩索收势";
   if(hook!=null&&hook.lit>=0)HookFlash(hook);
   if(!aim&&!cast&&!fly&&!catching){EndHook(false,true);return;}
   if(bodyIndex<0||!renderers[bodyIndex]){EndHook(false);return;}
   var body=renderers[bodyIndex];if(!body.sprite||!HookRig(hero,body)){EndHook(false);return;}
   var h=hook;
   if(!h.fsm.isActiveAndEnabled){EndHook(false);return;}
   if(aim){
    EndHook(false);return;
   }
   if(catching){
    h.root.SetActive(false);
    if(h.drawn)h.Mask();
    return;
   }
   string state=h.fsm.ActiveStateName;
   if(string.IsNullOrEmpty(state)||state=="Idle"||state=="Cancel All"){EndHook(false);return;}
   var tip=h.needle.position;
   bool ring=host=="Ring Harpoon Connect"||state.StartsWith("Ring ",StringComparison.Ordinal);
   Transform anchor=null;
   if(ring){
    var point=h.Source("Hornet Grab Point");
    if(point){h.ConnectRing(point);tip=point.position;anchor=point;}
   }
   if(!ring&&(!h.needleArt||!h.needleArt.enabled||!h.needle.gameObject.activeInHierarchy)){
    h.root.SetActive(false);
    if(h.drawn)h.Mask();
    return;
   }
   // The pose is drawn thirty degrees above the horizontal. Limit the
   // correction to twenty degrees either way, around the chest rather than the feet.
   var pivot=body.bounds.center;
   tip.z=pivot.z;
   var ray=tip-pivot;
   if(ray.sqrMagnitude>625f||float.IsNaN(ray.sqrMagnitude)){EndHook(false);return;}
   if(h.launch<0)h.launch=Time.time;
   if(cast){
    float a=Mathf.Atan2(ray.y,Mathf.Abs(ray.x))*Mathf.Rad2Deg;
    float rotation=Mathf.Clamp(a-30,-20,20);
    root.transform.rotation=Quaternion.Euler(0,0,(face?1:-1)*rotation);
    root.transform.position+=pivot-body.bounds.center;
   }
   // The catalog body uses a lower-left pivot. These fractions follow
   // the three extended-hand frames, then the forward hand in flight.
   var sz=body.sprite.bounds.size;
   bool open=cast||frame<6;
   Vector3 hand=body.transform.TransformPoint(new Vector3(sz.x*(open?(cast&&frame>=17?.82f:.86f):.83f),sz.y*(open?.935f:.45f),0));
   hand.z=tip.z;
   bool pull=state=="Pull Back"||host=="Harpoon Catch Back";
   float age=Mathf.Max(0,Time.time-h.launch);
   float progress=fly||pull?1:Mathf.Clamp01(age/.15f);
   Vector3 end=Vector3.Lerp(hand,tip,progress);
   if(h.flash&&h.lit<0&&(state=="Dash To Enemy"||state=="Ring Dash"&&anchor||state=="Dash"&&h.hitWall!=null&&h.hitWall.Value)){
    h.lit=Time.time;h.impact=tip;h.anchor=anchor;HookFlash(h);
   }
   Vector3 dir=end-hand;
   if(dir.sqrMagnitude<.016f||fly&&!ring&&(tip-pivot).x*(face?1:-1)<.36f){
    h.root.SetActive(false);
    if(h.drawn||cast)h.Mask();
    return;
   }
   dir.Normalize();var side=new Vector3(-dir.y,dir.x,0);
   h.drawn=true;h.root.SetActive(true);
   Pair(h.edge,hand,end);Pair(h.cord,hand,end);
   Pair(h.flare,Vector3.Lerp(hand,end,.49f),end);
   if(h.butterfly){HookButterfly(h,end,dir,progress);h.Mask();return;}
   float hit=fly?Mathf.Clamp01((age-.12f)*9):0;
   float radius=1+Mathf.Sin(hit*Mathf.PI)*.58f;
   float angle=fly?age*25-.94f:-1.38f;
   Pair(h.spoke,end-dir*.32f,end+dir*(.38f*radius));
   HookClaw(h.upper,end,dir,side,angle,radius);
   HookClaw(h.lower,end,dir,side,angle+Mathf.PI,radius);
   h.Mask();
  }
 }
}
