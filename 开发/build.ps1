param([switch]$English,[switch]$Installed,[switch]$LegacyMenu,[string]$Common=(Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Steam\steamapps\common'))
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$h=Join-Path $Common "Hollow Knight Silksong"
$m="$h\Hollow Knight Silksong_Data\Managed"
$b="$h\BepInEx\core"
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force 临时,发布 | Out-Null
$nodes=Get-Content '开发\配置.json' -Encoding utf8 -Raw|ConvertFrom-Json
if($nodes.Count -ne 15){throw '配置数量错误'}
$rows=for($i=0;$i -lt $nodes.Count;$i++){
    $x=$nodes[$i]
    foreach($key in 'type','name','gate','id','detail','cost','parent'){if([string]::IsNullOrWhiteSpace($x.$key)){throw "缺少字段 $i $key"}}
    if($x.id -ne $i -or $x.parent -ge $i -or $x.parent -lt -1 -or $x.gate -notin (0..5) -or $x.cost -le 0 -or ($i -lt 9) -ne ($x.type -eq '经络')){throw "引用错误 $i"}
    'new Node("'+$x.name.Replace('"','\"')+'",'+$x.cost+','+$x.parent+','+$x.gate+',"'+$x.detail.Replace('"','\"')+'")'
}
("namespace NineWeave { public static class Table {public static readonly Node[] All={"+($rows -join ",")+"};}}") | Set-Content '临时\Table.cs' -Encoding utf8
$src=@('开发\Weave.cs','开发\Rules.cs','开发\Link.cs','临时\Table.cs')
Copy-Item -LiteralPath "$b\Mono.Cecil.dll" -Destination 临时
& $csc /nologo /codepage:65001 /out:临时\Tests.exe "/r:$b\Mono.Cecil.dll" @src 开发\Frames.cs 开发\Test.cs
if($LASTEXITCODE){throw '规则测试编译失败'}
& ./临时\Tests.exe "$Common\Nine Sols"
if($LASTEXITCODE){throw '规则测试失败'}
$refs=@('mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.Physics2DModule','UnityEngine.AudioModule','UnityEngine.AnimationModule','UnityEngine.AssetBundleModule','UnityEngine.ImageConversionModule','TeamCherry.TK2D','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','PlayMaker','TeamCherry.SharedUtils')|ForEach-Object {"/r:$m\$_.dll"}
$refs+=@("/r:$b\BepInEx.dll","/r:$b\0Harmony.dll","/r:$b\Mono.Cecil.dll","/r:$m\UnityEngine.JSONSerializeModule.dll","/r:$m\Newtonsoft.Json.dll")
$out='临时\角色\NineWeave.dll'
if($Installed){$refs+='/define:INSTALLED';$out='临时\角色\空洞骑士羿之歌.dll'}
$local='开发'
$native='开发\原生'
if($English){
 & py -X utf8 开发/english.py
 if($LASTEXITCODE){throw 'English generation failed'}
 $local=$native='临时\English'
}
$src+="$local\本机接入.cs"
New-Item -ItemType Directory -Force 临时\角色 |Out-Null
if($LegacyMenu){$refs+='/define:LEGACY_MENU';$src+='开发\Relay.cs';$out='临时\NineWeave.dll'}
& $csc /noconfig /nostdlib /nologo /codepage:65001 /target:library @refs "/out:$out" @src "$local\KeyConfig.cs" 开发\弓箭\BowRules.cs 开发\弓箭\BowProgress.cs 开发\弓箭\BowRuntime.cs 开发\弓箭\BowProjectiles.cs /resource:开发\山海9000.png,NineWeave.Guide.png /resource:开发\向导补字.png,NineWeave.GuideGlyph.png "$local\Guide.cs" "$local\Mod.cs" "$native\融合菜单.cs" "$native\原作HUD.cs" 开发\角色\ActorMotion.cs 开发\角色\ActorRig.cs 开发\角色\ActorAudio.cs 开发\角色\LocalActor.cs 开发\角色\SceneActors.cs 开发\角色\Grapple.cs 开发\角色\Traversal.cs 开发\SolMotion.cs 开发\Effects.cs 开发\Progress.cs 开发\Fight.cs 开发\Actions.cs 开发\Frames.cs 开发\Media.cs
if($LASTEXITCODE){throw '模组编译失败'}

if($LegacyMenu){& "$PSScriptRoot\编译启动器.ps1" -Common $Common}
else{"仅编译游戏内角色模块 $out"}
