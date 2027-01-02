$release='0.2.0'
$hashes=Get-Content "$PSScriptRoot\releases.json" -Raw -Encoding UTF8|ConvertFrom-Json
$flavor=if($English){"$release/en"}else{$release}
$dll="$PSScriptRoot\安装版本\$flavor\$brand.dll"
$expected=$hashes.$flavor
function Read-Version($path){
 [void][Reflection.Assembly]::LoadFrom("$bundle\BepInEx\core\Mono.Cecil.dll")
 $m=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
 try{
 foreach($t in $m.Types){foreach($a in $t.CustomAttributes){
 if($a.AttributeType.FullName -eq 'BepInEx.BepInPlugin' -and $a.ConstructorArguments[0].Value -eq 'local.yisong'){return [version]$a.ConstructorArguments[2].Value}
 }}
 throw (L "未找到羿之歌插件标识。" "YiSong plugin ID missing.")
 }finally{$m.Dispose()}
}
function Invoke-Upgrade($op){
 if((Get-Digest $dll) -ne $expected -or (Read-Version $dll) -ne [version]$release){throw (L "安装包校验失败。" "Package verification failed.")}
 $rel="BepInEx\plugins\$brand\$brand.dll"
 $dest=Safe-Path $rel
 if(!(Test-Path -LiteralPath $receipt)){
 if(Test-Path -LiteralPath $dest){throw (L "发现无清单的插件，已停止以避免覆盖。" "Plugin found without receipt. No changes made.")}
 if($op -eq 'Scan'){return [pscustomobject]@{Mode='Install';Text=(L "未安装   ·   可安装 $release" "Not installed   ·   Available $release")}}
 throw (L "未找到原安装记录。" "No installation record.")
 }
 $record=Get-Content -Raw -Encoding UTF8 -LiteralPath $receipt|ConvertFrom-Json
 $items=@($record.files|Where-Object path -eq $rel)
 if($record.root -ne $target -or $items.Count -ne 1){throw (L "原安装清单与目录不一致。" "Receipt path mismatch.")}
 $entry=$items[0]
 $old=Get-Digest $dest
 if($entry.hash -ne $old){throw (L "现有插件已被改动，未覆盖。请核对安装清单。" "Plugin modified. Check the installation record.")}
 $v=Read-Version $dest
 $known=$hashes.PSObject.Properties|Where-Object {$_.Value -eq $old -and ($_.Name -split '/')[0] -eq "$v"}
 if(!$known){throw (L "未知构建 $v，未覆盖。" "Unknown build $v. No files changed.")}
 $part="BepInEx\plugins\$brand"
 $pathFile=Safe-Path "$part\本机路径.txt"
 $paths=Get-Content -LiteralPath $pathFile -Encoding UTF8
 $same=$sourcePath -and [IO.Path]::GetDirectoryName($sourcePath) -eq $paths[0] -and (Test-Path -LiteralPath "$($paths[1])\原作动作层级.json") -and (Test-Path -LiteralPath $paths[3])
 if($old -eq $expected -and $same){
 if($op -eq 'Scan'){return [pscustomobject]@{Mode='Current';Text=(L "已安装 $v   ·   已是当前版本" "Installed $v   ·   Up to date")}}
 return (L '已是当前版本。' 'Already up to date.')
 }
 if($op -eq 'Scan'){return [pscustomobject]@{Mode='Update';Text=(L "已安装 $v   →   更新版本或路径 $release" "Installed $v   →   Update or relink $release")}}
 $source=Get-GameRoot $sourcePath $donor
 $cache=Prepare-Source $source
 $id=[Guid]::NewGuid().ToString('N')
 $backup=[IO.Directory]::CreateDirectory("$state\Backups\$id").FullName
 [IO.File]::Copy($receipt,"$backup\manifest.json")
 $jobs=@()
 function JobFor($relative,$file){
  $to=Safe-Path $relative
  $row=@($record.files|Where-Object path -eq $relative)
  $isConfig=$relative -eq 'BepInEx\config\local.yisong.cfg'
  $prior=Get-Digest $to
  if(!$isConfig -and ($row.Count -ne 1 -or $row[0].hash -ne $prior)){throw "Modified file / 文件已修改 $relative"}
  $hash=Get-Digest $file
  if($prior -eq $hash){return}
  if($row.Count -eq 1 -and !$isConfig){$row[0].hash=$hash;$row[0].src=$file}
  [IO.File]::Copy($to,"$backup\$([IO.Path]::GetFileName($to))")
  [pscustomobject]@{To=$to;File=$file;Hash=$hash;Prior=$prior}
 }
 $jobs+=JobFor $rel $dll
 @($source,$cache,"$cache\combat","$cache\decoder\vgmstream-cli.exe")|Set-Content "$backup\paths.new" -Encoding UTF8
 $jobs+=JobFor "$part\本机路径.txt" "$backup\paths.new"
 $jobs+=JobFor "$part\箭槽.txt" "$cache\icons.txt"
 $cfg='BepInEx\config\local.yisong.cfg'
 $cfgPath=Safe-Path $cfg
 if((Test-Path -LiteralPath $cfgPath) -and ($English -ne ($known.Name -like '*/en'))){
  $map=Get-Content "$PSScriptRoot\keys.json" -Raw -Encoding UTF8|ConvertFrom-Json
  $body=[IO.File]::ReadAllText($cfgPath)
  $orig=$body
  foreach($pair in $map.PSObject.Properties){
   $a=$pair.Name;$z=$pair.Value
   if(!$English){$a,$z=$z,$a}
   $body=$body.Replace("[$a]","[$z]")
   $body=[regex]::Replace($body,"(?m)^"+[regex]::Escape($a)+"(?=[ \t]*=)",$z)
  }
  if($body -cne $orig){[IO.File]::WriteAllText("$backup\config.new",$body,[Text.Encoding]::UTF8);$jobs+=JobFor $cfg "$backup\config.new"}
 }
 $record|Add-Member -Force NoteProperty version $release
 $next="$receipt.$id.tmp"
 $done=@()
 try{
  $record|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $next -Encoding UTF8
  if((Get-Digest $receipt) -ne (Get-Digest "$backup\manifest.json") -or (Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)){throw 'Game running or manifest changed'}
  foreach($j in $jobs){
   if(!$j){continue}
   $to=$j.To
   [IO.File]::Copy($j.File,"$to.$id.tmp")
   if((Get-Digest "$to.$id.tmp") -ne $j.Hash -or (Get-Digest $to) -ne $j.Prior){throw "File changed $to"}
   [IO.File]::Replace("$to.$id.tmp",$to,"$to.$id.old")
   $done+=$to
   if((Get-Digest $to) -ne $j.Hash){throw "Write verification failed $to"}
  }
  [IO.File]::Replace($next,$receipt,"$receipt.$id.old")
 }catch{
  foreach($to in $done){[IO.File]::Replace("$to.$id.old",$to,"$to.$id.tmp")}
  throw
 }finally{
  foreach($f in @($next)+@($jobs|Where-Object {$_}|ForEach-Object {"$($_.To).$id.tmp"})){if([IO.File]::Exists($f)){[IO.File]::Delete($f)}}
 }
 foreach($to in @($done)+@($receipt)){[IO.File]::Delete("$to.$id.old")}
 L "已更新至 $release。请从原平台启动《丝之歌》。" "Updated to $release. Launch Silksong as usual."
}
