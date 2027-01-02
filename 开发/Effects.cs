using System.Collections.Generic;
using System.Reflection.Emit;
using System;
using UnityEngine;
using GlobalEnums;
using HarmonyLib;

namespace NineWeave {
    public sealed partial class Mod {
        // Borrow only Silksong's gameplay camera routing. Do not reuse any
        // damage profile, freeze the game, vibrate the controller or shake UI.
        static readonly System.Reflection.FieldInfo cameraRoute=AccessTools.Field(typeof(HeroController),"slightlySaltedCameraRumble");
        static readonly CameraShakeProfile[] taps=new CameraShakeProfile[3];
        static int pulseFrame=-1,pulsePriority=-1;
        internal static void Pulse(HeroController h,int kind){
            if(!h||CameraShakeManager.ShakeMultiplier<=0||kind<0||kind>=taps.Length)return;
            if(Time.frameCount==pulseFrame&&kind<=pulsePriority)return;
            var target=cameraRoute==null?null:cameraRoute.GetValue(h) as CameraShakeTarget;
            if(target==null||!target.Camera)return;
            var tap=taps[kind];
            if(!tap){
                var magnitude=AccessTools.Field(typeof(CameraShakeProfile),"magnitude");
                var duration=AccessTools.Field(typeof(CameraShakeProfile),"duration");
                var decay=AccessTools.Field(typeof(CameraShakeProfile),"decay");
                if(magnitude==null||duration==null||decay==null)return;
                tap=ScriptableObject.CreateInstance<CameraShakeProfile>();
                tap.hideFlags=HideFlags.HideAndDontSave;
                tap.name="YiSong Impact "+kind;
                magnitude.SetValue(tap,kind==0?.05f:kind==1?.075f:.095f);
                duration.SetValue(tap,kind==0?.085f:kind==1?.105f:.125f);
                decay.SetValue(tap,AnimationCurve.EaseInOut(0,1,1,0));
                taps[kind]=tap;
            }
            if(Time.frameCount==pulseFrame&&pulsePriority>=0)target.Camera.CancelShake(taps[pulsePriority]);
            pulseFrame=Time.frameCount;pulsePriority=kind;
            target.Camera.DoShake(tap,h,false,false,false);
        }
        long bonusHeal,drainCooldown,magnetTick;
        float reviveAt;
        bool kicked;
        static Mod Active(HeroController h){
            var p=live;
            return p&&p.enabledMode&&!p.probe&&p.r.Native!=null&&h&&h==HeroController.UnsafeInstance&&p.player==PlayerData.instance&&p.player!=null&&Playing(GameManager.UnsafeInstance)?p:null;
        }
        // Only combat trigger states. Never override HeroController.CanBeGrabbed globally.
        HealthManager lastCatch,overlapCounter;
        long overlapUntil;
        GameObject lastCatcher;
        long catchEnd;
        // The moving sword is a child of Lace. Detached lace_circle_slash effects are magic.
        static bool LaceRisingBlade(GameObject source){
            if(!source||source.name!="Circle Slash Mutli")return false;
            var owner=source.GetComponentInParent<HealthManager>();
            if(!owner||(owner.name!="Lace Boss2 New"&&owner.name!="Lost Lace Boss"))return false;
            foreach(var f in owner.GetComponents<PlayMakerFSM>())
                if(f.FsmName=="Control")return f.ActiveStateName=="J Slash Multi"||f.ActiveStateName=="Downstab"||f.ActiveStateName=="J Slash 1"||f.ActiveStateName=="J Slash 2"||f.ActiveStateName=="J Slash 3";
            return false;
        }
        static bool BreakState(HutongGames.PlayMaker.FsmState entry,bool grab=false){
            if(entry==null||entry.Fsm==null)return false;
            var h=HeroController.UnsafeInstance;var p=Active(h);
            if(!p||!Progress.Campaign||p.r.Native==null||!entry.Fsm.GameObject||
                !p.r.Native.Campaign||h.controlReqlinquished||h.cState.swimming||h.cState.dead||
                h.cState.transitioning||h.cState.isCaptured||h.cState.hazardDeath||h.cState.isPaused)return false;
            long now=p.clock.ElapsedMilliseconds;
            var obj=entry.Fsm.GameObject;string room=obj.scene.name,state=entry.Name;
            if(!obj.scene.IsValid())return false;
            string boss=null;
            bool bladeTrigger=state=="Start Hit?"&&(obj.name=="MultiHit"||obj.name=="MultiHit Air");
            bool tendril=state=="Hit"&&obj.transform.parent&&obj.transform.parent.name.StartsWith("Lost_Lace_Wake_Tendrils",StringComparison.Ordinal);
            bool cross=state=="Grab Start"&&obj.name.StartsWith("lost_lace_cross_slash_catcher",StringComparison.Ordinal);
            if((tendril||cross)&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Abyss_Cocoon")room="Abyss_Cocoon";
            if(room=="Cradle_03"&&state=="Catch Hero"&&obj.name.StartsWith("Silk Boss WebStrand"))boss="Silk Boss";
            else if(room=="Bay_Cave_10"&&((entry.Fsm.Name=="Grab Notify"&&state=="Grab Notify")||(obj.name=="Grab Cutscene Control"&&state=="Catch Effect")))boss="Blue Angel";

            else if((room=="Bone_East_12"||room=="Song_Tower_01"||room=="Abyss_Cocoon")&&
                    ((state=="Start Hit?"&&!bladeTrigger)||cross))
                boss=room=="Bone_East_12"?"Lace Boss1":room=="Song_Tower_01"?"Lace Boss2 New":"Lost Lace Boss";
            // Multi-wounders perform the capture before HeroController.TakeDamage.
            // Require their actual cancel and parry branches, never match arbitrary Hit states.
            bool multi=state=="Hit"&&Array.Exists(entry.Transitions,t=>t.EventName=="PARRIED")&&
                Array.Exists(entry.Transitions,t=>t.EventName=="CANCEL");
            bool direct=state=="Collide To Multihit"||state=="Start Hit?"||state=="Stab Thru"||state=="Pre Grab Check"||state=="Grab Check"&&entry.Fsm.Name=="Detect Grab"||state=="Grab"&&obj.name.StartsWith("Swamp Barnacle")||tendril||state=="Catch Hero 1"||state=="Grab Start";
            if(boss==null&&!grab&&!multi&&!direct)return false;
            // Cancel a combat capture without turning an aerial dash into a counter.
            if(p.fight.SealDash(now)||DashProtected(h))return true;
            // A zero-damage sword trigger starts a multi-hit sequence before TakeDamage.
            // Let a physical parry cancel that sequence, but never convert a body catcher.
            var fighter=obj.GetComponentInParent<HealthManager>();
            bool laceSword=fighter&&(fighter.name=="Lace Boss2 New"||fighter.name=="Lost Lace Boss"||fighter.name=="Lace Boss1")&&
                 (bladeTrigger||LaceRisingBlade(obj)||(multi&&(obj.name=="Combo Slash BodyCatcher"||obj.name=="Charge Hit"||obj.name=="Downstab Hit"||obj.name=="Combo Slash 1"||
                  obj.name=="Combo Slash 2"||obj.name=="MultiHit"||obj.name=="MultiHit Air"))||state=="Collide To Multihit");
            if(laceSword&&!p.r.Counter){
                p.ReleaseBeforeImpact(h,now);
                if(!p.r.Counter&&now>=p.r.GuardUntil&&Keys.Down(KeyConfig.Guard.Value)&&Control(h)&&
                   !p.fight.Casting&&!p.drinking&&!p.bow.Aiming&&!MovingSkill(h)&&!p.atBench)
                    p.fight.StartGuard(h,p.r,p.link,now);
                if(!p.r.Counter&&now>=p.r.GuardStart&&now<p.r.GuardUntil&&
                   (!h.cState.onGround||FrontGuard(h,obj,obj.GetComponent<Collider2D>()))){
                    int hit=1;
                    if(!Deflect(h,obj,ref hit,HazardType.ENEMY,DamagePropertyFlags.None))return true;
                }
                if(!p.r.Counter&&p.physicalCover.Covers(obj))return true;
            }
            // A body or another projectile can win the same physics step.
            // Recycle subsequent shells without paying a second counter reward.
            bool covered=p.counterCover.Covers(obj);
            if(covered){
                if(multi&&now>=p.r.GuardUntil){
                    var extraShell=obj.GetComponentInParent<ConchProjectileCollision>();
                    if(extraShell){BreakConch(extraShell);return true;}
                }
                if(!p.r.Counter||!h.cState.onGround)return true;
                // Only an overlapping body catch can still claim a throw
                // stagger here. Other contacts cannot cancel a successful
                // counter, even when the old source has already despawned.
                if(now>=p.r.GuardUntil&&(boss==null||now>=p.overlapUntil))return true;
            }
            if(!p.r.Skill(12)||!h.cState.onGround)return false;
            if(!p.r.Counter&&!p.r.ChargingGuard&&now>=p.catchEnd&&now>=p.overlapUntil)return false;
            var target=obj.GetComponentInParent<HealthManager>();
            string ownerName=boss??(tendril?"Lost Lace Boss":null);
            if(ownerName!=null&&(!target||target.name!=ownerName)){
                target=null;
                foreach(var enemy in UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsSortMode.None)){
                    if(enemy&&enemy.gameObject.scene.name==room&&enemy.name==ownerName&&!enemy.isDead&&enemy.hp>0){target=enemy;break;}
                }
                if(!target&&boss!=null)return false;
            }
            // A pooled conch has a Hit/CANCEL/PARRIED wounder on the sprite
            // and no DamageHero or EnemyBullet. Resolve ownership before rejecting
            // detached shots. Do not let scenery such as fan hazards award Qi.
            var conch=multi&&!target?obj.GetComponentInParent<ConchProjectileCollision>():null;
            if(multi&&!target)target=ShotOwner(obj);
            if(target&&(target.isDead||(target.hp<=0&&!target.hasSpecialDeath)||!target.isActiveAndEnabled))return false;
            if(!target&&!grab&&!direct&&!conch&&!obj.GetComponentInParent<EnemyBullet>()&&
               !(multi&&DetachedCombat(obj)))return false;
            if(!target&&state=="Catch Hero 1"&&!obj.GetComponentInParent<DamageHero>())return false;
            if(now<p.catchEnd&&(p.lastCatcher==obj||(target&&target==p.lastCatch))){
                if(conch)BreakConch(conch);
                return true;
            }
            // A body collider can resolve earlier in the same physics step as its catcher.
            // Preserve the successful counter without awarding qi or injury twice.
            if(target&&target==p.overlapCounter&&now<p.overlapUntil){
                p.lastCatcher=obj;p.lastCatch=target;p.catchEnd=p.overlapUntil;p.overlapUntil=0;
                if(conch)BreakConch(conch);
                if(boss!=null)p.StartCoroutine(StunAfterGrab(target,boss=="Blue Angel",boss.Contains("Lace"),target.transform.position.y));
                return true;
            }
            p.ReleaseBeforeImpact(h,now);
            if(!p.r.Counter||now<p.r.GuardStart||now>=p.r.GuardUntil)
                return covered;
            if(!h.CanTakeDamage())return false;
            double debt=p.r.Transfer;if(!p.r.Block(now,true,1))return false;
            p.counterCover.Begin(obj,KeyConfig.CounterProtectionMs,CounterRepriseMs);
            p.BeginGuardRecoil(h,obj);p.guardStop=now+Rules.CounterStopMs;
            p.fight.actions.Pose(h,"蓄力反击",now,CounterRepriseMs);
            if(p.fight.actions.Sound!=null)p.fight.actions.Sound("无量成功",h);
            p.lastCatch=target;p.lastCatcher=obj;p.catchEnd=now+Rules.CounterStopMs;
#if !GAMEPLAY_ONLY
            p.media.GuardContact(h,obj,true,false);
#endif
            if(target)p.CounterHit(h,target.gameObject,false,now,debt,boss!=null);
            if(conch)BreakConch(conch);
            if(boss==null){
                p.Logger.LogInfo("无量化解抓取 "+room+" "+obj.name+" "+entry.Fsm.Name+"/"+state+" 来源="+(target?target.name:"独立捕获体"));
                return true;
            }
            // Finish the catcher's cancel transition before sending the stun. A synchronous
            // CANCEL on the same FSM would otherwise replace Stun Start.
            p.StartCoroutine(StunAfterGrab(target,boss=="Blue Angel",boss.Contains("Lace"),target.transform.position.y));
            p.Logger.LogInfo("无量化解投技 "+room+" "+state+" "+boss);
            return true;
        }
        static System.Collections.IEnumerator StunAfterGrab(HealthManager target,bool angel,bool lace,float initialY){
            yield return null;
            if(!target||target.isDead||!target.isActiveAndEnabled||target.hp<=0||
                target.gameObject.scene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene())yield break;
            PlayMakerFSM control=null;
            foreach(var f in target.GetComponents<PlayMakerFSM>())if(f.FsmName=="Control"){control=f;break;}
            if(angel&&control){
                // The three lens attacks are separate actors. Stop their collision windows.
                foreach(var lens in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None)){
                    if(lens.gameObject.scene==target.gameObject.scene&&lens.name.StartsWith("Angel_Lense_Grab")&&
                       lens.FsmName=="Control"&&lens.ActiveStateName!="Dormant")lens.SetState("Dormant");
                }
                var body=target.GetComponent<Rigidbody2D>();
                var center=new Vector3(35f,17.28f,target.transform.position.z);
                target.transform.position=center;
                if(body){body.position=center;body.linearVelocity=Vector2.zero;}
                var mesh=target.GetComponent<MeshRenderer>();if(mesh)mesh.enabled=true;
                Physics2D.SyncTransforms();
            }
            // Stun skips Slash Slam. Retire the exact actor selected by CrossSlash Aim,
            // including its warning animation, without activating the slam hitbox.
            if(lace&&control&&(target.name=="Lace Boss1"||target.name=="Lace Boss2 New")){
                foreach(var slot in control.FsmVariables.GameObjectVariables)
                    if((slot.Name=="CrossSlash Obj"||slot.Name=="CrossSlash Energy")&&slot.Value&&slot.Value!=target.gameObject)
                        slot.Value.SetActive(false);
                var collider=target.GetComponent<Collider2D>();if(collider)collider.enabled=true;
                target.hasSpecialDeath=false;
            }
            var rb=lace?target.GetComponent<Rigidbody2D>():null;
            if(rb&&rb.bodyType==RigidbodyType2D.Kinematic)rb.bodyType=RigidbodyType2D.Dynamic;
            if(rb)rb.linearVelocity=Vector2.zero;
            // Use the native direct transition. Never synthesize a hit or touch stun thresholds.
            PlayMakerFSM stun=null;
            foreach(var f in target.GetComponents<PlayMakerFSM>())if(f.FsmName=="Stun Control"){stun=f;break;}
            if(stun){
                foreach(string key in new[]{"Hits Total","Combo Counter","Stun Damage"}){
                    var value=stun.FsmVariables.FindFsmFloat(key);
                    if(value!=null)value.Value=0f;
                }
                if(stun.isActiveAndEnabled&&stun.Fsm.GetState("Stun")!=null&&
                    !stun.ActiveStateName.StartsWith("Stun")&&(!control||!control.ActiveStateName.StartsWith("Stun")))
                    stun.SendEvent("STUN CONTROL FORCE STUN");
            }
            // Silk Boss accepts global STUN via Stun Type instead of Stun Start.
            if(control&&control.isActiveAndEnabled&&target.name=="Silk Boss"&&
               !control.ActiveStateName.Contains("Stun")&&control.Fsm.GetState("Stun Type")!=null)
                control.SendEvent("STUN");
            if(control&&control.isActiveAndEnabled&&!control.ActiveStateName.StartsWith("Stun")&&
               control.Fsm.GetState("Stun Start")!=null)control.SetState("Stun Start");
            if(!lace||!control)yield break;
            var sprite=target.GetComponent<MeshRenderer>();
            if(sprite)sprite.enabled=true;
            if(!rb)yield break;
            // Constrain only the forced airborne recoil, never a subsequent jump or phase.
            float end=Time.time+1.25f;
            while(rb&&control&&control.isActiveAndEnabled&&target&&!target.isDead&&target.hp>0&&Time.time<end&&
                  target.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()){
                string state=control.ActiveStateName;
                if(!state.StartsWith("Stun"))yield break;
                if(sprite&&!sprite.enabled)sprite.enabled=true;
                if(state!="Stun Start"&&state!="Stun Air")yield break;
                rb.simulated=true;
                if(rb.bodyType==RigidbodyType2D.Kinematic)rb.bodyType=RigidbodyType2D.Dynamic;
                if(rb.gravityScale<=0)rb.gravityScale=1;
                var speed=rb.linearVelocity;
                speed.x=Mathf.Clamp(speed.x,-9,9);
                speed.y=Mathf.Min(speed.y,rb.position.y>initialY+2f?-4f:8f);
                rb.linearVelocity=speed;
                yield return new WaitForFixedUpdate();
            }
        }
        static bool GrabCheck(HutongGames.PlayMaker.Actions.CanHeroBeGrabbed __instance){
            if(__instance.cannotTakeDmgEvent==null||!BreakState(__instance.State,true))return true;
            __instance.Fsm.Event(__instance.eventTarget,__instance.cannotTakeDmgEvent);__instance.Finish();return false;
        }
        static bool GrabCheckV2(HutongGames.PlayMaker.Actions.CanHeroBeGrabbedV2 __instance){
            if(__instance.Fsm.Name=="Grab Notify"||__instance.cannotTakeDmgEvent==null||!BreakState(__instance.State,true))return true;
            __instance.Fsm.Event(__instance.eventTarget,__instance.cannotTakeDmgEvent);__instance.Finish();return false;
        }
        static bool GrabSubroutine(HutongGames.PlayMaker.Actions.RunFSM __instance){
            string key=__instance.State.Name;
            if((key!="Pre Grab Check"&&key!="Grab Check"&&key!="Grab"&&key!="Catch Hero 1"&&key!="Grab Start")||!Array.Exists(__instance.State.Transitions,t=>t.EventName=="CANCEL")||
               !BreakState(__instance.State))return true;
            __instance.Fsm.Event("CANCEL");__instance.Finish();return false;
        }
        // Water Stun restarts the captain's stun meter immediately. A second
        // stagger can bypass Water Exit Leap, the state that normally releases
        // the position writer. Do this before the new vertical impulse, not
        // after a timeout: the next surface contact must be a fresh entry.
        HutongGames.PlayMaker.Fsm captainLeavingWater;
        HealthManager pendingCaptainFinish;
        static void CaptainPhase(HutongGames.PlayMaker.FsmState entry){
            var fsm=entry.Fsm;
            if(!live||!live.enabledMode||live.probe||fsm==null)return;
            var captain=fsm.GameObject;
            if(!captain||captain.name!="Bay Pirate Boss")return;
            if(entry.Name=="Stay Alive"&&fsm.Name=="Death Check"&&captain.scene.name=="Bay_Treasure_Island"){
                var hp=captain.GetComponent<HealthManager>();
                if(hp&&hp.hasSpecialDeath&&live.pendingCaptainFinish!=hp){
                    live.pendingCaptainFinish=hp;
                    live.StartCoroutine(live.RetryCaptainFinish(hp,fsm));
                }
                return;
            }
            if(fsm.Name!="Control")return;
            if(entry.Name=="Death Type")live.pendingCaptainFinish=null;
            if(entry.Name=="Water Exit Leap"){
                live.captainLeavingWater=fsm;
                return;
            }
            live.captainLeavingWater=null;
            var follow=FSMUtility.LocateFSM(captain,"Follow Surface");
            if(!follow||!follow.isActiveAndEnabled||follow.Fsm.ActiveState==null)return;
            if(follow.ActiveStateName=="Follow Surface"||follow.ActiveStateName=="Rise To Surface")
                follow.SendEvent("EXIT WATER");
        }
        // Death Check refuses a finish beyond the deck edges. Stay Alive adds
        // five HP, which may still leave a large seal hit below zero. Honor any
        // positive recovery. Only re-submit a rejected finish on solid ground
        // inside the host's actual limits. Never set HP or force a quest flag.
        System.Collections.IEnumerator RetryCaptainFinish(HealthManager hp,HutongGames.PlayMaker.Fsm check){
            yield return null;
            var state=check.GetState("In Bounds Check");
            HutongGames.PlayMaker.Actions.FloatInRange limits=null;
            if(state!=null)foreach(var action in state.Actions){
                limits=action as HutongGames.PlayMaker.Actions.FloatInRange;
                if(limits!=null)break;
            }
            var box=hp?hp.GetComponent<Collider2D>():null;
            while(hp&&hp==pendingCaptainFinish&&!hp.isDead&&hp.hp<=0&&hp.isActiveAndEnabled&&
                  enabledMode&&box&&limits!=null){
                var pos=hp.transform.position;
                if(box.enabled&&check.ActiveStateName=="Idle"&&pos.x>limits.lowerValue.Value&&pos.x<limits.upperValue.Value){
                    var foot=new Vector2(pos.x,box.bounds.min.y+.18f);
                    if(Physics2D.Raycast(foot,Vector2.down,.45f,1<<(int)PhysLayers.TERRAIN)){
                        pendingCaptainFinish=null;
                        check.Event("ZERO HP");
                        yield break;
                    }
                }
                yield return null;
            }
            if(pendingCaptainFinish==hp)pendingCaptainFinish=null;
        }
        // In the island fight the sea rises during combat. A very early
        // stagger can put the take-off point more than one jump below the
        // deck. Use the live terrain and the native leap velocity, leaving
        // ordinary jumps, hits, damage and both ending sequences to Control.
        static void ReturnToDeck(HutongGames.PlayMaker.Fsm fsm){
            var captain=fsm.GameObject;
            if(!captain||captain.scene.name!="Bay_Treasure_Island")return;
            var control=FSMUtility.LocateFSM(captain,"Control");
            if(!control||control.Fsm!=fsm)return;
            var vars=control.FsmVariables;
            var lo=vars.FindFsmFloat("Arena Min X");var hi=vars.FindFsmFloat("Arena Max X");
            var vx=vars.FindFsmFloat("Velocity X");
            var body=captain.GetComponent<Rigidbody2D>();
            if(!body||lo==null||hi==null||vx==null||hi.Value-lo.Value<10)return;
            var from=body.position;var velocity=body.linearVelocity;
            float gravity=-Physics2D.gravity.y*body.gravityScale;
            if(gravity<=0||velocity.y<=0)return;
            // The two arena bounds are also the edges of the solid deck.
            float middle=(lo.Value+hi.Value)*.5f;
            var deck=Physics2D.Raycast(new Vector2(middle,from.y+38),Vector2.down,38,1<<(int)PhysLayers.TERRAIN);
            if(!deck.collider)return;
            var box=captain.GetComponent<Collider2D>();
            float feet=box&&box.enabled?Mathf.Clamp(from.y-box.bounds.min.y,0,4):3;
            float rise=deck.point.y+feet-from.y;
            float peak=velocity.y*velocity.y/(2*gravity);
            if(rise+1<peak)return;
            // Aim a few units inside the nearer edge so the return can land
            // without intersecting the side of the platform on the way up.
            float high=rise+6;
            velocity.y=Mathf.Sqrt(2*gravity*high)+gravity*Time.fixedDeltaTime*.5f;
            float seconds=(velocity.y+Mathf.Sqrt(2*gravity*(high-rise)))/gravity;
            float target=Mathf.Clamp(from.x,lo.Value+5,hi.Value-5);
            velocity.x=(target-from.x)/seconds;
            vx.Value=velocity.x*(captain.transform.localScale.x>0?1:-1);
            body.linearVelocity=velocity;
        }
        // Multi-wounders call the hero before their later damage check.
        static bool BeforeMultiHit(HutongGames.PlayMaker.FsmState __instance){
            var entry=__instance;
            if(entry!=null&&!ReferenceEquals(live,null)&&live.fight.Binding)live.fight.BeforePhase(entry.Fsm);
            if(entry!=null&&(entry.Name=="Stun Start"||entry.Name=="Stun Off Edge"||entry.Name=="Death Type"||entry.Name=="Stay Alive"||entry.Name=="Water Exit Leap"))
                CaptainPhase(entry);
            if(entry!=null&&!ReferenceEquals(live,null)&&live.captainLeavingWater!=null&&live.captainLeavingWater==entry.Fsm&&entry.Name!="Water Exit Leap"){
                live.captainLeavingWater=null;
                if(entry.Name=="In Air"&&live.enabledMode&&!live.probe)ReturnToDeck(entry.Fsm);
            }
            if(entry==null||entry.Name!="Hit"||!Array.Exists(entry.Transitions,t=>t.EventName=="PARRIED")||
               !Array.Exists(entry.Transitions,t=>t.EventName=="CANCEL")||!BreakState(entry))return true;
            __instance.Fsm.Event("CANCEL");return false;
        }
        static bool CombatCatch(HutongGames.PlayMaker.Actions.CanHeroTakeDamage __instance){
            if(__instance.cannotTakeDmgEvent==null||!BreakState(__instance.State))return true;
            __instance.Fsm.Event(__instance.eventTarget,__instance.cannotTakeDmgEvent);__instance.Finish();return false;
        }
        // A strand can keep executing its notification actions in the same FSM tick as CANCEL.
        static bool AllowStrandSignal(HutongGames.PlayMaker.FsmStateAction action){
            if(!live||!live.enabledMode||action.State==null||action.State.Name!="Catch Hero"||!action.Owner||
               action.Owner.scene.name!="Cradle_03"||!action.Owner.name.StartsWith("Silk Boss WebStrand",StringComparison.Ordinal)||
               live.clock.ElapsedMilliseconds>=live.catchEnd||!live.lastCatch||live.lastCatch.name!="Silk Boss"||
               live.lastCatch.gameObject.scene!=action.Owner.scene)return true;
            live.Logger.LogInfo("无量取消丝线后续 "+action.GetType().Name);
            action.Finish();return false;
        }
        static bool StrandEntry(HutongGames.PlayMaker.Actions.SendEventByName __instance){
            return AllowStrandSignal(__instance);
        }
        int stoppedLensScene;
        float stoppedLensUntil;
        static bool CatchEntry(HutongGames.PlayMaker.Actions.SendEventToRegister __instance){
            if(!AllowStrandSignal(__instance))return false;
            // Stop HORNET CAUGHT itself, before the sequence queues the delayed camera grab.
            if(__instance.State.Name!="Grab Notify"||__instance.Fsm.Name!="Grab Notify"||
               !__instance.Owner||__instance.Owner.scene.name!="Bay_Cave_10")return true;
            // Several lenses may notify in the same physics tick, after Block consumes the guard.
            if(!live||live.stoppedLensScene!=__instance.Owner.scene.handle||Time.time>=live.stoppedLensUntil){
                if(!BreakState(__instance.State))return true;
                live.stoppedLensScene=__instance.Owner.scene.handle;
                live.stoppedLensUntil=Time.time+2.5f;
            }
            live.Logger.LogInfo("取消镜头捕获 "+__instance.Owner.transform.position);
            __instance.Finish();return false;
        }
        static void CancelBinding(HeroController __instance){
#if !GAMEPLAY_ONLY
            var p=Active(__instance);if(p)p.media.StopPreparation();
#endif
        }
#if !GAMEPLAY_ONLY
        static void HeroClip(AudioSource output,AudioClip clip,float volume){
            var p=live;
            if(p&&p.enabledMode&&!p.probe&&p.media!=null){
                var selected=p.media.VoiceClip(clip);
                if(selected!=clip){output.PlayOneShot(selected,volume);return;}
                if(p.media.Replaced(clip)||ActorAudio.Weak(clip)){SkippedHeroClips++;return;}
            }
            output.PlayOneShot(clip,volume*WorldGain());
        }
        // Substitute just the sample. Leave FSM events, mix group, pitch,
        // delays, source lifetime and the probability of playing untouched.
        static void SceneClip(AudioSource output,AudioClip clip,float volume){
            var p=live;
            if(p&&p.enabledMode&&!p.probe&&p.media!=null)clip=p.media.VoiceClip(clip);
            output.PlayOneShot(clip,volume);
        }
        static void SceneClipDefault(AudioSource output,AudioClip clip){SceneClip(output,clip,1);}
        static void ScenePoint(AudioClip clip,Vector3 position,float gain){
            var p=live;
            if(p&&p.enabledMode&&!p.probe&&p.media!=null)clip=p.media.VoiceClip(clip);
            AudioSource.PlayClipAtPoint(clip,position,gain);
        }
        static void ScenePointDefault(AudioClip clip,Vector3 position){ScenePoint(clip,position,1);}
        static void SetSceneClip(AudioSource output,AudioClip clip){
            var p=live;
            if(p&&p.enabledMode&&!p.probe&&p.media!=null&&p.media.SceneCast.SwapClip(output,clip))return;
            output.clip=clip;
        }
        // This one table is shared with a named Lace asset. Never substitute
        // the boss's use of the same recording.
        readonly Dictionary<RandomAudioClipTable,bool> retortSources=new Dictionary<RandomAudioClipTable,bool>();
        static void RetortVoice(RandomAudioClipTable __instance,ref AudioClip __result){
            var p=live;
            if(!p||!p.enabledMode||p.probe||p.media==null||!__result||!__instance)return;
            bool response;
            if(!p.retortSources.TryGetValue(__instance,out response)){
                if(p.retortSources.Count>=768)p.retortSources.Clear();
                response=__instance.name=="Retort Hornet Voice";
                p.retortSources[__instance]=response;
            }
            if(response)__result=p.media.VoiceClip(__result,true);
        }
        void PatchSceneSound(){
            var asm=typeof(HeroController).Assembly;
            var bind=new HarmonyMethod(typeof(Mod),"HeroClipCalls");
            foreach(string name in new[]{
                "RandomAudioClipTable","RandomAudioClipTableExtensions","NPCSpeakingAudio","AudioEventAnimationEvents",
                "PlayRandomAudioClip","PlayRandomAudioEvent","Actions.AudioPlayerOneShot","Actions.AudioPlayerOneShotSingle",
                "Actions.AudioPlayerOneShotSingleV2","Actions.AudioPlayRandom","Actions.AudioPlayRandomSingle",
                "Actions.AudioPlayRandomVoice","Actions.AudioPlay","Actions.AudioPlayV2","Actions.AudioPlaySimple",
                "Actions.AudioPlaySimpleBool","Actions.AudioPlaySimpleV2","Actions.AudioPlayDelay",
                "Actions.PlayOneShotOnAudioSource","Actions.LoopAudioClipInState","Actions.SetAudioClip",
                "Actions.SetRandomAudioClipFromTable","Actions.AudioSyncAction","Actions.PlaySound","Actions.PlayRandomSound"}){
                var type=asm.GetType(name.StartsWith("Actions.",StringComparison.Ordinal)?"HutongGames.PlayMaker."+name:name);
                if(type==null)continue;
                foreach(var method in AccessTools.GetDeclaredMethods(type)){
                    if(method.GetMethodBody()==null)continue;
                    switch(method.Name){
                        case "PlayOneShotUnsafe":case "SpawnAndPlayOneShot":case "PlayVoice":case "PlayAudioEvent":
                        case "Play":case "DoPlayRandomClip":case "OnEnter":case "DoPlay":case "DoSet":case "DoPlaySound":
                            patch.Patch(method,transpiler:bind);break;
                        case "SelectClip":
                            if(type==typeof(RandomAudioClipTable))patch.Patch(method,postfix:new HarmonyMethod(typeof(Mod),"RetortVoice"));
                            break;
                    }
                }
            }
        }
        static void HeroClipDefault(AudioSource output,AudioClip clip){HeroClip(output,clip,1);}
        static bool HeroSpeech(RandomAudioClipTable __0){
            var p=live;
            if(!p||!p.enabledMode||p.probe||p.media==null||!__0)return true;
            // Known dialogue goes through the host voice mixer and its own
            // scheduling. Only third-party hero tables need a fallback.
            string n=__0.name.ToLowerInvariant();
            if(n.StartsWith("talk hornet voice",StringComparison.Ordinal)||n=="hornet_talk_memory")return true;
            string cue=n.Contains("hurt")||n.Contains("weak")?"虚弱语音":
                n.Contains("sigh")?"叹息":n.Contains("question")?"疑问":n.Contains("think")?"思索":"应答";
            return !p.media.Speak(cue);
        }
        static GameObject JumpVisual(GameObject template,Transform parent,Vector3 position){
            var h=HeroController.UnsafeInstance;
            var p=Active(h);
            if(p&&p.media.AirJumpFx(h))return null;
            return ObjectPoolExtensions.Spawn(template,parent,position);
        }
        static GameObject HazardVisual(GameObject template){
            var obj=ObjectPoolExtensions.Spawn(template);
            // DieFromHazard disables the hero and spawns an animated body.
            // Leave the child splash, piercing, lightning and steam intact.
            if(obj&&live&&!live.probe&&live.media!=null)live.media.SceneCast.RegisterHazard(obj);
            return obj;
        }
        static IEnumerable<CodeInstruction> HeroClipCalls(IEnumerable<CodeInstruction> instructions,System.Reflection.MethodBase __originalMethod){
            var hazard=__originalMethod.DeclaringType.Name.StartsWith("<DieFromHazard>");
            var type=__originalMethod.DeclaringType;
            bool core=hazard||type==typeof(HeroController)||type==typeof(AudioEvent)||type==typeof(AudioEventRandom);
            var set=AccessTools.PropertySetter(typeof(AudioSource),"clip");
            var jumpSpawn=__originalMethod.Name=="DoDoubleJump"?AccessTools.Method(typeof(ObjectPoolExtensions),"Spawn",new[]{typeof(GameObject),typeof(Transform),typeof(Vector3)}):null;
            var single=AccessTools.Method(typeof(AudioSource),"PlayOneShot",new[]{typeof(AudioClip)});
            var one=AccessTools.Method(typeof(AudioSource),"PlayOneShot",new[]{typeof(AudioClip),typeof(float)});
            var point=AccessTools.Method(typeof(AudioSource),"PlayClipAtPoint",new[]{typeof(AudioClip),typeof(Vector3),typeof(float)});
            var pointDefault=AccessTools.Method(typeof(AudioSource),"PlayClipAtPoint",new[]{typeof(AudioClip),typeof(Vector3)});
            foreach(var ins in instructions){
                var call=ins.operand as System.Reflection.MethodInfo;
                if(hazard&&call!=null&&call.DeclaringType==typeof(ObjectPoolExtensions)&&call.Name=="Spawn"&&call.ReturnType==typeof(GameObject)&&call.GetParameters().Length==1&&call.GetParameters()[0].ParameterType==typeof(GameObject)){
                    ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),"HazardVisual");
                }
                else if(jumpSpawn!=null&&ins.Calls(jumpSpawn)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),"JumpVisual");}
                else if(ins.Calls(set)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),"SetSceneClip");}
                else if(ins.Calls(point)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),"ScenePoint");}
                else if(ins.Calls(pointDefault)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),"ScenePointDefault");}
                else if(ins.Calls(single)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),core?"HeroClipDefault":"SceneClipDefault");}
                else if(ins.Calls(one)){ins.opcode=OpCodes.Call;ins.operand=AccessTools.Method(typeof(Mod),core?"HeroClip":"SceneClip");}
                yield return ins;
            }
        }
        static bool BindSound(HutongGames.PlayMaker.FsmStateAction __instance){
            var fsm=__instance.Fsm;
            if(fsm==null||fsm.Name!="Bind"||!__instance.Owner)return true;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);
            if(!p||!p.media.HasMedicine||__instance.Owner.GetComponentInParent<HeroController>()!=h||
                h.cState.isInCutsceneMovement||h.cState.isCaptured)return true;
            switch(__instance.State.Name){
                case "Bind Ground":case "Bind Air":case "Binding":case "Bind Burst":
                case "Bind Start":case "Check Grounded":case "Remove Silk?":
                    p.media.ReplaceBinding(h);__instance.Finish();return false;
                default:return true;
            }
        }
#endif
#if !GAMEPLAY_ONLY
        // Preserve ReceiveHitEffect, damage callbacks, stagger and enemy flashes.
        // The profile section alone spawns Silk's blood, DamageSounds and flings.
        public static int DirectRoutes,SkippedDirect;
        static bool ReplaceDirect(HitInstance hit){
            if(Fight.ownHits<=0||!hit.IsHeroDamage)return false;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);
            if(!p||hit.Source!=h.gameObject||!p.media.IsReplaced)return false;
            SkippedDirect++;
            return true;
        }
        static AudioSource DirectAt(ref AudioEvent cue,Vector3 at,Action done,HitInstance hit){
            return ReplaceDirect(hit)?null:cue.SpawnAndPlayOneShot(at,done);
        }
        static AudioSource DirectPrefab(ref AudioEvent cue,AudioSource prefab,Vector3 at,Action done,HitInstance hit){
            return ReplaceDirect(hit)?null:cue.SpawnAndPlayOneShot(prefab,at,done);
        }
        // Patch only direct one-shots inside these receivers. Keep the hit event,
        // sprite flash, AI reactions, death audio and every unrelated AudioEvent.
        static IEnumerable<CodeInstruction> DirectHitCalls(IEnumerable<CodeInstruction> instructions){
            var at=AccessTools.Method(typeof(AudioEvent),"SpawnAndPlayOneShot",new[]{typeof(Vector3),typeof(Action)});
            var prefab=AccessTools.Method(typeof(AudioEvent),"SpawnAndPlayOneShot",new[]{typeof(AudioSource),typeof(Vector3),typeof(Action)});
            foreach(var ins in instructions){
                if(ins.Calls(at)||ins.Calls(prefab)){
                    var arg=new CodeInstruction(OpCodes.Ldarg_1);
                    arg.labels.AddRange(ins.labels);ins.labels.Clear();
                    yield return arg;
                    ins.operand=AccessTools.Method(typeof(Mod),ins.Calls(at)?"DirectAt":"DirectPrefab");
                }
                yield return ins;
            }
        }
        void InstallDirectHitAudio(){
            foreach(var type in new[]{typeof(EnemyHitEffectsBasic),typeof(EnemyHitEffectsRegular),
                typeof(EnemyHitEffectsArmoured),typeof(EnemyHitEffectsGhost),typeof(EnemyHitEffectsBlackKnight),
                typeof(EnemyHitEffectsShade),typeof(InfectedEnemyEffects)}){
                var args=type==typeof(EnemyHitEffectsBasic)||type==typeof(EnemyHitEffectsRegular)?
                    new[]{typeof(HitInstance),typeof(Vector2)}:new[]{typeof(HitInstance)};
                var receive=AccessTools.DeclaredMethod(type,"ReceiveHitEffect",args);
                if(receive==null){Logger.LogWarning("受击声音入口缺失 "+type.Name);continue;}
                patch.Patch(receive,transpiler:new HarmonyMethod(typeof(Mod),"DirectHitCalls"));
                DirectRoutes++;
            }
            Logger.LogInfo("直接受击声音路由 "+DirectRoutes);
        }
        public static int SkippedProfiles,SkippedSounds,SkippedSlashes;
        // The ray check knows its result before the throw has started. Only
        // replace that needle's early slash. Damage and the wall sound still
        // run on the original clock. The butterfly shows contact on arrival.
        static bool HookWallImpact(HutongGames.PlayMaker.Actions.SpawnObjectFromGlobalPool __instance){
            if(__instance.State==null||__instance.State.Name!="Hit Wall"||
               __instance.gameObject==null||!__instance.gameObject.Value||
               __instance.gameObject.Value.name!="Nail Terrain Hit Effect")return true;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);if(!p||!p.media.IsReplaced||!p.media.SceneCast.HasButterfly)return true;
            var hook=HookController(h);
            if(!hook||hook.Fsm!=__instance.Fsm)return true;
            __instance.Finish();
            return false;
        }
        static bool HookEnemyImpact(GameObject source){
            if(!source||source.name!="Harpoon Damager")return false;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);if(!p||!p.media.IsReplaced||!p.media.SceneCast.HasButterfly)return false;
            var hook=HookController(h);
            if(!hook||!hook.isActiveAndEnabled)return false;
            var damager=hook.FsmVariables.FindFsmGameObject("Harpoon Damager");
            return damager!=null&&damager.Value==source;
        }
        static void BeforeImpact(HitInstance __0,ref GameObject ___slashImpactPrefab,out GameObject __state){
            __state=null;
            if(!__0.IsHeroDamage||!___slashImpactPrefab)return;
            if(Fight.ownHits==0){
                if(!HookEnemyImpact(__0.Source))return;
            }else{
                var h=HeroController.UnsafeInstance;var p=Active(h);
                if(!p||__0.Source!=h.gameObject||!p.media.IsReplaced)return;
            }
            __state=___slashImpactPrefab;___slashImpactPrefab=null;SkippedSlashes++;
        }
        static void AfterImpact(ref GameObject ___slashImpactPrefab,GameObject __state){
            if(__state)___slashImpactPrefab=__state;
        }
        static bool OriginalContact(object __instance,HitInstance __2){
            if(Fight.ownHits==0||!__2.IsHeroDamage)return true;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);
            if(!p||__2.Source!=h.gameObject||!p.media.IsReplaced)return true;
            SkippedProfiles++;
            var sounds=AccessTools.Field(__instance.GetType(),"DamageSounds").GetValue(__instance) as Array;
            if(sounds!=null&&sounds.Length>0)SkippedSounds++;
            return false;
        }
#endif
        static void MoreDrops(ref int smallGeoCount,ref int mediumGeoCount,ref int largeGeoCount,
                              ref int largeSmoothGeoCount,ref int shellShardCount){
            var p=Active(HeroController.UnsafeInstance);if(!p)return;
            var r=p.r;
            smallGeoCount=r.DropCount(0,smallGeoCount);
            mediumGeoCount=r.DropCount(1,mediumGeoCount);
            largeGeoCount=r.DropCount(2,largeGeoCount);
            largeSmoothGeoCount=r.DropCount(3,largeSmoothGeoCount);
            shellShardCount=r.DropCount(4,shellShardCount);
        }
        void Effects(){
            patch.Patch(AccessTools.DeclaredMethod(typeof(HealthManager),"SpawnCurrency"),
                prefix:new HarmonyMethod(typeof(Mod),"MoreDrops"));
#if !GAMEPLAY_ONLY
            patch.Patch(AccessTools.DeclaredMethod(typeof(HutongGames.PlayMaker.Actions.SpawnObjectFromGlobalPool),"OnEnter"),
                prefix:new HarmonyMethod(typeof(Mod),"HookWallImpact"));
            patch.Patch(AccessTools.DeclaredMethod(typeof(HealthManager),"TakeDamage",new[]{typeof(HitInstance)}),
                prefix:new HarmonyMethod(typeof(Mod),"BeforeImpact"),finalizer:new HarmonyMethod(typeof(Mod),"AfterImpact"));
            InstallDirectHitAudio();
            var section=AccessTools.Inner(typeof(EnemyHitEffectsProfile),"ProfileSection");
            patch.Patch(AccessTools.DeclaredMethod(section,"SpawnEffects"),prefix:new HarmonyMethod(typeof(Mod),"OriginalContact"));
            foreach(var name in new[]{"HutongGames.PlayMaker.Actions.PlayRandomAudioClipTable","HutongGames.PlayMaker.Actions.AudioPlaySimpleBool","HutongGames.PlayMaker.Actions.AudioPlayInState",
                    "HutongGames.PlayMaker.Actions.AudioPlayerOneShotSingle","PlayAudioEventBase"}){
                var type=AccessTools.TypeByName(name);
                var onEnter=type==null?null:AccessTools.DeclaredMethod(type,"OnEnter");
                if(onEnter!=null)patch.Patch(onEnter,prefix:new HarmonyMethod(typeof(Mod),"BindSound"));
            }
#endif
            if(Progress.Campaign){
                patch.Patch(AccessTools.Method(typeof(BlackThreadState),"HandleDamagerSpawn"),postfix:new HarmonyMethod(typeof(Mod),"RememberDamager"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.CanHeroBeGrabbed),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"GrabCheck"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.CanHeroBeGrabbedV2),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"GrabCheckV2"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.RunFSM),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"GrabSubroutine"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.FsmState),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"BeforeMultiHit"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.CanHeroTakeDamage),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"CombatCatch"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.SendEventByName),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"StrandEntry"));
                patch.Patch(AccessTools.Method(typeof(HutongGames.PlayMaker.Actions.SendEventToRegister),"OnEnter"),prefix:new HarmonyMethod(typeof(Mod),"CatchEntry"));
            }
            patch.Patch(AccessTools.Method(typeof(HeroController),"BindInterrupted"),postfix:new HarmonyMethod(typeof(Mod),"CancelBinding"));

            patch.Patch(AccessTools.Method(typeof(HeroController),"CocoonBroken",new[]{typeof(bool),typeof(bool)}),
                prefix:new HarmonyMethod(typeof(Mod),"CocoonBefore"),postfix:new HarmonyMethod(typeof(Mod),"CocoonAfter"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"GetRunSpeed"),postfix:new HarmonyMethod(typeof(Mod),"RunSpeed"));
            patch.Patch(AccessTools.Method(typeof(TimeLimitSetV2),"DoAction"),postfix:new HarmonyMethod(typeof(Mod),"FastBind"));
            patch.Patch(AccessTools.Method(typeof(HeroController),"BindCompleted"),postfix:new HarmonyMethod(typeof(Mod),"Bound"));
        }
        static void RunSpeed(HeroController __instance,ref float __result){
            var p=Active(__instance);
            if(p&&p.r.Skill(6)&&__instance.cState.onGround&&__instance.cState.isSprinting&&!__instance.controlReqlinquished)__result*=KeyConfig.SolDash?1.3f:1.12f;
        }
        static void CocoonBefore(HeroController __instance,out bool __state){
            var p=Active(__instance);if(p)p.fight.actions.SaveFinisher(p.clock.ElapsedMilliseconds);
            __state=p && (p.player.IsSilkSpoolBroken || !string.IsNullOrEmpty(p.player.HeroCorpseScene)||__instance.PendingCocoonBreak);
        }
        static void CocoonAfter(HeroController __instance,bool __state){
            var p=Active(__instance);
            if(!p||!__state||!string.IsNullOrEmpty(p.player.HeroCorpseScene)||__instance.cState.dead)return;
            if(p.fight.actions.Sound!=null)p.fight.actions.Sound("收魂",__instance);
            if(p.r.Skill(14))__instance.AddHealth(1);
            if(!p.r.Confiscated&&p.r.Skill(21)){
                p.SyncBow();
                if(p.bow.Unlocked&&p.bow.GainAmmo(1)>0){
                    p.SaveBow();
#if !GAMEPLAY_ONLY
                    p.media.ArrowReturn(Fight.Origin(__instance)+Vector2.up*1.5f);
#endif
                }
            }
        }
        static void FastBind(TimeLimitSetV2 __instance){
            var a=__instance;
            if(a.StoreValue==null||a.StoreValue.Name!="Bind Time Limit"||a.TimeDelay==null||a.TimeDelay.Name!="Bind Time")return;
            var h=HeroController.UnsafeInstance;
            var p=Active(h);
            if(!p||!p.r.Jade(5)||a.Fsm==null||a.Fsm.Name!="Bind"||!a.Owner||a.Owner.GetComponentInParent<HeroController>()!=h)return;
            float time=a.TimeDelay.Value;
            if(time>0&&Mathf.Abs((a.StoreValue.Value-Time.time)-time)<.005f)a.StoreValue.Value=Time.time+time*.75f;
        }
        static void Bound(HeroController __instance){
            var p=Active(__instance);
            if(!p||p.r.GearLocked||p.r.Maggoted||__instance.cState.isMaggoted)return;
            if(p&&p.r.Jade(4))p.bonusHeal=p.clock.ElapsedMilliseconds+1600;
            if(p&&p.r.Jade(5))p.r.Soothe(4);
        }
        static bool DashPressed(){
            var keys=SolKeys();return keys!=null&&keys.Dash.WasPressed;
        }
        static readonly System.Reflection.FieldInfo recoilTime=AccessTools.Field(typeof(HeroController),"recoilTimer");
        static void RequestQuickRise(HeroController h){
            var s=h.cState;
            // In no_input HeroController.Update checks recoiling BEFORE it restores
            // the previous or airborne state. Let that branch own the entire exit,
            // including the revenge window. Never take control from story/grab FSMs.
            if(h.hero_state!=ActorStates.no_input||h.controlReqlinquished||s.isCaptured||
               s.dead||s.hazardDeath||s.hazardRespawning||s.isPaused||s.transitioning||
               s.isInCutsceneMovement||!s.recoiling||s.recoilFrozen)return;
            if(recoilTime!=null&&recoilTime.FieldType==typeof(float)&&!recoilTime.IsInitOnly)
                recoilTime.SetValue(h,h.RECOIL_DURATION);
        }
        bool DownDash(HeroController h){
            var s=h.cState;
            return !KeyConfig.SolDash&&r.Jade(3)&&!s.onGround&&!s.wallSliding&&!s.swimming&&!s.recoiling&&!s.isCaptured&&!s.transitioning&&
                !fight.Casting&&!drinking&&!r.Holding&&!s.attacking&&!bow.Aiming&&
                DownInput()&&DashPressed();
        }
        void Passives(HeroController h,long now){
            r.HealthPoints=Math.Max(1,Progress.Hp(player)*24-(int)Math.Round(r.MissingTenths*2.4));
            r.Tick(now);
#if !GAMEPLAY_ONLY

#endif
            if(reviveAt>0&&Time.time>=reviveAt){
                reviveAt=0;
                if(player.health>0&&Progress.Hp(player)<Progress.Limit(player))Progress.Heal(h,1);
#if !GAMEPLAY_ONLY
                media.RecoverInjury();
#endif
            }
            var s=h.cState;
            if(s.onGround)kicked=false;
            if(bonusHeal!=0&&now>=bonusHeal){bonusHeal=0;if(player.health>0&&r.HealTenths(5,Progress.Limit(player)-Progress.Hp(player))!=0)Progress.Heal(h,1);}
            if(s.recoiling&&!s.recoilFrozen&&r.Skill(13)&&DashPressed())RequestQuickRise(h);
            if(!Control(h))return;
            if(DownDash(h)){
                var body=h.GetComponent<Rigidbody2D>();
                if(body){
                    body.linearVelocity=new Vector2(body.linearVelocity.x,-Mathf.Abs(h.MAX_FALL_VELOCITY));
                    fight.actions.Pose(h,"速落",now,400);
                }
            }
            if(r.Jade(13)&&now>=magnetTick){
                magnetTick=now+160;
                foreach(var coin in UnityEngine.Object.FindObjectsByType<GeoControl>(FindObjectsSortMode.None)){
                    if(!coin.isActiveAndEnabled)continue;
                    var to=h.transform.position-coin.transform.position;
                    if(to.sqrMagnitude>36||to.sqrMagnitude<.2f||Physics2D.Linecast(h.transform.position,coin.transform.position,1<<(int)PhysLayers.TERRAIN))continue;
                    var body=coin.GetComponent<Rigidbody2D>();
                    if(body&&body.simulated&&body.bodyType==RigidbodyType2D.Dynamic)body.linearVelocity=(Vector2)to.normalized*14;
                }
            }
        }
        // The normal spinning shell is a DamageHero child, whereas the
        // heavy one is a multi-wounder. Both are recycled by the same event.
        static void BreakConch(ConchProjectileCollision shell){
            if(!shell||!shell.isActiveAndEnabled)return;
            var control=FSMUtility.LocateFSM(shell.gameObject,"Control");
            if(!control||!control.isActiveAndEnabled)return;
            var state=control.ActiveStateName;
            if(state!="Break"&&state!="Break SFX"&&state!="Recycle")
                control.SendEvent("PROJECTILE BREAK");
        }
        void ReturnShot(HeroController h,Component incoming,Vector2 velocity,double power){
            var config=new BowFlightConfig{
                TerrainMask=(1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN),
                EnemyMask=1<<(int)PhysLayers.ENEMIES,CloudMaxTargets=1,
                Speed=velocity.magnitude,CollisionRadius=.18f,MaxDistance=18,Lifetime=2f};
            var shot=new BowShot(new BowProfile(BowMode.Cloud,1),0,false,Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg);
            flights.RemoveAll(f=>!f);
            bool internalOnly=r.Counter;
            var flight=BowProjectile.Spawn(shot,incoming.transform.position,h.gameObject,config,null,null,
                (enemy,impact)=>{if(internalOnly)fight.WoundEnemy(enemy,power);else ArrowDamage(enemy,impact,(int)Math.Round(power,MidpointRounding.AwayFromZero));},null,null,null);
            flight.name="羿·弹反";flights.Add(flight);
            // Copy only the visible frame. The pooled hostile collider and scripts stay on the original.
            var src=incoming.GetComponentInChildren<MeshRenderer>();
            var filter=src?src.GetComponent<MeshFilter>():null;
            if(!filter||!filter.sharedMesh)return;
            var leaf=new GameObject("弹体");leaf.layer=src.gameObject.layer;
            leaf.transform.SetParent(flight.transform,false);
            leaf.transform.rotation=Quaternion.Euler(0,0,180)*src.transform.rotation;
            leaf.transform.localScale=src.transform.lossyScale;
            var snapshot=UnityEngine.Object.Instantiate(filter.sharedMesh);
            UnityEngine.Object.Destroy(snapshot,config.Lifetime+.1f);
            leaf.AddComponent<MeshFilter>().sharedMesh=snapshot;
            var render=leaf.AddComponent<MeshRenderer>();render.sharedMaterials=src.sharedMaterials;
            render.sortingLayerID=src.sortingLayerID;render.sortingOrder=src.sortingOrder;
        }
        // Detached projectiles lose their parent when rented from the scene pool.
        // All twelve PlayMaker spawn/fling actions pass their actual source here.
        sealed class ShotOrigin:MonoBehaviour {
            public HealthManager enemy;
            void OnDisable(){enemy=null;}
        }
        static void RememberDamager(GameObject owner,GameObject spawned){
            if(!spawned||!live||live.probe)return;
            var tag=spawned.GetComponent<ShotOrigin>();
            if(tag)tag.enemy=null;
            if(!owner)return;
            var enemy=owner.GetComponentInParent<HealthManager>();
            if(!enemy){
                var parent=owner.GetComponentInParent<ShotOrigin>();
                if(parent)enemy=parent.enemy;
            }
            if(!enemy||enemy.isDead||enemy.hp<=0||enemy.gameObject==spawned)return;
            if(!spawned.GetComponentInChildren<DamageHero>(true)&&!spawned.GetComponent<ConchProjectileCollision>()&&
               !HasCombatWounder(spawned))return;
            if(!tag)tag=spawned.AddComponent<ShotOrigin>();
            tag.enemy=enemy;
        }
        // A wounder can live in a prefab template without any serialized Hit
        // state on the instantiated object. These names are the standalone
        // combat templates. Steam hazards and fans are deliberately excluded.
        static readonly HashSet<string> looseAttacks=new HashSet<string>(StringComparer.Ordinal){
            "cog_dancer_fast_charge","clover_dancer_fast_charge","Tornado_Spin","Clover Dancer Sickle",
            "BodyWall L","BodyWall R","Husk Item Ambush","Coral Hunter Sickle","Carmelita Sickle",
            "Cloverstag White Sickle","cog_dancer_blade_sphere","clover_dancer_blade_sphere",
            "Song Automaton SlashMine","Tormented Trobbio Tornado","Trobbio Tornado","Pollen Shot FQ",
            "lace_bomb_slash","lace_circle_slash","lace_wild_slash_blade","Lost_Lace_Wake_Tendrils",
            "Vampire Gnat Sickle","lightning_bola_explode_parent","Angel_Rapid_Shot","abyss_wave"
        };
        static string PoolName(string name){
            // A spawner can instantiate an object already held by the room pool.
            int end=name.Length;
            while(end>=7&&String.CompareOrdinal(name,end-7,"(Clone)",0,7)==0)end-=7;
            return end==name.Length?name:name.Substring(0,end);
        }
        static bool DetachedCombat(GameObject obj){
            for(var t=obj.transform;t;t=t.parent){
                string name=PoolName(t.name);
                if(looseAttacks.Contains(name)||name.StartsWith("Hunter Child Sickle",StringComparison.Ordinal))return true;
            }
            return false;
        }
        // PlayMaker spawns in the game loop. Reuse the scratch list for effects
        // which have colliders but no DamageHero on their root or children.
        static readonly List<PlayMakerFSM> wounderParts=new List<PlayMakerFSM>(8);
        static bool HasCombatWounder(GameObject obj){
            if(!obj.GetComponentInChildren<Collider2D>(true))return false;
            try{
                obj.GetComponentsInChildren(true,wounderParts);
                foreach(var f in wounderParts){
                    if(!f)continue;
                    if(f.FsmTemplate&&f.FsmTemplate.name=="hornet_multi_wounder")return true;
                    if(f.Fsm==null||f.FsmStates==null)continue;
                    foreach(var state in f.FsmStates)
                        if(state!=null&&state.Name=="Hit"&&state.Transitions!=null&&
                           Array.Exists(state.Transitions,t=>t.EventName=="PARRIED")&&
                           Array.Exists(state.Transitions,t=>t.EventName=="CANCEL"))return true;
                }
                return false;
            }finally{wounderParts.Clear();}
        }
        // Scene-owned attack holders cannot pass through HandleDamagerSpawn.
        // Pair a verified pattern with its own boss, never the nearest enemy.
        static string ArenaOwner(string room,string node){
            switch(room){
            case "Belltown_Shrine":if(node=="Ground Bells"||node=="Spinner AtkBell")return "Spinner Boss";break;
            case "Bellway_Centipede_Arena":
                if(node=="BodyWall L"||node=="BodyWall R"||node=="Drop Bells")return "Giant Centipede Head";
                break;
            case "Bone_05_boss":if(node.StartsWith("BoneBeast DropBell",StringComparison.Ordinal)||node.StartsWith("BoneBeast AtkBell",StringComparison.Ordinal))return "Bone Beast";break;
            case "Library_13":
                if(node=="Boss Scene Trobbio"||node=="Trobbio Tornado")return "Trobbio";
                if(node=="Boss Scene TormentedTrobbio"||node=="Tormented Trobbio Tornado")return "Tormented Trobbio";
                break;
            case "Cradle_03":if(node=="Rubble Fields"||node=="Spike Floors")return "Silk Boss";break;
            case "Shellwood_11b_Memory":if(node=="Pollen Shot FQ"||node=="Flower Queen Spike")return "Flower Queen Boss";break;
            case "Shellwood_18":if(node=="Splinter Queen Gate Spike")return "Splinter Queen";break;
            case "Clover_19":if(node=="Cloverstag White Sickle")return "Cloverstag White Boss";break;
            case "Bone_East_18b":if(node=="Barb Traps")return "Bone Hunter Trapper";break;
            case "Bone_15":case "Bonetown_boss":if(node=="Boulders Battle")return "Skull King";break;
            case "Memory_Coral_Tower":if(node=="Coral King Shoot Spike"||node=="Coral Spike"||node=="Coral Death Spike"||node=="spear_set")return "Coral King";break;
            case "Bone_East_12":case "Song_Tower_01":
                if(node=="lace_bomb_slash"||node=="lace_circle_slash"||node=="lace_wild_slash_blade")
                    return room=="Bone_East_12"?"Lace Boss1":"Lace Boss2 New";
                break;
            }
            return null;
        }
        static HealthManager ShotOwner(GameObject shot){
            string room=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var tag=shot.GetComponentInParent<ShotOrigin>();
            if(tag&&tag.enemy&&!tag.enemy.isDead&&tag.enemy.hp>0&&tag.enemy.isActiveAndEnabled&&tag.enemy.gameObject.scene.name==room)return tag.enemy;
            string expected=null;
            for(var t=shot.transform;t;t=t.parent){
                string n=PoolName(t.name);
                if(expected==null)expected=ArenaOwner(room,n);
                if(room=="Bay_Cave_10"&&(n.StartsWith("Angel_")||n.StartsWith("BlueAngel")))expected="Blue Angel";
                if(room=="Abyss_Cocoon"&&(n=="Slam Tendrils"||n=="abyss_wave"))expected="Lost Lace Boss";
                if(room=="Coral_29"&&(n=="Mega Jelly Zap"||n=="boss_eggshell"||n=="lightning_rod_explode"))expected="Zap Core Enemy";
                if(room=="Organ_01"&&n=="Fog Damager")expected="Phantom";
                if(room=="Abyss_Cocoon"&&(n.StartsWith("Abyss Bullet")||n.StartsWith("Abyss Vomit Glob")||n.StartsWith("Lost Lace")||n.StartsWith("Lost_Lace")||n.StartsWith("Lace")||n.StartsWith("lace_")))expected="Lost Lace Boss";
            }
            // Pool FSMs sometimes retain an explicit shooter reference after detachment.
            foreach(var f in shot.GetComponentsInParent<PlayMakerFSM>()){
                if(f.FsmVariables==null)continue;
                foreach(var v in f.FsmVariables.GameObjectVariables){
                    if(!v.Value||(v.Name!="Owner"&&v.Name!="Shooter"&&v.Name!="Spawner"&&v.Name!="Firer"))continue;
                    var enemy=v.Value.GetComponentInParent<HealthManager>();
                    if(enemy&&!enemy.isDead&&enemy.hp>0&&enemy.gameObject.scene.name==room)return enemy;
                }
            }
            if(expected==null)return null;
            foreach(var m in UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsSortMode.None))
                if(m.gameObject.scene.name==room&&m.name==expected&&!m.isDead&&m.hp>0)return m;
            return null;
        }
        void ApplyCounterDebt(HealthManager owner,double amount,double prior){
            owner=Fight.HealthOf(owner);
            double transfer=Math.Min(prior,Math.Max(0,owner.hp-fight.InjuryOf(owner)-amount));
            fight.WoundEnemy(owner,amount+transfer);
            r.Transferred(transfer);
#if !GAMEPLAY_ONLY
            if(transfer>0)media.RecoverInjury();
#endif
        }
        // A grab trigger can consume the same collision later in this physics step.
        // Let it claim the stagger before applying ordinary counter buildup.
        System.Collections.IEnumerator ResolveCounterStun(HealthManager owner,long stamp){
            yield return null;
            if(owner&&owner.isActiveAndEnabled&&!owner.isDead&&owner.hp>0&&
                owner==overlapCounter&&stamp==overlapUntil&&stamp!=0)owner.ApplyStunDamage(3f);
        }
        void CounterHit(HeroController h,GameObject source,bool kick,long now,double beforeTransfer=0,bool forcedStun=false){
            // S24 requires a marked green weak point.

            var bullet=source.GetComponentInParent<EnemyBullet>();
            var shell=bullet?null:source.GetComponentInParent<ConchProjectileCollision>();
            Component projectile=bullet?(Component)bullet:shell;
            double amount=r.CounterPower(false,projectile!=null); // No marked green weak points in this build.
            var owner=source.GetComponentInParent<HealthManager>();
            if(!owner&&r.Counter)owner=ShotOwner(source);
            // GuardStopMs owns the reduced recovery window.
            if(projectile){
                if(!r.Counter&&!r.Skill(11)){
                    if(shell)BreakConch(shell);
                    return;
                }
                // OrbitShieldHit zeroes velocity immediately. Preserve the incoming path first.
                var rb=projectile.GetComponent<Rigidbody2D>();
                Vector2 returning=rb?-rb.linearVelocity:Vector2.zero;
                if(kick)returning=Vector2.down*Mathf.Max(26f,returning.magnitude);
                try{
                    double reflected=amount;
                    if(r.Counter&&owner&&!owner.isDead&&owner.hp>0){
                        double debt=r.CounterPower(false,false);
                        ApplyCounterDebt(owner,debt,beforeTransfer);
                        reflected=Math.Max(0,amount-debt);
                    }
                    if(r.Skill(11)&&reflected>0&&returning.sqrMagnitude>.001f)
                        ReturnShot(h,projectile,returning,reflected);
                }finally{
                    if(shell)BreakConch(shell);
                    else if(bullet)bullet.OrbitShieldHit(h.transform);
                }
                return;
            }
            if(!forcedStun&&owner&&owner.hp>0&&r.LastGuard!=GuardResult.Late){
                if(r.Counter&&owner==overlapCounter&&(owner.name=="Lace Boss1"||owner.name=="Lace Boss2 New"||
                    owner.name=="Lost Lace Boss"||owner.name=="Blue Angel"||owner.name=="Silk Boss"))
                    StartCoroutine(ResolveCounterStun(owner,overlapUntil));
                else owner.ApplyStunDamage(r.Counter?3f:1f);
            }
            if(amount<=0)return;
            var box=owner?owner.GetComponentInChildren<Collider2D>():null;
            if(!owner||owner.isDead||owner.hp<=0)return;
            if(!r.Counter&&(!box||Fight.Enemy(box)!=owner))return;
            
            if(r.Counter){
                ApplyCounterDebt(owner,amount,beforeTransfer);

                return;
            }
            // ReflectJade targets the posture receiver. Only settle this debt on detonation.
            if(r.Jade(18)){fight.WoundEnemy(owner,7.5);amount-=7.5;}
            if(amount>0&&box)Fight.Hit(h,box,(int)amount);
        }
        bool Incoming(HeroController h,ref int damage,long now){
            bonusHeal=0;
            damage=r.Wound(damage,now);
            int floor=h.CanTakeDamage()?r.SurvivalFloor(damage,Progress.Hp(player),Progress.Limit(player)):0;
            if(floor>0){
                reviveAt=Time.time+.55f;
#if !GAMEPLAY_ONLY
                media.ReviveLight(h);
#endif
                if(Progress.Hp(player)<floor)Progress.Heal(h,floor-Progress.Hp(player));
                if(Progress.Hp(player)<=floor){h.NailParry();return false;}
                damage=Progress.Hp(player)-floor;
            }
            return true;
        }
        struct TaggedHit {public HealthManager Pool;public int Hp;public bool Blade,Back,Blast,Down,Third;}
        internal static void PartRecovery(HeroController h,bool third){
            var p=Active(h);if(!p)return;
            double before=p.r.InjuryPoints;p.r.BladeRecovery(third);
#if !GAMEPLAY_ONLY
            if(p.r.InjuryPoints<before)p.media.RecoverInjury();
#endif
        }
        internal static void KickLanded(HeroController h){
            var p=Active(h);
            if(!p||!p.r.Skill(17)||p.kicked||h.cState.onGround)return;
            p.kicked=true;p.r.AddQi(1);KickBounce(h);
            p.fight.actions.Pose(h,"踢中",p.clock.ElapsedMilliseconds,250);
            if(p.fight.actions.Sound!=null)p.fight.actions.Sound("空中跳",h);
        }
        static void AfterHit(HealthManager __instance,TaggedHit __state){
            if(__state.Hp<=0||!__state.Pool||__state.Pool.hp>=__state.Hp)return;
            var h=HeroController.UnsafeInstance;var p=Active(h);
            if(!p)return;
            var r=p.r;long now=p.clock.ElapsedMilliseconds;
            if(__state.Blade&&!__state.Down)PartRecovery(h,__state.Third);
            if(__state.Down)KickLanded(h);
            if(__state.Back&&r.Jade(22)&&now>=p.drainCooldown&&p.player.health>0){
                p.drainCooldown=now+4000;Progress.Heal(h,1);
            }
            if(__state.Pool.hp<=0&&__state.Hp>0&&(!__state.Pool.hasSpecialDeath||__state.Pool.isDead)){
                if(__state.Blade)p.fight.actions.SaveFinisher(now);
                p.Supply();

            }
        }
    }
}
