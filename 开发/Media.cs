using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using HarmonyLib;
using Object=UnityEngine.Object;

namespace NineWeave {
    // Supports a local cache prepared from the player's installed game.
    internal sealed class Media {
        readonly Dictionary<string,Sprite[]> clips=new Dictionary<string,Sprite[]>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,Sprite> icons=new Dictionary<string,Sprite>();
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        readonly List<Object> owned=new List<Object>();
        readonly ActorRig rig=new ActorRig();
        readonly ActorAudio audio=new ActorAudio();
        readonly LocalActor local=new LocalActor();
        internal LocalActor SceneCast {get{return local;}}
        readonly Sprite[] arrowSprites=new Sprite[3];
        public BowMode DrawMode;
        public Sprite Arrow(BowMode mode){return arrowSprites[(int)mode];}
        const string ArrowPath="PlayerSprite/Yee_Skill/HoHoYee_Archery/Fx_Prepare/NormalArrow/預覽/NormalArrow Shoot/";
        sealed class TrackFrame {public float at,duration;public Sprite sprite;}
        readonly Dictionary<int,List<TrackFrame>> originalFx=new Dictionary<int,List<TrackFrame>>();
        void ReadTracks(){
            var dir=Environment.GetEnvironmentVariable("NW_COMBAT_TRACKS");
            if(String.IsNullOrEmpty(dir))return;
            var loaded=new Dictionary<string,Sprite>();
            foreach(var line in File.ReadAllLines(Path.Combine(dir,"轨道.tsv"))){
                var p=line.Split('\t');if(p.Length!=6||Path.GetFileName(p[3])!=p[3]||!p[3].EndsWith(".png"))throw new InvalidDataException();
                int key=int.Parse(p[0]);Sprite sp;
                if(!loaded.TryGetValue(p[3],out sp)){
                    var bytes=Read(new FileInfo(Path.Combine(dir,p[3])),8388608);
                    int w,h;Frames.CheckPng(bytes,out w,out h);if(w>2048||h>2048)throw new InvalidDataException();
                    var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(tex);
                    if(!ImageConversion.LoadImage(tex,bytes,true))throw new InvalidDataException();
                    tex.wrapMode=TextureWrapMode.Clamp;
                    var pivot=new Vector2(float.Parse(p[4],CultureInfo.InvariantCulture),float.Parse(p[5],CultureInfo.InvariantCulture));
                    sp=Sprite.Create(tex,new Rect(0,0,w,h),pivot,100,0,SpriteMeshType.FullRect);
                    sp.name=p[3];owned.Add(sp);loaded.Add(p[3],sp);
                }
                if(!originalFx.ContainsKey(key))originalFx[key]=new List<TrackFrame>();
                originalFx[key].Add(new TrackFrame{sprite=sp,at=float.Parse(p[2],CultureInfo.InvariantCulture),duration=float.Parse(p[1],CultureInfo.InvariantCulture)});
            }
        }
        sealed class Playback : MonoBehaviour {
            internal List<TrackFrame> frames;
            internal SpriteRenderer display;
            
            internal Vector3 origin;internal int waveDirection;
            internal float start;
            int index;
            void LateUpdate(){
                float age=Time.time-start;
                if(age>=frames[0].duration){Object.Destroy(gameObject);return;}
                
                if(waveDirection!=0)transform.position=origin+Vector3.right*(waveDirection*Actions.WaveDistance(age));
                while(index+1<frames.Count&&age>=frames[index+1].at)index++;
                display.sprite=frames[index].sprite;
            }
        }
        Playback PlayTrack(int key,string label,Vector3 at){
            List<TrackFrame> seq;
            if(!SourceRenderer||!originalFx.TryGetValue(key,out seq)||seq.Count==0)return null;
            var obj=new GameObject(label);obj.layer=SourceRenderer.gameObject.layer;obj.transform.position=at;
            var sr=obj.AddComponent<SpriteRenderer>();sr.sortingLayerID=SourceRenderer.sortingLayerID;
            sr.sortingOrder=SourceRenderer.sortingOrder+3;sr.sprite=seq[0].sprite;
            var fx=obj.AddComponent<Playback>();fx.frames=seq;fx.display=sr;fx.start=Time.time;
            return fx;
        }
        public void Wave(HeroController h){
            local.PoweredThird=true;var fx=PlayTrack(1768,"剑气玉原作斩击",h.transform.position);if(!fx)return;
            fx.origin=h.transform.position;fx.waveDirection=h.cState.facingRight?1:-1;
            fx.transform.localScale=new Vector3(h.cState.facingRight?1:-1,.9f,1)*ArrowScale;
        }
        public void LightArrow(SpriteRenderer arrow,BowMode mode,int level){
            if(!arrow||mode!=BowMode.Cloud)return;
            var fx=PlayTrack(level==3?2324:2323,"穿云原作发射",arrow.transform.position);
            if(!fx)return;
            fx.transform.rotation=arrow.transform.rotation*Quaternion.Euler(0,0,-45);
            fx.transform.localScale=Vector3.one*ArrowScale*.96f;
            fx.start-=fx.frames[1].at;
        }
        public float ArrowScale {get{return local.ActorScale;}}
        readonly List<Sprite> burstFrames=new List<Sprite>();
        readonly List<float> burstTimes=new List<float>();
        float burstDuration;
        sealed class Flash { public SpriteRenderer Sprite; public float At; }
        readonly List<Flash> flashes=new List<Flash>();
        public int BurstCount {get;private set;}
        public void BurstAt(Vector2 position,float scale){
            if(!SourceRenderer||burstFrames.Count==0)return;
            var go=new GameObject("爆破箭命中");go.layer=SourceRenderer.gameObject.layer;
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sortingLayerID=SourceRenderer.sortingLayerID;sr.sortingOrder=SourceRenderer.sortingOrder+2;
            go.transform.position=position;go.transform.localScale=Vector3.one*ArrowScale*scale;
            sr.sprite=burstFrames[0];
            flashes.Add(new Flash{Sprite=sr,At=Time.time});BurstCount++;
            Object.Destroy(go,burstDuration);
        }
        sealed class Seal {
            public Collider2D Target;
            public HealthManager Owner;
            public Vector3 Center,Offset;
            public Transform Anchor;
            public float Start;
            public int Power;
            public bool Exploded;
            public string Contact;
            public SpriteRenderer[] Layers=new SpriteRenderer[11];
            public float[] Dots;
            public void SetPower(int value){
                if(value>Power){
                    if(Dots==null)Dots=new float[5];
                    for(int i=Power;i<Mathf.Min(value,5);i++)Dots[i]=Time.time;
                }
                Power=value;
            }
        }
        readonly List<Seal> seals=new List<Seal>();
        readonly Dictionary<string,Sprite> sealArt=new Dictionary<string,Sprite>();
        Sprite Artwork(string path,int frame=-1){
            string key=path+frame;Sprite sprite;
            if(!sealArt.TryGetValue(key,out sprite))sealArt[key]=sprite=local.EffectSprite(path,frame);
            return sprite;
        }
        public void GuardContact(HeroController h,GameObject attacker,bool precise,bool kick){
            var box=h.GetComponent<Collider2D>();
            if(!box||!SourceRenderer)return;
            var b=box.bounds;
            float side=h.cState.facingRight?1:-1;
            if(attacker&&Mathf.Abs(attacker.transform.position.x-b.center.x)>.05f)
                side=Mathf.Sign(attacker.transform.position.x-b.center.x);
            Vector3 origin=b.center+(kick?Vector3.down*b.extents.y:new Vector3(side*.72f,.28f,0)*b.extents.y);
            seals.Add(new Seal{Center=origin,Anchor=kick?null:h.transform,Offset=origin-h.transform.position,
                Contact=precise?"YeeParrySpark":"YeeParryNot Accurate",Start=Time.time,Exploded=true});
        }
        internal bool Speak(string cue){return audio.PlayAction(cue);}
        internal AudioClip VoiceClip(AudioClip clip,bool retort=false){return audio.VoiceClip(clip,retort);}
        internal bool AirJumpFx(HeroController h){
            if(!SourceRenderer||!local.Contact("AirJumpEffect",0,1).sprite)return false;
            Vector3 center=Fight.Origin(h);
            var body=h.GetComponent<Collider2D>();
            if(body&&body.enabled)center.y=body.bounds.min.y;
            HitFlash(center,"AirJumpEffect");
            HitFlash(center,"AirJumpAfterImageEffect");
            return true;
        }
        public void HitFlash(Vector3 center,string name){
            seals.Add(new Seal{Center=center,Start=Time.time,Contact=name,Exploded=true});
        }
        public void Mark(Collider2D target,int power){
            if(!target){ClearSeals(false);return;}
            if(power<0){
                for(int i=seals.Count-1;i>=0;i--)if(!seals[i].Exploded&&seals[i].Target==target)RemoveSeal(i);
                return;
            }
            foreach(var seal in seals)if(!seal.Exploded&&seal.Target==target){seal.SetPower(power);return;}
            HitFlash(target.bounds.center,"FooAttackHit");
            var added=new Seal{Target=target,Owner=Fight.Enemy(target),Start=Time.time};added.SetPower(power);seals.Add(added);
        }
        public void FooImpact(Vector3 center,int power){
            seals.Add(new Seal{Center=center,Start=Time.time,Power=power,Exploded=true});
        }
        void RemoveSeal(int i){
            foreach(var layer in seals[i].Layers)if(layer){layer.enabled=false;Object.Destroy(layer.gameObject);}
            seals.RemoveAt(i);
        }
        bool superReleased;
        void ClearSeals(bool all){
            for(int i=seals.Count-1;i>=0;i--)if(all||!seals[i].Exploded||seals[i].Contact=="FooAttackHit")RemoveSeal(i);
        }
        void Layer(Seal seal,int index,Sprite sprite,Vector3 center,float size,float opacity){
            if(!sprite||!SourceRenderer)return;
            var sr=seal.Layers[index];
            if(!sr){
                var go=new GameObject(seal.Contact!=null?"原作接触-"+seal.Contact:seal.Exploded?"符咒命中":"附着符咒");go.layer=SourceRenderer.gameObject.layer;
                sr=seal.Layers[index]=go.AddComponent<SpriteRenderer>();
                sr.sortingLayerID=SourceRenderer.sortingLayerID;sr.sortingOrder=SourceRenderer.sortingOrder+24+index;
            }
            sr.sprite=sprite;sr.color=new Color(1,1,1,Mathf.Clamp01(opacity));
            float scale=local.ActorScale*size;
            sr.transform.localScale=Vector3.one*scale;sr.transform.position=center+(seal.Contact!=null?local.SpriteOffset(sprite):-sprite.bounds.center)*scale;
        }
        public readonly int[] BurstFrames=new int[6];
        void RenderSeals(){
            bool showingDots=false;
            for(int i=seals.Count-1;i>=0;i--){
                var s=seals[i];float age=Time.time-s.Start;
                if(s.Contact!=null){
                    if(s.Anchor)s.Center=s.Anchor.position+s.Offset;
                    bool jump=s.Contact.StartsWith("AirJump");
                    bool foo=s.Contact=="FooAttackHit";
                    bool guard=s.Contact.StartsWith("YeeParry");
                    if(age>=(jump?25f/60:guard?.46f:foo?.484f:.167f)){RemoveSeal(i);continue;}
                    Sprite first=null;
                    for(int track=0;track<2;track++){
                        var fx=local.Contact(s.Contact,age,track);
                        var sprite=fx.sprite;
                        if(track==0)first=sprite;else if(sprite==first)sprite=null;
                        if(sprite&&fx.color.a>.001f&&SourceRenderer){
                            float size=jump?1f:guard?.79f:foo?.72f:.43f;
                            Layer(s,track,sprite,s.Center,size,1);
                            var sr=s.Layers[track];
                            fx.color.a*=jump||guard||foo?1f:.68f;
                            sr.color=fx.color;
                            float scale=local.ActorScale*size;
                            var rot=Quaternion.Euler(0,0,fx.angle);
                            sr.transform.rotation=rot;
                            sr.transform.localScale=fx.scale*scale;
                            sr.transform.position=s.Center+(fx.position+rot*Vector3.Scale(local.SpriteOffset(sprite),fx.scale))*scale;
                        }
                        else if(s.Layers[track])s.Layers[track].sprite=null;
                    }
                }else if(s.Exploded){
                    int lv=Mathf.Clamp(s.Power,1,5);
                    if(age>=(lv==3?40f:50f)/60f){RemoveSeal(i);continue;}
                    string clip="Lv"+lv;
                    var body=local.Contact(clip,age,0);
                    var scale=body.scale*local.ActorScale*((lv==3||lv==4)?.8f:1f);
                    for(int track=0;track<(lv==5?2:1);track++){
                        var fx=track==0?body:local.Contact(clip,age,track);
                        if(!fx.sprite||fx.color.a<.001f||!SourceRenderer){
                            if(s.Layers[track])s.Layers[track].sprite=null;
                            continue;
                        }
                        var prev=s.Layers[track]?s.Layers[track].sprite:null;
                        Layer(s,track,fx.sprite,s.Center,1,1);
                        var sr=s.Layers[track];
                        sr.transform.localScale=track==0?scale:Vector3.Scale(scale,fx.scale);
                        sr.transform.position=s.Center+Vector3.Scale(local.SpriteOffset(fx.sprite),sr.transform.localScale);
                        sr.color=fx.color;
                        if(prev!=fx.sprite)BurstFrames[track==0?lv:0]++;
                    }
                }else{
                    if(s.Owner?s.Owner.isDead||!s.Owner.isActiveAndEnabled:!Fight.Lamp(s.Target,true)){RemoveSeal(i);continue;}
                    var center=(s.Target&&s.Target.isActiveAndEnabled?s.Target.bounds.center:s.Owner.transform.position)+Vector3.up*.32f*local.ActorScale;
                    bool sticking=age<35f/60;
                    string charm=sticking?"FoocharmSprite_stick":"FoocharmSprite_loop";
                    float t=sticking?age:(age-35f/60)%(61f/60);
                    var paper=local.Contact(charm,t,0);
                    var shadow=local.Contact(charm,t,1);
                    // Approximate the material fade with the original overlay alpha.
                    Layer(s,0,paper.sprite,center,.85f,Mathf.Max(.78f,shadow.color.a));
                    for(int j=0;j<5;j++){
                        int ball=j+1,ring=j+6;
                        if(showingDots||j>=s.Power){
                            if(s.Layers[ball])s.Layers[ball].sprite=null;
                            if(s.Layers[ring])s.Layers[ring].sprite=null;
                            continue;
                        }
                        float u=Mathf.Min(Time.time-s.Dots[j],58f/60);
                        var dot=local.Contact("FooDot",u,0);
                        var pulse=local.Contact("FooDot",u,1);
                        var halo=local.Contact("FooDot",u,2);
                        var pos=local.DotPosition(j)+local.Contact("FooDot",u,3).position*local.ActorScale;
                        Layer(s,ball,dot.sprite,pos,.6f*.98047f*pulse.scale.x,dot.color.a);
                        Layer(s,ring,Artwork("PlayerSprite/Effect_Foo/FooDots/D1/FooDot (1)/Ring"),pos,.6f*halo.scale.x,halo.color.a);
                    }
                    if(s.Power>0)showingDots=true;
                }
            }
        }
        SpriteRenderer returningArrow;
        Vector3 arrowOrigin;
        float arrowAt;
        public void ArrowReturn(Vector3 origin){
            if(!SourceRenderer)return;
            var image=local.EffectSprite(ArrowPath+"Light");
            if(!image)return;
            if(returningArrow)Object.Destroy(returningArrow.gameObject);
            var obj=new GameObject("三气回砂");obj.layer=SourceRenderer.gameObject.layer;
            returningArrow=obj.AddComponent<SpriteRenderer>();returningArrow.sprite=image;
            returningArrow.sortingLayerID=SourceRenderer.sortingLayerID;
            returningArrow.sortingOrder=SourceRenderer.sortingOrder+4;
            returningArrow.color=new Color(.3f,.73f,1,1);
            arrowOrigin=obj.transform.position=origin;arrowAt=Time.time;
            obj.transform.localScale=Vector3.one*(1.35f/image.bounds.size.y);
            Object.Destroy(obj,.45f);
        }
        SpriteRenderer revival;
        float revivalStart;
        public void ReviveLight(HeroController h){
            if(!SourceRenderer)return;
            var sprite=local.EffectSprite(ArrowPath+"Light");if(!sprite)return;
            if(revival)Object.Destroy(revival.gameObject);
            var obj=new GameObject("替死玉回光");obj.layer=SourceRenderer.gameObject.layer;
            revival=obj.AddComponent<SpriteRenderer>();revival.sprite=sprite;
            revival.sortingLayerID=SourceRenderer.sortingLayerID;revival.sortingOrder=SourceRenderer.sortingOrder+4;
            revival.color=new Color(.25f,1,.56f,1);obj.transform.localScale=Vector3.one*(1.35f/sprite.bounds.size.y);
            revivalStart=Time.time;obj.transform.position=Fight.Origin(h);Object.Destroy(obj,.56f);
        }
        void UpdateBursts(bool clear){
            if(revival){
                var actor=HeroController.UnsafeInstance;
                if(clear||!actor)Object.Destroy(revival.gameObject);
                else{
                    float t=Mathf.Clamp01((Time.time-revivalStart)/.55f);
                    revival.transform.position=Fight.Origin(actor)+new Vector2(Mathf.Sin(t*2*Mathf.PI),2.3f*Mathf.Sin(t*Mathf.PI));
                }
            }
            if(returningArrow){
                var h=HeroController.UnsafeInstance;
                if(clear||!h)Object.Destroy(returningArrow.gameObject);
                else returningArrow.transform.position=Vector3.Lerp(arrowOrigin,Fight.Origin(h),Mathf.SmoothStep(0,1,(Time.time-arrowAt)/.4f));
            }
            if(clear)ClearSeals(true);else RenderSeals();
            for(int i=flashes.Count-1;i>=0;i--){
                var f=flashes[i];var elapsed=Time.time-f.At;
                if(clear||!f.Sprite||elapsed>=burstDuration){
                    if(f.Sprite)Object.Destroy(f.Sprite.gameObject);flashes.RemoveAt(i);continue;
                }
                int frame=burstTimes.Count-1;
                while(frame>0&&elapsed<burstTimes[frame])frame--;
                f.Sprite.sprite=burstFrames[frame];
            }
        }
        void BindArrows(string path){
            var dir=new DirectoryInfo(Path.Combine(path,"弓箭"));
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)return;
            var index=new FileInfo(Path.Combine(dir.FullName,"弓箭资源.tsv"));
            if(!index.Exists)return;
            var lines=System.Text.Encoding.UTF8.GetString(Read(index,262144)).Split('\n');
            if(lines[0].TrimEnd()!="NW-BOW-1")throw new InvalidDataException("弓箭索引版本");
            var images=new Dictionary<string,string[]>();
            foreach(var line in lines){
                var row=line.TrimEnd().Split('\t');
                if(row.Length==7&&row[0]=="I")images[row[1]]=row;
            }
            bool burst=false;
            foreach(var line in lines){
                var row=line.TrimEnd().Split('\t');
                if(row[0]=="C"){
                    burst=row.Length==4&&row[1]=="resources.assets:2290";
                    if(burst)burstDuration=float.Parse(row[2],CultureInfo.InvariantCulture);
                    continue;
                }
                bool fx=burst&&row[0]=="F";
                if(row.Length!=3||(!fx&&row[0]!="M"))continue;
                int mode=fx?-1:int.Parse(row[1],CultureInfo.InvariantCulture);
                if(!fx&&(mode<0||mode>=3||arrowSprites[mode]))continue;
                var im=images[row[2]];
                if(Path.GetFileName(im[2])!=im[2]||!im[2].EndsWith(".png"))throw new InvalidDataException();
                var bytes=Read(new FileInfo(Path.Combine(dir.FullName,im[2])),2097152);
                int w,h;Frames.CheckPng(bytes,out w,out h);
                if(w>1024||h>1024||w.ToString()!=im[3]||h.ToString()!=im[4])throw new InvalidDataException();
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);owned.Add(tex);
                if(!ImageConversion.LoadImage(tex,bytes,true))throw new InvalidDataException();
                tex.wrapMode=TextureWrapMode.Clamp;
                var pivot=new Vector2(float.Parse(im[5],CultureInfo.InvariantCulture),float.Parse(im[6],CultureInfo.InvariantCulture));
                var sprite=Sprite.Create(tex,new Rect(0,0,w,h),pivot,100,0,SpriteMeshType.FullRect);
                sprite.name=row[2];owned.Add(sprite);
                if(fx){burstFrames.Add(sprite);burstTimes.Add(float.Parse(row[1],CultureInfo.InvariantCulture));}
                else arrowSprites[mode]=sprite;
            }
        }
        public string SourceClip {get{return local.SourceClip;}}
        internal float Displacement(string name,float frame,bool vertical){return local.Displacement(name,frame,vertical);}
        public string SourceFrame {get{return local.SourceFrame;}}
        public Renderer SourceRenderer {get{return local.Renderer;}}
        public void BeforeSound(HeroAudioController ctrl,GlobalEnums.HeroSounds sound){if(hidden)audio.BeforeSound(ctrl,sound);}
        public bool Replaced(object clip){return hidden&&audio.Replaced(clip);}
        public bool RouteStep(AudioSource output){return hidden&&audio.RouteStep(output);}
        public int ActiveLayers {get{return local.ActiveLayers;}}
        public int CueCount(string key){return audio.CueCount(key);}
        Renderer[] bindRenderers;
        HeroController focusOwner;
        readonly Dictionary<Renderer,bool> focusHidden=new Dictionary<Renderer,bool>();
        void FocusVisuals(HeroController hero){
            if(focusOwner!=hero||!hero){
                foreach(var item in focusHidden)if(item.Key)item.Key.forceRenderingOff=item.Value;
                focusHidden.Clear();focusOwner=hero;
                if(!hero)return;
                var ready=hero.transform.Find("Effects/Can Bind Effect");
                if(ready)foreach(var sr in ready.GetComponentsInChildren<Renderer>(true))focusHidden[sr]=sr.forceRenderingOff;
            }
            foreach(var item in focusHidden)if(item.Key)item.Key.forceRenderingOff=true;
        }
        bool[] bindHidden;
        float hideBindUntil=-1;
        public void ReplaceBinding(HeroController h){
            hideBindUntil=Time.time+(Opening?3.65f:1.2f);
            if(bindRenderers!=null)return;
            var effects=h.transform.Find("Bind Effects");if(!effects)return;
            var found=new List<Renderer>();
            foreach(var renderer in effects.GetComponentsInChildren<Renderer>(true)){
                if(Opening||renderer.name=="Bind Silk"||renderer.name=="Heal Anim"||renderer.name=="Dust L"||renderer.name=="Dust R"||renderer.name=="Pt Heal")found.Add(renderer);
            }
            bindRenderers=found.ToArray();bindHidden=new bool[bindRenderers.Length];
            for(int i=0;i<bindRenderers.Length;i++){
                bindHidden[i]=bindRenderers[i].forceRenderingOff;bindRenderers[i].forceRenderingOff=true;
            }
        }
        void RestoreBind(){
            if(bindRenderers==null)return;
            for(int i=0;i<bindRenderers.Length;i++)if(bindRenderers[i])bindRenderers[i].forceRenderingOff=bindHidden[i];
            bindRenderers=null;bindHidden=null;hideBindUntil=-1;
        }
        public bool HasMedicine {get{return sounds.ContainsKey("动作_药烟");}}
        public string SwordEffect {get{return local.SwordEffect;}}
        public bool HealVisible {get{return local.HealVisible;}}
        float healStart=-1;
        bool didSmoke,wasDead;
        int previousHealth=-1;
        public void RecoverInjury(){local.Recover(true);}
        public void StopPreparation(){audio.StopPreparation();}
        void SyncEvents(HeroController h, string special,string category,float progress){
            if(bindRenderers!=null&&Time.time>hideBindUntil)RestoreBind();
            var d=PlayerData.instance;
            var s=h.cState;
            bool healing=special=="治疗"&&!s.dead&&!s.recoiling&&!s.hazardDeath;
            if(healing&&healStart<0){ReplaceBinding(h);healStart=Time.time;didSmoke=false;}
            if(healing&&!didSmoke&&(progress>=0?progress>=.3f:Time.time-healStart>=.25f)){
                didSmoke=true;audio.PlayAction("药烟");
            }
            if(d!=null&&previousHealth>0&&d.health>previousHealth&&!s.dead&&!s.hazardDeath)
                local.Recover(false);
            if(d!=null)previousHealth=d.health;
            if(!healing&&healStart>=0){
                healStart=-1;
            }
            if(!wasDead&&s.dead&&!s.hazardDeath)PlayAction("死亡事件",h);
            wasDead=s.dead;
            if(special=="空中格挡"&&Current!="空中格挡"){audio.PlayAction("空转");audio.PlayAction("空防起手");}
            if(special=="踢化解"&&Current!="踢化解"){audio.PlayAction("空中跳");}

            string nextAction=special??category;
            if(nextAction!=Current){
                if(Current=="爬墙"||Current=="拉弓"||Current=="注气"||Current=="一气送气")audio.StopPreparation();
                if(nextAction=="爬墙")audio.Prepare("攀墙声");
                else if(nextAction=="拉弓")audio.Prepare("拉弓起手");
                else if(nextAction=="注气"||nextAction=="一气送气")audio.Prepare("符咒注气");
            }
        }
        public int PlayedSounds {get{return audio.Played;}}
        public string LastEvent {get;private set;}
        public float AudioPeak {get{return audio.OutputPeak;}}
        public string Current {get;private set;}
        public string Diagnostic {get;private set;}
        public Vector3 BladePoint(Collider2D box){return local.BladePoint(box);}
        public void PowerBlade(bool paid){local.PoweredBlade=paid;}
        public bool Confiscated {set{local.Confiscated=value;}}
        public IList<Collider2D> ActionTargets(int combo){return local.HitTargets(combo);}
        public bool IsReplaced {get{return hidden;}}
        HeroController hero;
        Vector3 previousPosition;float previousMotionTime;
        bool motionReady,lastGround;
        float landedAt=-1,runAt=-1,brakeAt=-1;
        bool running;
        string Locomotion(HeroController h,string category){
            var s=h.cState;
            bool ground=s.onGround;
            if(!ground){
                if(s.wallScrambling&&category!="攀越"&&category!="攀墙起势")category="爬墙";
                else if(s.wallClinging&&!s.wallJumping)category="紧贴墙面";
                else if(s.wallSliding&&!s.wallJumping&&!ActorMotion.WallPose(category)&&category!="贴墙出剑")category="滑墙";
                else if(s.inUpdraft&&(s.umbrellaFloating||s.floating||category=="乘风升空"))category="乘风升空";
                else if((s.umbrellaFloating||s.floating)&&category!="展斗篷"&&category!="收斗篷")category="斗篷滑翔";
            }
            float now=Time.time;
            if(motionReady&&!lastGround&&ground)landedAt=now;
            // A stale Dash clip may outlive the physics dash and replay the roll.
            if(ground&&!s.dashing&&!s.airDashing&&!s.backDashing&&!s.shadowDashing&&
               (category=="冲刺"||category=="后撤"||category=="空中冲刺"))category="冲刺收势";
            float dt=now-previousMotionTime,dx=Mathf.Abs(h.transform.position.x-previousPosition.x);
            bool sliding=motionReady&&dt>0&&dt<.1f&&dx<1.5f&&dx>.65f*dt;
            previousPosition=h.transform.position;previousMotionTime=now;
            bool moving=ground&&(sliding||Mathf.Abs(h.VelocityCurrent.x)>.4f||Mathf.Abs(h.GetComponent<Rigidbody2D>().linearVelocity.x)>.4f);
            // Host Idle To Run can lag velocity or restart on a reversal.
            if(moving&&!running)runAt=now;
            if(!moving&&running&&ground)brakeAt=now;
            if(!ground)brakeAt=-1;
            running=moving;lastGround=ground;motionReady=true;
            if(!s.onGround&&!s.wallSliding&&!s.wallClinging&&!s.wallScrambling&&!s.airDashing&&!s.isHarpoonDashing&&
                !s.floating&&!s.umbrellaFloating&&
                (s.isSprinting||category=="冲刺收势"||category=="疾跑"||category=="冲刺"&&s.jumping))
                return h.VelocityCurrent.y>.5f?"起跳":"下落";
            switch(category){
                case "冲刺收势":case "奔跑":case "起跑":case "停步":case "转身":case "落地":case "待机":case "起跳":case "下落":case "行走":case "疾跑":
                    if(!ground&&!s.wallSliding&&!s.wallClinging&&!s.dashing)
                        return s.jumping||s.wallJumping||h.VelocityCurrent.y>0?"起跳":"下落";
                    if(ground){
                        if(moving){
                            if(category=="冲刺收势")return "奔跑";
                            if(category=="行走"||category=="疾跑")return category;
                            return now-runAt<.125f?"起跑":"奔跑";
                        }
                        if(now-landedAt<1f/6)return "落地";
                        if(category=="转身")return category;
                        return now-brakeAt<1f/6?"停步":"待机";
                    }
                    break;
            }
            return category;
        }
        Renderer basis;
        Renderer[] hostRenderers;
        bool[] hostRenderingOff;
        ShadowCastingMode[] hostShadows;
        SpriteRenderer body;
        tk2dSpriteAnimator animator;
        bool hidden;
        int pixels;
        string lastClip;
        int lastFrame;
        public string Status {get{return (clips.Count+rig.Count+local.Count)+" 段动作，"+icons.Count+" 枚图标，"+sounds.Count+" 个音效";}}
        public void PlayAction(string name,HeroController h){
            if(String.IsNullOrEmpty(name)||!h)return;
            FocusVisuals(h);audio.Attach(h,sounds);
            if(name.StartsWith("引爆",StringComparison.Ordinal)&&name.Length>2){
                if(audio.PlayAction(name)){LastEvent="引爆";return;}
                name="引爆";
            }
            if(audio.PlayAction(name)){LastEvent=name;return;}
            if((name=="无量成功"||name=="空中化解"||name=="弹道格挡")&&audio.PlayAction("精准格挡")){
                LastEvent="精准格挡";return;
            }
            AudioClip clip;
            if(!sounds.TryGetValue("动作_"+name,out clip)&&!sounds.TryGetValue("音源_"+name,out clip))return;
            audio.Play(clip);LastEvent=name;
        }
        static byte[] Read(FileInfo f,long max) {
            if(f.Length>max || (f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            return File.ReadAllBytes(f.FullName);
        }
        public void ReadFolder(string path,System.Action<string> warn) {
            if(String.IsNullOrEmpty(path)||!Directory.Exists(path))return;
            var root=new DirectoryInfo(path);
            if((root.Attributes&FileAttributes.ReparsePoint)!=0)return;
            local.Load(path);
            try{BindArrows(path);ReadTracks();}catch(Exception e){warn("弓箭图像未完整加载 "+e.Message);}
            try{rig.Load(Path.Combine(path,"角色.bundle"),sounds);}catch(Exception e){warn("角色显示载入失败 "+e.Message);}
            int count=0;
            foreach(var file in root.EnumerateFiles()){
                if(!file.Extension.Equals(".wav",StringComparison.OrdinalIgnoreCase)&&!file.Name.StartsWith("图标_")&&Path.GetFileNameWithoutExtension(file.Name).Split('@').Length!=3)continue;
                if(++count>400)break;
                try {
                    string stem=Path.GetFileNameWithoutExtension(file.Name);
                    if(file.Extension.Equals(".wav",StringComparison.OrdinalIgnoreCase) && sounds.Count<512){
                        int ch,hz;
                        var samples=Frames.Pcm(Read(file,4194304),out ch,out hz);
                        var sound=AudioClip.Create(stem,samples.Length/ch,ch,hz,false);
                        owned.Add(sound);
                        if(sound.SetData(HeroPeakLimiter.Prepare(samples,ch),0))sounds[stem]=sound;
                        continue;
                    }
                    if(!file.Extension.Equals(".png",StringComparison.OrdinalIgnoreCase))continue;
                    bool icon=stem.StartsWith("图标_");
                    var parts=stem.Split('@');
                    if(!icon && parts.Length!=3)continue;
                    int n=icon?1:int.Parse(parts[1],CultureInfo.InvariantCulture);
                    int ppu=icon?100:int.Parse(parts[2],CultureInfo.InvariantCulture);
                    int w,h;byte[] bytes=Read(file,16777216);
                    Frames.CheckPng(bytes,out w,out h);
                    if(n<1 || n>128 || ppu<1 || ppu>4096 || w%n!=0 || pixels+w*h>33554432)throw new InvalidDataException();
                    pixels+=w*h;
                    var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    owned.Add(image);
                    if(!ImageConversion.LoadImage(image,bytes,true))throw new InvalidDataException();
                    image.wrapMode=TextureWrapMode.Clamp;
                    image.filterMode=FilterMode.Bilinear;
                    var sprites=new Sprite[n];
                    for(int i=0;i<n;i++){
                        sprites[i]=Sprite.Create(image,new Rect(i*(w/n),0,w/n,h),new Vector2(.5f,icon?.5f:0f),ppu,0,SpriteMeshType.FullRect);
                        owned.Add(sprites[i]);
                    }
                    if(icon)icons[stem.Substring(3)]=sprites[0];
                    else clips[parts[0]]=sprites;
                }catch(Exception){warn("忽略无法识别的本地素材 "+file.Name);}
            }
            var bank=new DirectoryInfo(Path.Combine(path,"原作声音映射","事件音频"));
            if(bank.Exists&&(bank.Attributes&FileAttributes.ReparsePoint)==0&&(bank.Parent.Attributes&FileAttributes.ReparsePoint)==0){
                var routes=new Dictionary<string,string>{
                    {"VO_YiAdult_Emotion_DisdainHurt_v1","负伤短声#1"},{"VO_YiAdult_Emotion_DisdainHurt_v2","负伤短声#2"},
                    {"VO_YiAdult_Emotion_DisdainHurt_v3","负伤短声#3"},{"VO_YiAdult_Emotion_DisdainHurt_v4","负伤短声#4"},
                    {"VO_YiAdult_Emotion_Struggle_v1","坠地喘息"},{"VO_YiAdult_Emotion_Struggle_v2","虚弱语音"},{"VO_YiAdult_Emotion_Struggle_v3","虚弱语音"},
                    {"CharSFX_ChargeParry_Success","无量成功"},{"CharSFX_ChargeParry_Cancel","无量取消"},
                    {"Player_SFX_PerfectReflect_Bullet","弹道格挡"},
                    {"Player_SFX_Jump_Air","空中跳"},{"Player_SFX_Reflect_Air","空防起手"},{"Player_SFX_PerfectReflect","空中化解"},
                    {"EnemySFX_Hurt_NormalHit","剑击命中"},{"EnemySFX_Hurt_FullHit","末段命中"},
                    {"EnemySFX_Hurt_ChargeHit","蓄斩命中"},{"CharSFX_FooCharge_Hint","注气提示"},
                    {"EnemySFX_Hurt_Bow_Penetrate","穿云命中"},{"EnemySFX_Hurt_Bow_Tracking","追踪命中"}
                };
                foreach(var file in bank.EnumerateFiles("*.wav")){
                    string stem=Path.GetFileNameWithoutExtension(file.Name),action;
                    int split=stem.LastIndexOf("__v",StringComparison.Ordinal);
                    if(split<0||!routes.TryGetValue(stem.Substring(0,split),out action)||sounds.Count>=512)continue;
                    try{
                        int ch,hz;
                        var samples=Frames.Pcm(Read(file,4194304),out ch,out hz);
                        var clip=AudioClip.Create(stem,samples.Length/ch,ch,hz,false);
                        owned.Add(clip);
                        if(clip.SetData(HeroPeakLimiter.Prepare(samples,ch),0)){
                            string suffix="#"+((action=="虚弱语音"||action=="坠地喘息")?stem.Substring(split-1,1):"")+stem.Substring(split+3);
                            sounds["动作_"+action+(action.IndexOf('#')<0?suffix:"")]=clip;
                            // The supplied 151.27s contact shares the enemy impact layers.
                            // Keep a separate cue for attachment, without allocating another clip.
                            
                            if(action=="剑击命中")sounds["动作_贴符命中"+suffix]=clip;
                        }
                    }catch(Exception e){warn("事件声音不可用 "+stem+" "+e.Message);}
                }
            }
            try{ConnectEvents(path,warn);}catch(Exception e){warn("声音映射不可用 "+e.Message);}
            BuildBreathing();
            audio.Index(sounds);
            local.Voices=audio;
        }
        void BuildBreathing(){
            // The host's continuous weak track has rests between breaths.
            // Space out three locally decoded takes instead of looping one
            // short grunt every second. No work runs on the mixer thread.
            var parts=new List<AudioClip>();
            foreach(var item in sounds)if(item.Value&&(item.Key.StartsWith("动作_虚弱语音#",StringComparison.Ordinal)||
                item.Key.StartsWith("动作_坠地喘息#",StringComparison.Ordinal)))parts.Add(item.Value);
            if(parts.Count==0)return;
            int hz=parts[0].frequency,ch=parts[0].channels;
            int frames=Mathf.RoundToInt(13.32f*hz);
            var pcm=new float[frames*ch];
            int i=0;
            foreach(float t in new[]{.08f,2.4f,5.15f,8.6f,10.64f}){
                AudioClip c=parts[i++%parts.Count];int pos=Mathf.RoundToInt(t*hz)*ch;
                if(c.channels!=ch||c.frequency!=hz||c.samples>hz*2||c.samples*ch>pcm.Length-pos)continue;
                var clip=new float[c.samples*ch];
                if(!c.GetData(clip,0))continue;
                for(int b=0;b<clip.Length;b++)pcm[pos+b]=clip[b]*.77f;
            }
            var loop=AudioClip.Create("Yi - weak breathing",frames,ch,hz,false);
            owned.Add(loop);
            if(loop.SetData(pcm,0))sounds["动作_虚弱喘息循环"]=loop;
        }
        // Play the local event scores through the installed decoder. No audio files are written.
        void ConnectEvents(string path,Action<string> warn){
            var tool=Environment.GetEnvironmentVariable("NW_AUDIO_PLAYER");
            if(String.IsNullOrEmpty(tool)||!File.Exists(tool))return;
            using(var hash=System.Security.Cryptography.SHA256.Create())
            using(var stream=File.OpenRead(tool)){
                if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","")!="10FB0691538D3133F0115A071F89775FC99F32210B7E5991CFC3C2869247E4B2")
                    throw new InvalidDataException("播放器版本不符");
            }
            var dir=Path.Combine(path,"原作声音映射","事件谱");
            var routes=new Dictionary<string,string>{
                {"应答#1","VO_YiAdult_Emotion_Affirmation_v1"},{"应答#2","VO_YiAdult_Emotion_Affirmation_v2"},
                {"发力#1","VO_YiAdult_Emotion_Anger_v1"},{"发力#2","VO_YiAdult_Emotion_Anger_v2"},
                {"用力#1","VO_YiAdult_Emotion_Disdain_v1"},{"用力#2","VO_YiAdult_Emotion_Disdain_v3"},
                {"呼唤#1","VO_YiAdult_Emotion_Summoning_v1"},{"呼唤#2","VO_YiAdult_Emotion_Summoning_v3"},
                {"轻唤","VO_YiAdult_Emotion_Summoning_v2"},{"挑战","VO_YiAdult_Emotion_Anger_v4"},
                {"苏醒声","VO_YiAdult_Emotion_Muted_v1"},{"惊醒声","VO_YiAdult_Emotion_Bewilderment_v1"},
                {"吸收发力","VO_YiAdult_Emotion_Struggle_v1"},{"蓄势声","VO_YiAdult_Emotion_Muted_v3"},
                {"疑问#1","VO_YiAdult_Emotion_Bafflement_v1"},{"思索#1","VO_YiAdult_Emotion_Think_v1"},
                {"叹息#1","VO_YiAdult_Emotion_Sigh_v1"},
                {"拉弓起手","CharSFX_Bow_Preattack"},{"穿云发射","CharSFX_Bow_Shoot_Penetrate"},
                {"爆破发射","CharSFX_Bow_Shoot_Explode"},{"追踪发射","CharSFX_Bow_TrackingBow {r}"},
                {"爆破命中","CharSFX_Bow_Explode"},{"药烟","Player_SFX_Smoke {r}"},
                {"剑蓄力","CharSFX_JianAttack_Charging"},{"剑蓄满","CharSFX_JianAttack_ChargeFull"},
                {"蓄力斩","CharSFX_JianAttack_Attack {r}"},{"符咒注气","Player_SFX_FooCharge {r}"},
                {"死亡事件","Player_SFX_Death {r}"},{"复生事件","CharSFX_Lotus_Revive"},
                {"钩索起手","Player_SFX_HookFly {r}"},{"速落","Player_SFX_DownDash"},
                {"贴符起手","Player_SFX_HeavyAttack_Foo"},{"太极命中","CharSFX_WeaknessAttack {r}"},{"空转","CharSFX_AerialSpin {r}"},{"攀墙声","Player_SFX_WallClimb"},
                {"收魂","CharSFX_RetrieveXP"},{"空中跳","Player_SFX_Jump_Air {r}"},{"踢颅击","CharSFX_DownAttack {r}"},{"上斩","Player_SFX_Sword_Swing {r}"}
            };
            for(int level=1;level<=5;level++)routes.Add("引爆"+level,"Player_SFX_FooExplode_Lv"+level+" {r}");
            foreach(var pair in routes){
                int takes=pair.Key=="踢颅击"||pair.Key=="太极命中"||pair.Key=="空转"?4:1;
                for(int take=0;take<takes;take++){
                var score=Path.Combine(dir,pair.Value+".txtp");
                if(!File.Exists(score))continue;
                try{
                    var start=new System.Diagnostics.ProcessStartInfo(tool,"-i -p \""+score+"\"");
                    start.WorkingDirectory=Path.GetDirectoryName(tool);
                    start.CreateNoWindow=true;start.UseShellExecute=false;start.RedirectStandardOutput=true;
                    using(var proc=System.Diagnostics.Process.Start(start))
                    using(var output=new MemoryStream()){
                        var bytes=new byte[32768];
                        var input=proc.StandardOutput.BaseStream;
                        int count;
                        while((count=input.Read(bytes,0,bytes.Length))>0){
                            if(output.Length+count>4194304){proc.Kill();throw new InvalidDataException();}
                            output.Write(bytes,0,count);
                        }
                        if(!proc.WaitForExit(2500)){proc.Kill();throw new TimeoutException();}
                        if(proc.ExitCode!=0)throw new InvalidDataException();
                        int ch,hz;
                        var pcm=Frames.Pcm(output.ToArray(),out ch,out hz);
                        var sound=AudioClip.Create(pair.Value,pcm.Length/ch,ch,hz,false);
                        owned.Add(sound);
                        // DownAttack banks attenuate their layered samples. Lift quiet takes only.
                        if(pair.Key=="踢颅击"){
                            float peak=0;
                            foreach(float sample in pcm)peak=Mathf.Max(peak,Mathf.Abs(sample));
                            float lift=Mathf.Clamp(.33f/Mathf.Max(peak,.001f),1f,3f);
                            for(int i=0;i<pcm.Length;i++)pcm[i]*=lift;
                        }
                        if(sound.SetData(HeroPeakLimiter.Prepare(pcm,ch),0)){
                            sounds["动作_"+pair.Key+(takes==1?"":"#"+(take+1))]=sound;
                            if(pair.Key=="空中跳"){sounds["音源_空中跳"]=sound;sounds["动作_二段跳"]=sound;}
                        }
                    }
                }catch(Exception e){warn("声音事件未接入 "+pair.Key+" "+e.Message);}
                }
            }
        }
        public Sprite Icon(string name){
            Sprite icon;
            return name!=null && icons.TryGetValue(name,out icon)?icon:null;
        }
        readonly Dictionary<Renderer,bool> deathHidden=new Dictionary<Renderer,bool>();
        HeroDeathSequence deathFx;
        float deathAt=-1;
        Vector3 lastFeet;
        bool revivePending;
        void RestoreDeath(){
            foreach(var pair in deathHidden)if(pair.Key)pair.Key.forceRenderingOff=pair.Value;
            deathHidden.Clear();deathFx=null;deathAt=-1;
        }
        void DeathPose(HeroController h){
            if(deathAt<0){
                deathAt=Time.unscaledTime;revivePending=true;
                if(!wasDead)PlayAction("死亡事件",h);
                wasDead=true;
                UpdateBursts(true);local.ShowNocked(null);
            }
            if(!deathFx)deathFx=Object.FindFirstObjectByType<HeroDeathSequence>();
            if(deathFx&&deathHidden.Count==0){
                foreach(var rr in deathFx.GetComponentsInChildren<Renderer>(true)){
                    if(rr.name=="Black Wipe")continue;
                    deathHidden.Add(rr,rr.forceRenderingOff);
                }
            }
            foreach(var entry in deathHidden)if(entry.Key)entry.Key.forceRenderingOff=true;
            if(!basis)return;
            if(!hidden){hostRenderingOff[0]=basis.forceRenderingOff;hidden=true;}
            basis.forceRenderingOff=true;
            float age=Time.unscaledTime-deathAt;
            if(age>1.84f){local.Hide();return;}
            Current="死亡";
            local.Show(h,"死亡","死亡","Die",age/1.833333f,false,basis,lastFeet);
        }
        // Read the same usage flag the host toggles in TickSilkEat. Ordinary
        // silk spending, taking a hit or swimming must never fake a drain tick.
        static readonly System.Reflection.FieldInfo usageField=AccessTools.Field(typeof(SilkSpool),"usingSilk");
        SilkSpool statusSpool;
        List<SilkSpool.SilkUsingFlags> silkUsage;
        int feedingSilk=-1;
        float fedAt=-1;
        bool Feeding(int silk){
            var spool=SilkSpool.Instance;
            if(!spool||usageField==null){feedingSilk=-1;fedAt=-1;return false;}
            if(statusSpool!=spool||silkUsage==null){
                statusSpool=spool;
                silkUsage=usageField.GetValue(spool) as List<SilkSpool.SilkUsingFlags>;
            }
            bool eating=silkUsage!=null&&silkUsage.Contains(SilkSpool.SilkUsingFlags.Maggot);
            // The flag spans the whole (long) drain. Flinch only on its final
            // payment, not for seven seconds and not on cancelled drains.
            if(!eating&&feedingSilk>silk)fedAt=Time.time;
            feedingSilk=eating?silk:-1;
            return fedAt>=0&&Time.time-fedAt<.23f;
        }
        int cellScene=-1;
        tk2dSpriteAnimator cellActor;
        MeshRenderer cellMesh;
        PlayMakerFSM cellSequence;
        AudioSource cellVoice;
        bool cellHidden,previousCellHidden,previousCellMute;
        void UncoverCell(){
            if(!cellHidden)return;
            local.LeaveCage();
            if(cellMesh)cellMesh.forceRenderingOff=previousCellHidden;
            if(cellVoice)cellVoice.mute=previousCellMute;
            cellHidden=false;
        }
        void ForgetCell(){
            UncoverCell();
            cellActor=null;cellMesh=null;cellVoice=null;cellSequence=null;cellScene=-1;
        }
        // The Slab sequence hides the player mesh and animates a separate
        // child of a swinging rigidbody. Only substitute that child's visuals.
        bool PresentCell(HeroController h,bool bare,out string exitPose){
            exitPose=null;
            if(!bare||Opening||h.cState.dead||h.cState.hazardDeath){
                if(cellScene!=-1)ForgetCell();return false;
            }
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.handle!=cellScene){
                ForgetCell();
                if(!scene.isLoaded)return false;
                cellScene=scene.handle;
                if(scene.name!="Slab_03")return false;
                foreach(var door in scene.GetRootGameObjects()){
                    if(door.name!="door_slabCaged")continue;
                    var node=door.transform.Find("cage parent/cage/Hornet");if(!node)break;
                    cellActor=node.GetComponent<tk2dSpriteAnimator>();cellMesh=node.GetComponent<MeshRenderer>();
                    cellSequence=FSMUtility.LocateFSM(door,"Teleport Arrive");
                    var loop=node.Find("Weak Loop");if(loop)cellVoice=loop.GetComponent<AudioSource>();
                    break;
                }
            }
            if(!cellSequence||!cellSequence.isActiveAndEnabled||cellSequence.Fsm.ActiveState==null){UncoverCell();return false;}
            string state=cellSequence.ActiveStateName;
            switch(state){
                case "Hero Fling Out":case "Fling Anim 1":case "Fling Anim Loop":exitPose="破笼翻落";break;
                case "Land":exitPose="破笼倒地";break;
                case "Slab Title":case "Music":exitPose="破笼伏地";break;
                case "Get Up":exitPose="破笼起身";break;
            }
            if(exitPose!=null||!cellActor||!cellMesh||!cellMesh.enabled||!cellMesh.gameObject.activeInHierarchy||
                cellActor.CurrentClip==null||state=="Inert"||state=="Broken"||state=="Regain Control"){
                UncoverCell();return false;
            }
            var clip=cellActor.CurrentClip;
            string pose=ActorMotion.Cage(clip.name);
            if(pose==null||(!cellHidden&&cellMesh.forceRenderingOff)){UncoverCell();return false;}
            float ratio=ActorMotion.Ratio(cellActor.CurrentFrame,clip.frames.Length);
            if(!local.ShowInCage(h,basis,cellMesh,pose,clip.name,ratio)){UncoverCell();return false;}
            if(!cellHidden){
                previousCellHidden=cellMesh.forceRenderingOff;
                if(cellVoice){
                    previousCellMute=cellVoice.mute;
                    if(ActorAudio.Weak(cellVoice.clip)&&!local.SwapClip(cellVoice,cellVoice.clip))cellVoice.mute=true;
                }
                cellHidden=true;
            }
            cellMesh.forceRenderingOff=true;
            Current=pose;Diagnostic="牢笼 "+clip.name+" "+local.SourceClip;
            return true;
        }
        public void Restore(){
            ForgetCell();statusSpool=null;silkUsage=null;feedingSilk=-1;fedAt=-1;
            RestoreDeath();
            FocusVisuals(null);RestoreBind();UpdateBursts(true);audio.Restore();Current=null;healStart=-1;previousHealth=-1;lastClip=null;superReleased=false;
            RestoreVisual();
        }
        void RestoreVisual(){
            local.Hide();
            rig.Hide();
            if(hidden&&hostRenderers!=null)for(int i=0;i<hostRenderers.Length;i++)if(hostRenderers[i]){hostRenderers[i].forceRenderingOff=hostRenderingOff[i];hostRenderers[i].shadowCastingMode=hostShadows[i];}
            hidden=false;motionReady=running=false;landedAt=runAt=brakeAt=-1;
            if(body)body.enabled=false;
        }
        public void Detach(){
            local.FreeCast();
            Restore();rig.Detach();local.Detach();if(body)Object.Destroy(body.gameObject);
            body=null;basis=null;hero=null;animator=null;lastClip=null;hostRenderers=null;hostRenderingOff=null;hostShadows=null;
        }
        public void Dispose(){
            Detach();audio.Dispose();rig.Dispose();local.Dispose();
            foreach(var o in owned)if(o)Object.Destroy(o);
            burstFrames.Clear();burstTimes.Clear();owned.Clear();clips.Clear();icons.Clear();sounds.Clear();Array.Clear(arrowSprites,0,3);
        }
        bool Exists(string key){return key!=null&&(rig.Has(key)||clips.ContainsKey(key));}
        internal void Lesson(HeroController h,Vector3 pos,string motion,float phase,bool faceRight){
            var renderer=h.GetComponent<MeshRenderer>();if(!renderer)return;
            if(hero==h&&hostRenderers!=null)foreach(var r in hostRenderers)if(r)r.forceRenderingOff=true;
            hidden=true;
            if(local.Show(h,motion,motion,"Idle",phase,false,renderer,pos,faceRight))local.GroundLesson(pos.y);
        }
        public void HideActor(){UncoverCell();local.Hide();if(body)body.enabled=false;}
        internal bool Opening;
        internal float Drop;
        static readonly System.Reflection.FieldInfo swimControl=AccessTools.Field(typeof(HeroController),"waterCtrl");
        internal static string WaterPose(HeroController h){
            if(h.cState.dead||h.cState.hazardDeath||h.cState.recoiling||h.cState.isCaptured)return null;
            var water=swimControl==null?null:swimControl.GetValue(h) as HeroWaterController;
            if(!water||!water.IsInWater||(!h.cState.swimming&&water.CurrentState==HeroWaterController.States.Inactive))return null;
            switch(water.CurrentState){
                case HeroWaterController.States.Entered:return "入水";
                case HeroWaterController.States.SprintLeft:case HeroWaterController.States.SprintRight:return "疾泳";
                case HeroWaterController.States.SwimLeft:case HeroWaterController.States.SwimRight:return "游水";
                default:return "浮水";
            }
        }
        public void Show(HeroController h,string special,float progress){
            string openingMotion=special;
            if(h&&h==hero&&h.cState!=null&&h.cState.dead&&!h.cState.hazardDeath){DeathPose(h);return;}
            if(deathAt>=0)RestoreDeath();
            if(!h || !h.isActiveAndEnabled || h.cState==null){
                Diagnostic="角色未就绪";
                HideActor();return;
            }
            if(h!=hero){
                Detach();hero=h;
                basis=h.GetComponent<MeshRenderer>();
                animator=h.GetComponent<tk2dSpriteAnimator>();
                // Preserve world interactions and independent spell, dialogue and traversal effects.
                hostRenderers=h.GetComponents<Renderer>();
                hostRenderingOff=new bool[hostRenderers.Length];
                hostShadows=new ShadowCastingMode[hostRenderers.Length];
                for(int i=0;i<hostRenderers.Length;i++){hostRenderingOff[i]=hostRenderers[i].forceRenderingOff;hostShadows[i]=hostRenderers[i].shadowCastingMode;}
            }
            var pd=PlayerData.instance;
            bool bare=pd!=null&&pd.CurrentCrestID=="Cloakless";
            string exitPose;
            if(PresentCell(h,bare,out exitPose))return;
            if(!basis || !basis.enabled || (!hidden && basis.forceRenderingOff) || !animator || animator.CurrentClip==null){
                Diagnostic="原角色渲染入口未就绪 Mesh="+(basis?basis.enabled.ToString():"null")+" hidden="+hidden+" hostClip="+(animator&&animator.CurrentClip!=null);
                HideActor();return;
            }
            if(!hidden)for(int i=0;i<hostRenderers.Length;i++)if(hostRenderers[i]){
                hostRenderingOff[i]=hostRenderers[i].forceRenderingOff;hostShadows[i]=hostRenderers[i].shadowCastingMode;
            }
            var clip=animator.CurrentClip;
            var current=animator.CurrentFrame;
            string hostName=clip.name??"",firstSprite=null;
            if(hostName.Length==0&&clip.frames!=null&&clip.frames.Length>0){
                var f=clip.frames[0];
                var sprites=f!=null&&f.spriteCollection?f.spriteCollection.spriteDefinitions:null;
                if(sprites!=null&&(uint)f.spriteId<(uint)sprites.Length&&sprites[f.spriteId]!=null)firstSprite=sprites[f.spriteId].name;
            }
            string category=Locomotion(h,ActorMotion.FromClip(hostName,firstSprite,h.VelocityCurrent.y>0,h.cState.airDashing));
            // Throw Wait can reuse the charge artwork. A new charge begins with
            // Antic, never in the middle of the same needle's flight.
            if(!hostName.StartsWith("Super Jump",StringComparison.Ordinal)||hostName=="Super Jump Antic"||category=="上冲收势")superReleased=false;
            else if(category=="上冲起跃"||category=="上冲飞升")superReleased=true;
            else if(superReleased&&category=="上冲蓄势")category="上冲起跃";
            if(h.cState.recoiling||h.cState.dead||h.cState.hazardDeath||h.cState.isCaptured)special=null;
            bool dialogue=NativeHud.DialogueActive();
            if(dialogue){special=null;category=ActorMotion.Dialogue(category);}
            else if(h.cState.isCaptured)category="被抓";
            else if(h.cState.dead||h.cState.hazardDeath)category="死亡";
            else if(h.cState.recoiling)category="受击";
            if((h.controlReqlinquished&&!h.cState.swimming)||h.cState.isInCutsceneMovement||h.cState.needolinPlayingMemory)special=null;
            if(h.cState.needolinPlayingMemory)category="下弦织忆";
            if(!Opening&&ActorMotion.Teaching(hostName)&&!h.cState.hazardDeath&&!h.cState.dead&&!h.cState.recoiling&&!h.cState.isCaptured){
                special=null;category=hostName=="Weaver Pray End"?"收元":"抱元守一";
            }
            if(Opening)category=special=openingMotion;
            else if(hostName=="Weak Walk"||hostName=="Weak Walk Faster"){
                special=null;category=Mathf.Abs(h.VelocityCurrent.x)>.15f?"虚弱行走":"虚弱待机";
            }
            string waterPose=Opening?null:WaterPose(h);
            if(waterPose!=null&&special==null&&category!="水中受力")category=waterPose;
            bool maggot=h.cState.isMaggoted;
            bool feeding=maggot&&!h.cState.swimming&&pd!=null&&Feeding(pd.silk);
            if(!maggot||h.cState.swimming||h.cState.transitioning){feedingSilk=-1;fedAt=-1;feeding=false;}
            if(!Opening&&pd!=null&&!h.cState.dead&&!h.cState.hazardDeath&&!h.cState.recoiling&&
                !h.cState.needolinPlayingMemory&&waterPose==null){
                string cage=exitPose??ActorMotion.Cage(hostName);
                if(cage!=null){
                    special=null;category=cage;
                }else if((special=="冲刺"||special=="空中冲刺")&&(pd.IsAnyCursed||maggot||bare)){
                    special=special=="冲刺"?"虚弱翻滚":"虚弱空翻";
                }else if(!h.cState.isCaptured&&special==null&&!ActorMotion.Teaching(hostName)){
                    category=ActorMotion.Affliction(hostName,category,pd.IsAnyCursed,maggot,bare,
                        !dialogue&&feeding,h.cState.onGround);
                }
            }
            FocusVisuals(h);audio.Attach(h,sounds);
            SyncEvents(h,special,category,progress);
            if(healStart>=0&&progress<0)progress=Mathf.Clamp01((Time.time-healStart)/.83333f);
            Current=special??category??hostName;
            bool restart=lastClip!=hostName||current<lastFrame;
            if(special!=null)restart=false;
            float phase=Opening?progress:special!=null&&progress>=0?progress:ActorMotion.Ratio(current,clip.frames.Length);
            audio.Update(special,hostName,category,phase,restart);
            lastClip=hostName;lastFrame=current;
            string key=Exists(special)?special:Exists(hostName)?hostName:category;
            var box=h.GetComponent<Collider2D>();
            var foot=h.transform.position;
            if(box&&box.enabled)foot.y=box.bounds.min.y;
            if(waterPose!=null&&box&&box.enabled)foot.y=h.transform.position.y-.78f;
            if(Opening)foot.y+=Drop;
            lastFeet=foot;
            if(revivePending&&!h.cState.dead&&h.isActiveAndEnabled){
                revivePending=false;PlayAction("复生事件",h);
            }
            if(special!="连击3")local.PoweredThird=false;
            bool shown=local.Show(h,special,category,hostName,phase,restart,basis,foot);
            if(shown)local.ShowCorpse(basis);
            local.ShowNocked(shown&&special=="拉弓"?Arrow(DrawMode):null);
            UpdateBursts(false);
            if(shown){
                Diagnostic="原作层级显示 "+local.SourceClip;
                if(body)body.enabled=false;
                for(int i=0;i<hostRenderers.Length;i++)if(hostRenderers[i]){hostRenderers[i].forceRenderingOff=true;hostRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
                hidden=true;return;
            }
            Diagnostic="原作层级未返回显示 catalog="+local.Count+" key="+(special??category??hostName);
            if(!Exists(key)){RestoreVisual();return;}
            if(rig.Show(key,phase,foot,h.cState.facingRight,basis)){
                if(body)body.enabled=false;
                for(int i=0;i<hostRenderers.Length;i++)if(hostRenderers[i]){hostRenderers[i].forceRenderingOff=true;hostRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
                hidden=true;return;
            }
            Sprite[] sequence;
            if(!clips.TryGetValue(key,out sequence)){RestoreVisual();return;}
            if(!body){
                var go=new GameObject("本地动作");
                go.layer=h.gameObject.layer;
                body=go.AddComponent<SpriteRenderer>();body.enabled=false;
            }
            body.sprite=sequence[Mathf.RoundToInt(Mathf.Clamp01(phase)*(sequence.Length-1))];
            body.sortingLayerID=basis.sortingLayerID;body.sortingOrder=basis.sortingOrder;
            body.flipX=!h.cState.facingRight;
            body.gameObject.layer=basis.gameObject.layer;
            body.transform.position=foot;
            body.enabled=true;
            for(int i=0;i<hostRenderers.Length;i++)if(hostRenderers[i]){hostRenderers[i].forceRenderingOff=true;hostRenderers[i].shadowCastingMode=ShadowCastingMode.Off;}
            hidden=true;
        }
    }
}



