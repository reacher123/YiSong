param([string]$Python=(py -c "import sys;print(sys.executable)"))
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out=Join-Path $repo '临时\完整读取器'
$stage=Join-Path $out 'stage'
[void][IO.Directory]::CreateDirectory($stage)
$env:PYTHONPATH=(Join-Path $repo '临时\打包库')+';'+(Join-Path $repo '临时\读库')
foreach($name in '完整读取器.py','fmod_toolkit.py','准备固定弓箭.py'){Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $stage -Force}
Copy-Item -LiteralPath (Join-Path $repo '开发\工具\读取原作层级.py') -Destination $stage -Force
Copy-Item -LiteralPath (Join-Path $repo '开发\工具\准备原作HUD.py') -Destination $stage -Force
foreach($name in '读取九日资源.py','原作声音映射.py','原作声音冻结.py','准备原生界面.py'){
    $text=[IO.File]::ReadAllText((Join-Path $repo ('开发\工具\'+$name)))
    # Frozen importer resolves embedded modules, never a developer's 临时 directory.
    $text=$text.Replace("sys.path.insert(0, str(Path(__file__).resolve().parents[2] / '临时' / '读库'))",'')
    [IO.File]::WriteAllText((Join-Path $stage $name),$text,[Text.UTF8Encoding]::new($false))
}
$bow=[IO.File]::ReadAllText((Join-Path $repo '开发\弓箭\准备弓箭美术.py'))
$bow=[regex]::Replace($bow,'(?m)^sys\.path\[:0\].*\r?\n','')
$bow=[regex]::Replace($bow,'(?m)^from UnityPy\.helpers\.TypeTreeGenerator import TypeTreeGenerator\r?\n','')
$bow=[regex]::Replace($bow,'(?m)^  g=TypeTreeGenerator.*\r?\n','')
$bow=[regex]::Replace($bow,'(?m)^  self\.env\.typetree_generator=g\r?\n','')
[IO.File]::WriteAllText((Join-Path $stage '准备弓箭美术.py'),$bow,[Text.UTF8Encoding]::new($false))
foreach($name in '读取战斗轨道.py','读取箭槽.py'){
 Copy-Item "$repo\开发\弓箭\$name" $stage -Force
}
$decoder=Join-Path $repo '临时\vgmstream-r2168'
$archive=Join-Path $repo '第三方\vgmstream-r2168-win64.zip'
$expected=(Get-Content -LiteralPath (Join-Path $repo '第三方\vgmstream-r2168.json') -Raw|ConvertFrom-Json).digest.Substring(7)
if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ine $expected){throw '解码器原始包摘要不匹配'}
# Verify extracted generic tools against the pinned upstream archive as well.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$wwiser=Join-Path $env:LOCALAPPDATA 'NineWeave\资源验证\工具\wwiser.pyz'
if((Get-FileHash -LiteralPath $wwiser -Algorithm SHA256).Hash -ine 'f4ba1368895adab285f27fa37b142e5da805bcc6fb77e8daba282dac65d89411'){throw 'wwiser固定版本摘要不匹配'}
$wwiserModules=Join-Path $out 'wwiser-modules'
[void][IO.Directory]::CreateDirectory($wwiserModules)
[IO.Compression.ZipFile]::ExtractToDirectory($wwiser,$wwiserModules,$true)
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try{foreach($f in Get-ChildItem -LiteralPath $decoder -File){
    $entry=$zip.Entries | Where-Object {$_.Name -ceq $f.Name} | Select-Object -First 1
    if(!$entry){throw "解码器文件不在原包: $($f.Name)"}
    $s=$entry.Open();try{$hash=[Security.Cryptography.SHA256]::Create();try{$digest=[Convert]::ToHexString($hash.ComputeHash($s))}finally{$hash.Dispose()}}finally{$s.Dispose()}
    if((Get-FileHash -LiteralPath $f.FullName).Hash -cne $digest){throw "解码器解压文件摘要不匹配: $($f.Name)"}
}}finally{$zip.Dispose()}
& $Python (Join-Path $PSScriptRoot '收集许可.py') $repo $stage
if($LASTEXITCODE){throw '许可清单生成失败'}
$args=@('-m','PyInstaller','--noconfirm','--clean','--onefile','--console','--name','完整读取器',
    '--distpath',$out,'--workpath',(Join-Path $out 'work'),'--specpath',$out,
    '--paths',$stage,'--paths',(Join-Path $repo '临时\读库'),'--paths',$wwiserModules,
    '--add-data',"$stage\读取箭槽.py;.",'--add-data',"$stage\读取战斗轨道.py;.",'--add-data',"$stage\读取九日资源.py;.",'--add-data',"$stage\原作声音映射.py;.",'--add-data',"$stage\原作声音冻结.py;.",'--add-data',"$wwiser;.",
    '--add-data',"$stage\准备固定弓箭.py;.",'--add-data',"$stage\准备弓箭美术.py;.",
    '--add-data',"$stage\准备原生界面.py;.",'--add-data',"$stage\准备原作HUD.py;.",'--add-data',"$stage\读取原作层级.py;.",'--add-data',"$stage\third-party;third-party",
    '--add-data',"$decoder;decoder")
foreach($pkg in 'UnityPy','PIL','lz4','texture2ddecoder','etcpak','astc_encoder','fsspec','archspec','attrs','wwiser'){
    $args+=@('--collect-all',$pkg)
}
$args+=@('--exclude-module','pyfmodex','--hidden-import','准备弓箭美术','--hidden-import','wwiser.wcli','--hidden-import','读取九日资源','--hidden-import','读取原作层级','--hidden-import','PIL.PngImagePlugin',(Join-Path $stage '完整读取器.py'))
& $Python @args
if($LASTEXITCODE){throw '完整读取器冻结失败'}
& $Python (Join-Path $PSScriptRoot '检查冻结内容.py') (Join-Path $out '完整读取器.exe')
if($LASTEXITCODE){throw '冻结内容核验失败'}
& (Join-Path $out '完整读取器.exe') --phase notices
if($LASTEXITCODE){throw '冻结程序自检失败'}
Get-FileHash -LiteralPath (Join-Path $out '完整读取器.exe') -Algorithm SHA256

