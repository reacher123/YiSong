param([string]$Common='D:\steam\steamapps\common',[switch]$Compile)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if($Compile){
 foreach($lang in 'en','zh'){
  ./开发/build.ps1 -Common $Common -Installed -English:($lang -eq 'en')
  $to=if($lang -eq 'en'){'开发/安装版本/0.1.9.1/en'}else{'开发/安装版本/0.1.9.1'}
  [void][IO.Directory]::CreateDirectory("$PWD\$to")
  Copy-Item '临时/角色/空洞骑士羿之歌.dll' $to -Force
 }
 $hash=Get-Content 开发/releases.json -Raw|ConvertFrom-Json
 foreach($key in '0.1.9.1','0.1.9.1/en'){$hash.$key=(Get-FileHash "开发/安装版本/$key/空洞骑士羿之歌.dll").Hash}
 $hash|ConvertTo-Json|Set-Content 开发/releases.json -Encoding utf8BOM
 Copy-Item 临时/English/keys.json 开发/keys.json
 & $csc /nologo /codepage:65001 /out:开发\LocalPrepare.exe 开发\打包\LocalPrepare.cs 开发\打包\PrepareCompleteActor.cs
 if($LASTEXITCODE){throw 'LocalPrepare'}
}
& $csc /nologo /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /out:空洞骑士羿之歌-模组管理.exe 开发\本机安装入口.cs
if($LASTEXITCODE){throw 'Setup'}
foreach($lang in 'en','zh'){
 $dest="$PWD\发布\0.1.9.1\Local\YiSong-0.1.9.1-$lang"
 if(Test-Path $dest){throw "Output exists $dest"}
 function PutFile($f,$to=$f){
  [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName("$dest\$to"))
  [IO.File]::Copy("$PWD\$f","$dest\$to")
 }
 $exe=if($lang -eq 'en'){'YiSong-Setup.exe'}else{'空洞骑士羿之歌-模组管理.exe'}
 PutFile '空洞骑士羿之歌-模组管理.exe' $exe
 if($lang -eq 'en'){[IO.File]::WriteAllText("$dest\English.flag",'en')}
 foreach($f in '安装管理.ps1','安装窗口.ps1','更新管理.ps1','生成标题字.ps1','keys.json','releases.json','LocalPrepare.exe'){PutFile "开发\$f"}
 $sub=if($lang -eq 'en'){'en\'}else{''}
 PutFile "开发\安装版本\0.1.9.1\$($sub)空洞骑士羿之歌.dll"
 foreach($f in '临时\完整读取器\完整读取器.exe','临时\完整启动器\NineIsolation.dll','临时\完整启动器\NineMenu.dll'){PutFile $f}
 foreach($f in Get-ChildItem 临时/本机安装依赖,临时/vgmstream-r2168 -Recurse -Force -File){
  if($lang -eq 'en' -and $f.Name -in 'ModMenu.ChineseLocalization.dll','modmenu.zhcn.localization.cfg'){continue}
  PutFile $f.FullName.Substring($PWD.Path.Length+1)
 }
 $src="$PWD\发布\0.1.9.1\GitHub"
 foreach($f in Get-ChildItem $src -File -Recurse -Force|Where-Object {$_.Extension -in '.md','.csv' -and $_.FullName -notmatch '\\开发\\'}){
  PutFile $f.FullName.Substring($PWD.Path.Length+1) $f.FullName.Substring($src.Length+1)
 }
 $env:NW_FORM_TEST='1'
 $p=Start-Process "$dest\$exe" -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode){throw "Window failed $lang"}
 [IO.Compression.ZipFile]::CreateFromDirectory($dest,"$dest.zip",[IO.Compression.CompressionLevel]::Optimal,$true)
 "OK $lang"
}
