param([string]$Common="$env:ProgramFiles\Steam\steamapps\common",[switch]$RebuildImporter)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Set-Location -LiteralPath $repo
if($RebuildImporter){
 & (Join-Path $PSScriptRoot '构建完整读取器.ps1')
 if($LASTEXITCODE){throw '读取器构建失败'}
}
if(!(Test-Path -LiteralPath "临时\完整读取器\完整读取器.exe")){throw 'Build the local reader first using -RebuildImporter.'}
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /out:开发\LocalPrepare.exe /resource:开发\打包\OfflineLayout.tsv,payload.OfflineLayout.tsv 开发\打包\LocalPrepare.cs 开发\打包\PrepareCompleteActor.cs
if($LASTEXITCODE){throw 'LocalPrepare'}
