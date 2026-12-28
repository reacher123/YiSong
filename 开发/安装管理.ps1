param([ValidateSet('Install','Remove','Check','Scan','Update','Window','UninstallWindow')]$Action='Window',[string]$Silk,[string]$Nine,[switch]$English)
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $project
$English=[bool]($English -or (Test-Path "$project\English.flag"))
function L($zh,$en){if($English){return $en};return $zh}
$brand='空洞骑士羿之歌'
$display=L $brand 'Hollow Knight YiSong'
function Prepare-Source($root){
 $result="$project\临时\source-$([guid]::NewGuid()).txt"
 & "$project\开发\LocalPrepare.exe" $project $root $result
 if($LASTEXITCODE -or !(Test-Path -LiteralPath $result)){throw (L '九日资源准备失败，请核对游戏版本与读取器。' 'Nine Sols preparation failed. Check the game version and importer.')}
 $dir=(Get-Content $result -Encoding UTF8 -First 1)
 Remove-Item -LiteralPath $result
 if(@(Get-Content "$dir\icons.txt").Count -ne 9 -or !(Test-Path "$dir\combat\轨道.tsv")){throw 'Incomplete combat cache'}
 $decoder=[IO.Directory]::CreateDirectory("$dir\decoder").FullName
 foreach($item in Get-ChildItem "$project\临时\vgmstream-r2168" -File|Where-Object Extension -in '.exe','.dll'){
  $to="$decoder\$($item.Name)"
  if(!(Test-Path -LiteralPath $to)){[IO.File]::Copy($item.FullName,$to)}
  if((Get-Digest $item.FullName) -ne (Get-Digest $to)){throw "Decoder mismatch $to"}
 }
 return $dir
}
$bundle="$project\临时\本机安装依赖"
$game='Hollow Knight Silksong.exe'
$donor='NineSols.exe'
$steam=(Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
$libraries=@($steam,'D:\steam',"$env:ProgramFiles\Steam")
if($steam -and (Test-Path -LiteralPath "$steam\steamapps\libraryfolders.vdf")){
 foreach($line in Get-Content -LiteralPath "$steam\steamapps\libraryfolders.vdf" -Encoding UTF8){
  if($line -match '"path"\s+"([^"]+)"'){$libraries+=$Matches[1].Replace('\\','\')}
 }
}
function Find-GameExe($name){
 foreach($lib in $libraries){if(!$lib){continue}
 $folder=if($name -eq $game){'Hollow Knight Silksong'}else{'Nine Sols'}
 $file="$lib\steamapps\common\$folder\$name"
 if(Test-Path -LiteralPath $file -PathType Leaf){return (Get-Item -LiteralPath $file).FullName}}
}
if(!$Silk){$Silk=Find-GameExe $game}
if(!$Nine){$Nine=Find-GameExe $donor}
function Get-GameRoot($path,$name){
 if(!$path -or !(Test-Path -LiteralPath $path -PathType Leaf) -or [IO.Path]::GetFileName($path) -ne $name){throw (L "请选择 $name" "Select $name")}
 $folder=(Get-Item -LiteralPath $path).DirectoryName
 if(!(Test-Path -LiteralPath "$folder\$([IO.Path]::GetFileNameWithoutExtension($name))_Data\Managed\Assembly-CSharp.dll")){throw (L "游戏文件不完整 $folder" "Incomplete game folder $folder")}
 return $folder
}
function Get-Digest($path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
function Safe-Path($relative){
 $full=[IO.Path]::GetFullPath("$target\$relative")
 if(!$full.StartsWith("$target\",[StringComparison]::OrdinalIgnoreCase) -or $relative -match '\.\.|:|^\\' -or $relative -notmatch '^(BepInEx\\(plugins|config|patchers|core)\\|winhttp\.dll$|doorstop_config\.ini$|\.doorstop_version$)'){throw (L "路径超出安装范围 $relative" "Invalid path $relative")}
 $p=$full
 while($p -ne $target){
 if((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw (L "跳过重定向目录 $p" "Redirected folder $p")}
 $p=[IO.Path]::GetDirectoryName($p)}
 return $full
}
function Undo-Plan($items){
 foreach($entry in $items){
 $to=Safe-Path $entry.path
 if(!(Test-Path -LiteralPath $to -PathType Leaf)){continue}
 if((Get-Digest $to) -ne $entry.hash){
 if($entry.path -ne 'BepInEx\config\local.yisong.cfg'){Write-Output (L "已保留后来修改的文件 $to" "Kept modified file $to");continue}
 $backup="$state\改键-$([Guid]::NewGuid()).cfg"
 [IO.File]::Copy($to,$backup,$false)
 if((Get-Digest $backup) -ne (Get-Digest $to)){throw (L "改键备份核对失败" "Settings backup failed")}
 Write-Output (L "改键备份 $backup" "Settings backup $backup")
 }
 Remove-Item -LiteralPath $to
 }
}
. "$PSScriptRoot\更新管理.ps1"
function Invoke-Setup($op,$hostPath,$sourcePath){
 $target=Get-GameRoot $hostPath $game
 $state="$env:LOCALAPPDATA\YiSong\Receipts"
 $key=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($target.ToUpperInvariant()))).Replace('-','')
 if(!(Test-Path "$state\$key.json") -and (Test-Path "$project\本机安装记录\$key.json")){$state="$project\本机安装记录"}
 $receipt="$state\$key.json"
 if($op -notin 'Scan','Check' -and (Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)){throw (L "游戏仍在运行，请正常退出后操作。" "Close Silksong first.")}
 if($op -in 'Scan','Update'){return Invoke-Upgrade $op}
 if($op -eq 'Remove'){
 if(!(Test-Path -LiteralPath $receipt)){throw (L "该目录没有本机安装记录，未删除任何文件。" "No receipt found. Nothing was deleted.")}
 $record=Get-Content -LiteralPath $receipt -Encoding UTF8 -Raw|ConvertFrom-Json
 if($record.root -ne $target){throw (L "安装目录不符" "Installation path mismatch")}
 Undo-Plan $record.files
 foreach($rel in $record.folders){
 $p=if($rel -eq "BepInEx"){"$target\BepInEx"}else{Split-Path (Safe-Path "$rel\placeholder") -Parent}
 if((Test-Path -LiteralPath $p) -and ![IO.Directory]::GetFileSystemEntries($p).Length){[IO.Directory]::Delete($p)}
 }
 [IO.File]::Move($receipt,"$receipt.$([Guid]::NewGuid()).removed")
 return (L "已完成卸载。保留安装前的文件、存档和其他模组。" "Uninstalled. Existing files, saves and mods were kept.")
 }
 if(Test-Path -LiteralPath $receipt){throw (L "已存在安装记录，请重新扫描后更新。" "Already installed. Rescan before updating.")}
 $source=Get-GameRoot $sourcePath $donor
 $cache=Prepare-Source $source
 $tracks="$cache\combat"
 $audio="$cache\decoder\vgmstream-cli.exe"
 if((Get-Digest $dll) -ne $expected){throw (L "安装包校验失败。" "Package verification failed.")}
 foreach($p in $dll,$audio,"$cache\原层_3984d163_3686.png","$tracks\轨道.tsv","$bundle\BepInEx\plugins\ModMenu\Silksong.ModMenu.dll","$source\NineSols_Data\data.unity3d"){
 if(!(Test-Path -LiteralPath $p -PathType Leaf)){throw (L "文件缺失 $p" "File missing $p")}}
 $stage=[IO.Directory]::CreateDirectory("$project\临时\安装准备-$([Guid]::NewGuid())").FullName
 $part="BepInEx\plugins\$brand"
 [void][IO.Directory]::CreateDirectory("$stage\$part")
 [void][IO.Directory]::CreateDirectory("$stage\BepInEx\config")
 if(Test-Path -LiteralPath "$target\$part"){throw (L "模组目录已存在，拒绝覆盖" "Mod directory already exists.")}
 [IO.File]::Copy("$cache\icons.txt","$stage\$part\箭槽.txt")
 @($source,$cache,$tracks,$audio)|Set-Content -LiteralPath "$stage\$part\本机路径.txt" -Encoding UTF8
 & "$PSScriptRoot\生成标题字.ps1" "$stage\$part\羿.png"
 [IO.File]::Copy($dll,"$stage\$part\$brand.dll")
 if($English){@('[Yi/Controls]','Parry = O','Attack = J','Talisman = H','Cycle talisman = N','Heal = U','Bow = Y','Cycle arrow = P','Switch hero = F7')|Set-Content "$stage\BepInEx\config\local.yisong.cfg" -Encoding UTF8}
 else{@('[九日融合/技能键位]','格挡 = O','攻击 = J','贴符引爆 = H','切换贴符 = N','喝药 = U','弓箭 = Y','切换箭种 = P','开关融合 = F7')|Set-Content -LiteralPath "$stage\BepInEx\config\local.yisong.cfg" -Encoding UTF8
 }
 $known=@{}
 foreach($kind in 'plugins','patchers'){
 $path="$target\BepInEx\$kind"
 if(Test-Path -LiteralPath $path){foreach($f in Get-ChildItem -LiteralPath $path -Filter *.dll -File -Recurse){
 try{$known[[Reflection.AssemblyName]::GetAssemblyName($f.FullName).Name]=$true}catch [BadImageFormatException]{}
 }}}
 if($known[$brand] -or $known['NineWeave']){throw (L "检测到重复的融合插件，请先核对其他安装。" "Duplicate YiSong plugin detected.")}
 $items=@();$dirs=@{}
 foreach($base in $bundle,$stage){
 foreach($f in Get-ChildItem -LiteralPath $base -File -Recurse -Force){
 $rel=$f.FullName.Substring($base.Length+1)
 if($English -and $f.Name -in 'ModMenu.ChineseLocalization.dll','modmenu.zhcn.localization.cfg'){continue}
 $to=Safe-Path $rel
 if($base -eq $bundle -and $rel -like 'BepInEx\*' -and $f.Extension -eq '.dll' -and $known[[Reflection.AssemblyName]::GetAssemblyName($f.FullName).Name]){continue}
 if(Test-Path -LiteralPath $to){
 if($rel -like "$part\*"){throw (L "存在冲突 $rel" "Conflict $rel")}
 if($rel -in 'winhttp.dll','doorstop_config.ini' -and (Get-Digest $to) -ne (Get-Digest $f.FullName) -and !(Test-Path "$target\BepInEx\core\BepInEx.dll")){throw (L "存在其他加载器 $rel" "Other loader detected $rel")}
 continue}
 $p=Split-Path $to -Parent
 while($p -ne $target -and !(Test-Path -LiteralPath $p)){$dirs[$p.Substring($target.Length+1)]=$true;$p=Split-Path $p -Parent}
 $items+=[pscustomobject]@{path=$rel;hash=Get-Digest $f.FullName;src=$f.FullName}
 }}
 (L "目标 $target | 新增 $($items.Count) 个文件 | 已有文件保持不变" "Target $target | $($items.Count) new files | Existing files kept")
 if($op -eq 'Check'){return}
 [void][IO.Directory]::CreateDirectory($state)
 $journal=@{version=$release;root=$target;files=$items;folders=@($dirs.Keys|Sort-Object Length -Descending)}|ConvertTo-Json -Depth 5
 $fs=[IO.File]::Open($receipt,'CreateNew','Write','None')
 try{$bytes=[Text.Encoding]::UTF8.GetBytes($journal);$fs.Write($bytes,0,$bytes.Length)}finally{$fs.Dispose()}
 $done=@()
 try{
 foreach($item in $items){
 $to=Safe-Path $item.path
 [void][IO.Directory]::CreateDirectory((Split-Path $to -Parent))
 [IO.File]::Copy($item.src,$to,$false);$done+=$item
 if((Get-Digest $to) -ne $item.hash){throw (L "校验失败 $to" "Verification failed $to")}
 }
 }catch{Undo-Plan $done;[IO.File]::Move($receipt,"$receipt.$([Guid]::NewGuid()).failed");throw}
 (L "已安装。通过 Steam 启动，使用原游戏存档。请保留本机缓存和安装记录。" "Installed. Launch through Steam. Keep the local cache and receipts.")
}
if($Action -in 'Check','Install','Remove','Update','Scan'){Invoke-Setup $Action $Silk $Nine;return}
. "$PSScriptRoot\安装窗口.ps1"
