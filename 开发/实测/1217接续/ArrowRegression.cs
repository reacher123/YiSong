using System;
using NineWeave;
class ArrowRegression {
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Main(){
        var w=new Weave{Flags=63,Wallet=99999};
        var seen=new bool[9];
        for(int step=0;step<36;step++){
            for(int m=0;m<3;m++){
                var mode=(BowMode)m;
                var b=BowProgress.Restore(w,0);
                int lv=b.Level(mode);
                if(lv==0||seen[m*3+lv-1])continue;
                Require(b.Select(mode),"选择");
                for(int j=0;j<2;j++){
                    int ammo=b.Ammo;
                    Require(b.Begin(false,false,1),"起手");
                    b.ChargedReady();
                    BowShot shot;
                    Require(b.Release(0,out shot)&&shot.Profile.Level==lv&&shot.Profile.Mode==mode&&shot.Charged,"箭种等级");
                    int damage=BowProgress.Damage(shot);decimal raw=new[]{21,29,36}[lv-1]*(mode==BowMode.Tracking?.8m:1m);Require(damage==(int)Math.Round(raw,MidpointRounding.AwayFromZero),"单段伤害");
                    for(int t=10;t<=20;t++)Require(BowProgress.Damage(shot,t)==(int)Math.Round(raw*t/10m,MidpointRounding.AwayFromZero),"倍率 "+mode+" "+lv+" "+t);
                    Require(damage>0&&b.Ammo==ammo-1&&!b.Release(0,out shot),"消耗");
                    b=BowProgress.Restore(w,BowProgress.Pack(b));
                    Require(b.Selected==mode&&b.Ammo==ammo-1&&b.Level(mode)==lv,"存取");
                    Console.WriteLine("{0} Lv{1} autoShot={2} damage={3} ammo={4}",mode,lv,j,damage,b.Ammo);
                }
                Require(!b.Begin(false,false,1)&&b.Rest()==Math.Min(5,b.Capacity),"空仓及休息");
                seen[m*3+lv-1]=true;
            }
            bool changed=false;
            for(int i=0;i<36;i++){
                if(w.Skill(i))continue;
                var n=w.Copy();n.Learned|=1L<<i;n.Wallet-=Weave.Price(i);
                if(!w.Accept(n))continue;
                w=n;changed=true;break;
            }
            if(!changed)break;
        }
        for(int i=0;i<9;i++)Require(seen[i],"缺少箭种等级 "+i);
    }
}

