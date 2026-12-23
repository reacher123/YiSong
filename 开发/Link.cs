using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
namespace NineWeave {
    // Read scalar defaults only; never load the other game's assembly into Unity.
    public sealed class Link {
        public int Frame,Charge,Recovery,Full,Jades;
        static int CheckList(string root) {
            string catalog=File.ReadAllText(Path.Combine(root,"NineSols_Data","StreamingAssets","aa","catalog.json"));
            int count=0;
            foreach(string name in new[]{"背水玉","不動玉","借力玉","群咒玉 陰","爆劍玉","劍氣玉","刺蝟玉","調息玉","定身玉","反彈玉","奉還玉","化傷玉","恢復玉","快攻玉","七傷玉","竊命玉","竊氣玉","群咒玉 陽","神手玉","收金玉","速落玉","速藥玉","貪財玉","替死玉","無懼玉","卸力玉","修煉玉","藥學玉"})
                if(catalog.Contains("Jade_"+name+".png"))count++;
            if(count!=Weave.Costs.Length)throw new InvalidDataException("本机玉石目录不匹配");
            return count;
        }
        static int Time(double seconds,int min,int max) {
            int ms=(int)Math.Round(seconds*1000);
            if(ms<min||ms>max)throw new InvalidDataException("动作时序超出支持范围");
            return ms;
        }
        static double Default(ModuleDefinition m,string type,string field) {
            var ctor=m.GetType(type).Methods.First(x=>x.Name==".ctor" && x.HasBody);
            foreach(var op in ctor.Body.Instructions) {
                var f=op.Operand as FieldReference;
                if(f!=null && f.Name==field && op.OpCode.Name=="stfld" && op.Previous.OpCode.Name=="ldc.r4")
                    return Convert.ToDouble(op.Previous.Operand);
            }
            throw new InvalidDataException("没有找到对应的动作参数");
        }
        public static Link Read(string path) {
            using(var a=AssemblyDefinition.ReadAssembly(Path.Combine(path,"NineSols_Data","Managed","Assembly-CSharp.dll"))) {
                var m=a.MainModule;
                if(!m.GetType("JadeDataCollection").Methods.Any(x=>x.Name=="EquipJadeCheck") ||
                    !m.GetType("JadeData").Fields.Any(x=>x.Name=="Cost"))throw new InvalidDataException("没有找到玉石系统");
                var frame=m.GetType("PlayerAttackState").Fields.First(x=>x.Name=="DefaultFrameTime");
                return new Link{ Jades=CheckList(path),Frame=Time(Convert.ToDouble(frame.Constant),10,35),
                    Charge=Time(Default(m,"Player","MinChargeTime"),150,1800),
                    Recovery=Time(Default(m,"PlayerAttackState","DefaultAttackCoolDownTime"),120,1500),
                    Full=Time(Default(m,"PlayerSpecialChargedState","SpecialChargedFullTime"),200,2000)};
            }
        }
    }
}
