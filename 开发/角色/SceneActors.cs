using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace NineWeave {
 // Scene doubles animate independently of HeroController. Keep their transforms,
 // animation events, physics, particles, masks and native progress completely live.
 // Only the named character renderer is replaced. No video or camera hook.
 public sealed partial class LocalActor {
  enum Role {
   No, Phantom, Slash, Surface, Arrival, Rise, Tether, Wound, Slam, Bind,
   Suspended, Grab, Throw, Rest, Seated, Ritual, Fall, Cannon, Dice, Cocoon,
   Memory, SilkHeart, Tube, Seat, Execution, Hit, Lying, Flight, Death, Prison, HeartCut, Summit, Hazard
  }
  static Role Part(Renderer r){
   string n=r.name;
   if(n.EndsWith("(Clone)",StringComparison.Ordinal))n=n.Substring(0,n.Length-7);
   var parent=r.transform.parent;
   switch(n){
    case "DC Hornet":case "DC Hornet PosA":case "DC Hornet PosB":case "DC Hornet PosC":
     return r.gameObject.scene.name=="Organ_01"?Role.Phantom:Role.No;
    case "Hornet_character":return parent&&(parent.name=="Slash Anim"||parent.name.StartsWith("Hornet_parry_stab_cross_slash",StringComparison.Ordinal))?Role.Slash:Role.No;
    // Keep both Last_Dive sequences native. Only the jump from the
    // lake edge and the fall through the arena entrance are stand-ins.
    case "hornet sprite":return parent&&parent.name=="hornet_last_dive_surface"?Role.Surface:Role.No;
    case "Fake Hero Sprite":return parent&&parent.name=="Angel_lense_grab_catch"?Role.Grab:Role.No;
    case "Hero Sprite":return parent&&parent.name.StartsWith("Slab Fly Glob",StringComparison.Ordinal)?Role.Grab:Role.No;
    case "Webbed Hero":return Role.Suspended;
    case "Hero":return parent&&parent.name=="door_curseSequenceEnd"?Role.Suspended:Role.No;
    case "Hero Travel":return parent&&parent.name.StartsWith("weaver_lift_",StringComparison.Ordinal)?Role.Flight:Role.No;
    case "Hornet Catch Dummy":case "Hornet dummy":case "Beast Slash Caught Hornet":return Role.Grab;
    case "Hornet damage dummy":case "Hornet Interrupted":return Role.Hit;
    case "Hornet Fall Dummy":return parent&&parent.name=="door_entry"?Role.Arrival:Role.No;
    case "Hornet Tied Up":return Role.Suspended;
    case "Hornet Sleep Sprite":return Role.Lying;
    case "Hornet Bar Sit Bench":return Role.Seated;
    case "Hornet Wound":return Role.Wound;
    case "Hornet Slam":return Role.Slam;
    case "Fling Hornet":return Role.Throw;
    case "Hornet Leap":return Role.Flight;
    case "Hornet Sprite":return parent&&parent.name=="Silk Heart"?Role.SilkHeart:Role.No;
    case "Crest Get Hornet":return Role.Bind;
    case "Dice Hornet":return Role.Dice;
    case "Hornet Spider Travel":return Role.Seat;
    case "Hornet_red_memory_start_fall":return Role.Fall;
    case "Hero Death Cursed":case "Hero Death NonLethal":
    case "Hornet_Frosted":case "Hornet_Frost_Death":case "Hornet_Frost_Death_Cloakless":
    case "Hornet_death":case "Hornet_Death":return Role.Death;
    case "Fake Hornet":return parent&&parent.name=="DJ Get Sequence"?Role.Summit:Role.Wound;
    case "Hornet Dummy":
     if(!parent)return Role.No;
     switch(parent.name){
      case "Superjump Sequence":return Role.Rise;
      case "Tendril":case "Spinner Boss":case "First Weaver":return Role.Grab;
      case "Coral King":case "Init Sprites":return Role.Execution;
      case "Battle Completed Scene":case "Battle Cloakless Start Scene":return Role.Prison;
     }
     if(parent.name.StartsWith("Pirate_Cannon",StringComparison.Ordinal))return Role.Cannon;
     if(FinisherBody(parent.name))return Role.Execution;
     return Role.No;
    case "hornet":case "Hornet":
     if(!parent)return Role.No;
     switch(parent.name){
      case "bed":return Role.Lying;
      case "seat group":return Role.Seated;
      case "Webshot Scene":return Role.Tether;
      case "frame":return Role.Tube;
      case "cage":return r.gameObject.scene.name=="Cog_Dancers"?Role.Suspended:Role.No; // Slab_03 has its own handover.
      case "Death Silk":case "beast_slash_animation":return Role.Grab;
      case "Lift Offset":return Role.Rest;
      case "Hornet Ritual End":case "Hornet_Ritual":return Role.Ritual;
      case "root_memory":case "hive_memory":case "weaver_memory":case "beast_memory":return Role.Memory;
      case "Core":return parent.parent&&parent.parent.name=="pivot"?Role.Cocoon:Role.No;
     }
     if(parent.name.StartsWith("Memory Heart Death",StringComparison.Ordinal))return Role.HeartCut;
     return Role.No;
   }
   return Role.No;
  }
  sealed class Double {
   internal Renderer source;
   internal SpriteRenderer sr,display,instrument;
   internal tk2dSpriteAnimator anim;
   internal tk2dSprite mesh;
   internal LiftCompanion lace;
   internal PlayMakerFSM lesson;
   internal float burstAt=-1;
   internal Role role;
   internal bool hidden,original;
   internal string previous,raw,art,frameName="";
   internal float began,enabledAt,standingY;
   internal bool was,playing;
   internal int frame;
   internal int number;
   internal Sprite lastSprite;
   internal void Restore(){
    if(display)display.enabled=false;
    if(instrument)instrument.enabled=false;
    if(lace!=null)lace.Hide();
    if(source&&hidden)source.forceRenderingOff=original;
    hidden=false;previous=null;raw=null;was=false;burstAt=-1;
   }
   internal void Close(){
    Restore();if(display)Object.Destroy(display.gameObject);
    if(lace!=null){lace.Dispose();lace=null;}
   }
  }
  // The last ascent alternates between three ways of drawing Lace. She
  // starts in the emergence sequence, is baked into the player cels while
  // carried, and has an independent renderer again during the charge.
  // Use the scene's own separate cels. Some of the charge overlays have
  // cutouts for Hornet's horns, so use the complete carrying poses there.
  sealed class LiftCompanion {
   readonly Renderer charge;
   readonly SpriteRenderer ground;
   readonly tk2dSpriteCollectionData atlas;
   readonly int[] poses=new int[11];
   tk2dSprite sprite;
   MeshRenderer visible;
   bool masked;
   int previous=-1;
   internal LiftCompanion(Double d){
    var tr=d.source.transform;var child=tr.Find("Lace Dummy");
    if(child)charge=child.GetComponent<Renderer>();
    var group=tr.parent?tr.parent.parent:null;
    var waiting=group?group.Find("lace_ending_emerge/lace_dummy"):null;
    if(waiting)ground=waiting.GetComponent<SpriteRenderer>();
    atlas=d.mesh?d.mesh.Collection:null;
    if(!atlas)return;
    poses[0]=atlas.GetSpriteIdByName("ll_superjump_start_lace",-1);
    for(int i=0;i<10;i++)poses[i+1]=atlas.GetSpriteIdByName("LL_superjump_Lace_over000"+i,-1);
   }
   static bool Visible(Renderer r){
    return r&&r.enabled&&r.gameObject.activeInHierarchy&&!r.forceRenderingOff;
   }
   internal void Hide(){
    if(visible)visible.enabled=false;
    if(masked&&charge)charge.forceRenderingOff=false;
    masked=false;
   }
   internal void Dispose(){if(sprite)Object.Destroy(sprite.gameObject);}
   internal void Draw(Double d,string pose,int index){
    // The emergence Animator leaves its renderer enabled with zero alpha.
    // Its fade can run one rendered frame later than the Lift event.
    if(!atlas||pose=="Hornet Lift Lace"&&Visible(ground)&&ground.sprite&&ground.color.a>.01f){Hide();return;}
    int slot=1;
    Vector3 offset=new Vector3(.24f,.07f,-.01f);
    switch(pose){
     case "Hornet Lift Lace":
      if(index<12){slot=0;offset=Vector3.back*.01f;}
      else offset.y=Mathf.Lerp(-.15f,.07f,(index-12)/4f);
      break;
     case "Hornet Superjump Charge":case "Hornet Superjump Cancel":
      float t=pose=="Hornet Superjump Cancel"?1f-Mathf.Clamp01(index*.5f):Mathf.Clamp01(index*.25f);
      if(t>=.5f)slot=10;
      offset=new Vector3(.24f-.23f*t,.07f-.02f*t,-.01f);
      break;
     case "Hornet Superjump Throw":
      slot=7+Mathf.Clamp(index,0,3);offset=new Vector3(.04f,.13f,-.01f);break;
     case "Hornet Superjump":
      slot=index<3?10:7;offset=new Vector3(.06f,index<3?.12f:-.03f,-.01f);break;
    }
    int id=poses[slot];
    if(id<0){Hide();return;}
    if(!sprite){
     var go=new GameObject("羿·同行蕾丝"){layer=d.source.gameObject.layer};
     go.transform.SetParent(d.source.transform,false);
     sprite=tk2dSprite.AddComponent(go,atlas,id);
     visible=sprite.GetComponent<MeshRenderer>();previous=id;
    }
    if(previous!=id){sprite.SetSprite(id);previous=id;}
    if(Visible(charge)){masked=true;charge.forceRenderingOff=true;}
    sprite.color=d.mesh.color;
    sprite.transform.localPosition=offset;
    visible.sortingLayerID=d.source.sortingLayerID;
    visible.sortingOrder=d.source.sortingOrder+1;
    visible.enabled=true;
   }
  }
  readonly List<Double> doubles=new List<Double>();
  readonly HashSet<Renderer> registered=new HashSet<Renderer>();
  readonly List<MeshRenderer> stageMeshes=new List<MeshRenderer>();
  readonly List<SpriteRenderer> stageSprites=new List<SpriteRenderer>();
  readonly List<GameObject> stageRoots=new List<GameObject>();
  internal ActorAudio Voices;
  struct CastVoice {
   public AudioClip original,chosen;
  }
  readonly Dictionary<AudioSource,CastVoice> swappedVoices=new Dictionary<AudioSource,CastVoice>();
  readonly List<AudioSource> stageAudio=new List<AudioSource>();
  readonly HashSet<int> voiceRooms=new HashSet<int>();
  static readonly HashSet<string> voiceStages=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
   "Abyss_05","BoneTown","Cog_09_Destroyed","Memory_Red","Slab_03","Song_25","Tut_01","Tut_03"
  };
  float nextVoiceCheck;
  bool voiceActive;
  internal bool SwapClip(AudioSource source,AudioClip original){
   if(!source||!original||Voices==null)return false;
   var chosen=Voices.VoiceClip(original);
   if(!chosen||chosen==original)return false;
   swappedVoices[source]=new CastVoice{original=original,chosen=chosen};
   source.clip=chosen;
   return true;
  }
  void ReadVoices(GameObject go){
   go.GetComponentsInChildren<AudioSource>(true,stageAudio);
   foreach(var a in stageAudio){
    if(!a||!a.clip)continue;
    bool loop=a.loop&&a.isPlaying;
    if(SwapClip(a,a.clip)&&loop)a.Play();
   }
   stageAudio.Clear();
  }
  // sceneLoaded runs before the first Start/animation event in additive rooms.
  // Cover voice-only rooms too, even when HeroController is still disabled.
  internal void PrepareStageAudio(Scene scene){
   if(Voices==null||!scene.IsValid()||!scene.isLoaded||!voiceStages.Contains(scene.name)||!voiceRooms.Add(scene.handle))return;
   voiceActive=true;
   scene.GetRootGameObjects(stageRoots);
   foreach(var go in stageRoots)if(go)ReadVoices(go);
   stageRoots.Clear();
  }
  void RestoreVoices(){
   foreach(var entry in swappedVoices){
    var a=entry.Key;
    // A pooled channel can be reused by an NPC or an environment sound.
    if(a&&a.clip==entry.Value.chosen){
     bool loop=a.loop&&a.isPlaying;
     a.clip=entry.Value.original;
     if(loop)a.Play();
    }
   }
   swappedVoices.Clear();voiceRooms.Clear();stageAudio.Clear();voiceActive=false;
  }
  void CheckVoices(){
   if(Time.unscaledTime<nextVoiceCheck||swappedVoices.Count==0)return;
   nextVoiceCheck=Time.unscaledTime+1;
   foreach(var pair in swappedVoices)if(!pair.Key||pair.Key.clip!=pair.Value.chosen)stageAudio.Add(pair.Key);
   foreach(var a in stageAudio)swappedVoices.Remove(a);
   stageAudio.Clear();
  }
  readonly HashSet<int> stages=new HashSet<int>();
  readonly Dictionary<Clip,Track> bodyTracks=new Dictionary<Clip,Track>();
  int actorNode=-1;
  HeroController heroCast;
  static readonly HashSet<string> rooms=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
   "abyss_05","abyss_cocoon","ant_19","aqueduct_01","aqueduct_02","aqueduct_03","aqueduct_04",
   "aqueduct_06","aqueduct_07","aqueduct_08","arborium_tube","bay_01_boss","bay_02","bay_armada",
   "bay_cave_10","bay_fort_01","bay_fort_06","bay_fort_08","bay_fort_10","bay_fort_11","bay_house",
   "bay_island_tavern_interior","bay_pirate_intro","bay_treasure_island","belltown_room_spare","belltown",
   "belltown_shrine","bellway_city","bone_05","bone_05_boss","bone_east_08","bone_east_12","chapel_wanderer",
   "cog_dancers","coral_33","cradle_03","cradle_03_destroyed","greymoor_20c","hang_06b",
   "memory_coral_tower","memory_red","organ_01","peak_08b","peak_12",
   "room_caravan_interior_travel","slab_10b","slab_16","song_01b","song_enclave_tube","song_tower_01",
   "tube_hub","tut_04","tut_05","under_20","under_22","ward_02","weave_02","shellwood_25b",
   "memory_ant_queen","shellwood_11b_memory","clover_10"
  };
  internal void RegisterHazard(GameObject obj){
   // Only the root of the eight DieFromHazard prefabs owns the actor.
   // The sink prefab intentionally has no visible body. PresentCast respects
   // that state as well as the host's recycling of the whole object.
   if(obj)Register(obj.GetComponent<MeshRenderer>(),Role.Hazard);
  }
  void Register(Renderer r,Role role=Role.No){
   if(!r||registered.Contains(r))return;
   if(role==Role.No)role=Part(r);
   if(role==Role.No)return;
   registered.Add(r);
   doubles.Add(new Double{source=r,sr=r as SpriteRenderer,role=role,anim=r.GetComponent<tk2dSpriteAnimator>(),mesh=r.GetComponent<tk2dSprite>()});
  }
  void ReadCast(GameObject go){
   go.GetComponentsInChildren<MeshRenderer>(true,stageMeshes);
   foreach(var item in stageMeshes)Register(item);
   stageMeshes.Clear();
   go.GetComponentsInChildren<SpriteRenderer>(true,stageSprites);
   foreach(var item in stageSprites)Register(item);
   stageSprites.Clear();
  }
  readonly Dictionary<GameObject,bool> poolParts=new Dictionary<GameObject,bool>();
  static bool FinisherBody(string n){
   return n.StartsWith("Corpse Flower Queen",StringComparison.Ordinal)||
     n.StartsWith("Corpse Hunter Queen",StringComparison.Ordinal)||
     n.StartsWith("Corpse Green Prince",StringComparison.Ordinal);
  }
  // EnemyDeathEffects may already have its own corpse instance. The final
  // memory tableau is instantiated separately by PlayMaker, outside the pool.
  internal void RegisterFinisher(GameObject obj){
   if(!obj||catalog==null)return;
   string n=obj.name;
   if(FinisherBody(n)||n.StartsWith("Memory Heart Death",StringComparison.Ordinal))ReadCast(obj);
  }
  internal void RegisterPool(GameObject obj,GameObject prefab){
   if(!obj||!prefab||catalog==null)return;
   if(voiceActive&&prefab.name.StartsWith("Blue_Health_Overblue_burst",StringComparison.Ordinal))ReadVoices(obj);
   bool actor;
   if(!poolParts.TryGetValue(prefab,out actor)){
    string n=prefab.name;
    actor=n.StartsWith("Hornet_parry_stab_cross_slash",StringComparison.Ordinal)||
      FinisherBody(n)||
      n.StartsWith("Slab Fly Glob",StringComparison.Ordinal)||
      n.StartsWith("Memory Heart Death",StringComparison.Ordinal)||
      n.StartsWith("Hero Death Cursed",StringComparison.Ordinal)||
      n.StartsWith("Hero Death NonLethal",StringComparison.Ordinal)||
      n.StartsWith("Hero_Frost_Death",StringComparison.Ordinal)||
      n.StartsWith("Hero_Salt_Death",StringComparison.Ordinal)||
      n.StartsWith("Hero Death Memory",StringComparison.Ordinal)||
      n.StartsWith("Hero Death Black on White",StringComparison.Ordinal)||
      n.StartsWith("Hornet_red_memory_start_fall",StringComparison.Ordinal)||
      n.StartsWith("Hornet Cocoon Corpse Armada",StringComparison.Ordinal);
    poolParts[prefab]=actor;
   }
   if(actor)ReadCast(obj);
  }
  internal void FreeCast(){
   RestoreVoices();
   foreach(var d in doubles)d.Close();
   doubles.Clear();registered.Clear();stages.Clear();stageRoots.Clear();poolParts.Clear();heroCast=null;
  }
  internal void ClearCast(){
   if(voiceActive||swappedVoices.Count!=0)RestoreVoices();
   foreach(var d in doubles)if(d.was||d.hidden)d.Restore();
  }
  internal void TakeDouble(Renderer r,PlayMakerFSM owner=null){
   foreach(var d in doubles)if(d.source==r){d.Restore();d.lesson=owner;break;}
  }
  void ScanStage(Scene s){
   if(!s.IsValid()||!s.isLoaded)return;
   bool cast=stages.Add(s.handle)&&rooms.Contains(s.name);
   bool sound=voiceStages.Contains(s.name)&&Voices!=null&&voiceRooms.Add(s.handle);
   if(!cast&&!sound)return;
   s.GetRootGameObjects(stageRoots);
   foreach(var go in stageRoots)if(go){if(cast)ReadCast(go);if(sound)ReadVoices(go);}
   stageRoots.Clear();
  }
  // Get the body image from the player's prepared actor index, never a gameplay
  // attack volume. Keep the original pivot offsets between animation frames.
  Sprite StageSprite(string key,float age,float phase,out Image im,out int frame,bool white=false){
   im=null;frame=-1;
   Clip c;if(!clips.TryGetValue(key,out c)||c.sprites==null||c.sprites.Length==0)return null;
   Track t;if(!bodyTracks.TryGetValue(c,out t)){
    if(actorNode<0)actorNode=Array.FindIndex(catalog.nodes,v=>v.path=="PlayerSprite");
    foreach(var a in c.tracks)if(a.node==actorNode&&a.kind=="sprite"){t=a;break;}
    bodyTracks.Add(c,t);
   }
   if(t==null||t.values==null||t.values.Length==0)return null;
   float sample=phase>=0?Mathf.Clamp01(phase)*(c.frames-1):(c.loop?Mathf.Repeat(age,c.duration):age)*60;
   frame=Mathf.Clamp((int)sample,0,t.values.Length-1);
   string id=c.sprites[Mathf.Clamp(Mathf.RoundToInt(t.values[frame]),0,c.sprites.Length-1)];
   if(id==null||!images.TryGetValue(id,out im))return null;
   return LoadSprite(id,white);
  }
  // Reuse the room animator's frame clock for gestures with a single
  // start/end. Do not time the thread, movement or any reward from our art.
  static float ScenePhase(Double d){
   var a=d.anim;var c=a?a.CurrentClip:null;
   return c==null||c.frames==null||c.frames.Length<2?-1f:ActorMotion.Ratio(a.CurrentFrame,c.frames.Length);
  }
  // The Phantom double's pivot changes even while both feet are on the
  // bridge. Ignore trigger volumes and measure the bridge in world space.
  static readonly RaycastHit2D[] bridgeHits=new RaycastHit2D[4];
  internal static bool BridgeBelow(Vector3 at,out float y){
   var filter=new ContactFilter2D();
   filter.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.TERRAIN);
   filter.useTriggers=false;
   int n=Physics2D.Raycast((Vector2)at+Vector2.up*.35f,Vector2.down,filter,bridgeHits,7f);
   y=n>0?bridgeHits[0].point.y:at.y;
   return n>0;
  }
  internal void GroundLesson(float floor){
   if(!root||bodyIndex<0||!renderers[bodyIndex]||!renderers[bodyIndex].enabled)return;
   var shift=floor-renderers[bodyIndex].bounds.min.y;
   if(Mathf.Abs(shift)<.5f)root.transform.position+=Vector3.up*shift;
  }
  static string StagePose(Double d,string host,float time,ref float phase){
   switch(host){
    case "Hornet Kneel Start":case "Hornet Game Start":case "Hornet Desk Sit":
     phase=ScenePhase(d);return "SavePointEnter";
    case "Hornet Kneel End":case "Hornet Game End":case "Hornet Desk Stand":
     phase=ScenePhase(d);return "SavePointExit";
    case "Hornet Sit Up":case "Hornet Wake From Sleep":
     phase=ScenePhase(d);return "GetUp";
    case "Hornet Lay Down":phase=1f-Mathf.Clamp01(ScenePhase(d));return "GetUp";
    case "Hornet Lay Map Open":case "Hornet Lay Map Close":
     phase=ScenePhase(d);if(host=="Hornet Lay Map Close")phase=1-phase;
     phase=.09f+.36f*Mathf.Clamp01(phase);return "GetUp";
    case "Hornet Pickup":case "Hornet Take Dice":phase=ScenePhase(d);return "Interact";
    case "Hornet Roll":case "Hornet Roll Special":case "Hornet Throw":phase=ScenePhase(d);return "ThrowBomb";
    case "Hornet Fling":return "HurtInAirKnockBack";
    case "Hornet Drop":return "FastFall_Loop";
    case "Hornet Attack":case "Web Cut":
     phase=ScenePhase(d);return "AirAttack";
    case "Hornet Superjump Charge":case "Hornet Superjump Charge Lace":
     phase=1;return "LookingUp";
    case "Hornet Superjump Throw":phase=ScenePhase(d);return "LookingUp";
    case "Hornet Superjump Cancel":phase=1-ScenePhase(d);return "LookingUp";
    case "Hornet Superjump":
     if(d.anim.CurrentFrame<3){phase=.95f;return "Crouch";}
     phase=.31f+Mathf.Repeat(time*3,.68f);return "GrabHookFlying";
    case "Hornet Lift Lace":
     int lift=d.anim.CurrentFrame;
     if(lift<12){phase=Mathf.Clamp01(lift/5f);return "Crouch";}
     phase=Mathf.Clamp01((lift-12)/5f);return "Stand";
    case "Death Grab Hornet":return "HurtGrabbedFromTop";
    case "Hornet Look Back":case "Hornet Look Return":
     phase=ScenePhase(d);if(host=="Hornet Look Return")phase=1-phase;
     return "LookingUp";
    case "Death Land Hornet Clean":case "Death Land Hornet Return":
    case "Crest Return Land":case "Stab Land":case "Figure Land":
     return time<.18f?"Jump_4_FallToGround":"Crouch";
    case "Stab Antic":case "Crest Return LeapAntic":return "Crouch";
    case "Stab":case "Crest Return LeapDown":return "ShieldBreakAttack_DropLoop";
    case "Leap Up":return "Jump_1_Jump";
    case "Crest Return Idle":case "Thwip To Idle":return "Idle";
    case "Crest Return End":phase=ScenePhase(d);return "Stand";
    case "Wiggle":case "Witch Struggle":case "Web Struggle":case "Hornet Struggle":case "Gooped Shake":case "Gooped Shake N":return "HurtGrabbed";
    case "Gooped Land":case "Gooped Land N":case "Hit Ground":phase=ScenePhase(d);return "LieDownFromAir";
    case "Kill Hornet":case "Chew Hornet":return "HurtNotMove";
    case "Death Blast Up Hornet":return "HurtInAirKnockBack";
    case "Death Shake Hornet":return "HurtGrabbed";
    case "Hornet Needolin":case "Hornet Needolin Startle":return "Absorbing";
   }
   switch(d.role){
    case Role.Phantom:
     switch(host){
      case "DC Hornet Kickback":return "ParriedKnockbackInAir";
      case "DC Hornet Land":return time<.20f?"Jump_4_FallToGround":"Crouch";
      case "DC Hornet Prepare":phase=Mathf.Min(.42f,time*2.5f);return "ParryCounterPrepare";
      case "DC Hornet Dash":phase=Mathf.Min(.9f,time*4.5f);return "BackStabDash";
      case "DC Hornet Recover":
       // Follow the explosion cue rather than the tutorial's input or time
       // scale. Shield the face, brace through the pulse and rise as it fades.
       if(d.burstAt<0&&(d.lesson?d.lesson.ActiveStateName=="Death Explode":time>=7.05f))d.burstAt=time;
       if(d.burstAt>=0){
        float burst=time-d.burstAt;
        if(burst<.42f){phase=burst/.42f;return "ParryDeflect_0";}
        if(burst<1.21f)return "Crouch";
        if(burst<2.08f){phase=(burst-1.21f)/.87f;return "Stand";}
        if(burst<2.68f){phase=(burst-2.08f)/.60f;return "LookingDown";}
        return "LookedDownLoop";
       }
       if(time<.52f){phase=time/.52f;return "BackStabHit";}
       if(time<1.84f)return "Crouch";
       if(time<3.45f){phase=Mathf.Clamp01((time-1.84f)/1.61f);return "AbsorbEnd";}
       if(time<4.35f){phase=Mathf.Clamp01((time-3.45f)/.90f);return "LookingUp";}
       return "LookedUpLoop";
      case "DC Hornet End":phase=Mathf.Clamp01(1f-time/.38f);return "LookingUp";
     }
     return "Parry_0";
    case Role.Slash:phase=Mathf.Clamp01(.23f+time*1.35f);return "BackStabDash";
    case Role.Surface:return d.number<5?"Jump_1_Jump":"Jump_3_FallLoop";
    case Role.Arrival:case Role.Fall:return host.Contains("Land")?"FastFallToGround":"FastFall_Loop";
    case Role.Rise:return host.Contains("Antic")?"LookingUp":"GrabHookFlying";
    case Role.Summit:
     if(d.playing){
      if(d.number>=6){phase=Mathf.Clamp01((d.number-6)/2f);return "LookingUp";}
      phase=d.number%4<2?.79f:1f;return "Absorbing";
     }
     if(d.number<6){phase=Mathf.Min(.24f,d.number*.12f);return "Crouch";}
     phase=Mathf.Clamp01((d.number-6)/2f);return "LookingUp";
    case Role.Wound:case Role.Hit:return time<.21f?"HurtOnGroundKnockBack":"HurtNotMove";
    case Role.Slam:return "HurtInAirKnockBack";
    case Role.Grab:
     if(host=="Land")return "FastFallToGround";
     if(host=="Dash")return "BackStabDash";
     if(host=="End")return "Stand";
     return "HurtGrabbed";
    case Role.Throw:return "HurtInAirKnockBack";
    case Role.Suspended:
     if(host=="Sleep"||host=="Web Sleep"){phase=.06f;return "HurtGrabbedFromTop";}
     if(host.Contains("Wake")){phase=ScenePhase(d);return "HurtGrabbedFromTop";}
     return "HurtGrabbedFromTop";
    case Role.Tether:return "SavePointStay";
    case Role.Ritual:
     // The ritual cels show the hero lying back, rising with the light,
     // then lying still in the next scene until its wake-up event.
     if(d.frameName.StartsWith("Hornet_Ritual_end",StringComparison.OrdinalIgnoreCase)){
      if(d.number<2)return "LieDown";
      phase=Mathf.Clamp01((d.number-2)/7f);return "GetUp";
     }
     if(d.number<8){phase=Mathf.Clamp01(1-d.number/7f);return "GetUp";}
     if(d.number<19)return "LieDown";
     phase=Mathf.Clamp01((d.number-19)/8f)*.44f;return "HurtGrabbedFromTop";
    case Role.Lying:return host.Contains("Wake")?"GetUp":"LieDown";
    case Role.Seat:case Role.Seated:return "SavePointStay";
    case Role.Cannon:
     if(host.StartsWith("Shuttlecock",StringComparison.Ordinal)||host.Contains("Fire"))return "GrabHookFlying";
     if(host.Contains("Exit"))return "Jump_1_Jump";
     return time<.16f?"Jump_3_FallLoop":"Crouch";
    case Role.Dice:return "SavePointStay";
    case Role.Cocoon:return "Crouch";
    case Role.Memory:
     // These four recollections animate the sprite on a child of the
     // timeline. The child has no tk2d animator of its own.
     if(d.frameName.StartsWith("red_memory_palace_",StringComparison.Ordinal)){
      if(d.number<6)return "SavePointStay";
      if(d.number<16){phase=(d.number-6)/9f;return "SavePointExit";}
      return "Idle";
     }
     if(d.frameName.StartsWith("hornet_root_transform",StringComparison.Ordinal)){
      phase=Mathf.Min(.84f,d.number*.19f);return "Absorbing";
     }
     if(d.frameName.StartsWith("weaver_hornet_sew",StringComparison.Ordinal)){
      phase=.68f+.32f*Mathf.PingPong(d.number*.4f,1);return "Absorbing";
     }
     if(d.frameName.StartsWith("weaver_hornet_idle",StringComparison.Ordinal))return "Idle";
     if(d.frameName.StartsWith("death_cutscene_hornet",StringComparison.Ordinal))return "Jump_3_FallLoop";
     if(d.frameName.StartsWith("hornet_heart_grab_land",StringComparison.Ordinal)){
      if(d.number<5){phase=d.number*.25f;return "Jump_4_FallToGround";}
      if(d.number<9){phase=.24f;return "Crouch";}
      phase=(d.number-9)*.25f;return "Stand";
     }
     if(d.frameName.StartsWith("hornet_red_memory_beast_end",StringComparison.OrdinalIgnoreCase)){
      phase=d.number/8f;return "TurnAround";
     }
     return "LookingUp";
    case Role.SilkHeart:return "Hacking";
    case Role.Bind:return host.Contains("Sleep")?"LieDown":"Absorbing";
    case Role.Rest:
     if(host=="Idle")return "Idle";
     if(host.StartsWith("Land",StringComparison.Ordinal))return "Jump_4_FallToGround";
     if(host.StartsWith("Fall",StringComparison.Ordinal))return "Jump_3_FallLoop";
     return time<.43f?"LookingUp":"LookedUpLoop";
    case Role.Tube:return "Crouch";
    case Role.Execution:
     phase=ScenePhase(d);
     if(host.Contains("Land"))return "Jump_4_FallToGround";
     if(host.Contains("End"))return "Stand";
     if(host.Contains("Dash"))return "BackStabDash";
     if(host.Contains("Attach"))return "5_FooAttackInitDash";
     if(host=="Pull"||host=="Yank"||host=="Heart Grab")return "5_FooAttackHit";
     return "BackStabHit";
    case Role.HeartCut:
     // Follow the seven repeating native frames through hit-stop and fade.
     phase=d.number==0?.24f:d.number<3?.35f:d.number<5?.56f:.80f;
     return "5_FooAttackInitDash";
    case Role.Flight:
     if(d.source.name=="Hero Travel")return "ZipLineInAirLoop";
     return time<.47f?"AirJump":"Jump_3_FallLoop";
    case Role.Death:return "DyingLoop";
    case Role.Hazard:
     if(host=="Hornet Grab")return "HurtGrabbed";
     if(host=="Spike Death")return "HurtInAirKnockBack";
     if(host=="Spike Death Antic")return "HurtOnGroundKnockBack";
     return time<.17f?"HurtOnGroundKnockBack":"HurtNotMove";
    case Role.Prison:return host.Contains("Land")?"Jump_4_FallToGround_Weak":"Idle_Weak";
   }
   return "Crouch";
  }
  static int Suffix(string n){
   int x=0,m=1;
   int end=n.EndsWith("_hazed",StringComparison.Ordinal)?n.Length-6:n.Length;
   for(int i=end-1;i>=0&&m<10000&&n[i]>='0'&&n[i]<='9';i--){x+=(n[i]-'0')*m;m*=10;}
   return x;
  }
  // Tut_04 has a raised platform. The untrimmed frames share a 355 px
  // canvas even when the body occupies only its bottom 55 px. These local
  // offsets follow the original feet, the top of the table and the lift.
  static float RitualBase(Double d){
   int n=d.number;
   if(d.frameName.StartsWith("Hornet_Ritual_end",StringComparison.OrdinalIgnoreCase))
    return n<6?-1.31f:n==6?-1.34f:n==7?-1.42f:-1.66f;
   if(n<2)return -1.66f;
   if(n<6)return n==2?-1.38f:-1.27f;
   if(n<19)return -1.10f;
   if(n<24)return n==19?-.90f:n==20?-.76f:n==21?-.88f:n==22?-1.05f:-1.14f;
   return -.77f;
  }
  void PlayDouble(Double d){
   var r=d.source;var tr=r.transform;
   if(!d.was){
    d.enabledAt=Time.time;d.was=true;
    if(d.role==Role.Summit){
     // The summit double shares the hero origin, but sits above a sloping
     // platform. Sample the same feet as LocalActor before the handover.
     var box=heroCast?heroCast.GetComponent<Collider2D>():null;
     float foot=box&&box.enabled?box.bounds.min.y-tr.position.y:0;
     d.standingY=foot<-.8f&&foot>-2.2f?foot:-1.59f;
    }
   }
   if(d.sr&&d.lastSprite!=d.sr.sprite){
    d.lastSprite=d.sr.sprite;d.frameName=d.lastSprite.name;d.number=Suffix(d.frameName);
    d.playing=d.frameName.StartsWith("peak_needolin_look",StringComparison.Ordinal);
   }
   string host=d.anim&&d.anim.CurrentClip!=null?d.anim.CurrentClip.name:"";
   if(host!=d.raw){d.raw=host;d.enabledAt=Time.time;}
   float age=Time.time-d.enabledAt,phase=-1;
   var key=StagePose(d,host,age,ref phase);
   if(d.previous!=key){d.began=Time.time;d.previous=key;}
   Image im;int f;Sprite sprite=StageSprite(key,Time.time-d.began,phase,out im,out f,d.role==Role.HeartCut);
   if(!sprite){
    string fallback=d.role==Role.Suspended||d.role==Role.Grab?"HurtGrabbed":
       d.role==Role.Surface||d.role==Role.Arrival||d.role==Role.Flight?"Jump_3_FallLoop":
       d.role==Role.Lying||d.role==Role.Ritual?"LieDown":"Crouch";
    sprite=StageSprite(fallback,Time.time-d.began,-1,out im,out f);
    key=fallback;
   }
   if(!sprite){d.Restore();return;}
   if(!d.display){
    var root=new GameObject("羿·替身 "+r.name){layer=r.gameObject.layer};
    d.display=root.AddComponent<SpriteRenderer>();
    root.transform.SetParent(tr,false);
   }
   if(!d.hidden){d.original=r.forceRenderingOff;d.hidden=true;}
   r.forceRenderingOff=true;
   var v=d.display;v.enabled=true;v.sprite=sprite;v.sortingLayerID=r.sortingLayerID;v.sortingOrder=r.sortingOrder;
   v.color=d.sr?d.sr.color:d.mesh?d.mesh.color:Color.white;
   if(d.sr)v.maskInteraction=d.sr.maskInteraction;
   d.art=key;d.frame=f;
   // Transform space already includes parent motion and cutscene scaling.
   float h=2.22f,angle=0;
   Vector3 center=tr.InverseTransformPoint(r.bounds.center);
   bool right=d.sr?d.sr.flipX:d.mesh&&d.mesh.FlipX;
   if(host=="Idle Right"||host=="Turn Right")right=true;
   if(host=="Idle Left"||host=="Turn Left")right=false;
   bool feet=false;
   switch(d.role){
    case Role.Hazard:
     // The zap body inherits a 1.55x scale from the tendril. Normalize
     // only the actor, leaving the surrounding bolt at native size.
     h/=Mathf.Max(.1f,Mathf.Abs(tr.lossyScale.y));
     center.x=Mathf.Clamp(center.x,-.35f,.35f);
     if(host=="Hornet Grab")angle=6f*Mathf.Sin(age*44f);
     break;
    case Role.Summit:
     center=new Vector3(0,d.standingY,0);feet=true;
     break;
    case Role.Phantom:
     if(host=="DC Hornet Kickback"){
      // Keep the airborne arc authored by the scene.
      center=new Vector3(0,-.99f,0);feet=true;
     }else{
      float floor;
      center=new Vector3(0,-1.5f,0);
      if(BridgeBelow(tr.position,out floor))
       center.y=tr.InverseTransformPoint(new Vector3(tr.position.x,floor,tr.position.z)).y;
      feet=true;
     }
     break;
    case Role.Surface:
     center=Vector3.zero;angle=176f*Mathf.SmoothStep(0,1,(d.number-3)/11f);break;
    case Role.Ritual:
     // LieDown and GetUp point to the right in the actor sheet. Rotate
     // only the lifted pose, leaving the scene's pivot and light untouched.
     right=!d.sr||!d.sr.flipX;
     if(key=="HurtGrabbedFromTop")angle=(right?-1:1)*Mathf.Lerp(93,113,Mathf.Clamp01((d.number-19)/6f));
     break;
    case Role.Suspended:
     if(host=="Wiggle"||host.Contains("Struggle"))angle=Mathf.Sin(age*29)*9;
     break;
    case Role.Rise:
     int index=d.anim?d.anim.CurrentFrame:0;
     if(d.lace==null)d.lace=new LiftCompanion(d);
     d.lace.Draw(d,host,index);
     right=true;h=2.43f;
     if(host=="Hornet Superjump"&&index>=3){
      center=new Vector3(-.18f,-.5f,0);angle=90;
     }else{
      center=new Vector3(-.29f,-1.66f,0);feet=true;
     }
     break;
    case Role.Slash:case Role.Flight:case Role.Arrival:
     center=Vector3.zero;break;
    case Role.Cocoon:case Role.Cannon:case Role.Tube:h=1.97f;break;
    case Role.Memory:
     h=Mathf.Clamp(r.localBounds.size.y*.83f,1.25f,6f);
     // The original cel is padded below the knees. Centering a tightly
     // cropped sitting or crouching pose lifts it off the floor.
     if(d.frameName.StartsWith("red_memory_palace_",StringComparison.Ordinal)||
       d.frameName.StartsWith("hornet_heart_grab_land",StringComparison.Ordinal)){
      center.y-=h*.51f;feet=true;
     }
     break;
    case Role.HeartCut:h=Mathf.Clamp(r.localBounds.size.y*1.38f,1.6f,4f);break;
   }
   var at=v.transform;float unit=h/catalog.referenceHeight;
   var rot=Quaternion.Euler(0,0,angle);
   if(d.role==Role.Ritual){
    var bounds=sprite.bounds;
    var pivot=bounds.center;var span=bounds.extents;
    float actorSize=unit*100;
    var scale3=new Vector3(right?actorSize:-actorSize,actorSize,1);
    float tilt=angle*Mathf.Deg2Rad;
    float projected=(Mathf.Abs(Mathf.Sin(tilt))*span.x+Mathf.Abs(Mathf.Cos(tilt))*span.y)*actorSize;
    center.x+=(right?1:-1)*(key=="LieDown"?.24f:key=="HurtGrabbedFromTop"?.31f:Mathf.Lerp(.30f,-.15f,Mathf.Clamp01(phase)));
    center.y=RitualBase(d)+projected;
    at.localPosition=center-rot*Vector3.Scale(pivot,scale3);
    at.localRotation=rot;at.localScale=scale3;
    return;
   }
   Vector3 offset=feet?new Vector3(im.x,im.y-catalog.floorOffset,0):new Vector3(im.x,-im.height*.5f,0);
   // Position the lower bound of the current trimmed sprite instead of the
   // reference idle sprite. The origins differ by up to eleven source pixels.
   if(d.role==Role.Phantom&&host!="DC Hornet Kickback")offset.y=-sprite.bounds.min.y*100;
   if(!right)offset.x=-offset.x;
   at.localPosition=center+rot*(offset*unit);
   at.localRotation=rot;at.localScale=new Vector3(right?unit*100:-unit*100,unit*100,1);
   if(d.role==Role.Summit)SummitStrings(d,v,im);
  }
  void SummitStrings(Double d,SpriteRenderer body,Image im){
   if(!d.playing||!needleArt){if(d.instrument)d.instrument.enabled=false;return;}
   if(!d.instrument){
    var obj=new GameObject("羿·峰顶弦针"){layer=body.gameObject.layer};
    obj.transform.SetParent(body.transform,false);
    d.instrument=obj.AddComponent<SpriteRenderer>();d.instrument.sprite=needleArt;
   }
   bool up=d.number>=6;
   var s=d.instrument;
   s.enabled=true;s.color=body.color;s.sortingLayerID=body.sortingLayerID;s.sortingOrder=body.sortingOrder+1;
   s.maskInteraction=body.maskInteraction;
   float beat=Mathf.Sin(d.number*Mathf.PI*.5f);
   s.transform.localPosition=new Vector3((up?.82f:d.frame>=16?1.30f:1.15f)-im.x*.01f,
      (up?1.59f:1.86f)+beat*.037f-(im.y-catalog.floorOffset)*.01f,-.01f);
   s.transform.localScale=Vector3.one*.92f;
   s.transform.localRotation=Quaternion.Euler(0,0,(up?-14:-22)+beat*2);
  }
  internal void PresentCast(bool yi,Renderer manual){
   if(catalog==null)return;
   if(!yi){ClearCast();return;}
   voiceActive=true;CheckVoices();
   var hero=HeroController.UnsafeInstance;
   if(hero&&heroCast!=hero){
    var arts=hero.transform.Find("Special Attacks");
    if(arts){ReadCast(arts.gameObject);heroCast=hero;}
   }
   for(int i=0;i<SceneManager.sceneCount;i++)ScanStage(SceneManager.GetSceneAt(i));
   for(int i=doubles.Count-1;i>=0;i--){
    var d=doubles[i];var r=d.source;
    if(!r){d.Close();registered.Remove(r);doubles.RemoveAt(i);continue;}
    if(!r.enabled||!r.gameObject.activeInHierarchy||d.sr&&!d.sr.sprite||r==manual||
        !d.hidden&&r.forceRenderingOff){
     if(d.was||d.hidden)d.Restore();
     if(r==manual)r.forceRenderingOff=true;
     continue;
    }
    // The hero's own death animation is already positioned at lastFeet by
    // Media.DeathPose. Some death prefabs have no HeroDeathSequence at all.
    // Suppress their body only. Do not duplicate Yi, or mask the transition,
    // children with silk/ice effects, or the host animation event clock.
    if(d.role==Role.Death&&hero&&hero.cState!=null&&hero.cState.dead&&!hero.cState.hazardDeath){
     if(!d.hidden){d.original=r.forceRenderingOff;d.hidden=true;}
     r.forceRenderingOff=true;
     if(d.display)d.display.enabled=false;
     continue;
    }
    PlayDouble(d);
   }
  }
 }
}
