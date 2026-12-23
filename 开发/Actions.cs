using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using GlobalEnums;

namespace NineWeave {
    // The test build replaces only these three reads in its own process.
    public static class Keys {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Down(KeyCode key){return Input.GetKeyDown(key);}
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Held(KeyCode key){return Input.GetKey(key);}
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Focused(){return Application.isFocused;}
    }
    internal sealed class Actions {
        public Action<HeroController> Wave;
        public Action<bool> PowerBlade;
        public Action<string,HeroController> Sound;
        public Func<Collider2D,Vector3> BladePoint;
        public Action<Vector3,string> HitFlash;
        public Func<int,IList<Collider2D>> HitTargets;
        public bool InvokingHostAttack {get{return false;}}
        HeroController hero;
        int serial,amount;
        bool lunged,dodgeSlash;
        float bladeDirection;
        public void JumpStarted(){dodgeSlash=false;}
        public bool Rooted(long now,bool checkingJump=false){
            return now<poseEnd&&(pose=="蓄力放箭"||pose=="放箭"||pose=="爆破放箭"||
                (attackActive&&(serial==0||(dodgeSlash&&!checkingJump))));
        }
        float slideSpeed,slideDone;
        public void DodgeSlash(float speed){
            dodgeSlash=true;slideDone=0;
            slideSpeed=Mathf.Clamp(Mathf.Abs(speed),6f,12f);
        }
        void AdvanceSlide(HeroController h,long now){
            // Integrate the deceleration once even when host Move resets velocity in FixedUpdate.
            float t=Mathf.Clamp01((now-poseStart)/230f);
            float distance=slideSpeed*.23f*t*(1-.5f*t);
            if(distance<=slideDone)return;
            AdvanceBlade(h,distance-slideDone);
            slideDone=distance;
        }
        Rigidbody2D hover;
        bool ownsY;
        public void KeepHeight(HeroController h,long now){
            if(!hover||hover.gameObject!=h.gameObject)return;
            if(now>=(finisher=="蓄力斩"?finisherEnd:deadline)){EndHover();return;}
            if((hover.constraints&RigidbodyConstraints2D.FreezePositionY)==0){
                ownsY=true;hover.constraints|=RigidbodyConstraints2D.FreezePositionY;
            }
            hover.linearVelocity=new Vector2(hover.linearVelocity.x,0);
        }
        void EndHover(){
            if(hover&&ownsY)hover.constraints&=~RigidbodyConstraints2D.FreezePositionY;
            hover=null;ownsY=false;
        }
        void Lunge(HeroController h){
            if(lunged||serial!=0)return;
            lunged=true;
            var box=h.GetComponent<Collider2D>();var body=h.GetComponent<Rigidbody2D>();
            if(!box||!body)return;
            var size=(Vector2)box.bounds.size;
            AdvanceBlade(h,(hover?54:50)*size.y*1.08f/312f);
        }
        void AdvanceBlade(HeroController h,float step){
            var box=h.GetComponent<Collider2D>();var body=h.GetComponent<Rigidbody2D>();
            if(!box||!body||(body.constraints&RigidbodyConstraints2D.FreezePositionX)!=0)return;
            var size=(Vector2)box.bounds.size;
            var dir=Vector2.right*bladeDirection;
            foreach(var wall in Physics2D.BoxCastAll(Fight.Origin(h),new Vector2(size.x*.98f,size.y*.88f),0,dir,step+.04f,
                (1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN))){
                if(wall.collider&&!wall.collider.isTrigger&&Vector2.Dot(wall.normal,dir)<-.35f)
                    step=Mathf.Min(step,Mathf.Max(0,wall.distance-.04f));
            }
            // A charged sword steps up to a body, never into it. Foo has its own crossing rules.
            foreach(var other in Physics2D.BoxCastAll(Fight.Origin(h),size,0,dir,step+.075f,1<<(int)PhysLayers.ENEMIES)){
                if(Fight.Enemy(other.collider))step=Mathf.Min(step,Mathf.Max(0,other.distance-.075f));
            }
            body.position+=dir*step;Physics2D.SyncTransforms();
        }
        long deadline,extendAt,attackHitAt;
        float reach;
        readonly HashSet<int> touched=new HashSet<int>();
        bool charging,ready,attackActive,attackHit;
        string pose;
        long poseEnd,poseStart;
        long finisherStart,finisherEnd;
        string finisher;
        public void SaveFinisher(long now){
            if(!attackActive||serial>3||now>=deadline)return;
            finisher=serial==0?"蓄力斩":"连击"+serial;
            finisherStart=poseStart;finisherEnd=deadline;
        }
        public bool CounterImpact(long now){return finisher=="蓄力反击"&&now<finisherEnd;}
        public void StopFinisher(){if(finisher=="蓄力斩")EndHover();finisher=null;}
        public void FinishMotion(HeroController h,long now,ref string motion,ref float phase){
            if(finisher==null)return;
            var s=h.cState;
            if(now>=finisherEnd||s.dead||s.recoiling||s.hazardDeath||s.transitioning||s.dashing||s.isCaptured||
               s.isInCutsceneMovement||s.isBinding||s.isPaused||s.needolinPlayingMemory||motion!=null&&motion!=finisher){
                StopFinisher();return;
            }
            if(motion==null){motion=finisher;phase=Mathf.Clamp01((now-finisherStart)/(float)(finisherEnd-finisherStart));}
        }
        tk2dSpriteAnimator animator;

        public float Progress(long now){return pose==null||now>=poseEnd||poseEnd<=poseStart?-1:Mathf.Clamp01((float)(now-poseStart)/(poseEnd-poseStart));}
        public void Pose(HeroController h,string name,long now,int duration){
            EndHover();attackActive=false;amount=0;
            hero=h;pose=name;poseStart=now;poseEnd=now+duration;
            if(name=="蓄力反击"){finisher=name;finisherStart=now;finisherEnd=poseEnd;}
        }
        public string Motion(HeroController h,long now,int combo){
            if(!h || h!=hero || h.cState==null)return null;
            if(h.controlReqlinquished&&(!h.cState.swimming||
                (pose!="Parry Stance Flash"&&pose!="Parry Stance Ground"&&pose!="蓄力反击"&&pose!="Parry Clash")))return null;
            if(Applies(h,now))return serial==4?"上斩":serial==5?"踢颅击":serial==0?"蓄力斩":"连击"+serial;
            if(pose==null || now>=poseEnd)return null;
            switch(pose){
                case "Parry Stance":return "空中格挡";
                case "Parry Stance Ground":return "格挡";
                case "Parry Stance Flash":return "无量防御";
                case "速落":return h.cState.onGround?"重落地":"速落";
                case "踢中":case "蓄力反击":return pose;
                case "Parry Clash":
                    if(now-poseStart>170&&(!h.cState.onGround||Mathf.Abs(h.VelocityCurrent.x)>.4f))return null;
                    return "地面化解";
                case "Kick Clash":return "踢化解";
                case "Air Clash":return h.cState.onGround?null:"空防接触";
                case "符咒收势":case "爆破放箭":case "放箭":case "蓄力放箭":case "蓄气引爆":return pose;
                case "剑蓄力":return pose;
                case "剑蓄满":return pose;
                case "Silk Charge Antic":return "贴符";
                case "Silk Charge Recover":return "引爆";
                default:return null;
            }
        }
        public void HitPause(long now){
            long delta=Math.Max(0,(long)Math.Round(Time.unscaledDeltaTime*1000));
            if(finisher=="蓄力反击"){finisherStart+=delta;finisherEnd+=delta;}
            poseStart+=delta;poseEnd+=delta;deadline+=delta;attackHitAt+=delta;if(extendAt>0)extendAt+=delta;
        }
        Vector2 waveOrigin;
        float wavePrevious,waveStart;
        int waveDamage,waveSign;
        readonly HashSet<int> waveVictims=new HashSet<int>();
        void AdvanceWave(HeroController h){
            if(waveDamage<=0)return;
            float age=Time.time-waveStart;
            if(age<.25f)return;
            float travel=WaveDistance(age);
            Vector2 dir=Vector2.right*waveSign;
            float near=wavePrevious,far=travel+2.5f;
            wavePrevious=travel;
            foreach(var c in Physics2D.OverlapBoxAll(waveOrigin+dir*((near+far)*.5f),new Vector2(far-near,2.8f),0,1<<(int)PhysLayers.ENEMIES)){
                var e=Fight.Enemy(c);if(!e||waveVictims.Contains(e.GetInstanceID()))continue;
                var pt=c.ClosestPoint(waveOrigin+dir*far);
                if(Physics2D.Linecast(waveOrigin,pt,1<<(int)PhysLayers.TERRAIN))continue;
                int id=e.GetInstanceID();
                if(!Fight.Hit(h,c,waveDamage,true,.5f))continue;
                waveVictims.Add(id);
                if(serial==3&&attackActive)touched.Add(id);
                if(HitFlash!=null)HitFlash(pt,"YeeAttackHitEnemy 1");
                if(Sound!=null)Sound("末段命中",h);
            }
            if(travel>=8f)waveDamage=0;
        }
        public static float WaveDistance(float seconds){return Mathf.Clamp((seconds-.25f)*32f,0,8f);}
        public void Present(long now){
            if(!hero || pose==null)return;
            // Transplanted actions are rendered by LocalActor. Never ask a host
            // animation to stand in for them, including its sounds and events.
            if(now>=poseEnd)pose=null;
            return;
#if HOST_POSE_BRIDGE
            var h=hero;var s=h.cState;
            if(!animator || animator.gameObject!=h.gameObject)animator=h.GetComponent<tk2dSpriteAnimator>();
            bool air=!s.onGround && pose.StartsWith("Parry ");
            if(!animator || !h.AnimCtrl || !h.AnimCtrl.controlEnabled || (!s.onGround && !air) || s.attacking || s.dashing ||
              s.recoiling || s.dead || s.casting || s.isToolThrowing || s.parrying || h.controlReqlinquished ||
              s.nailCharging){if(!attackActive)pose=null;return;}
            if(!air&&Mathf.Abs(h.VelocityCurrent.x)>.2f){if(now>=poseEnd)pose=null;return;}
            if(now>=poseEnd){
                if(animator.IsPlaying(pose)){if(s.onGround)h.AnimCtrl.PlayIdle();else h.AnimCtrl.ResetAirAnim();}
                pose=null;return;
            }
            if(animator.IsPlaying(pose))return;
            var clip=animator.GetClipByName(pose);
            if(clip==null || clip.frames.Length==0 || clip.fps<=0){pose=null;return;}
            if(animator.CurrentClip!=null){
                var name=animator.CurrentClip.name;
                if(!(air && (name.StartsWith("Jump") || name.StartsWith("Fall"))) && !name.Contains("Idle") && !name.StartsWith("Parry ") && !name.StartsWith("Silk Charge") && !name.StartsWith("Charge Up"))return;
            }
            animator.PlayFrom(clip,Mathf.Min((now-poseStart)*.001f,(clip.frames.Length-1)/clip.fps));
#endif
        }
        public void ConfirmSound(HeroController h){if(Sound!=null)Sound("蓄满",h);}
        public void Cancel(){
            waveDamage=0;
            StopCharge();
            if(pose!=null && hero && animator && animator.IsPlaying(pose) && hero.AnimCtrl && hero.AnimCtrl.controlEnabled && !hero.controlReqlinquished && hero.cState.onGround && !hero.cState.attacking && !hero.cState.dead && !hero.cState.recoiling)hero.AnimCtrl.PlayIdle();
            pose=null;hero=null;amount=0;extendAt=0;deadline=0;if(finisher!="蓄力斩")EndHover();attackActive=false;attackHit=false;touched.Clear();
        }
        public void StopCharge(){
            if(pose=="剑蓄满" || pose=="剑蓄力")poseEnd=0;
            charging=ready=false;
        }
        public void Charge(HeroController h,bool complete,long now){
            if(h.cState.nailCharging)return;
            hero=h;
            if(complete && !ready){
                ready=true;if(Sound!=null)Sound("剑蓄满",h);
                Pose(h,"剑蓄满",now,int.MaxValue);
            }else if(!complete && !charging){
                charging=true;Pose(h,"剑蓄力",now,int.MaxValue);
            }
        }
        public bool BladeRecovery(long now){
            return attackActive&&serial>=1&&serial<=3&&now>=attackHitAt;
        }
        public bool ThirdBlade {get{return attackActive&&serial==3;}}
        public bool DownKick {get{return attackActive&&serial==5;}}
        public void Swing(HeroController h,long now,int damage,float range,int combo){
            StopFinisher();EndHover();StopCharge();hero=h;pose=null;
            if(combo==0&&!h.cState.onGround){
                hover=h.GetComponent<Rigidbody2D>();
                if(hover){
                    ownsY=(hover.constraints&RigidbodyConstraints2D.FreezePositionY)==0;
                    hover.linearVelocity=Vector2.zero;
                    hover.constraints|=RigidbodyConstraints2D.FreezePositionY;
                }
            }
            amount=damage;extendAt=0;touched.Clear();worldSeen.Clear();triggerSeen.Clear();
            NoiseMaker.CreateNoise(Fight.Origin(h),6f,NoiseMaker.Intensities.Normal,false);
            serial=combo;lunged=dodgeSlash=false;bladeDirection=h.cState.facingRight?1:-1;
            // Keep the host's observable combo counter in sync for movement and
            // recovery code, while the actual hit window remains owned here.
            h.cState.attackCount++;
            // Match the original hitbox's first active animation frame at 60 fps.
            // First/second slash: frame 6. Third slash: frame 15. Charged slash: frame 11.
            attackActive=true;attackHit=false;attackHitAt=now+(serial==4?150:serial==5?50:serial==0?183:serial==3?(h.cState.onGround?250:233):100);
            deadline=now+(serial==5?250:serial==0||serial==3?667:334);pose=serial==0?"蓄力斩":"连击"+serial;poseStart=now;poseEnd=deadline;
            reach=range;
            if(PowerBlade!=null)PowerBlade(serial==0&&range>3.2f);
            if(serial==3&&range>2.5f){wavePrevious=0;waveStart=Time.time;waveDamage=damage;waveSign=(int)bladeDirection;waveVictims.Clear();waveOrigin=Fight.Origin(h);if(Wave!=null)Wave(h);}
            // The local rig supplies the ordinary blade hitboxes. Schedule only
            // paid reach extensions on the same first active frame.
            extendAt=serial==0&&range>3.2f?attackHitAt:0;
        }
        public bool Applies(HeroController h,long now){
            return amount>0 && attackActive && hero && h==hero && now<deadline;
        }
        readonly HashSet<IHitResponder> worldSeen=new HashSet<IHitResponder>();
        readonly List<IHitResponder> worldHits=new List<IHitResponder>();
        readonly HashSet<int> triggerSeen=new HashSet<int>();
        static readonly MethodInfo triggerEnter=AccessTools.Method(typeof(PlayMakerUnity2DProxy),"OnTriggerEnter2D");
        void StrikeTrigger(Collider2D box,Vector2 origin){
            // Replay the actual overlap only on the contacted FSM. No second damage collider.
            var bell=box.GetComponent<PlayMakerTriggerEnter2D>();
            if(bell&&bell.isActiveAndEnabled&&box.GetComponentInParent<BellBench>()&&triggerSeen.Add(bell.GetInstanceID())){
                var edge=new GameObject("羿剑锋"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
                edge.transform.position=origin;
                var shape=edge.AddComponent<CircleCollider2D>();shape.enabled=false;shape.isTrigger=true;
                UnityEngine.Object.Destroy(edge,.45f);
                AccessTools.Method(typeof(PlayMakerTriggerEnter2D),"OnTriggerEnter2D").Invoke(bell,new object[]{shape});
                return;
            }
            // Projectile FSMs listen for directional nail contacts even without IHitResponder.
            if(box.gameObject.layer==(int)PhysLayers.PROJECTILES){
                string evt=box.bounds.center.x>=origin.x?"TINK RIGHT":"TINK LEFT";
                foreach(var f in box.GetComponents<PlayMakerFSM>()){
                    if(!f.isActiveAndEnabled||f.Fsm.ActiveState==null||!Array.Exists(f.Fsm.ActiveState.Transitions,t=>t.EventName==evt))continue;
                    if(triggerSeen.Add(f.GetInstanceID()))f.SendEvent(evt);
                    return;
                }
            }
            var proxy=box.GetComponent<PlayMakerUnity2DProxy>();
            if(!proxy||!proxy.isActiveAndEnabled||triggerEnter==null||!triggerSeen.Add(proxy.GetInstanceID()))return;
            bool nail=false;
            foreach(var fsm in box.GetComponents<PlayMakerFSM>()){
                if(!fsm.isActiveAndEnabled||fsm.Fsm.ActiveState==null)continue;
                foreach(var action in fsm.Fsm.ActiveState.Actions){
                    var listener=action as HutongGames.PlayMaker.Actions.Trigger2dEventLayer;
                    if(listener!=null&&listener.collideTag!=null&&listener.collideTag.Value=="Nail Attack")nail=true;
                }
            }
            if(!nail)return;
            var g=new GameObject("羿剑锋"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
            g.transform.position=origin;
            var blade=g.AddComponent<CircleCollider2D>();blade.enabled=false;blade.isTrigger=true;
            UnityEngine.Object.Destroy(g,.45f);
            triggerEnter.Invoke(proxy,new object[]{blade});
        }
        [ThreadStatic] internal static bool worldImpact;
        void StrikeWorld(HeroController h,Collider2D box){
            bool old=worldImpact;worldImpact=true;
            try{Interact(h,box);}finally{worldImpact=old;}
        }
        void Interact(HeroController h,Collider2D box){
            if(!box||serial>=4||box.transform.IsChildOf(h.transform)||box.GetComponentInParent<HealthManager>())return;
            var origin=Fight.Origin(h);var point=box.ClosestPoint(origin);
            var stop=Physics2D.Linecast(origin,point,1<<(int)PhysLayers.TERRAIN);
            if(stop.collider&&stop.collider!=box&&stop.collider.transform!=box.transform)return;
            if(box.GetComponentInParent<HitResponse>()&&box.transform.root.name.Contains("Cocoon"))SaveFinisher(attackHitAt);
            // Both ordinary silk gates and the Bell Beast use this detector. Let
            // the host disable the wall, commit persistence and send FREE itself.
            if(serial>=1&&serial<=3&&box.name=="Special Detector"&&box.transform.parent&&
                box.transform.parent.name.StartsWith("Thick Silk Vines",StringComparison.Ordinal)){
                foreach(var gate in box.GetComponents<PlayMakerFSM>()){
                    if(gate.isActiveAndEnabled&&gate.FsmName=="Detect"&&gate.ActiveStateName=="Detect"&&triggerSeen.Add(gate.GetInstanceID())){
                        gate.SendEvent("HIT");return;
                    }
                }
            }
            // Drop bells live on HERO_ATTACK. TinkEffect.Hit requires DamageEnemies on
            // the source. Only dispatch to this receiver, without another live damage volume.
            var tink=box.GetComponent<TinkEffect>();
            if(tink&&tink.isActiveAndEnabled&&worldSeen.Add(tink)){
                var tip=new GameObject("羿剑接触"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
                tip.transform.position=origin;
                var edge=tip.AddComponent<DamageEnemies>();edge.enabled=false;edge.manualTrigger=true;edge.Tinked=new UnityEngine.Events.UnityEvent();
                edge.attackType=AttackTypes.Nail;edge.direction=h.cState.facingRight?0:180;
                try{tink.Hit(new HitInstance{Source=tip,IsHeroDamage=true,IsFirstHit=true,AttackType=AttackTypes.Nail,
                    IsNailTag=true,Direction=edge.direction,MagnitudeMultiplier=1,Multiplier=1,DamageDealt=amount,SilkGeneration=HitSilkGeneration.None});}
                finally{UnityEngine.Object.Destroy(tip,.1f);}
            }
            StrikeTrigger(box,origin);if(!box||!box.isActiveAndEnabled)return;
            worldHits.Clear();
            HitTaker.GetHitResponders(worldHits,box.gameObject,null);
            var bellBody=box.GetComponent<HitRigidbody2D>();
            if(bellBody&&!worldHits.Contains(bellBody))worldHits.Add(bellBody);
            foreach(var receiver in worldHits){
                var component=receiver as Component;
                if(!component||component is HealthManager||component.transform.IsChildOf(h.transform)||!worldSeen.Add(receiver))continue;
                var hit=new HitInstance{Source=h.gameObject,IsHeroDamage=true,IsFirstHit=true,
                    AttackType=AttackTypes.Nail,IsNailTag=true,DamageDealt=amount,Multiplier=1,MagnitudeMultiplier=1,
                    Direction=point.x>=origin.x?0:180,SilkGeneration=HitSilkGeneration.None};
                receiver.Hit(hit);
            }
        }
        HealthManager bladeTarget;
        bool BladeHit(HeroController h,Collider2D box){
            bladeTarget=Fight.Enemy(box);
            try{
                Vector3 center=BladePoint!=null?BladePoint(box):box.bounds.center;
                int victim=bladeTarget.GetInstanceID();
                bool hit=Fight.Hit(h,box,amount,false,serial==0?1f:serial==3?.5f:serial==1||serial==2?1f/3f:0);
                if(hit&&serial==3&&waveDamage>0)waveVictims.Add(victim);
                if(hit&&HitFlash!=null)HitFlash(center,serial==5?"JumpKickHit Enemy":serial==0||serial==3?"YeeAttackHitEnemy 1":"YeeAttackHitEnemy");
                if(hit&&Sound!=null&&serial>=0&&serial<=3)
                    Sound(serial==0?"蓄斩命中":serial==3?"末段命中":"剑击命中",h);
                return hit;
            }
            finally{bladeTarget=null;}
        }
        public void InterruptBlade(){
            EndHover();attackActive=false;attackHit=false;extendAt=deadline=0;amount=0;
            StopCharge();
        }
        public bool Adjust(HealthManager target,ref HitInstance hit,long now){
            if(!bladeTarget||target!=bladeTarget||!Applies(HeroController.UnsafeInstance,now)||!hero||hit.Source!=hero.gameObject||!hit.IsHeroDamage||hit.DamageDealt<=0)return false;
            int id=target.GetInstanceID();
            if(!touched.Add(id))return false;
            hit.DamageDealt=amount;return true;
        }
        public void Tick(HeroController h,long now){
            if(attackActive&&now>=deadline){EndHover();attackActive=false;amount=0;}
            if(attackActive&&dodgeSlash&&!h.cState.recoiling&&!h.cState.transitioning)AdvanceSlide(h,now);
            if(attackActive&&(serial==0||dodgeSlash)&&!h.cState.recoiling&&h.cState.facingRight!=(bladeDirection>0)){
                if(bladeDirection>0)h.FaceRight();else h.FaceLeft();
            }
            if(attackActive && now>=attackHitAt && now<deadline){
                Lunge(h);
                IList<Collider2D> activeTargets=HitTargets!=null?HitTargets(serial):null;
                if(activeTargets!=null){foreach(Collider2D activeTarget in new List<Collider2D>(activeTargets)){var activeEnemy=Fight.Enemy(activeTarget);if(attackActive&&!activeEnemy){if(serial==5)Mod.TryPogo(h,activeTarget,now);else StrikeWorld(h,activeTarget);}if(attackActive&&activeEnemy&&!touched.Contains(activeEnemy.GetInstanceID())&&BladeHit(h,activeTarget))touched.Add(activeEnemy.GetInstanceID());}}
                else if(!attackHit&&serial<4){attackHit=true;Collider2D activeTarget=Fight.Find(h,reach,null);var activeEnemy=Fight.Enemy(activeTarget);if(activeEnemy&&BladeHit(h,activeTarget))touched.Add(activeEnemy.GetInstanceID());}
            }
            AdvanceWave(h);
            if(!Applies(h,now))return;

            if(extendAt==0 || now<extendAt||HitTargets!=null)return;
            extendAt=0;
            if(touched.Count>0)return;
            Collider2D target=Fight.Find(h,reach,null);
            var hm=Fight.Enemy(target);
            float normal=serial==0?3.2f:2.5f;
            if(!hm || ((Vector2)target.ClosestPoint(Fight.Origin(h))-Fight.Origin(h)).sqrMagnitude<=normal*normal)return;
            if(BladeHit(h,target)){touched.Add(hm.GetInstanceID());}
        }
    }
}




