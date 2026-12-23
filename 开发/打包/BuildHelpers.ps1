param([string]$Common="$env:ProgramFiles\Steam\steamapps\common",[switch]$RebuildImporter)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Set-Location $repo
if($RebuildImporter){& (Join-Path $PSScriptRoot '构建完整读取器.ps1');if($LASTEXITCODE){throw '读取器构建失败'}}
$out=Join-Path $repo '临时\完整启动器'
[void][IO.Directory]::CreateDirectory($out)
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$m=Join-Path $Common 'Nine Sols\NineSols_Data\Managed'
$h=Join-Path $Common 'Hollow Knight Silksong'
$b=Join-Path $h 'BepInEx\core'
& $csc /nologo /codepage:65001 /target:library "/r:$b\Mono.Cecil.dll" "/out:$out\NineIsolation.dll" 开发\原生\NineIsolation.cs
if($LASTEXITCODE){throw '原作隔离模块编译失败'}
$refs=@('mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.Physics2DModule','UnityEngine.AudioModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','Unity.TextMeshPro','DOTween','UniTask','rcg.rcgmakercore.Runtime','InControl','Newtonsoft.Json','UnityEngine.AnimationModule','UnityEngine.AddressableAssets','Unity.Addressables','Sirenix.OdinInspector.Attributes') | Where-Object {Test-Path -LiteralPath "$m\$_.dll"} | ForEach-Object {"/r:$m\$_.dll"}
$refs+=@("/r:$b\BepInEx.dll","/r:$b\0Harmony.dll")
& $csc /noconfig /nostdlib /nologo /codepage:65001 /target:library @refs "/out:$out\NineMenu.dll" 开发\原生\NineMenu.cs 开发\原生\UiSource.cs 开发\Weave.cs
if($LASTEXITCODE){throw '原作界面导出模块编译失败'}
& $csc /nologo /codepage:65001 /target:library "/r:$b\Mono.Cecil.dll" "/out:$out\SaveSandbox.dll" 开发\实测\Isolate.cs
if($LASTEXITCODE){throw '试玩存档隔离模块编译失败'}
