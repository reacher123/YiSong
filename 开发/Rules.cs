using System;
namespace NineWeave {
    public enum GuardResult { Miss, Late, Perfect, Counter }
    public sealed class Node {
        public readonly string Name,Text;
        public readonly int Cost,Parent,Gate;
        public Node(string name,int cost,int parent,int gate,string text) {
            Name=name; Cost=cost; Parent=parent; Gate=gate; Text=text;
        }
    }
    public sealed class Rules {
        public const int FirstJade=9;
        public static readonly string[] Gates={"长椅","冲刺","蹬墙跳","丝弦","滑翔","二段跳"};
        public Weave Native { get; private set; }
        public void Sync(Weave w){
            if(!w.Valid())throw new InvalidOperationException();
            Native=w.Copy();Bits=Native.Legacy;Access=Native.Flags;Qi=Math.Min(Qi,MaxQi);
        }
        public bool Skill(int id){return Native!=null && Native.Skill(id);}
        public bool Jade(int id){return !Confiscated&&Native!=null&&Native.Jade(id);}
        // These are live restrictions. They never rewrite the saved loadout,
        // campaign unlocks, progression bonuses or Hornet's inventory.
        public bool Parasitized {get;private set;}
        public bool Maggoted {get;private set;}
        public bool Confiscated {get;private set;}
        public bool GearLocked {get{return Parasitized||Confiscated;}}
        public const float PrisonReach=.60f;
        public float MeleeReach {get{return Confiscated?PrisonReach:1f;}}
        public int MeleeDamage(int amount){return Confiscated&&amount>0?(amount+1)/2:amount;}
        int lockedQi;
        public bool HalfQi {get;private set;}
        public const double CureInterval=5.0;
        double doseUntil=-1;
        public double CureTimeLeft(double now){return Maggoted?Math.Max(0,doseUntil-now):0;}
        public bool TakeAntidote(double now){
            if(!Maggoted||GearLocked)return false;
            if(doseUntil>=now){
                doseUntil=-1;
                return true;
            }
            doseUntil=now+CureInterval;
            return false;
        }
        public void Conditions(bool cursed,bool maggot,bool stripped){
            if(Maggoted!=maggot){
                Maggoted=maggot;HalfQi=false;doseUntil=-1;
            }
            if(Parasitized==cursed&&Confiscated==stripped)return;
            Parasitized=cursed;Confiscated=stripped;
            if(stripped)ChainUntil=0;
            // Only bank real Qi that fell outside the new limit. A temporary
            // borrowed point may expire, but must not become permanent on exit.
            int cap=MaxQi;
            if(Qi>cap&&BorrowedUntil!=0){Qi--;BorrowedUntil=0;}
            if(Qi>cap){lockedQi+=Qi-cap;Qi=cap;}
            if(!GearLocked){Qi=Math.Min(cap,Qi+lockedQi);lockedQi=0;}
        }
        public int Bits {get;private set;}
        public int Access {get;private set;}
        public int Selection, Pending=-1;
        public long ConfirmUntil;
        public int Qi,Combo;
        // PlayerAttackState.count is distinct from the displayed sword number.
        // Its two aerial pairs never pass through the paid ground finisher.
        int attackIndex;
        public bool AirSwordSpent {get;private set;}
        public void RefillAirSword(){AirSwordSpent=false;}
        public void ResetForms(){attackIndex=0;AirSwordSpent=false;}
        public static int SwordDamage(int unscaled,int tenths){return (unscaled*tenths+5)/10;}
        public static int RollCooldownMs(bool jade){return jade?750:1000;}
        public const int RollInputBufferMs=160;
        public static int RollFrames(bool air,bool down){return down?15:air?16:15;}
        public static bool CanRoll(bool airborne,bool spent,bool cooldown,bool down,bool jade){
            return (airborne&&down&&jade)||(!cooldown&&(!airborne||!spent));
        }
        public int PressForm(long now,int recovery,bool low,bool air,bool wall,out float reach){
            reach=0;
            if((air&&!wall&&AirSwordSpent)||!Begin(now))return 0;
            if(now>=ComboEnd)attackIndex=0;
            int which;
            if(wall){which=1+(attackIndex&1);attackIndex=which%2;}
            else if(air){
                which=1+(attackIndex&1);attackIndex++;
                if(attackIndex>=4){attackIndex=0;AirSwordSpent=true;}
            }else{
                if(attackIndex>=3)attackIndex=0;
                which=attackIndex+1;attackIndex=which%3;
            }
            int result=Strike(now,recovery,low,false,true,out reach,which);
            // ResetAttackPoseTime runs after leaving the current attack.
            ComboEnd=now+(which==3?667:334)+300;
            return result;
        }
        public void FormExit(long now){if(ComboEnd!=0)ComboEnd=now+300;}
        public bool Defending(long t){return Counter&&GuardUntil!=0&&t<GuardStart+667;}
        public void EndCounterRecovery(long now){
            // Counter is a phase, not a latch. A short tap during recovery must not
            // leave the next physical attack or dash classified as a counter.
            if(!Counter||now<GuardStart+667)return;
            Counter=GuardHint=false;
            GuardUntil=PerfectUntil=0;
        }
        public bool CanBranchCounter(long t,bool held){return ChargingGuard&&held&&t-GuardStart>=ReadyAt&&t-GuardStart<CancelAt;}
        public void CancelCounter(){
            StopPreparing(false);Counter=GuardHint=false;
            GuardUntil=PerfectUntil=NextGuard=ChainUntil=0;
        }
        // Keep fractions in each denomination, so every extra pickup has its authored value.
        readonly int[] carry=new int[5];
        public int DropCount(int kind,int count){
            if(kind<0||kind>=5||count<=0||!Jade(kind==4?26:27))return count;
            int unit=kind==4?10:5;
            long sum=(long)carry[kind]+count;
            carry[kind]=(int)(sum%unit);
            return (int)Math.Min(int.MaxValue,count+sum/unit);
        }
        // Keep source points for damage, recovery and HUD. Legacy callers count occupied quarters.
        public int HealthPoints=120;
        public double InjuryPoints {get;private set;}
        double recoveryDelay;
        public int Injury {get{return (int)Math.Ceiling(InjuryPoints/6);} set{InjuryPoints=value*6;recoveryDelay=Jade(16)?3:5;}}
        public const int BottleMax=3;
        public int BottleLimit {get{return Native!=null&&Native.Campaign?2+(Native.Spools+1)/2:BottleMax;}}
        public int DrinkTenths {get{return Native!=null&&Native.Campaign?10+2*(Native.Spools/2):10;}}
        public int Bottles=BottleMax,MedicineProgress,Style;
        public Action SaveSupplies;
        public void CommitSupplies(){if(SaveSupplies!=null)SaveSupplies();}
        public bool TrialBasics;
        public bool Available(int style){return style==0||style==1&&(TrialBasics||Has(7))||style==2&&(TrialBasics||Skill(22));}
        public void CycleStyle(){
            do{Style=(Style+1)%3;}while(!Available(Style));
            CommitSupplies();
        }
        // The seal owns its Qi until strike, automatic attachment, miss or interruption.
        // Reserve it immediately so it cannot be spent twice, but publish the whole cost
        // to the HUD and medicine meter in one step at the end of the action.
        int reservedQi;
        public int DisplayQi {get{return Math.Min(MaxQi,Qi+reservedQi);}}
        internal void ReserveCast(int amount){
            Spend(amount);
            reservedQi+=amount;
        }
        internal void SettleCast(){
            int amount=reservedQi;
            if(amount==0)return;
            reservedQi=0;
            CreditMedicine(amount);
        }
        public void PayCast(int amount){
            Spend(amount);
            CreditMedicine(amount);
        }
        void CreditMedicine(int amount){
            if(Confiscated)return;
            MedicineProgress+=amount;
            while(MedicineProgress>=4&&Bottles<BottleLimit){
                MedicineProgress-=4;Bottles++;
            }
            MedicineProgress=Math.Min(4,MedicineProgress);
            CommitSupplies();
        }
        public bool UseBottle(){
            if(GearLocked||Bottles<=0)return false;
            if(MedicineProgress==4)MedicineProgress=0;
            else Bottles--;
            CommitSupplies();return true;
        }
        public bool ChargingGuard,Counter,Saved,GuardHint;
        public long GuardStart,ChainUntil,BorrowedUntil;
        public void AddQi(int count){
            if(count<0)throw new ArgumentOutOfRangeException();
            if(count==0||Qi>=MaxQi)return;
            // Count successful recovery events once, including a counter with
            // bonus Qi. Full gauges and failed blocks cannot bank half a charge.
            if(Maggoted){
                HalfQi=!HalfQi;
                if(HalfQi)return;
                count=1;
            }
            Qi+=Math.Min(MaxQi-Qi,count);
        }
        public void Spend(int n){if(n<0||n>Qi)throw new InvalidOperationException("气力不足");Qi-=n;if(n>0)BorrowedUntil=0;}
        public void Hurt(int units,long now){HurtPoints(units*6,now);}
        void HurtPoints(int points,long now){InjuryPoints=Math.Min(Math.Max(0,HealthPoints-1),InjuryPoints+points);// StatData 62235/62236, base HP 120 (62240), five masks × four quarters.
            recoveryDelay=Jade(16)?3:5;}
        public void Soothe(int units){InjuryPoints=Math.Max(0,InjuryPoints-units*6);}
        // PlayerAttackState.Hitted, AttackChipDamageRecovery 62257, PlayerThirdAttack doubles it.
        public void BladeRecovery(bool third){
            if(Jade(17))InjuryPoints=Math.Max(0,InjuryPoints-(third?10:5));
        }
        public void Tick(long now){
            if(BorrowedUntil>0&&now>=BorrowedUntil){BorrowedUntil=0;Qi=Math.Max(0,Qi-1);}
        }
        // InternalDamageUpdater.Update uses scaled play time, independently of input timers.
        public void AdvanceInjury(double seconds){
            if(seconds<=0||InjuryPoints<=0)return;
            double delay=Math.Min(seconds,recoveryDelay);
            recoveryDelay-=delay;
            InjuryPoints=Math.Max(0,InjuryPoints-(seconds-delay)*(Jade(16)?8:4));
        }
        public int VariableCost(long held,int prepaid=0){return held<250?0:Math.Min(Math.Min(Qi+prepaid,Skill(33)?5:4),1+(int)Math.Min(4,(held-250)/200));}
        // Player.ParryCounterCheck then ParryCounterPrepare event 2 at frame 10.
        public const int PrepareAt=333,PrepareLimit=1400,EnterBufferAt=417,ReadyAt=500,PostLockAt=1667,CancelAt=1833,BaseDefenseMs=333;
        public static int ExtraGuardMs;
        public static int DefenseMs {get{return BaseDefenseMs+ExtraGuardMs;}}
        public void StopPreparing(bool forTalisman){
            ChargingGuard=false;
            if(!forTalisman&&BorrowedUntil!=0){Qi=Math.Max(0,Qi-1);BorrowedUntil=0;}
        }
        public bool CounterReady(long now,bool held,int frame,int charge){
            if(!ChargingGuard||!Skill(12))return false;
            // ParryCounterPrepare events at 5 (buffer), 10 (ready), 80 (lock) and 90 (done).
            if(now-GuardStart>=CancelAt){StopPreparing(false);GuardHint=false;return false;}
            if(now-GuardStart>=charge&&Skill(35)&&!borrowTried){
                borrowTried=true;if(BorrowedUntil==0&&Qi<MaxQi){Qi++;BorrowedUntil=long.MaxValue;}
            }
            if(held||now-GuardStart>=PostLockAt||
                (now-GuardStart>=EnterBufferAt&&now-GuardStart<charge))return false;
            StopPreparing(false);
            if(now-GuardStart<charge)return false;
            Counter=true;GuardStart=now;GuardUntil=PerfectUntil=now+DefenseMs;NextGuard=now+667;return true;
        }
        public long GuardUntil,PerfectUntil,NextGuard,NextHit,ComboEnd;
        long pressureUntil;
        int pressure;
        bool borrowTried;
        public GuardResult LastGuard {get;private set;}
        public bool Holding,Instant,Still;
        public long Started;
        // StatData 62269 ChargeAttackChargeTime. MinChargeTime gates the cue only.
        public const int SwordBuildMs=1000;
        double swordElapsed=-1;
        public void AdvanceSword(double milliseconds,bool stationary){
            if(!Holding)return;
            Still=stationary;
            swordElapsed=Math.Max(0,swordElapsed)+Math.Max(0,milliseconds)*(stationary&&Has(10)?2:1);
        }
        public double SwordTime(long now){
            return swordElapsed>=0?swordElapsed:(now-Started)*(Still&&Has(10)?2:1);
        }
        public int Capacity {
            get { if(Native!=null&&Native.Campaign)return Native.Capacity;int result=2;for(int i=1;i<Gates.Length;i++) if((Access&(1<<i))!=0) result++; return result; }
        }
        public int Used {
            get { if(Native!=null)return Native.Used;int result=0;for(int i=FirstJade;i<Table.All.Length;i++) if(Has(i)) result+=Table.All[i].Cost;return result; }
        }
        public const int CounterStopMs=200,CounterChainMs=520;
        public int GuardStopMs {get{return LastGuard==GuardResult.Counter?CounterStopMs:Jade(10)?100:130;}}
        public int MaxQi {get{
            int total=(Native==null?2:1)+(Has(0)?1:0)+(Has(1)?1:0)+(Has(2)?1:0)+(Skill(29)?1:0)+(Jade(24)?1:0);
            return Parasitized?Math.Min(3,total):total;
        }}
        public bool Has(int i) {
            if(i<0||i>=Weave.Old.Length||Confiscated&&i>=FirstJade)return false;
            if(Native!=null)return i<FirstJade?Skill(Weave.Old[i]):Jade(Weave.Old[i]);
            return (Bits&(1<<i))!=0&&Open(i);
        }
        public bool Open(int i) { return (Access&(1<<Table.All[i].Gate))!=0; }
        public void Load(int bits,int access) {
            Native=null;Bits=bits; Access=access;
            if(bits<0 || bits>=(1<<Table.All.Length)) throw new InvalidOperationException("进度格式不兼容");
            if(Used>Capacity) throw new InvalidOperationException("玉石算力异常");
            Qi=Math.Min(Qi,MaxQi);
        }
        public string Check(int i,int shards) {
            Node n=Table.All[i];
            if(!Open(i)) return "需要先获得"+Gates[n.Gate];
            if(i>=FirstJade) return !Has(i) && Used+n.Cost>Capacity ? "算力不足，先卸下其他玉石" : null;
            if(Has(i)) return "已经习得";
            if(n.Parent>=0 && !Has(n.Parent)) return "先学会"+Table.All[n.Parent].Name;
            return shards<n.Cost ? "甲壳碎片不足" : null;
        }
        public void Cancel() {Pending=-1;}
        public void Step(int direction) {
            Cancel();
            Selection=(Selection+direction+Table.All.Length)%Table.All.Length;
        }
        // Commit receives both sides of the trade. Publish the new mask only on success.
        public string Select(long now,int shards,Func<int,int,bool> commit) {
            int i=Selection;
            string reason=Check(i,shards);
            if(reason!=null){Cancel();return reason;}
            int price=i<FirstJade ? Table.All[i].Cost : 0;
            if(price>0 && (Pending!=i || now>=ConfirmUntil)) {
                Pending=i;ConfirmUntil=now+5000;
                return "再按一次 Y，消耗 "+price+" 枚甲壳碎片";
            }
            Cancel();
            int updated=Bits^(1<<i);
            if(!commit(updated,price)) return "未能保存，本次未购买";
            Bits=updated;
            return (price>0?"习得":Has(i)?"装上":"卸下")+" · "+Table.All[i].Name;
        }
        public void Reset(bool clearQi) {
            SettleCast();
            Holding=false; Instant=false; GuardUntil=NextGuard=NextHit=ComboEnd=0;
            StopPreparing(false);Counter=GuardHint=false;ChainUntil=0;
            GuardStart=PerfectUntil=pressureUntil=0;pressure=0;borrowTried=false;LastGuard=GuardResult.Miss;
            ResetForms();Combo=0;Cancel(); if(clearQi){Qi=Injury=lockedQi=0;HalfQi=false;doseUntil=-1;HalfMissing=false;BorrowedUntil=0;Saved=false;}
        }
        public void ResumeGuard(long now){
            GuardStart=now-PrepareAt;GuardUntil=PerfectUntil=0;
            ChargingGuard=true;Counter=GuardHint=borrowTried=false;
        }
        public bool Guard(long now,int frame) {
            if(frame<=0)throw new ArgumentOutOfRangeException("frame");
            if(now<NextGuard)return false;
            if(Jade(11)&&now<ChainUntil){
                Counter=true;ChargingGuard=false;GuardStart=now;ChainUntil=0;
                GuardUntil=PerfectUntil=now+DefenseMs;NextGuard=now+667;return true;
            }
            GuardStart=now;ChargingGuard=Skill(12);Counter=false;borrowTried=GuardHint=false;
            // Missed taps narrow only the precision window. A precise deflection restores it.
            pressure=now<pressureUntil?Math.Min(2,pressure+1):0;
            pressureUntil=now+frame*35;
            PerfectUntil=now+frame*(6-pressure*2)+ExtraGuardMs;
            GuardUntil=now+frame*10+ExtraGuardMs;NextGuard=now+frame*22;return true;
        }
        // Successful traversal is not a whiff or a combat parry. Allow the
        // next input immediately without granting Qi, counter links or i-frames.
        public void FinishPogo(){
            GuardUntil=PerfectUntil=NextGuard=pressureUntil=0;pressure=0;
            StopPreparing(false);
        }
        public bool Block(long now,bool normal,int incoming=1) {
            // PlayerParryState.AccurateParry: incoming * ChipDamageRatio (62258, .5) / 2.
            // One host mask represents four quarters. Late guards take the full chip amount.
            int quarters=Math.Max(1,Math.Min(12,incoming));
            LastGuard=GuardResult.Miss;
            if(!normal || now<GuardStart || now>=GuardUntil)return false;
            GuardUntil=0;if(Counter)ChargingGuard=false;
            if(!Counter&&now>=PerfectUntil){LastGuard=GuardResult.Late;AddQi(1);Hurt(quarters*2,now);return true;}
            LastGuard=Counter?GuardResult.Counter:GuardResult.Perfect;
            NextGuard=now+(Counter?CounterStopMs:0);pressureUntil=0;pressure=0;
            AddQi(1+(Counter&&Skill(26)?1:0)+(Jade(24)?1:0));
            // AccurateParry IL_020a bypasses recovery when TradePowerWithInternalInjuryJade is active.
            if(Jade(24))Hurt(quarters*2,now);
            else if(Skill(18))Soothe(quarters);
            if(Counter&&Jade(11))ChainUntil=now+CounterChainMs;
            if(Holding && Has(11))Instant=true;
            return true;
        }
        public bool Begin(long now) {
            if(Holding || now<NextHit)return false;
            Holding=true;Instant=false;Still=true;swordElapsed=-1;Started=now;return true;
        }
        // The original game attacks on press. Holding the same press tracks a
        // separate charge and a short release must never issue a second slash.
        public int PressAttack(long now,int recovery,bool low,out float reach) {
            reach=0;
            if(!Begin(now))return 0;
            return Strike(now,recovery,low,false,true,out reach);
        }
        public bool ChargeReady(long now,int charge) {
            return Holding&&(Access&2)!=0&&(Instant||SwordTime(now)>charge+SwordBuildMs);
        }
        public int ReleaseCharge(long now,int charge,int recovery,bool low,out float reach) {
            reach=0;
            bool heavy=ChargeReady(now,charge);
            Holding=false;
            if(!heavy||now<NextHit)return 0;
            return Strike(now,recovery,low,true,true,out reach);
        }
        public int Release(long now,int charge,int recovery,bool low,out float reach) {
            reach=0;if(!Holding)return 0;
            bool heavy=ChargeReady(now,charge);Holding=false;
            return Strike(now,recovery,low,heavy,false,out reach);
        }
        int Strike(long now,int recovery,bool low,bool heavy,bool nativeTiming,out float reach,int form=0) {
            Combo=heavy?0:form!=0?form:now<ComboEnd?Combo%3+1:1;
            if(heavy)attackIndex=0;
            ComboEnd=now+recovery*2;
            if(!heavy&&Jade(14)){recovery=recovery*3/4;HurtPoints(5,now);}
            NextHit=now+(heavy || Combo==3?recovery:recovery/2);
            // PlayerAttackState uses 0.3332 s, or 0.2499 s with QuickAttack.
            // This cooldown is distinct from animation recovery events.
            if(nativeTiming)NextHit=now+(Jade(14)?250:334);
            reach=heavy?3.2f:2.5f;
            if(heavy && Has(13) && Qi>=1) {reach=6;Spend(1);}
            if(Combo==3 && Has(14) && Qi>=2) {reach=10;Spend(2);}
            if(Native!=null&&Native.Campaign&&!heavy)return (int)Math.Round((2+Combo+Native.Needle*2)*(low&&Has(9)?1.5:1));
            int damage=(int)Math.Round((heavy?(reach==6&&Native!=null?21:16):4+Combo*2)*(1+(Has(3)?.23:0)+(Has(4)?.23:0))*(low&&Has(9)?1.5:1));
            return heavy?damage:(damage+1)/2;
        }
        public int Targets {get{return 1+(Jade(8)?1:0)+(Jade(9)?1:0);}}
        public double CounterPower(bool kick,bool projectile){
            double amount=(Counter?(Skill(19)?30:18):0)+(kick&&Skill(16)?5:0)+(Jade(18)?7.5:0);
            if(projectile&&Skill(11))amount+=(Skill(24)?14:7)+(Jade(19)?7.5:0);
            return amount;
        }
        public double Transfer {get{return Counter&&Jade(25)?Math.Min(InjuryPoints,30):0;}}
        public void Transferred(double points){InjuryPoints=Math.Max(0,InjuryPoints-Math.Max(0,points));}
        // Host health stores the ceiling of the actual health.
        public int MissingTenths;
        public bool HalfMissing {get{return MissingTenths!=0;}set{MissingTenths=value?5:0;}}
        public int HealTenths(int amount,int space){
            int filled=Math.Min(Math.Max(0,amount),Math.Max(0,space)*10+MissingTenths);
            InjuryPoints=Math.Max(0,InjuryPoints-Math.Max(0,amount-filled)*2.4d);
            int delta=filled-MissingTenths;
            int gain=(delta+9)/10;
            MissingTenths=gain*10-delta;return gain;
        }
        public int HalfHeal(){return HealTenths(5,1);}
        public int Wound(int damage,long now){
            if(damage<=0)return damage;
            bool heavy=damage>=2;
            damage+=(int)(InjuryPoints/24);InjuryPoints%=24;
            if(Jade(12)&&heavy){damage-=HalfHeal();Hurt(2,now);}
            return damage;
        }
        public int SurvivalFloor(int damage,int health,int maximum){
            if(Saved||!Jade(20)||damage<health||health<=0)return 0;
            Saved=true;return Math.Max(1,maximum/4);
        }
        public int Cost(bool flow) { return flow ? (Has(8)?1:2) : Math.Min(3,Qi); }
        public int Blast(int spent,bool flow) {return Blast(spent,flow,false);}
        public int Blast(int spent,bool flow,bool variable) {
            bool empowered=!flow&&!variable&&spent==3&&Skill(34);
            int damage=(int)Math.Round((flow?14:spent==5&&Skill(33)?45:6+spent*5)*(1+(Has(5)?.23:0)+(Has(6)?.23:0)+(empowered?.23:0)));
            return (damage*4+1)/3;
        }
    }
}
