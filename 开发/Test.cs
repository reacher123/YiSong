using System;
using NineWeave;

class Tests {
    static int count;
    static void Must(bool b,string reason){
        if(!b){ Console.Error.WriteLine("失败 "+reason);Environment.Exit(1); }
        count++;
    }
    static void Main(string[] args) {
        Link l=Link.Read(args[0]);
        Must(l.Jades==28,"玉石目录");
        Must(l.Frame==17 && l.Charge==500 && l.Recovery==450 && l.Full==800,"动作数据");
        Must(Frames.Sync(0,7,4)==0 && Frames.Sync(6,7,4)==3,"动作首尾帧");
        Must(Frames.Sync(0,1,3)==0 && Frames.Sync(9,5,3)==2 && Frames.Sync(-2,5,3)==0,"动作越界");
        for(int m=1;m<=48;m++)for(int n=1;n<=32;n++){
            int last=-1;
            for(int i=0;i<m;i++){int f=Frames.Sync(i,m,n);if(f<last || f>=n)throw new Exception("动作倒退");last=f;}
        }
        int ch,hz;
        var wave=new byte[]{82,73,70,70,40,0,0,0,87,65,86,69,102,109,116,32,16,0,0,0,1,0,1,0,64,31,0,0,128,62,0,0,2,0,16,0,100,97,116,97,4,0,0,0,0,128,0,64};
        var pcm=Frames.Pcm(wave,out ch,out hz);
        Must(pcm.Length==2 && pcm[0]==-1 && pcm[1]==.5 && ch==1 && hz==8000,"音效采样");
        wave[40]=66;bool rejected=false;
        try{Frames.Pcm(wave,out ch,out hz);}catch(System.IO.InvalidDataException){rejected=true;}
        Must(rejected,"损坏音效");
        rejected=false;
        try{Frames.CheckPng(new byte[40],out ch,out hz);}catch(System.IO.InvalidDataException){rejected=true;}
        Must(rejected,"无效图片");
        var r=new Rules();
        int purse=200,mask=0,trades=0;
        Func<int,int,bool> pay=(bits,price)=>{trades++;mask=bits;purse-=price;return true;};
        r.Load(0,1);
        Must(r.Check(0,0)!=null && r.Check(1,200)!=null,"不足与探索门槛");
        r.Select(0,purse,pay); Must(purse==200 && r.Bits==0 && r.Pending==0,"未确认");
        r.Select(5000,purse,pay);Must(trades==0,"过时重新确认");
        r.Select(5100,purse,(bits,price)=>false);Must(!r.Has(0)&&purse==200,"提交失败");
        r.Select(5200,purse,pay);r.Select(5300,purse,pay);r.Select(5400,purse,pay);
        Must(purse==180 && r.MaxQi==3 && trades==1 && mask==1,"只扣一次");
        r.Load(0,63);Must(r.Check(1,200)!=null,"父节点");
        r.Selection=0;r.Select(0,200,pay);r.Step(1);Must(r.Pending==-1,"翻页取消");
        for(int i=0;i<Table.All.Length;i++) {
            r.Load(0,63);r.Selection=i;
            r.Load(i<Rules.FirstJade?(1<<i)-1:0,63);
            int fee=0;
            Func<int,int,bool> commit=(v,p)=>{fee+=p;return true;};
            if(i<Rules.FirstJade)r.Select(0,999,commit);
            r.Select(50,999,commit);Must(r.Has(i),"解锁 "+i);
            Must(fee==(i<Rules.FirstJade?Table.All[i].Cost:0),"费用 "+i);
            if(i>=Rules.FirstJade){r.Select(60,999,commit);Must(!r.Has(i) && r.Used==0,"卸下 "+i);}
        }
        r.Load(1<<9,3);Must(r.Check(10,99)!=null,"算力");
        r.Load(0,63);Must(r.Guard(10,l.Frame) && !r.Guard(15,l.Frame),"按住");
        Must(!r.Block(50,false) && r.Block(100,true) && !r.Block(120,true) && r.Qi==1,"只挡一次");
        r.Guard(500,l.Frame);Must(!r.Block(770,true),"过期");
        float range;
        r.Load(1<<10,63);r.Begin(600);Must(r.Release(1351,l.Charge,l.Recovery,false,out range)==16,"不动玉");
        r.Load(1<<11,63);r.Begin(2100);r.Guard(2110,l.Frame);r.Block(2120,true);
        Must(r.Release(2130,l.Charge,l.Recovery,false,out range)==16,"借力玉");
        r.Reset(false);Must(!r.Holding && r.Qi==2 && r.Pending==-1,"切场");
        r.Load(1<<13,63);r.Begin(2400);r.Release(3901,l.Charge,l.Recovery,false,out range);
        Must(range==6&&r.Qi==1,"爆剑玉");r.Reset(true);Must(r.Qi==0,"死亡");
        r.Load(1<<14,63);r.Qi=2;
        for(int i=0;i<3;i++) {r.Begin(4000+300*i);r.Release(4030+300*i,l.Charge,l.Recovery,false,out range);}
        Must(r.Combo==3 && range==10 && r.Qi==0,"剑气玉");
        r.Load(511,63);Must(r.Cost(true)==1 && r.MaxQi==5 && r.Blast(3,false)>21,"进阶经络");
        r=new Rules();r.Load(0,63);
        Must(r.PressAttack(0,l.Recovery,false,out range)==3&&r.Combo==1&&r.Holding,"按下立即普通出剑");
        Must(r.ReleaseCharge(80,l.Charge,l.Recovery,false,out range)==0&&!r.Holding,"短按松开不能再出剑");
        Must(r.PressAttack(333,l.Recovery,false,out range)==0,"原作普通攻击冷却不能提前");
        Must(r.PressAttack(334,l.Recovery,false,out range)==4&&r.Combo==2,"冷却结束接第二剑");
        Must(r.ReleaseCharge(1835,l.Charge,l.Recovery,false,out range)==16&&r.Combo==0,"普通攻击后独立蓄力释放");
        r.Reset(true);r.Sync(new Weave{Flags=63,Jades=1<<14});
        Must(r.PressAttack(0,l.Recovery,false,out range)>0&&r.NextHit==250&&r.Injury==1,"快攻玉使用原作冷却并增加内伤");
        r.ReleaseCharge(30,l.Charge,l.Recovery,false,out range);
        Must(r.PressAttack(249,l.Recovery,false,out range)==0&&r.PressAttack(250,l.Recovery,false,out range)>0,"快攻玉冷却边界");
        Console.WriteLine("通过 "+count+" 项规则检查");
    }
}
