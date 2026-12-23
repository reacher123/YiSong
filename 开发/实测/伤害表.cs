using System;
using NineWeave;
class DamageGrid {
 static void Main(){
 Console.WriteLine("方式,命中条件,耗气或箭等级,原始,强化一,强化二,双强化,三气专精,专精加一,专精加二,全部强化");
 for(int m=0;m<3;m++)for(int back=0;back<2;back++)for(int n=1;n<=6;n++){
 Console.Write(new[]{"一气贯通","行云流水","收放自如"}[m]+(back==0?",常规,":",触发背击,")+n);
 for(int i=0;i<8;i++){
 var r=new Rules();r.Sync(new Weave{Flags=63,Learned=((long)(i&1)<<30)|((long)(i&2)<<26)|((long)(i&4)<<32)|(n==5?1L<<33:0)|(m==1&&n==1?1L<<32:0)});
 bool ok=n<=(m==0?3:m==1?2:5);
 int val=r.Blast(n,m==1,m==2);if(back==1)val+=val/2;Console.Write(","+(ok?val.ToString():"—"));
 }Console.WriteLine();}
 for(int m=0;m<3;m++)for(int n=1;n<=3;n++){
 var p=new BowProfile((BowMode)m,n);Console.WriteLine(p.Name+(m==2?",每段,":",单目标,")+n+","+BowProgress.Damage(new BowShot(p,1,true,0))+",,,,,,,");}
 }
}
