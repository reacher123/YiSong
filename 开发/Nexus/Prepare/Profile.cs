using System.Drawing;
using System.Drawing.Drawing2D;
using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

partial class Launcher {
    static string donor,project;
    static byte[] Content(string file){return File.ReadAllBytes(Path.Combine(project,file));}
    static string[] Files(bool core){return Directory.GetFiles(Path.Combine(project,@"BepInEx\core"),"*.dll").Select(f=>@"BepInEx\core\"+Path.GetFileName(f)).ToArray();}
    static bool Same(string file,byte[] bytes){return File.Exists(file)&&File.ReadAllBytes(file).SequenceEqual(bytes);}
    static void Main(string[] args){
        try{Prepare(args);}
        catch(Exception e){Console.Error.WriteLine(e.Message);Environment.ExitCode=1;}
    }
    static void Prepare(string[] args){
        if(args.Length==2 && args[0]=="glyph"){
            using(var img=new Bitmap(304,306))
            using(var g=Graphics.FromImage(img))
            using(var path=new GraphicsPath())
            using(var m=new Matrix())
            using(var brush=new SolidBrush(Color.FromArgb(255,255,207,67))){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var family=FontFamily.Families.OrderBy(x=>x.Name=="SimSun"||x.Name=="宋体"?0:1)
                    .FirstOrDefault(x=>new[]{"SimSun","宋体","Microsoft YaHei","Microsoft YaHei UI"}.Contains(x.Name))??FontFamily.GenericSerif;
                path.AddString("羿",family,1,300,PointF.Empty,StringFormat.GenericTypographic);
                var r=path.GetBounds();m.Translate(14,16);m.Scale(270/r.Width,270/r.Height);m.Translate(-r.X,-r.Y);path.Transform(m);
                foreach(int i in new[]{19,14,9,5,2})using(var pen=new Pen(Color.FromArgb(18,255,201,63),i)){
                    pen.LineJoin=LineJoin.Round;g.DrawPath(pen,path);
                }
                g.FillPath(brush,path);img.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
            }
            return;
        }
        project=AppDomain.CurrentDomain.BaseDirectory;
        donor=args[0];
        bool owned;
        using(var gate=new Mutex(true,@"Local\NineWeave_Native",out owned)){
            if(!owned)throw new InvalidOperationException("Preparation is already running.");
            var cache=Path.Combine(args[2],CompleteVersion+"-"+PrepSignature());
            Directory.CreateDirectory(cache);
            if(File.Exists(Path.Combine(cache,"完整准备完成.json")))PrepImport(args[1],cache,"validate",null);
            else{
                PrepImport(args[1],cache,"media",null);
                var folder=Path.Combine(cache,"ui-"+Guid.NewGuid().ToString("N"));
                PrepExportUi(folder);
                PrepImport(args[1],cache,"ui",Path.Combine(folder,"原生经络布局.tsv"));
            }
            File.WriteAllText(Path.Combine(project,"result.txt"),cache,Encoding.UTF8);
        }
    }
    const string CompleteVersion="profile-015";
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
        b.Append(PrepHash(Content("完整读取器.py"))).Append(PrepHash(Content("NineMenu.dll"))).Append(PrepHash(Content("NineIsolation.dll")));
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
        var info=new ProcessStartInfo(tool,"-B -X utf8 "+PrepQuote(Path.Combine(project,"完整读取器.py"))+" --game "+PrepQuote(donor)+" --output "+PrepQuote(cache)+" --phase "+phase+(layout==null?"":" --layout "+PrepQuote(layout))){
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
}
