using System;
using System.Globalization;

namespace NineWeave {
    public sealed class Weave {
        public int Page, Flags, Wallet, Jades;
        public long Learned;
        // NW5 remains the legacy interchange format. Campaign entitlements come from the active slot.
        public bool Campaign;
        public int Owned,Slots,Metal,Needle,Credits,Spools,Arts;
        public bool Owns(int i){return Campaign?(Owned&(1<<i))!=0:Access(Gates[i]);}
        public static bool Blade(int i){return i==25||i==31;}
        public int Fee(int i){return Campaign&&Credits>0?0:Price(i);}
        public bool SameRoute(Weave w){return Campaign==w.Campaign&&Owned==w.Owned&&Slots==w.Slots&&Metal==w.Metal&&Needle==w.Needle&&Spools==w.Spools&&Arts==w.Arts;}
        public int Purchases(Weave after){
            int n=0;for(int i=0;i<36;i++)if(!Skill(i)&&after.Skill(i)&&Price(i)>0)n++;return n;
        }
        public static readonly int[] Costs={2,1,3,1,2,2,2,2,2,2,2,2,3,1,2,2,2,2,3,1,2,1,2,3,3,2,2,2};
        public static readonly int[] Gates={1,2,4,2,0,1,3,1,3,4,0,2,3,0,2,0,1,2,3,1,4,2,4,5,5,3,4,5};
        public static readonly int[] Old={7,15,28,25,31,30,27,20,32,15,0,1,8,2,23};
        public static readonly int[] Parent={-1,-1,-1,-1,-1,-1,0,1,-1,2,-1,3,-1,6,7,9,10,10,11,12,6,14,15,15,18,19,19,20,20,22,22,24,28,29,29,26};
        static readonly int[] Second={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,14,-1,14,16,-1,-1,-1,-1,-1,-1,-1,23,26,28,23,-1};
        public static long Parents(int i){return (Parent[i]<0?0:1L<<Parent[i]) | (Second[i]<0?0:1L<<Second[i]);}
        public static int Price(int i){return Parent[i]<0?0:i<13?40:i<32?80:120;}
        public bool Access(int i){return (Flags&(1<<i))!=0;}
        public long Roots {get{if(Campaign)return 15L|(Access(5)?16L:0)|(Access(1)?288L:0)|((Arts&1)!=0?1024L:0)|((Arts&2)!=0?4096L:0)|(Needle>=1?1L<<25:0)|(Needle>=2?1L<<31:0);return 15L|(Access(5)?16L:0)|(Access(1)?32L:0)|(Access(1)?256L:0)|(Access(2)?1024L:0)|(Access(3)?4096L:0);}}
        public bool Skill(int i){return ((Learned|Roots)&(1L<<i))!=0;}
        public bool Jade(int i){return (Jades&(1<<i))!=0;}
        public int Capacity {get{if(Campaign)return Slots;int n=2;for(int i=1;i<6;i++)if(Access(i))n++;return n;}}
        public int Used {get{int n=0;for(int i=0;i<28;i++)if(Jade(i))n+=Costs[i];return n;}}
        public Weave Copy(){return (Weave)MemberwiseClone();}
        public static Weave Migrate(int flags,int wallet,int old){
            var w=new Weave{Flags=flags,Wallet=wallet};
            for(int i=0;i<Old.Length;i++)if((old&(1<<i))!=0){
                if(i<9)w.Learned|=1L<<Old[i];
                else if(w.Access(Gates[Old[i]]) && w.Used+Costs[Old[i]]<=w.Capacity)w.Jades|=1<<Old[i];
            }
            return w;
        }
        public int Legacy {get{
            int bits=0;
            for(int i=0;i<Old.Length;i++)if(i<9?Skill(Old[i]):Jade(Old[i]))bits|=1<<i;
            return bits;
        }}
        public bool Valid(){
            if(Page<0||Page>1||Flags<1||Flags>63||!Access(0)||Wallet<0||Jades<0||Jades>=1<<28||Learned<0||Learned>=1L<<36||Used>Capacity)return false;
            for(int i=0;i<28;i++)if(Jade(i)&&!Owns(i))return false;
            for(int i=0;i<36;i++)if(Parent[i]<0&&(Learned&(1L<<i))!=0)return false;
            return true;
        }
        // A v1 purchase can predate a newly introduced prerequisite. Only the exact
        // skills in that slot's original legacy mask may keep the exception.
        public bool ValidHistory(int old){
            if(!Valid()||old<0||old>=(1<<Old.Length))return false;
            long grandfathered=Migrate(Flags,Wallet,old).Learned;
            if((Learned&grandfathered)!=grandfathered)return false;
            long known=Learned|Roots;
            for(int i=0;i<36;i++){
                if(((Learned&~grandfathered)&(1L<<i))==0)continue;
                long need=Parents(i);
                if((known&need)!=need||(i==21&&!Access(3)))return false;
            }
            return true;
        }
        public bool Accept(Weave after){
            if(!Valid()||after==null||!after.Valid()||Flags!=after.Flags||Page!=after.Page||(Learned&after.Learned)!=Learned)return false;
            if(!SameRoute(after))return false;
            int charge=0,free=Credits;
            if(Campaign&&((after.Learned^Learned)&((1L<<25)|(1L<<31)))!=0)return false;
            for(int i=0;i<36;i++)if(after.Skill(i)&&!Skill(i)){
                long need=Parents(i);
                if((need & (after.Roots|after.Learned))!=need || (i==21&&!Access(3)))return false;
                if(Campaign&&free>0&&Price(i)>0)free--;else charge+=Price(i);
            }
            return Wallet-charge==after.Wallet&&(!Campaign||free==after.Credits);
        }
        public override string ToString(){return string.Format(CultureInfo.InvariantCulture,"NW5 {0} {1} {2} {3} {4}",Page,Flags,Wallet,Learned,Jades);}
        public static Weave Read(string line){
            if(line==null)throw new FormatException();
            var p=line.Trim().Split(' ');
            if(p.Length!=6||p[0]!="NW5")throw new FormatException();
            var c=CultureInfo.InvariantCulture;
            var w=new Weave{Page=int.Parse(p[1],c),Flags=int.Parse(p[2],c),Wallet=int.Parse(p[3],c),Learned=long.Parse(p[4],c),Jades=int.Parse(p[5],c)};
            if(!w.Valid())throw new FormatException();
            return w;
        }
    }
}
