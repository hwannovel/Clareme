# Clareme.exe 를 빌드한다. 윈도우에 기본으로 들어 있는 .NET Framework 4 컴파일러(csc)를 쓰므로 따로 설치할 것이 없다.
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw ".NET Framework 4 컴파일러(csc.exe)를 찾지 못했습니다." }

$ico = Join-Path $root "assets\clareme.ico"
if (-not (Test-Path $ico)) { & (Join-Path $PSScriptRoot "make-icon.ps1") }

$out = Join-Path $root "bin"
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /optimize+ /target:winexe /codepage:65001 `
    "/out:$out\Clareme.exe" "/win32icon:$ico" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll `
    (Join-Path $root "src\Clareme.cs")
if ($LASTEXITCODE -ne 0) { throw "빌드 실패" }
Write-Host "빌드 완료: $out\Clareme.exe"
