using System;
using UnityEngine;
using GlobalEnums;
using System.Collections.Generic;
namespace NineWeave {
    internal sealed class Fight {
        public Action<Vector3> ReturnArrow;
        public readonly Actions actions=new Actions();
        long buffered,sealBuffer;
        bool dashBuffered;long airGuardBuffer;
        long lastSprint=-1000;
        float sprintSpeed;
        public void Sprinting(long now,float speed){lastSprint=now;sprintSpeed=speed;}
        public bool AirParryRequested(HeroController h,long now){
            return !h.cState.onGround&&(now<airGuardBuffer||Keys.Down(KeyConfig.Guard.Value));
        }
        public bool WantsSeal(long now){return now<sealBuffer||Keys.Down(KeyConfig.Talisman.Value);}
        public bool RollCancelInput(HeroController h,Rules r,long now){
            return (WantsSeal(now)&&r.Qi>0)||now<buffered||Keys.Down(KeyConfig.Attack.Value)||
                ((h.cState.onGround||r.Skill(10))&&(Keys.Down(KeyConfig.Guard.Value)||now<airGuardBuffer));
        }
        public void CancelDefense(HeroController h,Rules r,long now){
            if(r.GuardHint&&r.ChargingGuard&&actions.Sound!=null)actions.Sound("无量取消",h);
            r.CancelCounter();resumeGuard=false;heldSince=-1;airGuardBuffer=0;actions.StopFinisher();actions.Pose(h,null,now,0);
        }
        public void DuringDash(Rules r,long now,HeroController h){
            if(Keys.Down(KeyConfig.Talisman.Value))sealBuffer=now+440;
            if((KeyConfig.SolDash&&h.cState.onGround||!h.cState.onGround&&(!Progress.Campaign||r.Skill(10)))&&Keys.Down(KeyConfig.Guard.Value))airGuardBuffer=now+280;
            if(r.ChargingGuard)r.StopPreparing(false);
            if(Keys.Down(KeyConfig.Attack.Value)&&!r.Holding){dashBuffered=true;buffered=now+440;}
            if(r.Holding&&Keys.Held(KeyConfig.Attack.Value))r.AdvanceSword(Time.deltaTime*1000.0,false);
        }
        const int Wall=(1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN);
        internal const int Enemies=(1<<(int)PhysLayers.ENEMIES)|(1<<(int)PhysLayers.INTERACTIVE_OBJECT);
        Collider2D primary,second,third;
        bool variable;
        long castStart;
        public float DashStartX {get;private set;}
        public bool Casting {get{return until>0;}}
        public bool SealDash(long now){
            return Casting&&!stopped&&now>=castStart&&now<castStart+250&&travel<travelLimit-.001f;
        }
        public bool Injecting(long now){return Casting&&!automatic&&attached!=0&&now>=attached+HitEnd;}
        public Action<Collider2D,int> Mark;
        long attached,windup;
        float direction,travel,travelLimit;
        bool stopped,swing;
        const float Reach=5.4f,DashSeconds=.25f;
        HealthManager crossed;
        static Collider2D ValidBox(Collider2D c,HealthManager owner){
            if(c&&c.isActiveAndEnabled&&(owner?Enemy(c)==owner:Lamp(c,true)!=null))return c;
            if(!owner||owner.isDead||!owner.isActiveAndEnabled)return null;
            foreach(var candidate in owner.GetComponentsInChildren<Collider2D>())
                if(candidate.enabled&&Enemy(candidate)==owner)return candidate;
            return null;
        }
        // During injection only suppress body overlap with the marked enemy.
        public bool Crossing(GameObject source){
            return Casting&&attached!=0&&crossed&&!crossed.isDead&&source==crossed.gameObject;
        }
        // PlayerFooAttackState enters the next state at hit frame 20. Events
        // in the three follow-up clips use separate clocks (60 authored fps).
        const int HitEnd=334, AllStrike=750, VariableStrike=67, FlowDelay=1750;
        long releasing;
        sealed class PendingFlow {
            internal long due;
            internal Collider2D first,second,third;
            internal HealthManager owner,secondOwner,thirdOwner;
            internal int paid,damage;
        }
        readonly List<PendingFlow> pending=new List<PendingFlow>();
        public bool HasFlow{get{return pending.Count!=0;}}
        // The automatic seal belongs to the target from first contact. Only
        // the follow-through and the HUD settlement belong to the caster.
        void AttachFlow(Rules r){
            if(power>1)r.ReserveCast(power-1);
            pending.Add(new PendingFlow{due=castStart+FlowDelay,first=primary,second=second,third=third,
                owner=crossed,secondOwner=Enemy(second),thirdOwner=Enemy(third),
                paid=power,damage=r.Blast(power,true,false)});
            if(Mark!=null){
                Mark(primary,0);if(second)Mark(second,0);if(third)Mark(third,0);
            }
        }
        public void EndFlowMotion(){
            if(automatic&&attached!=0)FinishCast();
        }
        public void CastMotion(long now,ref string motion,ref float ratio){
            if(!Casting)return;
            if(attached==0||now-castStart<65){motion="贴符";ratio=Mathf.Clamp01((now-castStart+windup)/(windup>0?650f:450f));return;}
            long elapsed=now-attached-HitEnd;
            if(elapsed<0||automatic){motion="贴中";ratio=Mathf.Clamp01((now-attached)/500f);}
            else if(releasing>0){motion="蓄气引爆";ratio=Mathf.Clamp01((now-releasing)/700f);}
            else if(variable){motion="注气";ratio=Mathf.Clamp01(elapsed*60f/95000f);}
            else {motion="一气送气";ratio=Mathf.Clamp01(elapsed*60f/49000f);}
        }
        void Unmark(Collider2D c){
            if(!c||Mark==null)return;
            foreach(var item in pending)if(c==item.first||c==item.second||c==item.third)return;
            Mark(c,-1);
        }
        sealed class Hold {
            public HealthManager target;
            public Rigidbody2D body;
            public RigidbodyConstraints2D owned;
            public tk2dSpriteAnimator anim;
            public float end;
            public Vector2 velocity;
            public RigidbodyType2D bodyType;
            public HutongGames.PlayMaker.Fsm controller;
            public HutongGames.PlayMaker.FsmState phase;
            public void Release(bool resumeMotion){
                if(body){
                    var locks=body.constraints;
                    body.constraints=locks&~owned;
                    // Some bosses set their dive velocity once and wait for a
                    // collision. Unity zeros locked axes. Preserve new recoil,
                    // host-owned constraints and any subsequent phase change.
                    if(resumeMotion&&target&&target.isActiveAndEnabled&&!target.isDead&&target.hp>0&&
                       body.bodyType==bodyType&&body.simulated&&owned!=0&&
                       (controller==null||controller.ActiveState==phase)){
                        var v=body.linearVelocity;
                        var axes=owned&locks;
                        if((axes&RigidbodyConstraints2D.FreezePositionX)!=0&&Mathf.Abs(v.x)<.001f)v.x=velocity.x;
                        if((axes&RigidbodyConstraints2D.FreezePositionY)!=0&&Mathf.Abs(v.y)<.001f)v.y=velocity.y;
                        body.linearVelocity=v;
                    }
                }
                if(anim&&anim.Paused)anim.Resume();
            }
        }
        readonly List<Hold> holds=new List<Hold>();
        public bool Binding{get{return holds.Count!=0;}}
        public void BeforePhase(HutongGames.PlayMaker.Fsm controller){
            // Release before the next movement state writes a one-shot impulse.
            // Hit, sound and stun counters running on other FSMs do not end a bind.
            if(controller==null)return;
            for(int i=holds.Count-1;i>=0;i--){
                var slot=holds[i];if(slot.controller!=controller)continue;
                holds.RemoveAt(i);slot.Release(false);
            }
        }
        static readonly System.Reflection.FieldInfo big=HarmonyLib.AccessTools.Field(typeof(HealthManager),"bigEnemyDeath");
        public int BindCount{get;private set;}
        public float BindDuration{get;private set;}
        void BindEnemy(Collider2D box,bool jade){
            var target=Enemy(box);if(!target||target.isDead)return;
            float seconds=.2f;
            if(jade){
                bool boss=false;
                for(var root=target.transform;root;root=root.parent){
                    var label=root.name.ToLowerInvariant();
                    if(label.Contains("boss")||label.Contains("moss mother")||label.Contains("mossbone mother")||label.Contains("mossbone queen"))boss=true;
                }
                foreach(var fsm in target.GetComponentsInChildren<PlayMakerFSM>(true)){
                    if(fsm.FsmName.IndexOf("Boss",StringComparison.OrdinalIgnoreCase)>=0){boss=true;break;}
                }
                seconds=boss?.125f:big!=null&&true.Equals(big.GetValue(target))?.25f:.5f;
            }
            BindCount++;BindDuration=seconds;
            foreach(var prev in holds)if(prev.target==target){prev.end=Time.time+seconds;return;}
            var b=target.GetComponent<Rigidbody2D>();
            var a=target.GetComponentInChildren<tk2dSpriteAnimator>();
            var lockState=new Hold{target=target,body=b,end=Time.time+seconds};
            var control=FSMUtility.LocateFSM(target.gameObject,"Control");
            if(control&&control.isActiveAndEnabled){lockState.controller=control.Fsm;lockState.phase=control.Fsm.ActiveState;}
            if(b&&b.bodyType!=RigidbodyType2D.Static){
                lockState.velocity=b.linearVelocity;lockState.bodyType=b.bodyType;
                lockState.owned=RigidbodyConstraints2D.FreezePosition&~b.constraints;
                b.linearVelocity=Vector2.zero;b.constraints|=lockState.owned;
            }
            if(a&&!a.Paused){a.Pause();lockState.anim=a;}
            holds.Add(lockState);
        }
        public void ReleaseHolds(HealthManager retiring=null,bool all=false){
            for(int i=holds.Count-1;i>=0;i--){
                var f=holds[i];
                if(all||!f.target||f.target==retiring||f.target.isDead||!f.target.isActiveAndEnabled||Time.time>=f.end){
                    holds.RemoveAt(i);f.Release(true);
                }
            }
        }
        bool DetonateFlow(HeroController h,Rules r,PendingFlow f,Collider2D c,HealthManager owner){
            if(!c&&!owner)return false;
            if(c!=primary&&c!=second&&c!=third)Unmark(c);
            // A phase transition can replace just one hurtbox. Keep each
            // attached enemy's identity, never search for a nearby substitute.
            var contact=ValidBox(c,owner);
            return contact&&Burst(h,contact,r,f.damage,f.paid);
        }
        public void TickFlow(HeroController h,PlayerData d,Rules r,long now){
            for(int i=pending.Count-1;i>=0;i--){
                var f=pending[i];if(now<f.due)continue;
                pending.RemoveAt(i);
                bool hit=DetonateFlow(h,r,f,f.first,f.owner);
                hit|=DetonateFlow(h,r,f,f.second,f.secondOwner);
                hit|=DetonateFlow(h,r,f,f.third,f.thirdOwner);
                if(hit&&r.Jade(21))Retrieve(d);
                if(hit)Mod.Pulse(h,2);
                if(hit&&actions.Sound!=null)actions.Sound("引爆"+f.paid,h);
            }
        }
        // Sweep the hero footprint against solids, then sweep FooInit up to that limit.
        void Advance(HeroController h,Rules r,long now){
            bool lead=now<castStart;
            if(stopped||lead&&(windup==0||castStart-now>33))return;
            bool firstFrame=!lead&&!swing;
            if(firstFrame){swing=true;if(actions.Sound!=null)actions.Sound("贴符起手",h);}
            var box=h.GetComponent<Collider2D>();
            var body=h.GetComponent<Rigidbody2D>();
            if(!box||!box.enabled||!body){stopped=true;return;}
            var origin=Origin(h);var dir=Vector2.right*direction;
            float leadDistance=windup>0?.31f*Mathf.Clamp01((now-castStart+50)/50f):0;
            float step=Mathf.Max(0,Mathf.Min(travelLimit,leadDistance+Mathf.Max(0,now-castStart)*Reach/(DashSeconds*1000f))-travel);
            var size=(Vector2)box.bounds.size;
            foreach(var wall in Physics2D.BoxCastAll(origin,new Vector2(size.x*.98f,size.y*.90f),0,dir,step+.04f,Wall)){
                if(!wall.collider||wall.collider.isTrigger||Vector2.Dot(wall.normal,dir)>-.35f)continue;
                step=Mathf.Min(step,Mathf.Max(0,wall.distance-.04f));stopped=true;
            }
            if(!lead&&attached==0){
                float unit=size.y*1.08f/312f;
                // Sweep the full gap between the torso and the leading edge of FooInit.
                float span=175.6f*unit+step;
                float best=float.MaxValue;
                // One radial touch at release, measured to the hurtbox, never to the pivot.
                // Use the same authored leading edge as FooInit. Do not turn the dash.
                if(firstFrame){
                    float radius=175.6f*unit;
                    foreach(var c in Physics2D.OverlapCircleAll(origin,radius,Enemies)){
                        if(!Vital(c)||c.transform.IsChildOf(h.transform))continue;
                        var pt=c.ClosestPoint(origin);float dist=(pt-origin).sqrMagnitude;
                        if(dist>radius*radius||dist>=best||Physics2D.Linecast(origin,pt,Wall))continue;
                        best=dist;primary=c;
                    }
                }
                foreach(var c in Physics2D.OverlapBoxAll(origin+dir*span*.5f,new Vector2(span,100*unit),0,Enemies)){
                    if(!Vital(c)||c.transform.IsChildOf(h.transform))continue;
                    var pt=c.ClosestPoint(origin);float dist=(pt-origin).sqrMagnitude;
                    if(Vector2.Dot(pt-origin,dir)<-.001f||dist>=best||Physics2D.Linecast(origin,pt,Wall))continue;
                    best=dist;primary=c;
                }
                if(primary){
                    attached=now;crossed=Enemy(primary);
                    var b=primary.bounds;
                    float farSide=travel+direction*(b.center.x-origin.x)+b.extents.x+size.x*.5f+.45f;
                    travelLimit=Mathf.Clamp(farSide,Reach,Reach+3f);
                    if(actions.Sound!=null)actions.Sound("贴符命中",h);
                    second=r.Targets>1?Find(h,4.5f,primary):null;
                    third=second&&r.Targets>2?Find(h,5f,primary,second):null;
                    BindEnemy(primary,r.Jade(7));
                    if(second)BindEnemy(second,r.Jade(7));
                    if(third)BindEnemy(third,r.Jade(7));
                    if(automatic)AttachFlow(r);
                    else until=attached+HitEnd+(variable?1584:AllStrike);
                }
            }
            if(lead)stopped=false;
            if(step>0){body.position+=dir*step;travel+=step;Physics2D.SyncTransforms();}
            if(travel>=travelLimit-.001f||now-castStart>=410)stopped=true;
        }
        long until;
        int power,lastDot;
        bool automatic;
        Rigidbody2D suspended;
        RigidbodyConstraints2D ownedAxes;
        void Suspend(HeroController hero){
            var rb=hero.GetComponent<Rigidbody2D>();
            if(!rb)return;
            rb.linearVelocity=Vector2.zero;
            // A ground cast may cross a ledge before the seal detonates.
            var needed=RigidbodyConstraints2D.FreezePosition;
            ownedAxes=needed&~rb.constraints;
            suspended=rb;
            rb.constraints|=ownedAxes;
        }
        public void KeepHeight(HeroController h){
            if(Casting&&suspended&&suspended.gameObject==h.gameObject){
                ownedAxes|=RigidbodyConstraints2D.FreezePosition&~suspended.constraints;
                suspended.constraints|=ownedAxes;
                suspended.linearVelocity=Vector2.zero;
            }
        }
        Rules castingRules;
        void FinishCast(){
            var settled=castingRules;castingRules=null;
            if(suspended)suspended.constraints&=~ownedAxes;
            suspended=null;
            Unmark(primary);Unmark(second);Unmark(third);
            attached=releasing=0;actions.Cancel();sealBuffer=buffered=0;dashBuffered=false;primary=second=third=null;
            variable=false;until=0;automatic=false;
            if(settled!=null)settled.SettleCast();
        }
        public void Cancel(bool keepFlow=false){
            heldSince=-1;resumeGuard=false;airGuardBuffer=0;if(!keepFlow)ReleaseHolds(null,true);
            if(keepFlow){FinishCast();return;}
            if((Casting||pending.Count>0)&&Mark!=null)Mark(null,0);
            pending.Clear();crossed=null;FinishCast();
        }
        internal static Vector2 Origin(HeroController h) {
            var b=h.GetComponent<Collider2D>();
            return b && b.enabled ? (Vector2)b.bounds.center : (Vector2)h.transform.position;
        }
        // A Pyre lantern is a PlayMaker damage receiver, not a HealthManager.
        // Match only the live hook collider, never the decorative cage, pods,
        // inactive phase, pickups or the other 19-layer world interactions.
        internal static PlayMakerFSM Lamp(Collider2D box,bool attached=false){
            if(!box||!box.isActiveAndEnabled||box.gameObject.layer!=(int)PhysLayers.INTERACTIVE_OBJECT||
               box.name!="Collider"||!box.CompareTag("Recoiler"))return null;
            var parent=box.transform.parent;
            if(!parent||!parent.parent||parent.parent.name!="Wisp Pyre Effigy")return null;
            bool core=parent.name=="Core";
            if(!core&&!parent.name.StartsWith("Brazier Arm ",StringComparison.Ordinal))return null;
            var receiver=FSMUtility.LocateFSM((core?parent.parent:parent).gameObject,core?"Take Damage":"wisp_brazier_arm");
            if(!receiver||!receiver.isActiveAndEnabled||receiver.Fsm.ActiveState==null)return null;
            var hp=receiver.FsmVariables.FindFsmInt("HP");
            if(hp==null||hp.Value<=0||(!attached&&!Responder(receiver)))return null;
            return receiver;
        }
        static ReceivedDamageProxy Responder(PlayMakerFSM fsm){
            if(!fsm||!fsm.isActiveAndEnabled||fsm.Fsm.ActiveState==null)return null;
            foreach(var a in fsm.Fsm.ActiveState.Actions){
                var rec=a as HutongGames.PlayMaker.Actions.ReceivedDamageBase;
                if(rec==null||!rec.Enabled||rec.sendEvent==null||rec.sendEvent.Name!="DAMAGED")continue;
                var go=rec.Target.GetSafe(rec);
                if(go)return go.GetComponent<ReceivedDamageProxy>();
            }
            return null;
        }
        internal static bool HitLamp(PlayMakerFSM lamp,HitInstance hit){
            var responder=Responder(lamp);
            if(!responder||!responder.isActiveAndEnabled||hit.DamageDealt<=0)return false;
            // Manual spell hits are rejected by ReceivedDamageBase. Keep the actual
            // attack type and let the host subtract HP, wobble and advance phases.
            hit.IsFirstHit=true;hit.IsManualTrigger=false;
            ownHits++;
            try{return responder.Hit(hit).response!=IHitResponder.Response.None;}
            finally{ownHits--;}
        }
        // HealthManager.Hit subtracts from SendDamageTo for secondary
        // bodies (e.g. Driller B). Keep poses and colliders on the struck
        // body, but share injury, payment and per-swing identity.
        internal static HealthManager HealthOf(HealthManager body){
            return body&&body.SendDamageTo?body.SendDamageTo:body;
        }
        internal static Component Vital(Collider2D c,bool attached=false){
            if(!c)return null;
            return c.gameObject.layer==(int)PhysLayers.ENEMIES?(Component)HealthOf(Enemy(c)):Lamp(c,attached);
        }
        internal static Component BladeTarget(Collider2D c){
            var enemy=Enemy(c);return enemy?(Component)HealthOf(enemy):Lamp(c);
        }
        // Some stage props sit under a monster or carry a zero-HP manager
        // for visual feedback. Never use their trigger as an enemy hurtbox.
        internal static bool TendrilSensor(Collider2D box){
            return box.gameObject.layer==(int)PhysLayers.HERO_ATTACK&&box.name=="Attack Detector"&&
                box.transform.parent&&box.transform.parent.name=="Tendril"&&box.GetComponent<PlayMakerTriggerEnter2D>();
        }
        internal static HealthManager Enemy(Collider2D box) {
            if(!box || !box.isActiveAndEnabled)return null;
            var hm=box.GetComponentInParent<HealthManager>();
            if(hm&&((hm.hp<=0&&hm.GetComponent<BouncePod>())||TendrilSensor(box)))return null;
            return hm && hm.isActiveAndEnabled && !hm.isDead ? hm : null;
        }
        internal static Collider2D Find(HeroController h,float range,Collider2D skip,Collider2D skip2=null) {
            var a=Origin(h);
            float direction=h.cState.facingRight?1:-1;
            var center=a+Vector2.right*direction*range*.5f;
            var targets=Physics2D.OverlapBoxAll(center,new Vector2(range,2.8f),0,Enemies);
            float best=float.MaxValue;
            Collider2D picked=null;
            var previous=Vital(skip,true);var other=Vital(skip2,true);
            foreach(var box in targets) {
                var hm=Vital(box);
                if(!hm || hm==previous || hm==other || hm.transform.IsChildOf(h.transform)) continue;
                var p=box.ClosestPoint(a);
                float d=(a-p).sqrMagnitude;
                if(d>=best || Physics2D.Linecast(a,p,Wall))continue;
                best=d;picked=box;
            }
            return picked;
        }
        [ThreadStatic] internal static int ownHits;
        internal static bool Hit(HeroController h,Collider2D box,int amount,bool attachedSeal=false,float stun=0) {
            var hm=Enemy(box);
            var lamp=hm?null:Lamp(box);
            if(!hm&&!lamp)return false;
            var a=Origin(h);var p=box.ClosestPoint(a);
            // Once attached, damage originates on the marked enemy. Only the initial
            // sweep and unmarked strikes require a clear path from the hero.
            if(!attachedSeal&&((p-a).sqrMagnitude>121 || Physics2D.Linecast(a,p,Wall)))return false;
            var hit=new HitInstance{ Source=h.gameObject,IsHeroDamage=true,IsFirstHit=true,
                AttackType=stun>0&&!attachedSeal?AttackTypes.Nail:AttackTypes.Spell,IsNailTag=stun>0&&!attachedSeal,StunDamage=stun,DamageDealt=amount,Direction=p.x>=a.x?0:180,Multiplier=1,
                MagnitudeMultiplier=1,SilkGeneration=HitSilkGeneration.None};
            if(lamp)return HitLamp(lamp,hit);
            ownHits++;
            try{return hm.Hit(hit).response==IHitResponder.Response.DamageEnemy;}
            finally{ownHits--;}
        }
        public Action<Vector3,int> Impact;
        readonly Dictionary<HealthManager,double> injuries=new Dictionary<HealthManager,double>();
        public void ClearInjuries(){injuries.Clear();}
        public void Forget(HealthManager target){injuries.Remove(target);}
        public double InjuryOf(HealthManager target){
            target=HealthOf(target);
            double amount;
            return target&&target.isActiveAndEnabled&&!target.isDead&&injuries.TryGetValue(target,out amount)?amount:0;
        }
        public void WoundEnemy(HealthManager target,double amount){
            target=HealthOf(target);
            if(target&&amount>0)injuries[target]=Math.Min(Math.Max(0,target.hp),InjuryOf(target)+amount);
        }
        public bool Bursting {get;private set;}
        bool Burst(HeroController h,Collider2D c,Rules r,int damage,int level){
            var target=Enemy(c);
            if(!target&&!Lamp(c))return false;
            var center=c.bounds.center;
            bool hit;
            Bursting=true;
            // Restore our animator and body locks before the host enters its death FSM.
            if(target)ReleaseHolds(target);
            var pool=HealthOf(target);
            int before=pool?pool.hp:0;
            try{hit=Hit(h,c,damage+(int)Math.Round(InjuryOf(pool),MidpointRounding.AwayFromZero),true);
                if(hit&&before>0&&(!pool||pool.hp<before))Forget(pool);
            }finally{Bursting=false;}
            if(hit&&Impact!=null)Impact(center,level);
            
            return hit;
        }
        static void Retrieve(PlayerData d){
            if(d.HeroCorpseType==HeroDeathCocoonTypes.Cursed || d.HeroCorpseMoneyPool<=0 ||
               d.HeroCorpseScene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)return;
            // Return only loose currency. The cocoon, spool repair and quest flags stay with the game.
            int pool=d.HeroCorpseMoneyPool;
            // The game credits this queue on the next update. An immediate balance check would duplicate the pool.
            CurrencyManager.AddCurrency(pool,CurrencyType.Money,false);
            d.HeroCorpseMoneyPool=0;
        }
        int guardFrame=-1;
        long heldSince=-1;
        bool resumeGuard;
        public void TrackGuard(HeroController h,long now,bool locked){
            if(!Keys.Held(KeyConfig.Guard.Value)){heldSince=-1;resumeGuard=false;return;}
            if(heldSince<0)heldSince=now;
            // Like Player.ParryCounterCheck, remember IsPressed during an action
            // that consumes this frame. Never replay WasPressed or a jade chain.
            if(locked||Casting||!h.cState.onGround||Keys.Down(KeyConfig.Attack.Value)||h.cState.attacking)
                resumeGuard=true;
            if(!h.cState.onGround&&now-heldSince>Rules.PrepareAt)heldSince=now-Rules.PrepareAt;
        }
        public string StartGuard(HeroController h,Rules r,Link link,long now){
            if(guardFrame==Time.frameCount||actions.ParryLocked(now)||r.Defending(now))return null;
            actions.ExitForm(now,r);
            guardFrame=Time.frameCount;

                if(h.cState.swimming||(!h.cState.onGround&&Progress.Campaign&&!r.Skill(10)))return null;
                // An airborne press always belongs to the kick, even inside Jade's chain window.
                if(!h.cState.onGround)r.ChainUntil=0;
                if(!r.Guard(now,link.Frame)){if(h.cState.onGround)resumeGuard=true;return "格挡尚未恢复";}
                resumeGuard=!h.cState.onGround;
                bool right=Keys.Held(KeyCode.D)||Keys.Held(KeyCode.RightArrow);
                bool left=Keys.Held(KeyCode.A)||Keys.Held(KeyCode.LeftArrow);
                if(h.cState.onGround&&right!=left&&h.cState.facingRight!=right){if(right)h.FaceRight();else h.FaceLeft();}
                actions.InterruptBlade();sealBuffer=buffered=0;
                if(!h.cState.onGround){
                    // BouncePod.WillRespond compares the last Nail attack across all pods.
                    // Issue one stamp per accepted air kick, never per overlapping collider.
                    h.IncrementAttackCounter();
                    r.StopPreparing(false);
                }
                if(r.Counter){
                    actions.Pose(h,"Parry Stance Flash",now,850);
                    if(actions.Sound!=null)actions.Sound("蓄力反击",h);
                    return "连续无量反击";
                }
                actions.Pose(h,h.cState.onGround?"Parry Stance Ground":"Parry Stance",now,r.ChargingGuard?Rules.PrepareAt:link.Frame*10+Rules.ExtraGuardMs);return h.cState.onGround?"格挡化力":"空中格挡";
            }
        public string Step(HeroController h,PlayerData d,Rules r,Link link,long now) {
            // Mod.Update advances the attack once, after the control gate.
            if(until>0) {
                if(h.cState.dashing){FinishCast();return "贴符中断";}
                if(!h.cState.recoiling){
                    var rb=h.GetComponent<Rigidbody2D>();
                    if(rb&&Mathf.Abs(rb.linearVelocity.x)>.01f)rb.linearVelocity=new Vector2(0,rb.linearVelocity.y);
                }
                Advance(h,r,now);
                if(attached==0){
                    if(stopped){FinishCast();return "贴符落空";}
                    return null;
                }
                if(automatic){
                    if(now-attached<HitEnd)return null;
                    FinishCast();return "行云流水附着，恢复行动";
                }
                if(!Vital(primary,true)){
                    var replacement=ValidBox(primary,crossed);
                    if(!replacement){FinishCast();return "目标已离开";}
                    Unmark(primary);primary=replacement;
                }
                long elapsed=now-attached-HitEnd;
                int dots=elapsed<0?0:variable?(releasing>0?power:r.VariableCost(elapsed,1)):power;
                if(variable&&dots>lastDot&&actions.Sound!=null)actions.Sound("注气提示",h);
                lastDot=dots;
                if(Mark!=null){
                    Mark(primary,dots);if(second)Mark(second,dots);if(third)Mark(third,dots);
                }
                bool held=Keys.Held(KeyConfig.Talisman.Value);
                if(releasing==0&&variable&&(!held||now>=until)&&dots>0){
                    power=dots;releasing=now;until=now+VariableStrike;
                }
                if(!held&&releasing==0&&now<until){
                    // PlayerFooAttackState.OnStateExit spends the reserved Qi even on a whiff.
                    FinishCast();return "贴符中断";
                }
                if(now<until)return null;
                if(power<=0||r.Qi<power-1){FinishCast();return "蓄气中断";}
                if(power>1)r.ReserveCast(power-1);
                var target=primary;var extra=second;var last=third;
                int damage=r.Blast(power,false,variable);
                bool refill=!variable&&power==3&&r.Skill(34)&&target;
                Vector3 from=refill?target.bounds.center:Vector3.zero;
                FinishCast();
                bool hit=Burst(h,target,r,damage,power);
                if(extra)hit|=Burst(h,extra,r,damage,power);
                if(last)hit|=Burst(h,last,r,damage,power);
                if(hit&&r.Jade(21))Retrieve(d);
                if(hit){
                    Mod.Pulse(h,2);
                    if(refill&&ReturnArrow!=null)ReturnArrow(from);
                    actions.Pose(h,"符咒收势",now,200);
                    if(actions.Sound!=null)actions.Sound("引爆"+power,h);
                }
                return hit?"符咒引爆":"目标已离开";
            }
            long guardBufferEnd=airGuardBuffer;
            bool guardHeld=Keys.Held(KeyConfig.Guard.Value);
            bool guardDown=(h.cState.onGround||!Progress.Campaign||r.Skill(10))&&(Keys.Down(KeyConfig.Guard.Value)||now<airGuardBuffer);airGuardBuffer=0;
            if(actions.FormLocked(now)&&!(guardDown&&!actions.ParryLocked(now))){
                if(Keys.Down(KeyConfig.Guard.Value))airGuardBuffer=now+160;
                else if(guardDown)airGuardBuffer=guardBufferEnd;
                if(r.Holding){
                    if(Keys.Held(KeyConfig.Attack.Value))r.AdvanceSword(Time.deltaTime*1000.0,h.VelocityCurrent.x==0f);
                    else r.Holding=false;
                }
                if(Keys.Down(KeyConfig.Attack.Value))buffered=now+190;
                if(Keys.Down(KeyConfig.Talisman.Value))sealBuffer=now+280;
                return null;
            }
            // Player.ParryCounterCheck checks IsPressed and a 0.33333..1.4 second hold.
            // Continue charging without granting another perfect block on landing.
            if(resumeGuard&&guardHeld&&heldSince>=0&&!guardDown&&h.cState.onGround&&
               !h.cState.swimming&&!h.cState.attacking&&!h.cState.dashing&&r.Skill(12)&&
               !r.ChargingGuard&&now>=r.GuardUntil&&now>=r.NextGuard&&
               now-heldSince>=Rules.PrepareAt&&now-heldSince<Rules.PrepareLimit&&!Keys.Down(KeyConfig.Attack.Value)){
                resumeGuard=false;
                actions.InterruptBlade();actions.StopCharge();buffered=0;r.Holding=false;
                r.ResumeGuard(now);
            }
            if(r.ChargingGuard&&now-r.GuardStart>=Rules.CancelAt){
                r.StopPreparing(false);r.GuardHint=false;
                if(actions.Sound!=null)actions.Sound("无量取消",h);
            }
            if(r.ChargingGuard&&guardHeld&&now-r.GuardStart>=Rules.PrepareAt){
                if(Keys.Down(KeyConfig.Attack.Value))buffered=now+160;
                if(Keys.Down(KeyConfig.Talisman.Value))sealBuffer=now+160;
                if(now-r.GuardStart>=Rules.ReadyAt)r.CounterReady(now,true,link.Frame,Rules.ReadyAt);
            }
            if(r.ChargingGuard&&(!h.cState.onGround||h.cState.dashing||
                (((!guardHeld&&now-r.GuardStart<Rules.PrepareAt)||r.CanBranchCounter(now,guardHeld))&&
                (now<buffered||Keys.Down(KeyConfig.Attack.Value)||(WantsSeal(now)&&r.Qi>0))))){
                bool toFoo=h.cState.onGround&&!h.cState.dashing&&WantsSeal(now)&&r.Qi>0;
                resumeGuard=false;
                r.StopPreparing(toFoo);
                if(!toFoo&&r.GuardHint&&actions.Sound!=null)actions.Sound("无量取消",h);
            }
            if(r.ChargingGuard&&!r.GuardHint&&now-r.GuardStart>=Rules.ReadyAt){
                r.GuardHint=true;actions.ConfirmSound(h);
            }
            bool abort=r.ChargingGuard&&!guardHeld&&now-r.GuardStart>=Rules.PrepareAt&&now-r.GuardStart<Rules.EnterBufferAt;
            if(abort&&actions.Sound!=null)actions.Sound("无量取消",h);
            if(r.CounterReady(now,guardHeld,link.Frame,Rules.ReadyAt)){
                actions.Pose(h,"Parry Stance Flash",now,850);
                if(actions.Sound!=null)actions.Sound("蓄力反击",h);
                return "无量反击";
            }
            if(guardDown)return StartGuard(h,r,link,now);
            if(r.ChargingGuard)return null;
            if(r.Defending(now))return null;
            if(Keys.Down(KeyConfig.Talisman.Value))sealBuffer=now+280;
            bool cast=now<sealBuffer;
            bool flow=cast&&r.Style==1;
            bool adjust=cast&&r.Style==2;
            if(Keys.Down(KeyConfig.Attack.Value)){dashBuffered=(dashBuffered&&now<buffered)||h.cState.isSprinting||now-lastSprint<100;buffered=now+190;}
            if(!r.Holding&&!cast&&now>=buffered&&Keys.Held(KeyConfig.Attack.Value)&&(r.Access&2)!=0&&now>=r.NextHit){
                r.Begin(now);dashBuffered=false;
            }
            if(!r.Holding && now>=buffered && !flow && !cast)return null;
            if((!cast&&!h.CanAttack()) || h.cState.attacking || h.cState.dashing || h.cState.airDashing) {
                if(r.Holding&&Keys.Held(KeyConfig.Attack.Value))r.AdvanceSword(Time.deltaTime*1000.0,false);return null;
            }
            bool low=d.health*4<=d.maxHealth;
            if(r.Holding&&!cast){
                if(Keys.Held(KeyConfig.Attack.Value))r.AdvanceSword(Time.deltaTime*1000.0,h.VelocityCurrent.x==0f);
                if(!Keys.Held(KeyConfig.Attack.Value)){
                    float chargeRange;
                    int chargeDamage=r.ReleaseCharge(now,link.Charge,link.Recovery,low,out chargeRange);
                    actions.StopCharge();
                    if(chargeDamage>0){actions.Swing(h,now,r.MeleeDamage(Rules.SwordDamage(chargeDamage,KeyConfig.BladeTenths)),chargeRange*r.MeleeReach,r.Combo);return "乾坤剑";}
                }else if((r.Access&2)!=0&&now>=r.NextHit){
                    if(r.Instant || r.SwordTime(now)>link.Charge)actions.Charge(h,r.ChargeReady(now,link.Charge),now);
                }
            }
            if(now<r.NextHit&&!(cast&&actions.BladeRecovery(now)))return null;
            if(cast || flow) {
                sealBuffer=0;
                if(flow && !r.Available(1))return "尚未习得行云流水";
                if(adjust&&!r.Available(2))return "尚未习得收放自如";
                int cost=adjust?1:r.Cost(flow);
                if(cost==0 || r.Qi<cost)return "气力不足";
                DashStartX=h.GetComponent<Rigidbody2D>().position.x;
                r.ReserveCast(1);castingRules=r;
                windup=0; // Shared ground/air startup. Skip the air-only anticipation in the visual track.
                Suspend(h);
                variable=adjust;castStart=now+windup;
                direction=h.cState.facingRight?1:-1;travel=0;travelLimit=Reach;crossed=null;stopped=swing=false;attached=0;
                actions.ExitForm(now,r);actions.StopCharge();actions.InterruptBlade();sealBuffer=buffered=0;automatic=flow;power=cost;lastDot=0;r.Holding=false;
                until=castStart+FlowDelay;
                Advance(h,r,now);
                return variable?"收放自如":flow?"行云流水":"一气贯通 · 按住 "+KeyConfig.Label(KeyConfig.Talisman.Value);
            }
            if(now>=buffered)return null;
            buffered=0;
            bool air=!h.cState.onGround;
            bool kick=air&&r.Skill(17)&&Mod.DownInput();
            if(kick)r.ComboEnd=0;
            float range;
            int amount=KeyConfig.SolSword&&!kick?r.PressForm(now,link.Recovery,low,air,h.cState.wallSliding||h.cState.wallClinging,out range):r.PressAttack(now,link.Recovery,low,out range);
            if(amount<=0)return null;
            if(kick){
                r.Holding=false;r.ComboEnd=0;
                actions.Swing(h,now,amount,range,5);
                if(actions.Sound!=null){actions.Sound("空中跳",h);actions.Sound("踢颅击",h);}
                return "踢颅击";
            }
            bool sprint=!KeyConfig.SolSword&&dashBuffered&&(!air||now-lastSprint<100);
            if(r.Combo==0||(!sprint&&r.Combo>=1&&r.Combo<=3))amount=Rules.SwordDamage(amount,KeyConfig.BladeTenths);
            actions.Swing(h,now,r.MeleeDamage(amount),range*r.MeleeReach,r.Combo);
            if(sprint){dashBuffered=false;actions.DodgeSlash(now-lastSprint<450?sprintSpeed:h.VelocityCurrent.x);return "冲刺斩";}
            return r.Combo==0?"乾坤剑":"三元剑 · "+r.Combo;
        }
    }
}


