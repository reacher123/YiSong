param([string]$Common,[string]$work)
$ErrorActionPreference='Stop'
$m="$Common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed"
$b="临时\本机安装依赖\BepInEx\core"
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs=@('mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.Physics2DModule','UnityEngine.AudioModule','UnityEngine.AnimationModule','UnityEngine.AssetBundleModule','UnityEngine.ImageConversionModule','TeamCherry.TK2D','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','PlayMaker','TeamCherry.SharedUtils')|ForEach-Object {"/r:$m\$_.dll"}
$refs+=@("/r:$b\BepInEx.dll","/r:$b\0Harmony.dll","/r:$b\Mono.Cecil.dll","/r:$m\UnityEngine.JSONSerializeModule.dll","/r:$m\Newtonsoft.Json.dll")

$src=(Get-ChildItem "$work\Zh\*.cs","$work\En\*.cs").FullName
& $csc /noconfig /nostdlib /nologo /codepage:65001 /target:library /define:INSTALLED /define:YISONG_PROFILE @refs "/out:$work\pkg\plugins\YiSong\YiSong.dll" @src "$work\ProfilePlugin.cs" /resource:开发\山海9000.png,NineWeave.Guide.png /resource:开发\向导补字.png,NineWeave.GuideGlyph.png
if($LASTEXITCODE){throw "compile"}
