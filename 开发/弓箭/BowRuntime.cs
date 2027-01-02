using System;
using System.Collections.Generic;
using UnityEngine;
using GlobalEnums;
namespace NineWeave {
    public sealed partial class Mod {
        BowRules bow=new BowRules();
        Weave bowTree;
        long drawnAt,nextShot;
        internal float lastAimAngle;
        Rigidbody2D fixedBow;
        RigidbodyConstraints2D bowLocks;
        TimeManager.TimeControlInstance bowTime;
        void ReleaseFeet(){
            if(bowTime!=null){bowTime.Release();bowTime=null;}
            if(fixedBow)fixedBow.constraints&=~bowLocks;
            bowLocks=0;
            fixedBow=null;
        }
        // PlayerWeaponState.AnimationEvent(2) calls ReleaseCheck(true) at frame 45.
        const int ArrowReleaseMs=45*1000/60;
        public long LastDrawDuration {get;private set;}
        readonly List<BowProjectile> flights=new List<BowProjectile>();
        void SyncBow(){
            if(bowTree==r.Native)return;
            bowTree=r.Native;
            try {bow=BowProgress.Restore(bowTree,Progress.ReadBow(scene),r.TrialBasics);}
            catch(FormatException e){Logger.LogWarning(e.Message);bow=new BowRules();}
            if(Progress.Maxed&&Progress.ReadBow(scene)==0)bow.FreeRefill();
            if(Progress.FullTrial){
                bow.UnlockBow();
                for(int m=0;m<3;m++)for(int l=bow.Level((BowMode)m)+1;l<=3;l++)bow.GrantLevel((BowMode)m,l);
                while(bow.GrantCapacityUpgrade()){}
                bow.FreeRefill();
            }
            SaveBow();
        }
        void SaveBow(){
            if(bow.Unlocked&&scene!=null&&scene==SceneData.instance&&player==PlayerData.instance&&bowTree==r.Native)
                Progress.StoreBow(scene,BowProgress.Pack(bow));
        }
        void CancelBow(bool purge){
            ReleaseFeet();bow.Cancel();
            if(!purge)return;
            foreach(var f in flights)if(f)f.Stop();
            flights.Clear();nextShot=0;
        }
        void Supply(){if(bow.Unlocked&&bow.GainRepository(1)>0)SaveBow();}
        bool TryBow(HeroController h,long now){
            if(r.GearLocked||!bow.Unlocked)return false;
            if(fight.Casting||now<r.GuardUntil||r.Holding||r.ChargingGuard||h.cState.attacking||h.cState.dashing||h.cState.swimming||now<r.NextHit){ReleaseFeet();bow.Cancel();return false;}
            if(!bow.Aiming&&(Keys.Down(KeyConfig.Guard.Value)||Keys.Down(KeyConfig.Attack.Value)||Keys.Down(KeyConfig.Talisman.Value))){
                ReleaseFeet();bow.Cancel();return false;
            }
            if(Keys.Down(KeyConfig.BowCycle.Value)&&!bow.Aiming){if(bow.Cycle(1))SaveBow();return true;}
            if(!bow.Aiming&&Keys.Down(KeyConfig.Bow.Value)&&now>=nextShot&&bow.Begin(false,false,1))drawnAt=now;
            if(!bow.Aiming)return false;
            var body=h.GetComponent<Rigidbody2D>();
            if(body){
                if(!fixedBow){
                    fixedBow=body;
                    var axes=h.cState.onGround?RigidbodyConstraints2D.FreezePositionX:RigidbodyConstraints2D.FreezePosition;
                    bowLocks=axes&~body.constraints;
                    body.constraints|=bowLocks;
                    bowTime=TimeManager.CreateTimeControl(1f);
                }
                // PlayerWeaponState uses unscaled time. Keep the host ticking for input and cancellation.
                bowTime.TimeScale=Mathf.Lerp(1f,.1f,(now-drawnAt)/500f);
                body.linearVelocity=new Vector2(0,(body.constraints&RigidbodyConstraints2D.FreezePositionY)!=0?0:body.linearVelocity.y);
            }
            var input=SolKeys();var state=h.cState;
            int x=input==null?0:(input.Right.IsPressed?1:0)-(input.Left.IsPressed?1:0);
            int y=input==null?0:(input.Up.IsPressed?1:0)-(input.Down.IsPressed?1:0);
            if(!state.wallSliding&&x!=0&&state.facingRight!=(x>0)){
                if(x>0)h.FaceRight();else h.FaceLeft();
            }
            if(now-drawnAt<ArrowReleaseMs)return true;
            bow.ChargedReady();
            float angle=BowRules.Aim(x,y,state.facingRight,state.wallSliding?(state.facingRight?-1:1):0);
            lastAimAngle=angle;
            BowShot shot;
            if(!bow.Release(angle,out shot))return true;
            ReleaseFeet();LastDrawDuration=now-drawnAt;
            var settings=FlightSettings(h,shot);
            flights.RemoveAll(f=>!f);
            try{
                Sprite sprite=null;
#if !GAMEPLAY_ONLY
                sprite=media.Arrow(shot.Profile.Mode);
#endif
                var flight=BowProjectile.Spawn(shot,Fight.Origin(h),h.gameObject,settings,sprite,null,Impact,ArrowEnd,null,null);
                ConnectParts(flight);
                flights.Add(flight);
#if !GAMEPLAY_ONLY
                if(sprite&&media.SourceRenderer){
                    var renderer=flight.GetComponent<SpriteRenderer>();
                    renderer.sortingLayerID=media.SourceRenderer.sortingLayerID;
                    renderer.sortingOrder=media.SourceRenderer.sortingOrder+1;
                    flight.gameObject.layer=media.SourceRenderer.gameObject.layer;
                    flight.transform.localScale=Vector3.one*media.ArrowScale;
                    media.LightArrow(renderer,shot.Profile.Mode,shot.Profile.Level);
                }
#endif
            }catch{bow.GainAmmo(shot.AmmoCost);throw;}
            var mode=shot.Profile.Mode;
            if(fight.actions.Sound!=null)fight.actions.Sound(mode==BowMode.Cloud?"穿云发射":mode==BowMode.Explosion?"爆破发射":"追踪发射",h);
            fight.actions.Pose(h,shot.Charged?"蓄力放箭":mode==BowMode.Explosion?"爆破放箭":"放箭",now,link.Recovery);
            SaveBow();nextShot=r.NextHit=now+link.Recovery;
            Logger.LogInfo(shot.Profile.Name+" 等级 "+shot.Profile.Level+" 蓄力 "+shot.Charged+" 余量 "+bow.Ammo);
            return true;
        }
        static BowFlightConfig FlightSettings(HeroController h,BowShot shot){
            return new BowFlightConfig{
                TerrainMask=(1<<(int)PhysLayers.TERRAIN)|(1<<(int)PhysLayers.SOFT_TERRAIN),EnemyMask=Fight.Enemies,
                Speed=shot.Profile.Mode==BowMode.Tracking?22:33,CollisionRadius=.18f,BeamRadius=Mathf.Max(.65f,h.GetComponent<Collider2D>().bounds.extents.y*.9f),MaxDistance=shot.Profile.Mode==BowMode.Tracking?110:18,Lifetime=shot.Profile.Mode==BowMode.Tracking?5f:1.2f,
                CloudMaxTargets=shot.Profile.Level==3?0:shot.Profile.Level,ExplosionRequiresLineOfSight=true,
                ExplosionRadius=4.5f+.5f*shot.Profile.Level,TrackingRadius=9,TrackingDegreesPerSecond=600,TrackingSearchInterval=.06f};
        }
        void ConnectParts(BowProjectile flight){
            flight.ResolvePart=box=>Fight.Lamp(box);
            flight.DamagePart=PartImpact;
        }
        void PartImpact(Component part,BowImpact impact){
            var h=HeroController.UnsafeInstance;
            if(!h||Active(h)!=this||h.cState.dead||h.cState.transitioning||h.controlReqlinquished||impact.Source!=h.gameObject)return;
            var hit=new HitInstance{Source=impact.Source,IsHeroDamage=true,IsFirstHit=true,
                AttackType=AttackTypes.Spell,Multiplier=1,MagnitudeMultiplier=1,
                Direction=Mathf.Atan2(impact.Direction.y,impact.Direction.x)*Mathf.Rad2Deg,
                DamageDealt=BowProgress.Damage(impact.Shot,KeyConfig.ArrowTenths),SilkGeneration=HitSilkGeneration.None};
            if(!Fight.HitLamp(part as PlayMakerFSM,hit)||impact.Explosion)return;
            if(fight.actions.Sound!=null)fight.actions.Sound(impact.Shot.Profile.Mode==BowMode.Cloud?"穿云命中":"追踪命中",h);
            if(fight.actions.HitFlash!=null)fight.actions.HitFlash(impact.Position,"YeeAttackHitEnemy");
        }
        void ArrowEnd(BowImpact impact){
            var h=HeroController.UnsafeInstance;
            if(!impact.Explosion||!h||Active(h)!=this||impact.Source!=h.gameObject||h.cState.transitioning)return;
            if(fight.actions.Sound!=null)fight.actions.Sound("爆破命中",h);
#if !GAMEPLAY_ONLY
            media.BurstAt(impact.Position,(4.5f+.5f*impact.Shot.Profile.Level)/(2.1f+.35f*impact.Shot.Profile.Level));
#endif
        }
        static void ArrowDamage(HealthManager enemy,BowImpact impact,int damage){
            Fight.ownHits++;
            try{BowProjectile.ApplyHostHit(enemy,impact,damage,AttackTypes.Spell);}
            finally{Fight.ownHits--;}
        }
        void Impact(HealthManager enemy,BowImpact impact){
            var h=HeroController.UnsafeInstance;
            if(!h||Active(h)!=this||h.cState.dead||h.cState.transitioning||h.controlReqlinquished||impact.Source!=h.gameObject)return;
            int hp=enemy.hp;Vector3 center=impact.Position;
            ArrowDamage(enemy,impact,BowProgress.Damage(impact.Shot,KeyConfig.ArrowTenths));
            if(hp>0&&(!enemy||enemy.hp<hp)&&fight.actions.Sound!=null&&impact.Shot.Profile.Mode!=BowMode.Explosion)
                fight.actions.Sound(impact.Shot.Profile.Mode==BowMode.Cloud?"穿云命中":"追踪命中",h);
            if(hp>0&&(!enemy||enemy.hp<hp)&&fight.actions.HitFlash!=null&&impact.Shot.Profile.Mode!=BowMode.Explosion)
                fight.actions.HitFlash(center,"YeeAttackHitEnemy");
            if(hp>0&&(!enemy||enemy.hp<=0&&(!enemy.hasSpecialDeath||enemy.isDead)))Supply();
        }
    }
}


