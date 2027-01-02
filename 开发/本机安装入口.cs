using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.2.0")]
[assembly:System.Reflection.AssemblyProduct("空洞骑士羿之歌")]
class Setup {
 [STAThread] static int Main(){
 bool english=File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"English.flag"));
 string caption=english?"YiSong":"空洞骑士羿之歌";
 bool first;
 using(var gate=new System.Threading.Mutex(true,@"Local\YiSongSetupManager",out first)){
 if(!first){MessageBox.Show(english?"YiSong is already open.":"管理器已打开。",caption);return 0;}
 try{
 string root=AppDomain.CurrentDomain.BaseDirectory;
 string file=Path.Combine(root,@"开发\安装管理.ps1");
 if(!File.Exists(file))throw new FileNotFoundException("Keep the installer in its extracted folder. / 请保留完整目录。");
 string action="Window";
 var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
     "-NoProfile -STA -ExecutionPolicy Bypass -File \""+file+"\" -Action "+action);
 info.UseShellExecute=false;info.WorkingDirectory=root;info.CreateNoWindow=true;info.RedirectStandardError=true;
 using(var p=Process.Start(info)){
 string error=p.StandardError.ReadToEnd();p.WaitForExit();
 if(p.ExitCode!=0)throw new Exception(error);
 }
 GC.KeepAlive(gate);
 return 0;
 }catch(Exception e){
 if(Environment.GetEnvironmentVariable("NW_FORM_TEST")!="1")MessageBox.Show(e.Message,caption);
 return 1;
 }}
 }
}
