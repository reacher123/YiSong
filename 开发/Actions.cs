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
        public Func<string,float,bool,float> RootTrack;
        bool form,wallForm,airForm,airImpact;
        public bool ChargeRecovery(long t){return KeyConfig.SolSword&&attackActive&&serial==0&&t<deadline;}
        public bool ParryLocked(long t){return ChargeRecovery(t)?t-poseStart<500:FormLocked(t);}
        float formStep,scaleStep;
        public bool StrictForm(long t){return form&&attackActive&&t<deadline;}
        public bool GroundForm(long t){return StrictForm(t)&&!wallForm&&!airForm;}
        public bool FormLocked(long t){return ChargeRecovery(t)?t-poseStart<534:StrictForm(t)&&t-poseStart<(serial==3?334:167);}
        public void ExitForm(long t,Rules r){
            if(!StrictForm(t)&&!ChargeRecovery(t))return;
            r.FormExit(t);InterruptBlade();StopFinisher();pose=null;
        }
        void StepForm(HeroController h,long t){
            if(!attackActive||serial<1||serial>3||dodgeSlash||wallForm||RootTrack==null||h.cState.dashing||h.cState.isCaptured)return;
            float dx=Mathf.Abs(RootTrack(airForm?(serial==1?"AirAttack":serial==2?"AirAttack2":"AirAttack3"):serial==1?"Attack":serial==2?"Attack2":reach>2.5f?"Attack3 Charged":"Attack3",(t-poseStart)*.06f,false))*scaleStep;
            float step=dx-formStep;if(Mathf.Abs(step)<=.001f)return;formStep=dx;
            if(airForm&&h.cState.onGround)return;
            if(!airForm&&!h.cState.onGround)return;
            var box=h.GetComponent<Collider2D>();if(!box)return;
            var at=new Vector2(box.bounds.center.x+bladeDirection*(step+box.bounds.extents.x*.5f),box.bounds.min.y+.1f);
            if(airForm||Physics2D.Raycast(at,Vector2.down,.45f,(1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN))){
                if(step<0)bladeDirection=-bladeDirection;
                AdvanceBlade(h,Mathf.Abs(step));
                if(step<0)bladeDirection=-bladeDirection;
            }
        }
        public void JumpStarted(){dodgeSlash=false;}
        public bool Rooted(long now,bool checkingJump=false){
            return now<poseEnd&&(pose=="蓄力放箭"||pose=="放箭"||pose=="爆破放箭"||
                (attackActive&&((serial==0&&(!KeyConfig.SolSword||FormLocked(now)))||(dodgeSlash&&!checkingJump))));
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
            if(airImpact&&StrictForm(now)&&airForm&&!h.cState.onGround&&!h.cState.dashing&&!h.cState.recoiling){
                var rb=h.GetComponent<Rigidbody2D>();
                if(rb&&rb.gravityScale>0)rb.linearVelocity-=Physics2D.gravity*rb.gravityScale*(1f-280f/830f)*Time.fixedDeltaTime;
            }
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
            // Root position is in scene units (8 atlas pixels per unit).
            float travel=RootTrack==null?0:RootTrack(hover?"AirChargeAttack":"AttackCharged",11,false);
            float distance=(travel>1?travel:hover?54:50)*size.y*1.08f/39f;
            if(wallForm)return;
            if(!hover&&h.cState.onGround){
                int mask=(1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN);
                for(float x=.12f;x<distance+.12f;x+=.12f){
                    var ahead=new Vector2(box.bounds.center.x+bladeDirection*Mathf.Min(distance,x),box.bounds.min.y+.2f);
                    if(!Physics2D.Raycast(ahead,Vector2.down,.65f,mask)){distance=Mathf.Max(0,x-.12f);break;}
                }
            }
            AdvanceBlade(h,distance);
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
        public bool GuardImpact(long now){
            return CounterImpact(now)||(now<poseEnd&&(pose=="Parry Clash"||pose=="Kick Clash"||pose=="Air Clash"));
        }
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
            if(Applies(h,now)&&form&&wallForm)return serial==1?"贴墙出剑":"贴墙二剑";
            if(Applies(h,now))return serial==4?"上斩":serial==5?"踢颅击":serial==0?"蓄力斩":"连击"+serial;
            if(pose==null || now>=poseEnd)return null;
            switch(pose){
                case "Parry Stance":return "空中格挡";
                case "Parry Stance Ground":return "格挡";
                case "Parry Stance Flash":return "无量防御";
                case "重落地":return pose;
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
            foreach(var c in Physics2D.OverlapBoxAll(waveOrigin+dir*((near+far)*.5f),new Vector2(far-near,2.8f),0,Fight.Enemies)){
                var e=Fight.Vital(c);if(!e||waveVictims.Contains(e.GetInstanceID()))continue;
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
            amount=damage;extendAt=0;touched.Clear();worldSeen.Clear();triggerSeen.Clear();edgeSource=null;
            NoiseMaker.CreateNoise(Fight.Origin(h),6f,NoiseMaker.Intensities.Normal,false);
            form=KeyConfig.SolSword&&combo>=1&&combo<=3;
            airImpact=false;wallForm=h.cState.wallSliding||h.cState.wallClinging;
            airForm=!wallForm&&!h.cState.onGround;
            if(combo>=1&&combo<=3){
                var box=h.GetComponent<Collider2D>();formStep=0;
                var input=GameManager.UnsafeInstance.inputHandler.inputActions;
                scaleStep=(box?box.bounds.size.y:2.08f)*1.08f/39f*(input.Left.IsPressed||input.Right.IsPressed?.95f:.55f);
            }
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
        // A scene wall can subscribe directly to Trigger2dEvent (UseOwner).
        // PlayMakerUnity2DProxy only covers the separate Layer variant. Deliver
        // a single disabled nail contact to the active listener, never BREAK.
        GameObject edgeSource;
        CircleCollider2D NailEdge(Vector2 origin){
            if(!edgeSource){
                edgeSource=new GameObject("羿剑锋"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
                var shape=edgeSource.AddComponent<CircleCollider2D>();
                shape.enabled=false;shape.isTrigger=true;
                UnityEngine.Object.Destroy(edgeSource,.75f);
            }
            edgeSource.transform.position=origin;
            return edgeSource.GetComponent<CircleCollider2D>();
        }
        // Only a down-facing nail source can activate directional tink receivers.
        // HitSlidePlatform.GetValidDirection works in unscaled terrain-local
        // box extents and falls back to the source root. A detached sword proxy
        // has no second point. Never feed an interior point to GetAngle(-1).
        static bool SlideSource(TinkEffect tink,ref Vector2 at,bool down){
            var parent=tink.transform.parent;
            var plat=parent?parent.GetComponentInParent<HitSlidePlatform>():null;
            if(!plat)return true;
            var shape=parent.GetComponent<BoxCollider2D>();
            if(!plat.isActiveAndEnabled||!shape||!shape.isActiveAndEnabled)return false;
            var center=(Vector2)plat.transform.position+shape.offset;
            var span=shape.size*.5f;
            var diff=at-center;
            if(down){
                // A legitimate downward stroke can overlap the top edge.
                if(diff.y<0f)return false;
                at.y=Mathf.Max(at.y,center.y+span.y+.01f);
            }else if(Mathf.Abs(diff.x)<span.x&&Mathf.Abs(diff.y)<span.y){
                // The host can push the hero centre just inside a scaled
                // lip when two platforms meet. Keep the tolerance within
                // one body half-width and reject a fully buried source.
                if(shape.OverlapPoint(at)&&Mathf.Min(span.x-Mathf.Abs(diff.x),span.y-Mathf.Abs(diff.y))>.25f)return false;
                if(span.x-Mathf.Abs(diff.x)<span.y-Mathf.Abs(diff.y))at.x=center.x+Mathf.Sign(diff.x)*(span.x+.01f);
                else at.y=center.y+Mathf.Sign(diff.y)*(span.y+.01f);
            }
            return true;
        }
        internal static bool HitDownTink(TinkEffect tink,Vector2 origin){
            if(!SlideSource(tink,ref origin,true))return false;
            var tip=new GameObject("羿下劈接触"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
            try{
                tip.transform.position=origin;
                var edge=tip.AddComponent<DamageEnemies>();
                edge.enabled=false;edge.manualTrigger=true;edge.Tinked=new UnityEngine.Events.UnityEvent();
                edge.attackType=AttackTypes.Nail;edge.direction=270;
                return tink.Hit(new HitInstance{Source=tip,IsHeroDamage=true,IsFirstHit=true,AttackType=AttackTypes.Nail,
                    IsNailTag=true,Direction=270,MagnitudeMultiplier=0,Multiplier=1,DamageDealt=1,SilkGeneration=HitSilkGeneration.None}).response==IHitResponder.Response.GenericHit;
            }finally{UnityEngine.Object.Destroy(tip,.1f);}
        }
        // The trap listens for nail-layer contact on its rigidbody.
        internal bool TripMite(Collider2D box,Vector2 origin){
            if(!box||!box.isActiveAndEnabled||box.name!="Tink Collider"||
               box.gameObject.layer!=(int)PhysLayers.INTERACTIVE_OBJECT||!box.GetComponent<TinkEffect>())return false;
            var body=box.attachedRigidbody;
            if(!body||!body.name.StartsWith("Mite Trap",StringComparison.Ordinal))return false;
            var f=FSMUtility.LocateFSM(body.gameObject,"Control");
            if(!f||!f.isActiveAndEnabled||f.Fsm.ActiveState==null||f.ActiveStateName!="Idle")return false;
            foreach(var a in f.Fsm.ActiveState.Actions){
                var trigger=a as HutongGames.PlayMaker.Actions.Trigger2dEventLayer;
                if(trigger==null||!trigger.Enabled||trigger.sendEvent==null||trigger.sendEvent.Name!="SPRING"||
                   trigger.collideLayer==null||trigger.collideLayer.Value!=(int)PhysLayers.HERO_ATTACK)continue;
                trigger.DoTriggerEnter2D(NailEdge(origin));
                if(f.ActiveStateName=="Idle")return false;
                // The attack trigger and the three animated teeth are siblings.
                // Carry the native downstrike cooldown across that single snap.
                foreach(var tooth in body.GetComponentsInChildren<DamageHero>(true))
                    if(tooth.hazardType==HazardType.ENEMY)tooth.SetCooldown(.5f);
                return true;
            }
            return false;
        }
        bool StrikeTendril(Collider2D box,Vector2 origin){
            // Swamp Barnacle's child FSM checks the source tag, DamageEnemies
            // component and positive GetDamageDealt before asking its parent
            // to retract. Let that state machine handle range, rearm and stun.
            var f=FSMUtility.LocateFSM(box.gameObject,"Detect Attack");
            if(!f||!f.isActiveAndEnabled||f.Fsm.ActiveState==null||triggerSeen.Contains(f.GetInstanceID()))return false;
            foreach(var action in f.Fsm.ActiveState.Actions){
                var enter=action as HutongGames.PlayMaker.Actions.Trigger2dEventV2;
                if(enter==null||!enter.Enabled||enter.trigger!=HutongGames.PlayMaker.Trigger2DType.OnTriggerEnter2D||
                   enter.gameObject==null||enter.gameObject.OwnerOption!=HutongGames.PlayMaker.OwnerDefaultOption.UseOwner||
                   enter.collideLayer==null||enter.collideLayer.Value!=(int)PhysLayers.HERO_ATTACK)continue;
                var edge=NailEdge(origin);
                var hit=edge.GetComponent<DamageEnemies>();
                if(!hit){hit=edge.gameObject.AddComponent<DamageEnemies>();hit.enabled=false;hit.manualTrigger=true;}
                hit.damageDealt=amount;hit.attackType=AttackTypes.Nail;
                triggerSeen.Add(f.GetInstanceID());enter.DoTriggerEnter2D(edge);return true;
            }
            return false;
        }
        bool TriggerOwner(Collider2D box,Vector2 origin){
            var f=box.GetComponent<PlayMakerFSM>();
            if(!f)return false;
            bool sent=false;
            foreach(var fsm in box.GetComponents<PlayMakerFSM>()){
                if(!fsm.isActiveAndEnabled||fsm.Fsm.ActiveState==null)continue;
                int id=fsm.GetInstanceID();
                if(triggerSeen.Contains(id))continue;
                foreach(var act in fsm.Fsm.ActiveState.Actions){
                    var trigger=act as HutongGames.PlayMaker.Actions.Trigger2dEvent;
                    if(trigger==null||!trigger.Enabled||trigger.collideTag==null||trigger.collideTag.Value!="Nail Attack"||
                       trigger.gameObject==null||trigger.gameObject.OwnerOption!=HutongGames.PlayMaker.OwnerDefaultOption.UseOwner||
                       trigger.trigger!=HutongGames.PlayMaker.Trigger2DType.OnTriggerEnter2D)continue;
                    triggerSeen.Add(id);
                    trigger.DoTriggerEnter2D(NailEdge(origin));sent=true;
                    break;
                }
            }
            return sent;
        }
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
        void StrikeWorld(HeroController h,Collider2D box,IList<Collider2D> contacts){
            bool old=worldImpact;worldImpact=true;
            try{Interact(h,box,contacts);}finally{worldImpact=old;}
        }
        void Interact(HeroController h,Collider2D box,IList<Collider2D> contacts){
            if(!box||serial>=4||box.transform.IsChildOf(h.transform))return;
            bool sensor=Fight.TendrilSensor(box);
            var pod=box.GetComponent<BouncePod>();
            if(!sensor&&!pod&&box.GetComponentInParent<HealthManager>())return;
            var origin=Fight.Origin(h);var point=box.ClosestPoint(origin);
            var stop=Physics2D.Linecast(origin,point,1<<(int)PhysLayers.TERRAIN);
            if(stop.collider&&stop.collider!=box&&stop.collider.transform!=box.transform){
                // Hidden walls are themselves terrain. At corners (e.g. the bellway)
                // the floor's edge intersects the ray to the nearest point even
                // though the actual sword volume touches the destructible face.
                // Only defer to the host's direction/trigger test for those walls.
                bool wall=false;
                if(box.gameObject.layer==(int)PhysLayers.TERRAIN){
                    var fsm=box.GetComponent<PlayMakerFSM>();
                    wall=fsm&&fsm.isActiveAndEnabled&&fsm.FsmName!=null&&
                        fsm.FsmName.StartsWith("breakable_wall",StringComparison.OrdinalIgnoreCase);
                }
                if(!wall&&!(box.transform.parent==stop.collider.transform&&box.GetComponentInParent<HitSlidePlatform>()))return;
            }
            if(sensor){StrikeTendril(box,origin);return;}
            if(pod){
                // Music-box notes need the original InertHit/BounceHit event,
                // including the puzzle's lockout while playing back the tune.
                if(!pod.isActiveAndEnabled||worldSeen.Contains(pod))return;
                var note=new HitInstance{Source=h.gameObject,IsHeroDamage=true,IsFirstHit=true,AttackType=AttackTypes.Nail,
                    IsNailTag=true,DamageDealt=amount,Direction=point.x>=origin.x?0:180,Multiplier=1,MagnitudeMultiplier=1,SilkGeneration=HitSilkGeneration.None};
                if(!pod.WillRespond(note))return;
                var music=pod.GetComponentInParent<BouncePodSequence>();
                if(music){
                    // The sword can overlap neighbouring keys on different frames.
                    // Pick a single physically contacted bell for the entire swing.
                    // No access to the melody, the correct answer or the puzzle state.
                    if(triggerSeen.Contains(music.GetInstanceID()))return;
                    float score=((Vector2)box.bounds.center-origin).sqrMagnitude;
                    foreach(var c in contacts){
                        if(!c||c==box||!c.isActiveAndEnabled||((Vector2)c.bounds.center-origin).sqrMagnitude>=score)continue;
                        var other=c.GetComponent<BouncePod>();
                        if(other&&other!=pod&&other.isActiveAndEnabled&&other.GetComponentInParent<BouncePodSequence>()==music&&other.WillRespond(note))return;
                    }
                    triggerSeen.Add(music.GetInstanceID());
                }
                worldSeen.Add(pod);pod.Hit(note);
                return;
            }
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
            if(tink&&tink.isActiveAndEnabled&&!worldSeen.Contains(tink)){
                if(!SlideSource(tink,ref origin,false))return;
                worldSeen.Add(tink);
                var tip=new GameObject("羿剑接触"){tag="Nail Attack",layer=(int)PhysLayers.HERO_ATTACK};
                tip.transform.position=origin;
                var edge=tip.AddComponent<DamageEnemies>();edge.enabled=false;edge.manualTrigger=true;edge.Tinked=new UnityEngine.Events.UnityEvent();
                edge.attackType=AttackTypes.Nail;edge.direction=h.cState.facingRight?0:180;
                try{tink.Hit(new HitInstance{Source=tip,IsHeroDamage=true,IsFirstHit=true,AttackType=AttackTypes.Nail,
                    IsNailTag=true,Direction=edge.direction,MagnitudeMultiplier=1,Multiplier=1,DamageDealt=amount,SilkGeneration=HitSilkGeneration.None});}
                finally{UnityEngine.Object.Destroy(tip,.1f);}
            }
            bool ownerNail=TriggerOwner(box,origin);
            if(!box||!box.isActiveAndEnabled)return;
            if(!ownerNail)StrikeTrigger(box,origin);
            if(!box||!box.isActiveAndEnabled)return;
            worldHits.Clear();
            HitTaker.GetHitResponders(worldHits,box.gameObject,null);
            var bellBody=box.GetComponent<HitRigidbody2D>();
            if(bellBody&&!worldHits.Contains(bellBody))worldHits.Add(bellBody);
            foreach(var receiver in worldHits){
                var component=receiver as Component;
                if(!component||component is HealthManager||component.transform.IsChildOf(h.transform)||!worldSeen.Add(receiver))continue;
                // ReceivedDamageProxy can re-enter Hit 2 on the same swing.
                if(ownerNail&&component is ReceivedDamageProxy)continue;
                var hit=new HitInstance{Source=component is ReceivedDamageProxy?NailEdge(origin).gameObject:h.gameObject,IsHeroDamage=true,IsFirstHit=true,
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
                bool part=!bladeTarget;
                var receiver=part?(Component)Fight.Lamp(box):Fight.HealthOf(bladeTarget);
                if(!receiver)return false;
                int victim=receiver.GetInstanceID();
                bool hit=Fight.Hit(h,box,amount,false,serial==0?1f:serial==3?.5f:serial==1||serial==2?1f/3f:0);
                if(hit&&form&&(wallForm||airForm)&&!h.cState.onGround){
                    var body=h.GetComponent<Rigidbody2D>();
                    airImpact=true;
                    if(body)body.linearVelocity=new Vector2(body.linearVelocity.x*.5f,wallForm?0:Mathf.Lerp(80,45,((h.transform.position.y-center.y)/.0576f+36)/58)*.0576f);
                }
                if(hit&&part){
                    if(serial==5)Mod.KickLanded(h);
                    else if(serial<=3)Mod.PartRecovery(h,serial==3);
                }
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
            if(!h.cState.recoiling)StepForm(h,now);
            if(airForm&&h.cState.onGround&&StrictForm(now)&&!FormLocked(now)){InterruptBlade();pose=null;}
            if(attackActive&&(serial==0||dodgeSlash||GroundForm(now))&&!h.cState.recoiling&&h.cState.facingRight!=(bladeDirection>0)){
                if(bladeDirection>0)h.FaceRight();else h.FaceLeft();
            }
            if(attackActive && now>=attackHitAt && now<deadline){
                Lunge(h);
                IList<Collider2D> activeTargets=HitTargets!=null?HitTargets(serial):null;
                if(activeTargets!=null){
                    var contacts=new List<Collider2D>(activeTargets);
                    foreach(Collider2D activeTarget in contacts){
                        if(!attackActive)break;
                        if(!activeTarget||!activeTarget.isActiveAndEnabled)continue;
                        var activeEnemy=Fight.BladeTarget(activeTarget);
                        if(!activeEnemy){
                            if(serial==5)Mod.TryPogo(h,activeTarget,now);
                            else StrikeWorld(h,activeTarget,contacts);
                        }else if(!touched.Contains(activeEnemy.GetInstanceID())&&BladeHit(h,activeTarget))touched.Add(activeEnemy.GetInstanceID());
                    }
                }
                else if(!attackHit&&serial<4){attackHit=true;Collider2D activeTarget=Fight.Find(h,reach,null);var activeEnemy=Fight.BladeTarget(activeTarget);if(activeEnemy&&BladeHit(h,activeTarget))touched.Add(activeEnemy.GetInstanceID());}
            }
            AdvanceWave(h);
            if(!Applies(h,now))return;

            if(extendAt==0 || now<extendAt||HitTargets!=null)return;
            extendAt=0;
            if(touched.Count>0)return;
            Collider2D target=Fight.Find(h,reach,null);
            var hm=Fight.BladeTarget(target);
            float normal=serial==0?3.2f:2.5f;
            if(!hm || ((Vector2)target.ClosestPoint(Fight.Origin(h))-Fight.Origin(h)).sqrMagnitude<=normal*normal)return;
            if(BladeHit(h,target)){touched.Add(hm.GetInstanceID());}
        }
    }
}




