using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
public static class NineIsolation {
    public static IEnumerable<string> TargetDLLs { get { yield return "Assembly-CSharp.dll"; } }
    public static void Patch(AssemblyDefinition a){
        string root=Environment.GetEnvironmentVariable("NW_NATIVE_SESSION");
        if(string.IsNullOrEmpty(root) || !File.Exists(Path.Combine(root,"request")))return;
        string folder=Path.Combine(root,"saves");
        var fs=a.MainModule.GetType("SaveManager").NestedTypes.Single(x=>x.Name=="UnityFileSystem");
        var path=fs.Methods.Single(x=>x.Name=="get_RootPath");
        var anchor=path.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call && i.Operand.ToString().Contains("::get_persistentDataPath()"));
        anchor.OpCode=OpCodes.Ldstr;anchor.Operand=folder;
        foreach(var type in a.MainModule.GetTypes())foreach(var m in type.Methods){
            if(!m.HasBody)continue;
            foreach(var ins in m.Body.Instructions){
                if(ins.OpCode==OpCodes.Call && ins.Operand.ToString().Contains("::get_persistentDataPath()")){
                    ins.OpCode=OpCodes.Ldstr;ins.Operand=folder;
                }
            }
        }
        foreach(var name in new[]{"OnAcquired","RemoveAchievement"}){
            var me=a.MainModule.GetType("AchievementData").Methods.Single(x=>x.Name==name && x.ReturnType.Name=="Void");
            me.Body=new MethodBody(me);me.Body.GetILProcessor().Emit(OpCodes.Ret);
        }
        File.WriteAllText(Path.Combine(root,"isolated"),folder);
    }
}
