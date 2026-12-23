using System;
namespace NineWeave {
    // Only inventory persists. Derive capabilities afresh from this slot's exploration and skills.
    public static class BowProgress {
        const int Version=1<<22;
        public static int Pack(BowRules b){
            return b.Unlocked ? Version | b.Ammo | ((int)b.Selected<<3) | (b.Repository<<5) : 0;
        }
        public static BowRules Restore(Weave w,int inventory,bool trialBasics=false){
            if(w==null||!w.Valid())throw new ArgumentException("经络记录错误");
            var b=new BowRules();
            if(w.Campaign){
                b.UnlockBow();
                for(int i=0;i<=w.Metal;i++)b.GrantLevel((BowMode)(i%3),1+i/3);
                for(int i=0;i<Math.Min(3,w.Metal/2);i++)b.GrantCapacityUpgrade();
            }else{
            if(!trialBasics&&!w.Access(1))return b;
            b.UnlockBow();
            Grant(b,BowMode.Cloud,true,w.Skill(20),w.Skill(28));
            Grant(b,BowMode.Explosion,trialBasics||w.Access(3),w.Skill(22),w.Skill(33));
            Grant(b,BowMode.Tracking,trialBasics||w.Access(5),w.Skill(24),w.Skill(31));
            foreach(int i in new[]{7,15,29})if(w.Skill(i))b.GrantCapacityUpgrade();
            }
            if(inventory==0){b.GainAmmo(2);b.GainRepository(5);return b;}
            int ammo=inventory&7,selected=(inventory>>3)&3,stock=(inventory>>5)&131071;
            if((inventory>>22)!=1||ammo>5||selected==3||stock>BowRules.RepositoryCapacity)
                throw new FormatException("弓箭库存无效");
            b.GainAmmo(ammo);b.GainRepository(stock);b.Select((BowMode)selected);
            return b;
        }
        static void Grant(BowRules b,BowMode mode,bool unlocked,bool second,bool third){
            if(!unlocked)return;
            b.GrantLevel(mode,1);
            if(second){b.GrantLevel(mode,2);if(third)b.GrantLevel(mode,3);}
        }
        public static int Damage(BowShot shot,int tenths){
            int percent=shot.Profile.Mode==BowMode.Tracking?64:100;
            return (BaseDamage(shot)*Math.Max(10,Math.Min(20,tenths))*percent+500)/1000;
        }
        public static int Damage(BowShot shot){return Damage(shot,10);}
        static int BaseDamage(BowShot shot){
            const int basic=8;
            // Use exact hundredths. Mono and the standalone runner otherwise disagree at 5 x 1.70.
            int percent=(int)Math.Round(100d*shot.Profile.SourceLevelMultiplier);
            int original=(int)Math.Round(basic*percent*(shot.Charged?175:100)/10000m,MidpointRounding.ToEven);
            return (original*3+1)/2;
        }
    }
}
