param([string]$Common=(Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Steam\steamapps\common'),[switch]$Compile)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$version=[regex]::Match((Get-Content 开发/Mod.cs -Raw),'BepInPlugin\(Id,"[^"]+","([0-9.]+)"').Groups[1].Value
if(!$version){throw '缺少模组版本号'}
$installerVersion=[regex]::Match((Get-Content 开发/本机安装入口.cs -Raw),'AssemblyFileVersion\("([0-9.]+)"').Groups[1].Value
$updateVersion=[regex]::Match((Get-Content 开发/更新管理.ps1 -Raw),'(?m)^\$release=''([0-9.]+)''').Groups[1].Value
if($updateVersion -ne $version -or $installerVersion -notin @($version,"$version.0")){
 throw "版本不一致，模组 $version，更新程序 $updateVersion，安装器 $installerVersion"
}
if($Compile){
 foreach($lang in 'en','zh'){
  ./开发/build.ps1 -Common $Common -Installed -English:($lang -eq 'en')
  $to=if($lang -eq 'en'){"开发/安装版本/$version/en"}else{"开发/安装版本/$version"}
  [void][IO.Directory]::CreateDirectory("$PWD\$to")
  Copy-Item '临时/角色/空洞骑士羿之歌.dll' $to -Force
 }
 $hash=Get-Content 开发/releases.json -Raw|ConvertFrom-Json -AsHashtable
 foreach($key in $version,"$version/en"){$hash.$key=(Get-FileHash "开发/安装版本/$key/空洞骑士羿之歌.dll").Hash}
 $hash|ConvertTo-Json|Set-Content 开发/releases.json -Encoding utf8BOM
 Copy-Item 临时/English/keys.json 开发/keys.json
 & $csc /nologo /codepage:65001 /out:开发\LocalPrepare.exe /resource:开发\打包\OfflineLayout.tsv,payload.OfflineLayout.tsv 开发\打包\LocalPrepare.cs 开发\打包\PrepareCompleteActor.cs
 if($LASTEXITCODE){throw 'LocalPrepare'}
}
& $csc /nologo /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /out:空洞骑士羿之歌-模组管理.exe 开发\本机安装入口.cs
if($LASTEXITCODE){throw 'Setup'}
foreach($lang in 'en','zh'){
 $dest="$PWD\发布\$version\Local\YiSong-$version-$lang"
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
 PutFile "开发\安装版本\$version\$($sub)空洞骑士羿之歌.dll"
 foreach($f in '临时\完整读取器\完整读取器.exe'){PutFile $f}
 foreach($f in Get-ChildItem 临时/本机安装依赖,临时/vgmstream-r2168 -Recurse -Force -File){
  if($lang -eq 'en' -and $f.Name -in 'ModMenu.ChineseLocalization.dll','modmenu.zhcn.localization.cfg'){continue}
  PutFile $f.FullName.Substring($PWD.Path.Length+1)
 }
 foreach($doc in (Get-ChildItem -LiteralPath $PWD -File -Filter '*.md')){PutFile $doc.Name}
 foreach($folder in 'docs','设计','临时\Licenses'){
  foreach($file in Get-ChildItem -LiteralPath $folder -File -Recurse -Force){
   $rel=$file.FullName.Substring($PWD.Path.Length+1)
   if($folder -eq 'docs' -and $file.Extension -notin '.md','.png','.jpg'){continue}
   PutFile $rel ($rel -replace '^临时\\','')
  }
 }
 PutFile '开发\打包\许可状态.md'
 $env:NW_FORM_TEST='1'
 $p=Start-Process "$dest\$exe" -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode){throw "Window failed $lang"}
 [IO.Compression.ZipFile]::CreateFromDirectory($dest,"$dest.zip",[IO.Compression.CompressionLevel]::Optimal,$true)
 "OK $lang"
}

# Build the separate Nexus profile plugin from the same release sources.
if(!$Compile){./开发/build.ps1 -Common $Common -Installed -English}
& py -X utf8 开发/Nexus/package.py $Common CHANGELOG.md
if($LASTEXITCODE){throw 'Nexus 轻量包生成失败'}
