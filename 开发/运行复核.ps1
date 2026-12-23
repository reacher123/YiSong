param([string]$Audit)
$ErrorActionPreference='Stop'
$scope=[System.Runtime.Loader.AssemblyLoadContext]::new("WeaveCheck",$true)
try{
    $base=Split-Path $Audit -Parent
    [void]$scope.LoadFromStream([IO.MemoryStream]::new([IO.File]::ReadAllBytes("$base\NineWeave.dll")))
    $reader=$scope.LoadFromStream([IO.MemoryStream]::new([IO.File]::ReadAllBytes($Audit)))
    $reader.EntryPoint.Invoke($null,@())
}finally{$scope.Unload()}
