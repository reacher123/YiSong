using System;
using NineWeave;
class WeaveAudit {
    static int assertions,bundles,steps;
    static void Check(bool ok){if(!ok)throw new Exception("未通过 "+assertions);assertions++;}
    static void Bundles(Weave seed,Weave w,int first){
        Check(seed.Accept(w));bundles++;
        for(int i=first;i<28;i++){
            var next=w.Copy();next.Jades|=1<<i;
            if(!next.Access(Weave.Gates[i])||next.Used>next.Capacity)Check(!seed.Accept(next));
            else Bundles(seed,next,i+1);
        }
    }
    static void Main(){
        for(int flags=1;flags<=63;flags+=2){
            var seed=Weave.Migrate(flags,2160,0);
            var w=seed.Copy();
            Check(w.ToString()==Weave.Read(w.ToString()).ToString());
            for(int i=0;i<36;i++){
                if(Weave.Price(i)==0)continue;
                var n=w.Copy();n.Learned|=1L<<i;n.Wallet-=Weave.Price(i);
                bool legal=(Weave.Parents(i)&(w.Learned|w.Roots))==Weave.Parents(i)&&(i!=21||w.Access(3));
                Check(w.Accept(n)==legal);
                if(!legal)continue;
                n.Wallet++;Check(!w.Accept(n));n.Wallet--;
                Check(!n.Accept(w));Check(seed.Accept(n));
                steps++;w=n;
            }
            if(flags==63)Check(w.Wallet==0&&w.Learned==68719471296L);
            Bundles(seed,seed,0);
            var change=w.Copy();change.Flags^=2;Check(!w.Accept(change));
            change=w.Copy();change.Page=1;Check(!w.Accept(change));
            change=w.Copy();change.Learned|=1L<<36;Check(!w.Accept(change));
            change=w.Copy();change.Learned|=1L;Check(!w.Accept(change));
            change=w.Copy();change.Jades=1<<28;Check(!w.Accept(change));
        }
        var full=Weave.Read("NW5 0 63 0 68719471296 0");
        var rules=new Rules();rules.Sync(full);
        Check(rules.MaxQi==5);rules.Qi=5;
        Check(rules.VariableCost(249)==0&&rules.VariableCost(250)==1&&rules.VariableCost(449)==1&&rules.VariableCost(450)==2&&rules.VariableCost(1049)==4&&rules.VariableCost(1050)==5);
        Check(rules.Blast(5,false)>rules.Blast(4,false)&&rules.Cost(true)==1);
        rules.Reset(true);
        Check(rules.Guard(0,17)&&!rules.CounterReady(499,false,17,500));
        Check(rules.Guard(600,17)&&rules.CounterReady(1100,false,17,500));
        Check(rules.Qi==0&&rules.Block(1160,true)&&rules.Qi==2);
        rules.Tick(3000);Check(rules.Qi==2);
        rules.Reset(true);
        Check(rules.Guard(0,17)&&!rules.CounterReady(500,true,17,500)&&rules.Qi==1);
        rules.Tick(4000);Check(rules.Qi==1);
        rules.StopPreparing(false);Check(rules.Qi==0);
        rules.Reset(true);Check(rules.Guard(0,17)&&rules.CounterReady(500,false,17,500)&&rules.Block(832,true));
        rules.Reset(true);Check(rules.Guard(0,17)&&rules.CounterReady(500,false,17,500)&&!rules.Block(833,true));
        rules.Reset(true);rules.Sync(new Weave{Flags=1});Check(rules.Guard(0,17)&&!rules.CounterReady(500,false,17,500));
        full.Jades=(1<<24)|(1<<11);rules.Sync(full);rules.Reset(true);Check(rules.MaxQi==6);
        Check(rules.Guard(0,17)&&rules.CounterReady(510,false,17,500)&&rules.Block(530,true));
        Check(!rules.Guard(729,17)&&rules.Guard(730,17)&&rules.Counter&&rules.Injury==2);
        for(int i=0;i<8;i++){
            long t=740+i*210;
            Check(rules.Block(t,true)&&rules.LastGuard==GuardResult.Counter);
            Check(!rules.Guard(t+199,17)&&rules.Guard(t+200,17)&&rules.Counter);
        }
        for(int bits=0;bits<32768;bits++){
            var old=Weave.Migrate(63,0,bits);
            Check(old.Valid()&&(old.Legacy&511)==(bits&511));
        }
        Console.WriteLine("新版通过 {0} 项检查，32 种探索进度，{1} 次经络学习，{2} 种进度与合法配装组合",assertions,steps,bundles);
    }
}

