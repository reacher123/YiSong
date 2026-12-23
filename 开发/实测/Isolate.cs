using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class SaveSandbox {
    public static IEnumerable<string> TargetDLLs {get {yield return "Assembly-CSharp.dll";}}
    public static void Patch(AssemblyDefinition a) {
        string root=Environment.GetEnvironmentVariable("NW_SANDBOX");
        if(String.IsNullOrEmpty(root)||!File.Exists(Path.Combine(root,"fresh.only")))return;
        var desk=a.MainModule.GetType("DesktopPlatform");
        foreach(var m in new[]{desk.Methods.Single(x=>x.Name=="Awake"),a.MainModule.GetType("Platform").Methods.Single(x=>x.Name=="get_UserDataDirectory")}) {
            var ins=m.Body.Instructions.Single(x=>x.OpCode==OpCodes.Call && x.Operand.ToString().Contains("::get_persistentDataPath()"));
            ins.OpCode=OpCodes.Ldstr;
            ins.Operand=Path.Combine(root,"saves");
        }
        foreach(string name in new[]{"PushAchievementUnlock","UpdateAchievementProgress"}) {
            var method=desk.Methods.Single(m=>m.Name==name);
            method.Body=new MethodBody(method);
            method.Body.GetILProcessor().Emit(OpCodes.Ret);
        }
        File.WriteAllText(Path.Combine(root,"redirected.ok"),"1");
    }
}
