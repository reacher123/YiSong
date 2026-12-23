using System;
using System.Globalization;

namespace NineWeave {
    public enum BowMode { Cloud=0, Explosion=1, Tracking=2 }

    // Reference metadata, NOT host damage or whole-volley damage.
    public sealed class BowProfile {
        public readonly BowMode Mode;
        public readonly int Level,SourceAsset;
        public readonly float SourceBaseDamage,SourceLevelMultiplier;
        public string Name { get { return Mode==BowMode.Cloud?"穿云箭":Mode==BowMode.Explosion?"爆破箭":"追踪箭"; } }
        public BowProfile(BowMode mode,int level) {
            if((int)mode<0||(int)mode>2||level<1||level>3)throw new ArgumentOutOfRangeException();
            Mode=mode;Level=level;SourceAsset=62307+(int)mode*3+level-1;
            SourceBaseDamage=mode==BowMode.Cloud?136f:mode==BowMode.Explosion?18f:30f;
            SourceLevelMultiplier=level==1?1f:level==2?1.35f:1.7f;
        }
    }

    public sealed class BowShot {
        public readonly BowProfile Profile;
        public readonly int AmmoCost;
        public readonly bool Charged;
        public readonly float Angle;
        internal BowShot(BowProfile p,int cost,bool charged,float angle) {Profile=p;AmmoCost=cost;Charged=charged;Angle=angle;}
    }

    // Pure independent state. Caller owns input, animation events, projectile implementation,
    // damage mapping and durable storage; this class never loads either game's code.
    public sealed class BowRules {
        public const int BaseCapacity=2,MaxCapacityUpgrades=3,RepositoryCapacity=99999;
        int levels,capacityUpgrades,ammo,repository;
        BowMode selected,prepared;
        bool bowUnlocked,aiming,canRelease,charged;
        int preparedCost=1;
        public bool Unlocked { get { return bowUnlocked; } }
        public bool Aiming { get { return aiming; } }
        public bool CanRelease { get { return aiming&&canRelease; } }
        public int Ammo { get { return ammo; } }
        public int Repository { get { return repository; } }
        public int Capacity { get { return BaseCapacity+capacityUpgrades; } }
        public int CapacityUpgrades { get { return capacityUpgrades; } }
        public BowMode Selected { get { return selected; } }
        public int Level(BowMode mode) { CheckMode(mode);return (levels>>((int)mode*2))&3; }
        static void CheckMode(BowMode mode) {if((int)mode<0||(int)mode>2)throw new ArgumentOutOfRangeException("mode");}

        // Progression grants are supplied by the integration's validated purchase/unlock transaction.
        // Unlocking the bow itself does not silently grant all three arrow families or ammunition.
        public void UnlockBow() {bowUnlocked=true;}
        public bool GrantLevel(BowMode mode,int level) {
            CheckMode(mode);
            if(aiming||level<1||level>3||level!=Level(mode)+1)return false;
            levels=(levels&~(3<<((int)mode*2)))|(level<<((int)mode*2));
            if(Level(selected)==0)selected=mode;
            return true;
        }
        public bool GrantCapacityUpgrade() {
            if(aiming||capacityUpgrades>=MaxCapacityUpgrades)return false;
            capacityUpgrades++;return true;
        }
        public bool Select(BowMode mode) {
            CheckMode(mode);
            if(aiming||!bowUnlocked||Level(mode)==0)return false;
            selected=mode;return true;
        }
        public bool Cycle(int direction) {
            if(direction==0||aiming||!bowUnlocked)return false;
            int step=direction>0?1:2;
            for(int i=1;i<=3;i++) {
                BowMode m=(BowMode)(((int)selected+step*i)%3);
                if(Level(m)>0)return Select(m);
            }
            return false;
        }
        public int GainAmmo(int amount) {
            if(amount<0)throw new ArgumentOutOfRangeException("amount");
            int n=Math.Min(amount,Capacity-ammo);ammo+=n;return n;
        }
        public int GainRepository(int amount) {
            if(amount<0)throw new ArgumentOutOfRangeException("amount");
            int n=Math.Min(amount,RepositoryCapacity-repository);repository+=n;return n;
        }
        // ScriptableDataFloat.RestoreFromRepository semantics; call only at confirmed rest.
        public int Rest() {
            Cancel();int n=Math.Min(Capacity-ammo,repository);ammo+=n;repository-=n;return n;
        }
        // Separate explicit source action PlayerGiveFreeAmmoToFullAction, NOT implicit every rest.
        public void FreeRefill() {Cancel();ammo=Capacity;}

        // Charged readiness comes from an animation event, not a guessed hold duration.
        public bool Begin(bool movementLocked,bool slowWalking,int configuredAmmoCost) {
            if(configuredAmmoCost<1)throw new ArgumentOutOfRangeException("configuredAmmoCost");
            if(aiming||!bowUnlocked||Level(selected)==0||movementLocked||slowWalking||ammo<configuredAmmoCost)return false;
            prepared=selected;preparedCost=configuredAmmoCost;aiming=true;canRelease=false;charged=false;return true;
        }
        public void ReleaseReady() {if(aiming)canRelease=true;}
        public void ChargedReady() {if(aiming){charged=true;canRelease=true;}}
        public bool Release(float angle,out BowShot shot) {
            shot=null;
            if(float.IsNaN(angle)||float.IsInfinity(angle))throw new ArgumentOutOfRangeException("angle");
            if(!CanRelease)return false;
            int cost=charged?preparedCost:1;
            if(ammo<cost){Cancel();return false;}
            shot=new BowShot(new BowProfile(prepared,Level(prepared)),cost,charged,angle);
            ammo-=cost;Cancel();return true;
        }
        public void Cancel() {aiming=false;canRelease=false;charged=false;}
        public static float Aim(float x,float y,bool facingRight,int wallSlideDir) {
            if(float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y))throw new ArgumentOutOfRangeException();
            if(wallSlideDir==-1)return 0f;
            if(wallSlideDir==1)return 180f;
            if(x==0f&&y==0f)return facingRight?0f:180f;
            return (float)(Math.Round(Math.Atan2(y,x)*180.0/Math.PI/45.0,MidpointRounding.ToEven)*45.0);
        }

        public override string ToString() {
            return string.Format(CultureInfo.InvariantCulture,"NWB1 {0} {1} {2} {3} {4} {5}",bowUnlocked?1:0,levels,capacityUpgrades,ammo,repository,(int)selected);
        }
        public static BowRules Read(string line) {
            if(line==null)throw new FormatException("弓箭存档为空");
            var p=line.Trim().Split(' ');int[] v=new int[6];
            if(p.Length!=7||p[0]!="NWB1")throw new FormatException("弓箭存档版本错误");
            for(int i=0;i<6;i++)if(!int.TryParse(p[i+1],NumberStyles.Integer,CultureInfo.InvariantCulture,out v[i]))throw new FormatException();
            if(v[0]<0||v[0]>1||v[1]<0||v[1]>63||v[2]<0||v[2]>3||v[3]<0||v[3]>BaseCapacity+v[2]||v[4]<0||v[4]>RepositoryCapacity||v[5]<0||v[5]>2)throw new FormatException("弓箭存档数值越界");
            var r=new BowRules {bowUnlocked=v[0]==1,levels=v[1],capacityUpgrades=v[2],ammo=v[3],repository=v[4],selected=(BowMode)v[5]};
            if(r.levels!=0&&r.Level(r.selected)==0)throw new FormatException("选中了未获得箭种");
            return r;
        }
    }
}
