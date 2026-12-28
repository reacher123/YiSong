using System;
using System.Collections.Generic;
using UnityEngine;

namespace NineWeave {
    // Explicit HOST units. No value here is an implied reconstruction of Nine Sols balance.
    public sealed class BowFlightConfig {
        public float Speed,MaxDistance,Lifetime,CollisionRadius,BeamRadius;
        public int TerrainMask,EnemyMask;
        public bool TerrainTriggersBlock,ExplosionRequiresLineOfSight;
        // 0 = unlimited; 1 = stop at first distinct target. Caller chooses each arrow level.
        public int CloudMaxTargets;
        public float ExplosionRadius,TrackingRadius,TrackingDegreesPerSecond,TrackingSearchInterval;
        public BowFlightConfig Copy() {return (BowFlightConfig)MemberwiseClone();}
        static bool Positive(float n) {return n>0&&!float.IsNaN(n)&&!float.IsInfinity(n);}
        public void Validate(BowMode mode) {
            if(!Positive(Speed)||!Positive(MaxDistance)||!Positive(Lifetime)||!Positive(CollisionRadius)||TerrainMask==0||EnemyMask==0||CloudMaxTargets<0)
                throw new ArgumentException("弓弹配置必须明确提供有效的宿主速度、距离、寿命、半径与碰撞层");
            if((TerrainMask&EnemyMask)!=0)throw new ArgumentException("地形与敌人碰撞层必须分开，避免敌人被当作墙壁");
            if(mode==BowMode.Explosion&&!Positive(ExplosionRadius))throw new ArgumentException("爆破范围未配置");
            if(mode==BowMode.Tracking&&(!Positive(TrackingRadius)||!Positive(TrackingDegreesPerSecond)||!Positive(TrackingSearchInterval)))throw new ArgumentException("追踪参数未配置");
        }
    }

    public sealed class BowImpact {
        public readonly BowShot Shot;
        public readonly GameObject Source;
        public readonly Vector2 Position,Direction;
        public readonly bool Explosion;
        internal BowImpact(BowShot shot,GameObject source,Vector2 position,Vector2 direction,bool explosion) {
            Shot=shot;Source=source;Position=position;Direction=direction;Explosion=explosion;
        }
    }

    // Swept physics; no Rigidbody, native damage prefab or direct hp writes.
    // Source metadata verified 2026-12-15: resources.assets tracking PoolObject78082 /
    // Projectile87309 Speed700; follower86756 min400/max800, MaxRotateSpeed600,
    // maxFollowTime5, pool timeout20. Exploding PoolObject96060/93097/93096 Speed1500.
    // These are SOURCE units; no host defaults are derived from them. NormalAttackDmg62277
    // BaseValue20 and third62270 BaseValue40 are useful normalization references, NOT host hp.
    public sealed class BowProjectile : MonoBehaviour {
        BowShot shot;
        BowFlightConfig config;
        GameObject owner;
        Vector2 direction;
        float elapsed,distance,searchAt,returnAt;
        readonly Dictionary<int,float> nextPass=new Dictionary<int,float>();
        bool running,ended;
        Component trackingTarget;
        // Optional per-flight adapter for independently damageable encounter parts.
        // The normal projectile API and reflected shots still use HealthManager.
        internal Func<Collider2D,Component> ResolvePart;
        internal Action<Component,BowImpact> DamagePart;
        Collider2D trackingCollider;
        Action<HealthManager,BowImpact> damage;
        Action<BowImpact> impactEffect;
        Func<Collider2D,HealthManager> resolve;
        Func<HealthManager,bool> eligible;
        readonly HashSet<int> hitTargets=new HashSet<int>();
        readonly List<RaycastHit2D> beamHits=new List<RaycastHit2D>();
        readonly List<RaycastHit2D> casts=new List<RaycastHit2D>();
        readonly List<RaycastHit2D> sight=new List<RaycastHit2D>();
        readonly List<Collider2D> overlaps=new List<Collider2D>();

        // Caller must supply locally extracted original sprite/material, or attach its own visuals.
        // null sprite creates no renderer; no substitute artwork is ever drawn.
        public static BowProjectile Spawn(BowShot shot,Vector3 position,GameObject owner,
            BowFlightConfig config,Sprite originalSprite,Material originalMaterial,
            Action<HealthManager,BowImpact> onDamage,Action<BowImpact> onImpact,
            Func<Collider2D,HealthManager> resolveTarget,Func<HealthManager,bool> canTarget) {
            if(shot==null||config==null||onDamage==null)throw new ArgumentNullException();
            config.Validate(shot.Profile.Mode);
            var go=new GameObject("NineWeave Bow Projectile");go.transform.position=position;
            if(originalSprite!=null) {
                var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=originalSprite;
                if(originalMaterial!=null)renderer.sharedMaterial=originalMaterial;
            }
            var projectile=go.AddComponent<BowProjectile>();
            projectile.Initialize(shot,owner,config,onDamage,onImpact,resolveTarget,canTarget);
            return projectile;
        }

        // Initialize once on an existing caller-owned visual GameObject as an alternative to Spawn.
        public void Initialize(BowShot value,GameObject source,BowFlightConfig settings,
            Action<HealthManager,BowImpact> onDamage,Action<BowImpact> onImpact,
            Func<Collider2D,HealthManager> resolveTarget,Func<HealthManager,bool> canTarget) {
            if(running||ended)throw new InvalidOperationException("弓弹只能初始化一次");
            if(value==null||settings==null||onDamage==null)throw new ArgumentNullException();
            settings.Validate(value.Profile.Mode);
            shot=value;owner=source;config=settings.Copy();damage=onDamage;impactEffect=onImpact;
            resolve=resolveTarget??CanonicalHealth;eligible=canTarget??LiveEnemy;
            float angle=shot.Angle*Mathf.Deg2Rad;direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            elapsed=distance=searchAt=0;running=true;Align();
        }
        // Multi-phase bosses can have zero HP while their active damage
        // receiver is still waiting for the hit that advances the phase.
        public static bool LiveEnemy(HealthManager target) {
            return target&&target.isActiveAndEnabled&&!target.isDead&&(target.hp>0||target.hasSpecialDeath);
        }
        // Optional callback adapter. Host chooses normalized damage explicitly; never pass source
        // BaseDamage here without its own validated unit/balance conversion. Hit preserves native
        // immunity/block/recoil handling. No IgnoreInvulnerable/IgnoreBlock flags are set.
        public static void ApplyHostHit(HealthManager target,BowImpact impact,int hostDamage,AttackTypes attackType) {
            if(impact==null)throw new ArgumentNullException("impact");
            if(hostDamage<1)throw new ArgumentOutOfRangeException("hostDamage");
            if(!LiveEnemy(target))return;
            target.Hit(new HitInstance {
                Source=impact.Source,AttackType=attackType,DamageDealt=hostDamage,Multiplier=1f,
                MagnitudeMultiplier=1f,Direction=Mathf.Atan2(impact.Direction.y,impact.Direction.x)*Mathf.Rad2Deg,
                IsHeroDamage=true,IsManualTrigger=true
            });
        }
        // Canonicalize multipart enemies before deduplication; custom resolver may override this.
        public static HealthManager CanonicalHealth(Collider2D collider) {
            if(collider==null)return null;
            var target=collider.GetComponentInParent<HealthManager>();
            for(int i=0;target!=null&&target.SendDamageTo!=null&&target.SendDamageTo!=target&&i<16;i++)target=target.SendDamageTo;
            return target;
        }
        bool Own(Collider2D collider) {return collider==null||collider.transform.IsChildOf(transform)||(owner!=null&&collider.transform.IsChildOf(owner.transform));}
        bool Terrain(Collider2D collider) {return (config.TerrainMask&(1<<collider.gameObject.layer))!=0&&(!collider.isTrigger||config.TerrainTriggersBlock);}
        Component Target(Collider2D collider) {
            if(Own(collider)||(config.EnemyMask&(1<<collider.gameObject.layer))==0)return null;
            if(ResolvePart!=null&&collider.gameObject.layer==(int)GlobalEnums.PhysLayers.INTERACTIVE_OBJECT)
                return ResolvePart(collider);
            HealthManager target=resolve(collider);return target!=null&&eligible(target)?target:null;
        }
        ContactFilter2D Filter(int mask) {
            var filter=new ContactFilter2D();filter.SetLayerMask(mask);filter.useTriggers=true;return filter;
        }
        void Align() {transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);}
        void FixedUpdate() {
            if(!running||ended)return;
            try {Advance(Time.fixedDeltaTime);}catch(Exception ex){Debug.LogException(ex);Stop();}
        }
        void Advance(float dt) {
            if(dt<=0)return;
            dt=Mathf.Min(dt,config.Lifetime-elapsed);
            if(dt<=0){Stop();return;}
            Vector2 origin=transform.position;
            bool seeker=shot.Profile.Mode==BowMode.Tracking;
            if(seeker)Steer(origin,dt);
            float speed=config.Speed;
            if(seeker&&trackingCollider){
                // Tighten the turn near the target so a short pass cannot become
                // a permanent orbit outside a small enemy's hurtbox.
                float range=Vector2.Distance(origin,trackingCollider.bounds.center);
                speed=Mathf.Min(speed,Mathf.Max(5f,range*4f));
            }
            float travel=Mathf.Min(speed*dt,config.MaxDistance-distance);
            if(travel<=0){Stop();return;}
            if(seeker){
                // CircleCast may skip a hurtbox that already contains the arrow, even
                // after the next pass becomes due. Check the start of this sweep too.
                overlaps.Clear();
                Physics2D.OverlapCircle(origin,config.CollisionRadius,Filter(config.EnemyMask),overlaps);
                foreach(var box in overlaps){
                    var target=Target(box);
                    if(!target||!Visible(origin,box.ClosestPoint(origin))||!TryPass(target,origin))continue;
                    if(!ended)MoveTo(origin,0,dt);
                    return;
                }
            }
            casts.Clear();
            if(shot.Profile.Mode==BowMode.Cloud&&config.BeamRadius>0){
                // The beam is wider than its wall probe. Unity can omit initial overlaps from casts.
                float radius=Mathf.Max(config.CollisionRadius,config.BeamRadius);
                Physics2D.CircleCast(origin,config.CollisionRadius,direction,Filter(config.TerrainMask),casts,travel);
                var enemies=Filter(config.EnemyMask);
                beamHits.Clear();Physics2D.CircleCast(origin,radius,direction,enemies,beamHits,travel);
                casts.AddRange(beamHits);
                if(distance==0){
                    overlaps.Clear();Physics2D.OverlapCircle(origin,radius,enemies,overlaps);
                    foreach(var box in overlaps){
                        var target=Target(box);if(!target||!Visible(origin,box.ClosestPoint(origin)))continue;
                        Hit(target,origin,false);
                        if(ended)return;
                        if(config.CloudMaxTargets>0&&hitTargets.Count>=config.CloudMaxTargets){Impact(origin,null);return;}
                    }
                }
            }else Physics2D.CircleCast(origin,config.CollisionRadius,direction,Filter(config.TerrainMask|config.EnemyMask),casts,travel);
            // Ordered explicitly, with terrain winning ties so a wall's far-side enemy is not hit.
            casts.Sort(delegate(RaycastHit2D a,RaycastHit2D b) {
                int d=a.distance.CompareTo(b.distance);if(d!=0)return d;
                bool at=a.collider!=null&&Terrain(a.collider),bt=b.collider!=null&&Terrain(b.collider);
                return at==bt?0:at?-1:1;
            });
            foreach(var hit in casts) {
                Collider2D collider=hit.collider;if(Own(collider))continue;
                Vector2 center=origin+direction*Mathf.Clamp(hit.distance,0,travel);
                if(Terrain(collider)){
                    if(!seeker){Impact(center,null);return;}
                    // Player arrow 87309 uses HitSolidPolicy.remain. Keep the
                    // original lifetime and per-enemy cooldown. In the host,
                    // skim the contact plane so a seeking turn cannot bury the
                    // arrow inside solid scenery or score a hit beyond it.
                    Vector2 normal=hit.normal;
                    if(hit.distance<=.0001f){
                        Vector2 gap=origin-collider.ClosestPoint(origin);
                        if(gap.sqrMagnitude>.000001f)normal=gap.normalized;
                    }
                    if(Vector2.Dot(direction,normal)>=-.0001f)continue;
                    travel=Mathf.Max(0,Mathf.Min(hit.distance,travel)-.008f);
                    Vector2 pos=origin+direction*travel;
                    Vector2 tangent=new Vector2(normal.y,-normal.x);
                    float sign=Vector2.Dot(direction,tangent);
                    if(Mathf.Abs(sign)<.001f&&trackingCollider)
                        sign=Vector2.Dot((Vector2)trackingCollider.bounds.center-pos,tangent);
                    if(Mathf.Abs(sign)<.001f){
                        var hero=owner?owner.GetComponent<HeroController>():null;
                        sign=Mathf.Abs(tangent.y)>.7f?tangent.y:tangent.x*(hero&&!hero.cState.facingRight?-1:1);
                    }
                    direction=tangent*(sign<0?-1f:1f);
                    MoveTo(pos,travel,dt);
                    return;
                }
                Component target=Target(collider);if(target==null||hitTargets.Contains(target.GetInstanceID()))continue;
                if(shot.Profile.Mode==BowMode.Cloud&&!Visible(origin,collider.ClosestPoint(origin)))continue;
                if(shot.Profile.Mode==BowMode.Explosion){Impact(center,target);return;}
                if(seeker){
                    if(!TryPass(target,center))continue;
                    travel=Mathf.Clamp(hit.distance,0,travel);
                    if(ended)return;
                    break;
                }
                Hit(target,center,false);
                if(ended)return;
                if(shot.Profile.Mode!=BowMode.Cloud||(config.CloudMaxTargets>0&&hitTargets.Count>=config.CloudMaxTargets)) {Impact(center,null);return;}
            }
            MoveTo(origin+direction*travel,travel,dt);
        }
        bool TryPass(Component target,Vector2 center){
            int id=target.GetInstanceID();float ready;
            if(nextPass.TryGetValue(id,out ready)&&elapsed<ready)return false;
            // Multipart hurtboxes and both contact paths share one cooldown.
            nextPass[id]=elapsed+.30f;
            trackingTarget=null;trackingCollider=null;
            returnAt=searchAt=elapsed+.10f;
            Deliver(target,new BowImpact(shot,owner,center,direction,false));
            return true;
        }
        void MoveTo(Vector2 pos,float travel,float dt){
            transform.position=new Vector3(pos.x,pos.y,transform.position.z);
            elapsed+=dt;distance+=travel;Align();
            if(elapsed>=config.Lifetime||distance>=config.MaxDistance)Stop();
        }
        void Deliver(Component target,BowImpact impact){
            var enemy=target as HealthManager;
            if(enemy)damage(enemy,impact);
            else if(target&&DamagePart!=null)DamagePart(target,impact);
        }
        void Hit(Component target,Vector2 position,bool explosion) {
            if(target==null||!hitTargets.Add(target.GetInstanceID()))return;
            Deliver(target,new BowImpact(shot,owner,position,direction,explosion));
        }
        void Impact(Vector2 position,Component directTarget) {
            if(ended)return;
            // Stop before callbacks to prevent re-entrant damage/physics from detonating twice.
            ended=true;running=false;
            transform.position=new Vector3(position.x,position.y,transform.position.z);
            try {
                if(shot.Profile.Mode==BowMode.Explosion) {
                    Hit(directTarget,position,true);
                    overlaps.Clear();Physics2D.OverlapCircle(position,config.ExplosionRadius,Filter(config.EnemyMask),overlaps);
                    foreach(Collider2D collider in overlaps) {
                        Component target=Target(collider);if(target==null)continue;
                        Vector2 near=collider.ClosestPoint(position);
                        if(config.ExplosionRequiresLineOfSight&&!Visible(position,near))continue;
                        Hit(target,position,true);
                    }
                }
                if(impactEffect!=null)impactEffect(new BowImpact(shot,owner,position,direction,shot.Profile.Mode==BowMode.Explosion));
            } finally {Destroy(gameObject);}
        }
        bool Visible(Vector2 origin,Vector2 point) {
            Vector2 delta=point-origin;if(delta.sqrMagnitude<0.000001f)return true;
            sight.Clear();Physics2D.Raycast(origin,delta.normalized,Filter(config.TerrainMask),sight,delta.magnitude);
            foreach(var hit in sight)if(!Own(hit.collider)&&Terrain(hit.collider))return false;
            return true;
        }
        void Steer(Vector2 origin,float dt) {
            if(elapsed<returnAt)return;
            bool valid=trackingTarget!=null&&trackingCollider!=null&&trackingCollider.enabled&&trackingCollider.gameObject.activeInHierarchy&&Target(trackingCollider)==trackingTarget&&
                ((Vector2)trackingCollider.bounds.center-origin).sqrMagnitude<=config.TrackingRadius*config.TrackingRadius&&Visible(origin,trackingCollider.bounds.center);
            if(!valid){trackingTarget=null;trackingCollider=null;}
            if(elapsed>=searchAt) {
                searchAt=elapsed+config.TrackingSearchInterval;
                if(trackingTarget==null) {
                    overlaps.Clear();Physics2D.OverlapCircle(origin,config.TrackingRadius,Filter(config.EnemyMask),overlaps);
                    float best=float.PositiveInfinity;
                    foreach(Collider2D collider in overlaps) {
                        Component target=Target(collider);if(target==null)continue;
                        Vector2 point=collider.bounds.center;float square=(point-origin).sqrMagnitude;
                        float ready;
                        if(nextPass.TryGetValue(target.GetInstanceID(),out ready)&&ready>elapsed)square+=config.TrackingRadius*config.TrackingRadius;
                        if(square>=best||!Visible(origin,point))continue;
                        best=square;trackingTarget=target;trackingCollider=collider;
                    }
                }
            }
            if(trackingCollider==null)return;
            Vector2 desired=(Vector2)trackingCollider.bounds.center-origin;
            if(desired.sqrMagnitude<0.000001f)return;
            float angle=Mathf.MoveTowardsAngle(Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,
                Mathf.Atan2(desired.y,desired.x)*Mathf.Rad2Deg,config.TrackingDegreesPerSecond*dt)*Mathf.Deg2Rad;
            direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        }
        public void Stop() {if(ended)return;ended=true;running=false;Destroy(gameObject);}
        void OnDisable() {running=false;}
    }
}
