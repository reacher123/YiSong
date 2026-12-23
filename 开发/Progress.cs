using System;
using UnityEngine;

namespace NineWeave {
    public static class Progress {
        // The host may keep the same PlayerData and SceneData objects after a purchase.
        // Refresh from the committed slot on the next frame, even without a menu callback.
        public static uint Revision {get;private set;}
        internal static Func<bool> MenuCommitAllowed;
        const string Section="NineWeave.v1", Id="Nodes";
        static readonly bool sandbox=!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("NW_SANDBOX"));
        static readonly bool trial=sandbox&&Environment.GetEnvironmentVariable("NW_FULL_TRIAL")=="1";
        static readonly bool campaign=sandbox&&!trial&&Environment.GetEnvironmentVariable("NW_CAMPAIGN")=="1";
        public static bool FullTrial {get{return trial;}}
        internal static bool LocalInstall=false;
        static SceneData rematch;
        internal static bool InRematch {get{return rematch!=null;}}
        // A temporary scene store is not a new profile. Never stamp MaxYi on the proxy.
        internal static void BindSession(SceneData previous,SceneData next,bool samePlayer){
            bool inherit=Campaign&&samePlayer&&previous!=null&&next!=null&&
                (previous==rematch||Get(previous,"MaxYi")==1)&&Get(next,"MaxYi")==0&&Get(next,"Version")==0;
            rematch=inherit?next:null;
            if(!inherit)return;
            foreach(string key in new[]{"Version","Lo","Hi","Jades","Supplies2","Bow1"})
                Set(next,key,Get(previous,key));
        }
        public static bool Maxed {get{return Campaign&&SceneData.instance!=null&&(SceneData.instance==rematch||Get(SceneData.instance,"MaxYi")==1);}}
        public static void BeginMax(SceneData s){
            Set(s,"MaxYi",1);Revision++;
        }
        public static int Extra(PlayerData d){
            return Maxed&&d.health>0?Math.Max(0,10-d.maxHealth-Get(SceneData.instance,"ExtraLost")):0;
        }
        public static int Hp(PlayerData d){return d.health+Extra(d);}
        public static int Limit(PlayerData d){return Maxed?10:d.maxHealth;}
        public static void RefillExtra(){if(Maxed)Set(SceneData.instance,"ExtraLost",0);}
        public static void Debit(PlayerData d,ref int amount){
            int take=Math.Min(Extra(d),amount);if(take<=0)return;
            Set(SceneData.instance,"ExtraLost",10-d.maxHealth-Extra(d)+take);amount-=take;
        }
        public static void Heal(HeroController h,int gain){
            var d=PlayerData.instance;
            if(Maxed&&d.health>0){
                int reserve=Math.Max(0,gain-(d.maxHealth-d.health));
                if(reserve>0){Set(SceneData.instance,"ExtraLost",Math.Max(0,Get(SceneData.instance,"ExtraLost")-reserve));gain-=reserve;}
            }
            if(gain>0)h.AddHealth(gain);
        }
        public static bool Campaign {get{return LocalInstall||campaign;}}
        // One-based IDs. Shop purchases and optional routes interleave in this suggested order.
        static readonly int[] order={8,20,5,10,11,17,23,16,6,14,7,22,1,28,27,4,15,21,18,19,25,9,26,2,3,13,24,12};
        static readonly string[] arts={"Silk Spear","Parry","Thread Sphere","Silk Charge","Silk Bomb","Silk Boss Needle"};
        public static bool FreeArt(string name){return Array.IndexOf(arts,name)>=2;}
        public static bool RewardCrest(string name){
            switch(name){case "Reaper":case "Wanderer":case "Warrior":case "Witch":case "Toolmaster":case "Seafarer":case "Spell":return true;}
            return false;
        }
        static float poll;
        static int lastNeedle,lastSpools;
        static readonly string[] MetalRooms={"Aqueduct_05","Bone_07","Coral_32","Dock_03","Under_19b","Wisp_05"};
        // PersistentBoolItem uses the base scene and pickup name. Both vendors
        // selling the Bonebottom stock share a single purchase bit.
        static int NativeMetal(PlayerData d,SceneData s){
            int count=(d.PurchasedBonebottomToolMetal?1:0)+(d.MerchantEnclaveToolMetal?1:0);
            foreach(string room in MetalRooms)
                if(s.PersistentBools.GetValueOrDefault(room,room=="Dock_03"?"Collectable Item Pickup":"Collectable Item Pickup - Tool Metal"))count++;
            var stock=CollectableItemManager.GetItemByName("Tool Metal");
            return Math.Min(8,Math.Max(count,stock?stock.CollectedAmount:0));
        }
        static void EarnMetal(CollectableItem __0,int __1){
            if(Maxed||!Campaign||!__0||__0.name!="Tool Metal"||__1<=0||SceneData.instance==null)return;
            var s=SceneData.instance;Set(s,"Metal",Math.Min(8,Get(s,"Metal")+__1));Revision++;
        }
        public static void Observe(PlayerData d,SceneData s,bool force){
            if(Maxed||!Campaign||(!force&&Time.unscaledTime<poll))return;poll=Time.unscaledTime+.25f;
            int nativeMetal=NativeMetal(d,s);
            if(nativeMetal>Get(s,"Metal")){Set(s,"Metal",nativeMetal);Revision++;}
            int mask=Get(s,"Arts"),slots=0;
            var tools=new System.Collections.Generic.HashSet<string>();
            foreach(var item in ToolItemManager.GetUnlockedTools()){
                if(!item||!item.IsUnlocked)continue;
                if(item.Type==ToolItemType.Skill){
                    int index=Array.IndexOf(arts,item.name);if(index>=0)mask|=1<<index;
                }else if(item.IsCounted)tools.Add(item.CountKey?item.CountKey.name:item.name);
            }
            foreach(var crest in ToolItemManager.GetAllCrests()){
                if(!crest||!crest.IsUnlocked||!crest.IsBaseVersion)continue;
                if(RewardCrest(crest.name))slots++;
            }
            // CountKey is shared by upgrades. Remember it even if a tool is removed later.
            int count=Get(s,"Tools");
            foreach(string key in tools){
                if(count>=order.Length)break;
                string id="Tool:"+key;
                if(Get(s,id)!=0)continue;
                Set(s,id,1);count++;
            }
            slots=Math.Max(slots,Get(s,"Crests"));
            int spools=Math.Max(Get(s,"Spools"),Math.Min(10,d.silkMax-9));
            if(mask!=Get(s,"Arts")||slots!=Get(s,"Crests")||count!=Get(s,"Tools")||lastNeedle!=d.nailUpgrades||spools!=lastSpools||spools!=Get(s,"Spools")){
                Set(s,"Arts",mask);Set(s,"Tools",count);Set(s,"Crests",slots);Set(s,"Spools",spools);
                lastNeedle=d.nailUpgrades;lastSpools=spools;Revision++;
            }
        }
        static void Route(Weave w,PlayerData d,SceneData s){
            w.Campaign=true;w.Arts=Get(s,"Arts");w.Slots=4+Get(s,"Crests");w.Needle=Math.Min(4,d.nailUpgrades);
            w.Metal=Get(s,"Metal");w.Spools=Get(s,"Spools");
            for(int i=0;i<Get(s,"Tools");i++)w.Owned|=1<<(order[i]-1);
            for(int i=2;i<6;i++)if((w.Arts&(1<<i))!=0)w.Credits+=2;
            w.Credits-=Get(s,"FreeSpent");
            if(w.Credits<0||w.Slots>11||w.Metal>8||w.Spools>10)throw new InvalidOperationException("流程记录越界");
        }
        public static int Flags(PlayerData d) {
            if(FullTrial||Maxed)return 63;
            return 1|(d.hasDash?2:0)|(d.hasWalljump?4:0)|(d.hasNeedolin?8:0)|(d.hasBrolly?16:0)|(d.hasDoubleJump?32:0);
        }
        public static int Read(SceneData s) {return s.PersistentInts.GetValueOrDefault(Section,Id);}
        public static void Put(SceneData s,int bits) {
            if(bits==0) s.PersistentInts.Remove(Section,Id);
            else s.PersistentInts.SetValue(new PersistentItemData<int>{SceneName=Section,ID=Id,Value=bits,IsSemiPersistent=false});
        }
        const string V="NineWeave.v2";
        public static int ToolCount(SceneData s){return Math.Min(order.Length,Get(s,"Tools"));}
        public static int AwardJade(int index){return order[index]-1;}
        static int Get(SceneData s,string id){return s.PersistentInts.GetValueOrDefault(V,id);}
        static void Set(SceneData s,string id,int value){
            if(value==0)s.PersistentInts.Remove(V,id);
            else s.PersistentInts.SetValue(new PersistentItemData<int>{SceneName=V,ID=id,Value=value,IsSemiPersistent=false});
        }
        public static void LoadSupplies(SceneData scene,Rules rules){
            if(Campaign){
                int v=Get(scene,"Supplies2");
                rules.Bottles=v==0?rules.BottleLimit:Math.Min(rules.BottleLimit,(v-1)%8);
                rules.MedicineProgress=v==0?0:(v-1)/8%5;rules.Style=v==0?0:(v-1)/40%3;
                rules.SaveSupplies=delegate{if(scene==SceneData.instance)Set(scene,"Supplies2",1+rules.Bottles+8*rules.MedicineProgress+40*rules.Style);};
                return;
            }
            int value=Get(scene,"Medicine1");
            rules.Bottles=value==0?Rules.BottleMax:(value-1)%4;
            rules.MedicineProgress=value==0?0:(value-1)/4%5;
            rules.Style=value==0?0:(value-1)/20%3;
            if(!rules.Available(rules.Style))rules.Style=0;
            rules.SaveSupplies=delegate{
                if(scene==SceneData.instance)Set(scene,"Medicine1",1+rules.Bottles+4*rules.MedicineProgress+20*rules.Style);
            };
        }
        public static int ReadBow(SceneData s){return Get(s,"Bow1");}
        public static void StoreBow(SceneData s,int packed){Set(s,"Bow1",packed);}
        public static Weave ReadTree(PlayerData d,SceneData s,int page){
            Weave w=Weave.Migrate(Flags(d),d.ShellShards,Read(s));
            w.Page=page;
            int version=Get(s,"Version");
            if(version!=0&&version!=5)throw new InvalidOperationException("经络版本不兼容，已停止写入");
            if(version==5){
                if((uint)Get(s,"Hi")>63||(uint)Get(s,"Lo")>0x3fffffff)throw new InvalidOperationException("经络位数错误");
                w.Learned=((long)Get(s,"Hi")<<30)|(uint)Get(s,"Lo");
                w.Jades=Get(s,"Jades");
            }
            if(Maxed){
                w.Campaign=true;w.Flags=w.Arts=63;w.Slots=11;w.Needle=4;w.Metal=8;w.Spools=10;
                w.Owned=(1<<28)-1;w.Learned=68719471296L;w.Credits=0;
            }else if(Campaign)Route(w,d,s);
            if(FullTrial)w.Learned=68719471296L;
            if(!w.ValidHistory(Read(s)))throw new InvalidOperationException("经络数据无效");
            return w;
        }
        static void Store(SceneData s,Weave w){
            Set(s,"Lo",(int)(w.Learned&0x3fffffffL));
            Set(s,"Hi",(int)(w.Learned>>30));
            Set(s,"Jades",w.Jades);Set(s,"Version",5);
        }
        public static bool Apply(PlayerData d,SceneData s,Weave before,Weave after){
            var paused=GameManager.UnsafeInstance!=null&&GameManager.UnsafeInstance.IsGamePaused();
            bool menu=MenuCommitAllowed!=null&&MenuCommitAllowed();
            if(d==null||s==null||before==null||after==null||d!=PlayerData.instance||s!=SceneData.instance||(!d.atBench&&!paused&&!menu)||!before.Accept(after)||
               ReadTree(d,s,before.Page).ToString()!=before.ToString())return false;
            var gm=GameManager.UnsafeInstance;
            if(!gm)return false;
            if(before.ToString()==after.ToString())return true;
            var actual=ReadTree(d,s,before.Page);
            if(!actual.SameRoute(before)||actual.Credits!=before.Credits)return false;
            int spent=Get(s,"FreeSpent");
            int version=Get(s,"Version"),lo=Get(s,"Lo"),hi=Get(s,"Hi"),jades=Get(s,"Jades");
            try{
                int price=before.Wallet-after.Wallet;
                Store(s,after);if(Campaign)Set(s,"FreeSpent",spent+before.Credits-after.Credits);
                if(price>0)CurrencyManager.ProcessTakeCurrency(price,CurrencyType.Shard,true);
                if(ReadTree(d,s,before.Page).ToString()!=after.ToString())throw new InvalidOperationException("扣除未完成");
            }catch{
                d.ShellShards=before.Wallet;
                Set(s,"Lo",lo);Set(s,"Hi",hi);Set(s,"Jades",jades);
                Set(s,"Version",version);if(Campaign)Set(s,"FreeSpent",spent);
                return false;
            }
            unchecked{Revision++;}
            gm.QueueSaveGame();
            gm.DoQueuedSaveGame();
            return true;
        }
    }
}
