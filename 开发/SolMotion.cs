using System;
using HarmonyLib;
using UnityEngine;

namespace NineWeave {
    public sealed partial class Mod {
        // Keep HeroController in charge of trigger contacts, wall transitions and
        // landing. Only the player's rolls opt into these rules. Cutscene,
        // harpoon, respawn and room-entry dashes must never acquire a roll.
        HeroController rollHero;
        bool rollAir,rollDown,airRollSpent,solAir,wasOnWall,usingRolls;
        float rollFrame,rollUnit,rollFace,readyRoll,rollTail,rollBuffer;
        int rollInputFrame=-1;
        float swordJumpBuffer,rollExitAt=-10;
        void SolExitGravity(HeroController h){
            var s=h.cState;
            if(!KeyConfig.SolDash||Time.time-rollExitAt>.24f)return;
            if(s.onGround||s.swimming||s.isCaptured||s.wallSliding||s.inUpdraft||s.floating||s.umbrellaFloating||
               s.jumping||s.doubleJumping||s.bouncing||s.dashing||s.isHarpoonDashing||s.recoiling||
               fight.Casting||bow.Aiming||HostOwnsInput(h)){rollExitAt=-10;return;}
            var rb=h.GetComponent<Rigidbody2D>();if(!rb||rb.linearVelocity.y>0)return;
            // Nine Sols Gravity=830. Match its acceleration at this character scale
            // after horizontal rolls, then blend back without changing global gravity.
            float t=(Time.time-rollExitAt)/.24f;
            float excess=-Physics2D.gravity.y*rb.gravityScale-830f*rollUnit;
            if(excess>0)rb.linearVelocity+=Vector2.up*(excess*Time.fixedDeltaTime*(1-t*t));
        }
        void FinishRoll(HeroController h){
            bool air=rollAir,down=rollDown;
            var keys=SolKeys();
            int x=keys==null?0:(keys.Right.IsPressed?1:0)-(keys.Left.IsPressed?1:0);
            h.FinishedDashing(down&&h.cState.onGround);
            // TRY SPRINT may take control synchronously even on a released
            // button and clamp velocity to the previous facing for several ticks.
            var run=Running(h);
            if(run&&(down||x!=rollFace||keys==null||!keys.Dash.IsPressed||!r.Skill(6)))
                run.SetState("Regain Control Normal");
            if(HostOwnsInput(h)||h.cState.wallSliding||h.cState.recoiling)return;
            if(x!=0&&x!=rollFace){if(x>0)h.FaceRight();else h.FaceLeft();}
            var rb=h.GetComponent<Rigidbody2D>();
            if(air&&!down&&!h.cState.onGround)rollExitAt=Time.time;
            if(rb)rb.linearVelocity=new Vector2(x*h.GetRunSpeed(),down&&!h.cState.onGround?Mathf.Max(rb.linearVelocity.y,-h.MAX_FALL_VELOCITY):0);
        }
        static readonly System.Reflection.MethodInfo bufferedJump=AccessTools.Method(typeof(HeroController),"HeroJump",Type.EmptyTypes);
        string rollTrack;
        static readonly System.Reflection.MethodInfo startPlayerDash=AccessTools.Method(typeof(HeroController),"HeroDashPressed");
        static HeroActions SolKeys(){
            var gm=GameManager.UnsafeInstance;
            return gm&&gm.inputHandler?gm.inputHandler.inputActions:null;
        }
        internal static bool DownInput(){
            var keys=SolKeys();return keys!=null&&keys.Down.IsPressed;
        }
        void PatchSolMotion(){
            var h=typeof(HeroController);
            patch.Patch(AccessTools.Method(h,"CanDash"),prefix:new HarmonyMethod(typeof(Mod),"BeforeRollCheck"),
                postfix:new HarmonyMethod(typeof(Mod),"AfterRollCheck"));
            patch.Patch(AccessTools.Method(h,"StartDashEffect"),prefix:new HarmonyMethod(typeof(Mod),"RollDirection"));
            patch.Patch(AccessTools.Method(h,"HeroDash",new[]{typeof(bool)}),postfix:new HarmonyMethod(typeof(Mod),"DashBegan"));
            patch.Patch(AccessTools.Method(h,"Dash"),prefix:new HarmonyMethod(typeof(Mod),"AdvanceRoll"),
                postfix:new HarmonyMethod(typeof(Mod),"RollSpeed"));
            patch.Patch(AccessTools.Method(h,"CancelDash"),postfix:new HarmonyMethod(typeof(Mod),"DashStopped"));
            patch.Patch(AccessTools.Method(h,"ResetAirMoves"),postfix:new HarmonyMethod(typeof(Mod),"BounceRestores"));
            patch.Patch(AccessTools.Method(h,"GetMaxFallVelocity"),postfix:new HarmonyMethod(typeof(Mod),"RollFallLimit"));
            patch.Patch(AccessTools.Method(h,"CanSprint"),postfix:new HarmonyMethod(typeof(Mod),"RunSkill"));
        }
        struct RollCheck {
            public bool Active,Air;
            public float Cooldown;
        }
        // Temporarily substitute the two *movement* predicates only. The
        // unmodified game still checks ability ownership, locks, etc. Restore
        // the host fields even when a query is used just to draw a prompt.
        static void BeforeRollCheck(HeroController __instance,ref float ___dashCooldownTimer,ref bool ___airDashed,out RollCheck __state){
            __state=default(RollCheck);
            var p=Active(__instance);
            if(!p||!KeyConfig.SolDash||HostOwnsInput(__instance))return;
            var s=__instance.cState;
            __state.Active=true;__state.Cooldown=___dashCooldownTimer;__state.Air=___airDashed;
            if(s.onGround&&p.solAir){p.RefreshSolMoves();p.solAir=false;}
            bool air=!s.onGround&&!s.wallSliding;
            bool permitted=Rules.CanRoll(air,p.airRollSpent||___airDashed,Time.time<p.readyRoll,DownInput(),p.r.Jade(3));
            if(s.swimming||s.recoiling||s.isCaptured||s.isBinding||p.fight.Casting||
               (air&&Progress.Campaign&&!p.r.Skill(5)))permitted=false;
            ___dashCooldownTimer=permitted?0:1;___airDashed=false;
        }
        static void AfterRollCheck(ref float ___dashCooldownTimer,ref bool ___airDashed,RollCheck __state){
            if(!__state.Active)return;
            ___dashCooldownTimer=__state.Cooldown;___airDashed=__state.Air;
        }
        static bool RollDirection(HeroController __instance,ref bool ___dashingDown){
            var p=Active(__instance);
            if(!p||!KeyConfig.SolDash||HostOwnsInput(__instance)||!__instance.cState.dashing)return true;
            ___dashingDown=!__instance.cState.onGround&&p.r.Jade(3)&&DownInput();
            return !___dashingDown;
        }
        static void DashBegan(HeroController __instance,bool __0,ref bool ___dashingDown,ref float ___dash_timer){
            var p=Active(__instance);
            if(!p||__0||HostOwnsInput(__instance)||!__instance.cState.dashing)return;
            var h=__instance;var s=h.cState; long now=p.clock.ElapsedMilliseconds;
            p.rollBuffer=0;p.rollInputFrame=Time.frameCount;
            // A successful dodge transition (never a CanDash query) exits the
            // counter. A held charged sword survives the roll.
            if(p.r.ChargingGuard||p.r.Counter||p.r.GuardUntil>now){
                p.fight.CancelDefense(h,p.r,now);
                p.recoilVelocity=0;
            }
            p.fight.actions.ExitForm(now,p.r);
            if(!KeyConfig.SolDash)return;
            p.usingRolls=true;p.rollHero=h;p.rollFrame=0;
            p.rollAir=!s.onGround;p.rollDown=p.rollAir&&p.r.Jade(3)&&DownInput();
            p.rollFace=s.facingRight?1:-1;
            p.rollTrack=p.rollDown?"FastFall":p.rollAir?"DashRollDodgeInAir":"DashRollDodge";
            var col=h.GetComponent<Collider2D>();
            p.rollUnit=(col&&col.bounds.size.y>0?col.bounds.size.y:2.08f)*1.08f/39f;
            ___dashingDown=p.rollDown;___dash_timer=.1f;
            p.readyRoll=Time.time+Rules.RollCooldownMs(p.r.Jade(3))*.001f;
            if(p.rollAir){p.solAir=true;p.airRollSpent=true;}
        }
        static bool AdvanceRoll(HeroController __instance,ref float ___dash_timer,ref bool ___dashingDown){
            var p=live;
            if(!p||p.rollHero!=__instance)return true;
            var h=__instance;
            if(!p.enabledMode||!KeyConfig.SolDash||!h.cState.dashing||HostOwnsInput(h)){
                p.rollHero=null;return true;
            }
            if(p.rollFrame>=Rules.RollFrames(p.rollAir,p.rollDown)-.001f||(p.rollDown&&h.cState.onGround)){
                p.FinishRoll(h);return false;
            }
            ___dash_timer=.1f;___dashingDown=p.rollDown;
            return true;
        }
        static void RollSpeed(HeroController __instance,Rigidbody2D ___rb2d){
            var p=live;
            if(!p||p.rollHero!=__instance||!__instance.cState.dashing||Time.deltaTime<=0)return;
            float dt=Time.deltaTime;
            int end=Rules.RollFrames(p.rollAir,p.rollDown);
            float next=Mathf.Min(end,p.rollFrame+dt*60);
            float step=0;
#if !GAMEPLAY_ONLY
            if(p.media.Displacement(p.rollTrack,end,p.rollDown)!=0){
                step=p.media.Displacement(p.rollTrack,next,p.rollDown)-p.media.Displacement(p.rollTrack,p.rollFrame,p.rollDown);
            }else
#endif
                step=(p.rollDown?-95f:p.rollAir?79.67f:83.17f)*(next-p.rollFrame)/end;
            float speed=step*p.rollUnit/dt;
            ___rb2d.linearVelocity=p.rollDown?new Vector2(0,speed):new Vector2(speed*p.rollFace,0);
            p.rollFrame=next;
        }
        static void RollFallLimit(HeroController __instance,ref float __result){
            if(live&&live.rollHero==__instance&&live.rollDown)__result=Mathf.Max(__result,80);
        }
        static void DashStopped(HeroController __instance){
            var p=live;if(!p||p.rollHero!=__instance)return;
            p.rollHero=null;p.rollTail=Time.time+.05f;
            if(p.rollAir&&__instance.cState.onGround)p.RefreshSolMoves();
            if(p.rollDown&&__instance.cState.onGround&&p.enabledMode&&!HostOwnsInput(__instance))
                p.fight.actions.Pose(__instance,"重落地",p.clock.ElapsedMilliseconds,130);
        }
        static void BounceRestores(HeroController __instance){
            var p=Active(__instance);if(p)p.RefreshSolMoves();
        }
        void RefreshSolMoves(){
            if(KeyConfig.SolDash){readyRoll=0;airRollSpent=false;}
            r.RefillAirSword();
        }
        void ClearSolMoves(){
            rollHero=null;rollExitAt=-10;swordJumpBuffer=rollBuffer=readyRoll=rollTail=0;solAir=airRollSpent=wasOnWall=usingRolls=false;
        }
        static void RunSkill(HeroController __instance,ref bool __result){
            var p=Active(__instance);
            if(p&&__result&&KeyConfig.SolDash&&!HostOwnsInput(__instance)&&!p.r.Skill(6))__result=false;
        }
        void TickSolMoves(HeroController h,long now){
            var s=h.cState;
            if(!KeyConfig.SolDash&&usingRolls)ClearSolMoves();
            if(rollHero&&rollHero!=h)ClearSolMoves();
            bool wall=s.wallSliding||s.wallClinging;
            if((wall&&!wasOnWall)||(s.onGround&&solAir))RefreshSolMoves();
            solAir=!s.onGround;wasOnWall=wall;
            if(s.onGround||wall)r.RefillAirSword();
            if(HostOwnsInput(h)||s.swimming||s.dead||s.isInCutsceneMovement){rollBuffer=0;return;}
            var keys=SolKeys();if(keys==null)return;
            // JumpBufferTime is 100 ms. Keep a short tap through the sword's
            // Break frame. Enter the native jump only if it remains legal.
            if(!s.onGround||s.jumping||s.dashing||!KeyConfig.SolSword)swordJumpBuffer=0;
            else if(keys.Jump.WasPressed&&fight.actions.FormLocked(now))swordJumpBuffer=Time.time+.1f;
            else if(swordJumpBuffer>Time.time&&!fight.actions.FormLocked(now)&&Control(h)&&h.CanJump()){
                swordJumpBuffer=0;bufferedJump.Invoke(h,null);
            }
            bool duringPrepare=r.ChargingGuard&&now-r.GuardStart>=Rules.PrepareAt;
            if((KeyConfig.SolDash||duringPrepare||fight.actions.StrictForm(now))&&keys.Dash.WasPressed&&rollInputFrame!=Time.frameCount)
                rollBuffer=Time.time+Rules.RollInputBufferMs*.001f;
            if(Time.time-rollExitAt<.24f&&s.isSprinting&&
               ((keys.Left.IsPressed&&rollFace>0)||(keys.Right.IsPressed&&rollFace<0))){
                var sprint=Running(h);if(sprint)sprint.SetState("Regain Control Normal");
            }
            if(rollHero==h){
                if(!s.dashing){rollHero=null;return;}
                if((rollDown||rollFrame>=13)&&fight.RollCancelInput(h,r,now)){
                    FinishRoll(h);
                    var run=Running(h);if(run)run.SetState("Regain Control Normal");
                }
                return;
            }
            if(rollBuffer>Time.time&&rollInputFrame!=Time.frameCount&&!s.dashing&&Control(h)&&h.CanDash()){
                // Let the native input handler see the press first. Replay
                // only the unconsumed edge during Nine Sols' input buffer.
                if(keys.Dash.WasPressed)return;
                rollBuffer=0;startPlayerDash.Invoke(h,null);
            }
        }
        void ShowSolRoll(HeroController h,ref string motion,ref float phase){
            if(rollHero!=h||!h||!h.cState.dashing)return;
            motion=rollDown?"速落":rollAir?"空中冲刺":"冲刺";
            phase=Mathf.Clamp01(rollFrame/Rules.RollFrames(rollAir,rollDown));
        }
    }
}
