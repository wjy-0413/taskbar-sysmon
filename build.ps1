# Build TaskbarSysMon with the csc.exe that ships with .NET Framework 4.x (no SDK needed).
# Usage:  powershell -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$src  = Join-Path $PSScriptRoot 'src\TaskbarSysMon.cs'
$out  = Join-Path $root 'TaskbarSysMon.exe'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) not found' }

& $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    "/out:$out" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    $src

if ($LASTEXITCODE -ne 0) { throw "Build failed, exit code $LASTEXITCODE" }
Write-Host "Built: $out"
