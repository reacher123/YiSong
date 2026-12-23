using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

// Integrate alongside Launcher.cs. Replace its PrepareActor() call with PrepareCompleteActor().
// Resource names: payload.完整读取器.exe, payload.NineMenu.dll, payload.NineIsolation.dll,
// plus existing payload.winhttp.dll and BepInEx/core resources.
partial class Launcher {
    const string CompleteVersion="complete-1";
    static string PrepQuote(string s){if(s.IndexOf('"')>=0)throw new ArgumentException("路径含无效引号");return "\""+s+"\"";}
    static string PrepHash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");}
    static void PrepWrite(string path,byte[] bytes){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(bytes,0,bytes.Length);
    }
    static string PrepSignature(){
        var b=new StringBuilder(CompleteVersion);
        foreach(string key in new[]{@"NineSols_Data\data.unity3d",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\Init.bnk",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\CharacterYi.bnk",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\Voice_YiAdult.bnk",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\Enemy_0_General.bnk",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\SoundbanksInfo.xml",@"NineSols_Data\StreamingAssets\Audio\GeneratedSoundBanks\Windows\CharacterYi.txt",@"NineSols_Data\Managed\Assembly-CSharp.dll"}){
            var f=new FileInfo(Path.Combine(donor,key));if(!f.Exists)throw new FileNotFoundException("未找到原作准备文件",f.FullName);
            b.Append('|').Append(key).Append(':').Append(f.Length).Append(':').Append(f.LastWriteTimeUtc.Ticks);
        }
        string aa=Path.Combine(donor,@"NineSols_Data\StreamingAssets\aa");
        string[] bundles=Directory.GetFiles(aa,"defaultlocalgroup*.bundle",SearchOption.AllDirectories);Array.Sort(bundles,StringComparer.Ordinal);
        if(bundles.Length==0)throw new FileNotFoundException("未找到九日原生界面Addressables。");
        foreach(string bundle in bundles){var f=new FileInfo(bundle);b.Append('|').Append(f.FullName.Substring(donor.Length)).Append(':').Append(f.Length).Append(':').Append(f.LastWriteTimeUtc.Ticks);}
        b.Append(PrepHash(Content("完整读取器.exe"))).Append(PrepHash(Content("NineMenu.dll"))).Append(PrepHash(Content("NineIsolation.dll")));
        return PrepHash(Encoding.UTF8.GetBytes(b.ToString())).Substring(0,24);
    }
    static string PrepSaveDigest(){
        var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\LocalLow\RedCandleGames\NineSols");
        var b=new StringBuilder();
        if(Directory.Exists(root)){
            string[] files=Directory.GetFiles(root,"*",SearchOption.AllDirectories);Array.Sort(files,StringComparer.Ordinal);
            foreach(string f in files){
                // Compare all regular files below formal save slot directories, including metadata.
                string rel=f.Substring(root.Length);
                if(!System.Text.RegularExpressions.Regex.IsMatch(rel,@"(?i)\\saveslot\d"))continue;
                b.Append(rel).Append(':').Append(PrepHash(File.ReadAllBytes(f))).Append('\n');
            }
        }
        return PrepHash(Encoding.UTF8.GetBytes(b.ToString()));
    }
    static void PrepImport(string tool,string cache,string phase,string layout){
        var log=new StringBuilder();
        var info=new ProcessStartInfo(tool,"--game "+PrepQuote(donor)+" --output "+PrepQuote(cache)+" --phase "+phase+(layout==null?"":" --layout "+PrepQuote(layout))){
            WorkingDirectory=cache,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        using(var p=new Process{StartInfo=info}){
            p.OutputDataReceived+=(s,e)=>{if(e.Data!=null)lock(log)log.AppendLine(e.Data);};
            p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(log)log.AppendLine(e.Data);};
            p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
            p.WaitForExit();
            File.WriteAllText(Path.Combine(cache,"准备-"+phase+".log"),log.ToString(),Encoding.UTF8);
            if(p.ExitCode!=0)throw new InvalidDataException("原作资源准备失败，详细记录：\n"+Path.Combine(cache,"准备-"+phase+".log"));
        }
    }
    static void PrepExportUi(string root){
        if(Process.GetProcessesByName("NineSols").Length!=0)throw new InvalidOperationException("《九日》正在运行，请保存并退出后再准备。");
        string hook=Path.Combine(donor,"winhttp.dll");byte[] loader=Content("winhttp.dll");bool placedHook=false;
        if(File.Exists(hook)||File.Exists(Path.Combine(donor,"doorstop_config.ini")))throw new InvalidOperationException("九日存在其他加载环境，未修改现有文件。");
        string before=PrepSaveDigest();
        Directory.CreateDirectory(Path.Combine(root,"saves"));
        foreach(string file in Files(true))if(file.StartsWith(@"BepInEx\core\",StringComparison.Ordinal))PrepWrite(Path.Combine(root,file),Content(file));
        PrepWrite(Path.Combine(root,@"BepInEx\plugins\NineMenu.dll"),Content("NineMenu.dll"));
        PrepWrite(Path.Combine(root,@"BepInEx\patchers\NineIsolation.dll"),Content("NineIsolation.dll"));
        File.WriteAllText(Path.Combine(root,"request"),"NW5 0 63 2160 0 0",Encoding.ASCII);
        string args="-batchmode -nographics -noaudio --doorstop-enabled true --doorstop-target-assembly "+PrepQuote(Path.Combine(root,@"BepInEx\core\BepInEx.Preloader.dll"))+" -logFile "+PrepQuote(Path.Combine(root,"player.log"))+" -silent-crashes";
        var info=new ProcessStartInfo(Path.Combine(donor,"NineSols.exe"),args){WorkingDirectory=donor,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
        info.EnvironmentVariables["NW_NATIVE_SESSION"]=root;info.EnvironmentVariables["NW_NATIVE_TEST"]="1";info.EnvironmentVariables["SteamAppId"]="1809540";
        foreach(string key in new[]{"SteamGameId","DOORSTOP_INITIALIZED","DOORSTOP_DISABLE","DOORSTOP_INVOKE_DLL_PATH","DOORSTOP_MANAGED_FOLDER_DIR","DOORSTOP_PROCESS_PATH","DOORSTOP_DLL_SEARCH_DIRS","DOORSTOP_CORLIB_OVERRIDE_PATH","MONO_PATH","NINEWEAVE_ROOT","NINEWEAVE_REPORT","NINEWEAVE_LAUNCHER"})info.EnvironmentVariables.Remove(key);
        try{
            if(Process.GetProcessesByName("NineSols").Length!=0)throw new InvalidOperationException("九日已经启动。");
            PrepWrite(hook,loader);placedHook=true;
            using(var p=Process.Start(info)){
                if(!p.WaitForExit(140000)){if(!p.HasExited){p.Kill();p.WaitForExit();}throw new TimeoutException("九日隔离界面准备超时，保留日志："+root);}
                if(p.ExitCode!=0)throw new InvalidDataException("九日隔离界面导出失败，保留日志："+root);
            }
            foreach(string name in new[]{"isolated","result","原生经络布局.tsv","原生玉石布局.tsv","原生菜单绑定.tsv","原生菜单选择.tsv"})
                if(!File.Exists(Path.Combine(root,name)))throw new InvalidDataException("九日隔离导出缺少 "+name+"，保留日志："+root);
            if(File.ReadAllText(Path.Combine(root,"isolated"))!=Path.Combine(root,"saves"))throw new InvalidDataException("九日隔离路径验证失败。");
        }finally{
            if(placedHook&&Process.GetProcessesByName("NineSols").Length==0&&Same(hook,loader))File.Delete(hook);
            if(before!=PrepSaveDigest())throw new InvalidDataException("九日正式存档校验发生变化，已停止。记录："+root);
        }
    }
    static string PrepareCompleteActor(){
        bool owned;
        using(var gate=new Mutex(true,@"Local\NineWeave_Native",out owned)){
            if(!owned)throw new InvalidOperationException("另一项九日准备工作正在运行。");
            string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NineWeave","角色",CompleteVersion+"-"+PrepSignature());
            Directory.CreateDirectory(cache);
            string tool=Path.Combine(cache,"完整读取器.exe");byte[] bytes=Content("完整读取器.exe");
            if(!Same(tool,bytes)){if(File.Exists(tool))File.Delete(tool);PrepWrite(tool,bytes);}
            if(File.Exists(Path.Combine(cache,"完整准备完成.json"))){PrepImport(tool,cache,"validate",null);return cache;}
            PrepImport(tool,cache,"media",null);
            string root=Path.Combine(cache,"隔离界面-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            PrepExportUi(root);
            PrepImport(tool,cache,"ui",Path.Combine(root,"原生经络布局.tsv"));
            return cache;
        }
    }
}
