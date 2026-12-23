using System;
using System.IO;
using System.Linq;
partial class Launcher {
    static string donor,project;
    static string Location(string file){
        if(file=="完整读取器.exe")return Path.Combine(project,@"临时\完整读取器",file);
        if(file=="NineIsolation.dll"||file=="NineMenu.dll")return Path.Combine(project,@"临时\完整启动器",file);
        return Path.Combine(project,@"临时\本机安装依赖",file);
    }
    static byte[] Content(string file){return File.ReadAllBytes(Location(file));}
    static bool Same(string file,byte[] bytes){return File.Exists(file)&&File.ReadAllBytes(file).SequenceEqual(bytes);}
    static string[] Files(bool core){return Directory.GetFiles(Location(@"BepInEx\core"),"*.dll").Select(f=>@"BepInEx\core\"+Path.GetFileName(f)).ToArray();}
    static int Main(string[] args){
        try{
            project=Path.GetFullPath(args[0]);donor=Path.GetFullPath(args[1]);
            var cache=PrepareCompleteActor();
            if(!File.Exists(Path.Combine(cache,"icons.txt"))||!File.Exists(Path.Combine(cache,@"combat\轨道.tsv")))throw new InvalidDataException("Missing combat tracks or arrow icons");
            File.WriteAllText(args[2],cache,System.Text.Encoding.UTF8);
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
