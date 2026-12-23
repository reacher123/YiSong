using System;
using NineWeave;
class EffectPairs {
    static Rules Make(int mask){
        var r=new Rules();
        var w=new Weave{Flags=63,Learned=68719471296L,Jades=mask};
        if(!w.ValidHistory(0))throw new Exception("前置或算力无效");
        r.Sync(w);return r;
    }
    static void Pair(string id,bool ok){
        if(!ok)throw new Exception("效果差异不符 "+id);
        Console.WriteLine(id+" 规则对照通过");
    }
    static int Hit(Rules r,bool low){float reach;return r.PressAttack(100,450,low,out reach);}
    static Rules Prerequisites(int id,bool learned){
        int index=id-1;
        long required=Weave.Parents(index);
        for(int i=35;i>=0;i--)if((required&(1L<<i))!=0)required|=Weave.Parents(i);
        var w=new Weave{Flags=63};
        w.Learned=(required&~w.Roots)|(learned?1L<<index:0);
        if(!w.ValidHistory(0)||w.Skill(index)!=learned)throw new Exception("前置错误 "+id);
        var r=new Rules();r.Sync(w);return r;
    }
    static void CompareSkills(){
        foreach(int id in new[]{8,16,29,30,17,20,24,25,26,28,31,32,33,34}){
            Rules off=Prerequisites(id,false),on=Prerequisites(id,true);
            string label="S"+id.ToString("00")+" 仅改变该节点 ";
            switch(id){
            case 8:case 16:case 29:case 30:
                off.AddQi(12);on.AddQi(12);
                Pair(label+"上限",on.MaxQi==off.MaxQi+1&&on.Qi==off.Qi+1);break;
            case 17:
                Pair(label+"普通踢不触发弱点反伤",off.CounterPower(false,false)==on.CounterPower(false,false)&&on.CounterPower(true,false)==5);break;
            case 20:
                off.Counter=on.Counter=true;
                Pair(label+"反击",off.CounterPower(false,false)==18&&on.CounterPower(false,false)==30);break;
            case 24:
                off.Guard(0,17);on.Guard(0,17);off.Block(50,true);on.Block(50,true);
                Pair(label+"普通化解仍一气",off.Qi==1&&on.Qi==1);break;
            case 25:
                Pair(label+"弹道",off.CounterPower(false,true)==7&&on.CounterPower(false,true)==14);break;
            case 26:case 32:
                off.Combo=on.Combo=2;off.ComboEnd=on.ComboEnd=1000;
                Pair(label+"三元剑末段",Hit(on,false)>Hit(off,false)&&on.Blast(2,false)==off.Blast(2,false));break;
            case 28:case 31:
                Pair(label+"三式",on.Blast(2,false)>off.Blast(2,false)&&on.Blast(2,true)>off.Blast(2,true)&&on.Blast(2,false,true)>off.Blast(2,false,true)&&Hit(on,false)==Hit(off,false));break;
            case 33:
                Pair(label+"行云耗气",off.Cost(true)==2&&on.Cost(true)==1);break;
            case 34:
                off.Qi=on.Qi=5;
                Pair(label+"第五格",off.VariableCost(1500)==4&&on.VariableCost(1500)==5&&on.Blast(5,false,true)>off.Blast(4,false,true));break;
            }
        }
    }
    static void Main(){
        CompareSkills();
        var a=Make(0);var b=Make(1);
        var loot=Make((1<<26)|(1<<27));
        for(int kind=0;kind<5;kind++){
            int total=0;
            for(int k=1;k<=100;k++){
                total+=loot.DropCount(kind,1);
                if(total!=k+k/(kind==4?10:5)||loot.DropCount(kind,0)!=0||a.DropCount(kind,1)!=1)throw new Exception("掉落累计异常");
            }
            Pair("J27/28 "+kind,total==(kind==4?110:120));
        }
        for(int before=0;before<=5;before++){
            var sword=Make(1<<23);sword.Qi=before;sword.Combo=2;sword.ComboEnd=1000;float length;
            sword.PressAttack(1,450,false,out length);
            Pair("J24 第三剑气力 "+before,sword.Qi==before-(before>=2?2:0)&&length==(before>=2?10f:2.5f));
        }
        for(int damage=1;damage<=3;damage++){
            var perfect=Make(0);var late=Make(0);
            perfect.Hurt(6,0);perfect.Guard(0,17);late.Guard(0,17);
            Pair("S19 来袭"+damage,perfect.Block(22,true,damage)&&late.Block(125,true,damage)
                &&perfect.Injury==6-damage&&late.Injury==2*damage);
        }
        for(int available=1;available<=5;available++){
            var cast=Make(0);cast.Qi=available;cast.MedicineProgress=0;cast.Bottles=1;
            cast.PayCast(1);
            Pair("起手扣一气 收放保留档位 "+available,cast.Qi==available-1&&cast.MedicineProgress==1&&cast.VariableCost(1200,1)==available);
        }
        int sum=0,paid=0;
        for(int id=0;id<36;id++){
            int expected=Weave.Parent[id]<0?0:id<13?40:id<32?80:120;
            if(Weave.Price(id)!=expected)throw new Exception("经络价格 "+id);
            sum+=expected;if(expected>0)paid++;
        }
        Pair("经络 9 免费 27 付费 共 2160 甲壳碎片",sum==2160&&paid==27);
        var losses=new[]{21,31,41,51,88};
        for(int qi=1;qi<=5;qi++)
            Pair("收放满经络 "+qi+" 气伤害 "+losses[qi-1],a.Blast(qi,false,true)==losses[qi-1]);
        Pair("行云满经络伤害 27",a.Blast(1,true)==27&&a.Blast(2,true)==27);
        for(int extra=0;extra<=100;extra+=10)for(int frame=10;frame<=35;frame++){
            Rules.ExtraGuardMs=extra;for(int tick=-1;tick<=10*frame+extra;tick++){
                a=Make(0);a.Guard(1000,frame);
                bool success=a.Block(1000+tick,true);
                bool perfect=tick>=0&&tick<6*frame+extra,late=tick>=6*frame+extra&&tick<10*frame+extra;
                if(success!=(perfect||late)||a.Qi!=(success?1:0)||a.Injury!=(late?2:0)||
                    a.LastGuard!=(perfect?GuardResult.Perfect:late?GuardResult.Late:GuardResult.Miss))
                    throw new Exception("格挡边界错误 "+frame+" / "+tick);
            }
        }
        Rules.ExtraGuardMs=0;Pair("C03 79222 组精准、普通、失效边界",true);
        for(int qi=0;qi<=5;qi++){
            a=Make(0);a.Qi=qi;
            if(a.Cost(false)!=Math.Min(3,qi)||a.Cost(true)!=1||a.VariableCost(1050)!=qi)throw new Exception("贴符可用气量错误");
            a.Bottles=0;a.MedicineProgress=0;
            bool denied=false;
            try{a.PayCast(qi+1);}catch(InvalidOperationException){denied=true;}
            if(!denied||a.Qi!=qi||a.MedicineProgress!=0||a.Bottles!=0)throw new Exception("气力不足时错误结算");
            a.Guard(0,17);
            if(!a.Block(130,true)||a.Block(131,true)||a.Qi!=Math.Min(qi+1,a.MaxQi)||a.Injury!=2)
                throw new Exception("普通格挡重复结算");
        }
        Pair("三式气量边界、透支拒绝、普通格挡单次回气",true);
        a=Make(0);b=Make(1<<19);
        var baseReflect=a.Native.Copy();baseReflect.Learned=1L<<11;
        if(!baseReflect.ValidHistory(0))throw new Exception("弹反强化前置不合法");
        a.Sync(baseReflect);
        Pair("S12/S25/J20 基础、强化、强化加玉",a.CounterPower(false,true)==7&&Make(0).CounterPower(false,true)==14&&b.CounterPower(false,true)==21.5);
        a=Make(0);b=Make(1);int checks=0;
        for(int stock=0;stock<=Rules.BottleMax;stock++)
        for(int progress=0;progress<(stock==Rules.BottleMax?5:4);progress++)
        for(int style=0;style<3;style++)
        for(int spend=1;spend<=(style==0?3:style==1?2:5);spend++){
            a=Make(0);a.Bottles=stock;a.MedicineProgress=progress;a.Style=style;a.Qi=spend;
            int saves=0;a.SaveSupplies=delegate{saves++;};
            a.PayCast(spend);
            int total=Math.Min(16,stock*4+progress+spend);
            if(a.Bottles!=Math.Min(Rules.BottleMax,total/4)||a.MedicineProgress!=(total==16?4:total%4)||a.Qi!=0||saves!=1)
                throw new Exception("药瓶累计或封顶失败");
            int before=a.MedicineProgress;
            a.CycleStyle();a.Reset(false);
            if(a.Style!=(style+1)%3||a.MedicineProgress!=before)throw new Exception("切换时进度丢失");
            bool used=a.UseBottle();
            if(used!=(total>=4)||a.Bottles*4+a.MedicineProgress!=total-(used?4:0)||a.MedicineProgress==4)
                throw new Exception("满药备用或喝药结算错误");
            checks++;
        }
        Pair("三种贴符累计四气 "+checks,checks==170);
        a=Make(0);a.Qi=4;a.Bottles=0;a.Spend(2);a.PayCast(2);
        Pair("非贴符耗气不补药",a.MedicineProgress==2&&a.Bottles==0);
        a=Make(0);a.Bottles=0;a.Qi=4;a.PayCast(3);a.CycleStyle();a.PayCast(1);
        Pair("一气三格接行云一格",a.MedicineProgress==0&&a.Bottles==1);
        a=Make(0);
        a.Begin(0);b.Begin(0);
        Pair("J01",!a.ChargeReady(1500,500)&&a.ChargeReady(1501,500)&&b.ChargeReady(751,500)&&!b.ChargeReady(750,500));
        b.AdvanceSword(500,true);b.AdvanceSword(500,false);
        Pair("J01移动",!b.ChargeReady(1000,500));
        b.AdvanceSword(1,true);Pair("J01停走累计",b.ChargeReady(1001,500));
        a=Make(0);b=Make(2);
        a.Begin(0);b.Begin(0);a.Guard(1,17);b.Guard(1,17);
        Pair("J02",a.Block(2,true)&&b.Block(2,true)&&!a.ChargeReady(3,500)&&b.ChargeReady(3,500));
        Pair("J09/J10",Make(0).Targets==1&&Make(256).Targets==2&&Make(512).Targets==2&&Make(768).Targets==3);
        a=Make(0);b=Make(1<<11);
        foreach(var r in new[]{a,b}){
            if(!r.Guard(0,17)||!r.CounterReady(501,false,17,500)||!r.Block(530,true)||r.Guard(729,17)||!r.Guard(730,17))throw new Exception();
        }
        Pair("J12",!a.Counter&&b.Counter);
        foreach(int at in new[]{729,730,1049,1050}){
            var chain=Make((1<<11)|(1<<10));
            chain.Guard(0,17);chain.CounterReady(501,false,17,500);chain.Block(530,true);
            bool accepted=chain.Guard(at,17);
            Pair("神手玉边界 "+at,chain.GuardStopMs==200&&accepted==(at>=730)&&(!accepted||chain.Counter==(at<1050)));
        }
        var expanded=Make(1<<24);expanded.HealthPoints=192;expanded.Hurt(40,0);
        Pair("七伤玉八格上限",expanded.InjuryPoints==191);
        var light=Make(1<<12);light.Hurt(4,0);
        Pair("化伤玉不重复转旧内伤",light.Wound(1,1)==2&&!light.HalfMissing);
        var heavyPair=Make(1<<12);
        Pair("化伤玉连续两次重击",heavyPair.Wound(2,1)==1&&heavyPair.Wound(2,2)==2&&!heavyPair.HalfMissing&&heavyPair.InjuryPoints==24);
        Pair("卸力玉普通硬直",Make(0).GuardStopMs==130&&Make(1<<10).GuardStopMs==100);
        var cap=Make(0);cap.Hurt(32,0);Pair("内伤留一点",cap.InjuryPoints==119);
        cap.HealthPoints=168;cap.Hurt(40,1);Pair("扩血内伤",cap.InjuryPoints==167);
        var max=Make(1<<24);max.Qi=6;max.Sync(Make(0).Native);Pair("卸七伤玉",max.MaxQi==5&&max.Qi==5);
        var start=new Rules();start.Sync(new Weave{Flags=1});Pair("初始气",start.MaxQi==1);
        start.Sync(new Weave{Flags=17});Pair("只有斗篷不提前解锁凌空闪",!start.Skill(5));
        start.Sync(new Weave{Flags=3});Pair("冲刺同时解锁凌空闪",start.Skill(5));
        a=Make(0);b=Make(1<<12);
        Pair("J13",a.Wound(2,0)==2&&b.Wound(2,0)==1&&b.Injury==2&&b.HalfMissing);
        a=Make(0);b=Make(1<<14);
        var quick=Make(1<<14);float qRange;
        for(int k=0;k<6;k++){
            quick.PressAttack(100+k*300,450,false,out qRange);quick.ReleaseCharge(130+k*300,500,450,false,out qRange);
            Pair("J15 "+(k+1)+"击",quick.InjuryPoints==(k+1)*5);
        }
        Pair("J15 结算保留余量",quick.Wound(1,2000)==2&&quick.InjuryPoints==6);
        Pair("J15",Hit(a,false)==Hit(b,false)&&a.NextHit==434&&b.NextHit==350&&a.Injury==0&&b.Injury==1);
        var soothe=Make(1<<17);soothe.Injury=4;
        soothe.BladeRecovery(false);Pair("J18 普通",soothe.InjuryPoints==19);
        soothe.BladeRecovery(true);Pair("J18 第三剑",soothe.InjuryPoints==9);
        soothe.BladeRecovery(true);Pair("J18 下限",soothe.InjuryPoints==0);
        Pair("J16",Hit(Make(1<<15),true)>Hit(Make(0),true)&&Hit(Make(1<<15),false)==Hit(Make(0),false));
        a=Make(0);b=Make(1<<16);
        foreach(var r in new[]{a,b}){r.Hurt(4,0);r.AdvanceInjury(3);r.AdvanceInjury(0);if(r.InjuryPoints!=24)throw new Exception("内伤过早恢复");r.AdvanceInjury(.25);}
        Pair("J17 延迟和连续恢复",a.InjuryPoints==24&&b.InjuryPoints==22);
        a.AdvanceInjury(1.75);b.AdvanceInjury(1.75);
        Pair("J17 五秒",a.InjuryPoints==24&&b.InjuryPoints==8);
        for(int i=0;i<60;i++){a.AdvanceInjury(1d/60);b.AdvanceInjury(1d/60);}
        Pair("J17 逐帧与下限",Math.Abs(a.InjuryPoints-20)<.00001&&b.InjuryPoints<.00001);
        Pair("J19",Make(1<<18).CounterPower(false,false)==7.5&&Make(0).CounterPower(false,false)==0);
        Pair("J20",Make(1<<19).CounterPower(false,true)==Make(0).CounterPower(false,true)+7.5&&Make(1<<19).CounterPower(false,false)==0);
        b=Make(1<<20);
        Pair("J21",Make(0).SurvivalFloor(4,4,8)==0&&b.SurvivalFloor(3,4,8)==0&&b.SurvivalFloor(4,4,8)==2&&b.SurvivalFloor(4,4,8)==0);
        b.Reset(false);Pair("J21中断",b.SurvivalFloor(4,4,8)==0);b.Reset(true);Pair("J21重置",b.SurvivalFloor(4,4,8)==2);
        a=Make(0);b=Make(1<<24);
        foreach(var r in new[]{a,b}){r.Guard(0,17);r.Block(1,true);}
        Pair("J25",b.MaxQi==a.MaxQi+1&&b.Qi==a.Qi+1&&b.Injury==2);
        a=Make(0);b=Make(1<<25);
        foreach(var r in new[]{a,b}){r.Hurt(9,0);r.Guard(0,17);r.CounterReady(501,false,17,500);r.Block(540,true);}
        Pair("J26",a.Transfer==0&&b.Transfer==30);
        double priorDebt=b.InjuryPoints;b.Transferred(b.Transfer);Pair("J26 recovery",b.InjuryPoints==priorDebt-30);
        var pipe=Make(0);pipe.Injury=8;pipe.MissingTenths=5;
        Pair("pipe empty first",pipe.HealTenths(12,1)==1&&pipe.MissingTenths==3&&pipe.InjuryPoints==48);
        Pair("pipe remaining",pipe.HealTenths(5,0)==0&&pipe.MissingTenths==0&&Math.Abs(pipe.InjuryPoints-43.2)<.0001);
        Pair("pipe full",pipe.HealTenths(20,0)==0&&pipe.InjuryPoints==0);
        a=Make(0);a.Guard(0,17);a.CounterReady(501,true,17,500);
        a.StopPreparing(true);a.Spend(1);a.StopPreparing(false);
        Pair("S36贴符",a.Qi==0&&a.BorrowedUntil==0);
        b=Make(0);b.Guard(0,17);b.CounterReady(501,true,17,500);b.Reset(false);
        a=Make(0);b=Make(0);
        var untrained=b.Native.Copy();untrained.Learned&=~(1L<<34);
        if(!untrained.ValidHistory(0))throw new Exception("未强化前置不合法");
        b.Sync(untrained);
        Pair("S35 一气三气 41→47",b.Blast(3,false,false)==41&&a.Blast(3,false,false)==47);
        Pair("S35 不影响行云、收放和低气",a.Blast(3,false,true)==41&&a.Blast(2,false)==b.Blast(2,false)&&a.Blast(1,true)==b.Blast(1,true));
        Pair("S36中断",b.Qi==0&&!b.Counter&&!b.ChargingGuard);
        a=Make(0);a.Guard(0,17);a.CounterReady(501,true,17,500);
        Pair("无量消散前末毫秒",a.CounterReady(Rules.CancelAt-1,false,17,500)&&a.Counter);
        b=Make(0);b.Guard(0,17);b.CounterReady(501,true,17,500);
        Pair("无量消散边界",!b.CounterReady(Rules.CancelAt,false,17,500)&&!b.ChargingGuard&&!b.Counter&&b.Qi==0);
        Pair("无量长按不重开",!b.CounterReady(5000,true,17,500)&&!b.CounterReady(5100,false,17,500)&&!b.Counter);
    }
}


