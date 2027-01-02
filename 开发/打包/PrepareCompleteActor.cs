using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

// The importer runs only against read-only asset files. In particular no game
// process, injected UI exporter, save redirection or store account is involved.
partial class Launcher {
#if YISONG_PROFILE
    const string CompleteVersion="profile-offline-1";
#else
    const string CompleteVersion="complete-offline-1";
#endif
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
        b.Append('|').Append(PrepHash(LayoutBytes()));
#if YISONG_PROFILE
        var inputs=Directory.GetFiles(project,"*.py");
        Array.Sort(inputs,StringComparer.Ordinal);
        foreach(var file in inputs)b.Append('|').Append(Path.GetFileName(file)).Append(':').Append(PrepHash(File.ReadAllBytes(file)));
#else
        b.Append('|').Append(PrepHash(Content("完整读取器.exe")));
#endif
        return PrepHash(Encoding.UTF8.GetBytes(b.ToString())).Substring(0,24);
    }
    static byte[] LayoutBytes(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.OfflineLayout.tsv")){
            if(s==null)throw new InvalidDataException("缺少离线界面索引 / Missing offline UI bindings.");
            using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}
        }
    }
    // Input records refer to named sprites in the player's own installation.
    // Assets, save-specific captions and inventory counts are not embedded.
    static string WriteBindings(string cache){
        var groups=new[]{new StringBuilder(),new StringBuilder(),new StringBuilder(),new StringBuilder()};
        int skills=0,jades=0,hud=0,panels=0;
        using(var text=new StringReader(new UTF8Encoding(false,true).GetString(LayoutBytes()))){
            string line;
            while((line=text.ReadLine())!=null){
                string kind=line.Split('\t')[0];
                int n;
                switch(kind){
                    case "NW-UI-1": case "META":case "I":case "T":n=0;break;
                    case "R":panels++;n=0;break;
                    case "S":skills++;n=1;break;
                    case "J":jades++;n=1;break;
                    case "C":case "K":case "V":n=2;break;
                    case "NW-HUD-1":n=3;break;
                    case "P":hud++;n=3;break;
                    default:throw new InvalidDataException("Unknown UI binding: "+kind);
                }
                groups[n].Append(line).Append('\n');
            }
        }
        if(skills!=36||jades!=28||hud!=123||panels!=2051)
            throw new InvalidDataException("界面索引不完整 / Incomplete offline UI bindings.");
        var folder=Path.Combine(cache,"layout-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        // Both panels have final coordinates in the merged layout. The reader
        // consumes the same coordinates for each of its two page passes.
        var names=new[]{"原生经络布局.tsv","原生菜单绑定.tsv","原生菜单选择.tsv","原作HUD精灵.tsv","原生玉石布局.tsv"};
        for(int i=0;i<names.Length;i++)PrepWrite(Path.Combine(folder,names[i]),Encoding.UTF8.GetBytes(groups[i%4].ToString()));
        return Path.Combine(folder,names[0]);
    }
    static void PrepImport(string tool,string cache,string phase,string layout){
        var log=new StringBuilder();
        string args="--game "+PrepQuote(donor)+" --output "+PrepQuote(cache)+" --phase "+phase+
            (layout==null?"":" --layout "+PrepQuote(layout));
#if YISONG_PROFILE
        args="-B -X utf8 "+PrepQuote(Path.Combine(project,"完整读取器.py"))+" "+args;
#endif
        var info=new ProcessStartInfo(tool,args){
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
    static string PrepCache(string parent,string interpreter){
        string cache=Path.GetFullPath(Path.Combine(parent,CompleteVersion+"-"+PrepSignature()));
        var source=Path.GetFullPath(donor).TrimEnd('\\','/')+"\\";
        if(cache.StartsWith(source,StringComparison.OrdinalIgnoreCase))
            throw new IOException("缓存须位于《九日》目录外 / Select a cache outside Nine Sols.");
        Directory.CreateDirectory(cache);
        string reader;
#if YISONG_PROFILE
        reader=interpreter;
#else
        reader=Path.Combine(cache,"完整读取器.exe");
        byte[] bytes=Content("完整读取器.exe");
        if(!Same(reader,bytes)){
            if(File.Exists(reader))File.Delete(reader);
            PrepWrite(reader,bytes);
        }
#endif
        var marker=Path.Combine(cache,"完整准备完成.json");
        if(File.Exists(marker)){
            try{PrepImport(reader,cache,"validate",null);return cache;}
            catch(InvalidDataException){/* missing or interrupted cache: recreate from the local files */}
        }
        // "all" runs both passes under one validation. Neither pass can fall
        // back to running the game, even for unsupported releases.
        PrepImport(reader,cache,"all",WriteBindings(cache));
        if(!File.Exists(marker))throw new InvalidDataException("未生成完整缓存 / Cache validation did not finish.");
        return cache;
    }
#if !YISONG_PROFILE
    static string PrepareCompleteActor(){
        bool owned;
        using(var gate=new Mutex(true,@"Local\NineWeave_Native",out owned)){
            if(!owned)throw new InvalidOperationException("另一项九日准备工作正在运行。");
            var appData=Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if(String.IsNullOrEmpty(appData)||!Path.IsPathRooted(appData))
                appData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return PrepCache(Path.Combine(appData,"NineWeave","角色"),null);
        }
    }
#endif
}
