<#
  Clareme setup / 설치 스크립트

  하는 일
    1. PC 가 에뮬레이터를 돌릴 수 있는지 확인 (64비트, 가상화, 자바 17 이상)
    2. 구글 공식 서버에서 Android SDK 명령줄 도구를 받고 체크섬 확인
    3. Android SDK 라이선스 동의 화면 표시 (사용자가 직접 y 로 동의)
    4. 에뮬레이터, platform-tools, Google Play 시스템 이미지 설치
    5. 가상기기(AVD) 생성 및 가벼운 설정 적용
    6. scrcpy 공식 배포본을 받고 SHA-256 확인
    7. Clareme.exe 빌드, 바탕화면 바로가기 생성

  구글 파일은 이 저장소에 들어 있지 않습니다. 모두 사용자 PC 에서 구글 서버로부터 직접 받습니다.

  실행:  powershell -ExecutionPolicy Bypass -File setup.ps1
  Run:   powershell -ExecutionPolicy Bypass -File setup.ps1  [-Lang en|ko]
#>
param(
    [string]$SdkRoot = $(if ($env:ANDROID_HOME) { $env:ANDROID_HOME } else { Join-Path $env:LOCALAPPDATA "Android\Sdk" }),
    [string]$AvdName = "Clareme",
    [int]$Api = 34,
    [int]$RamMB = 2048,
    [int]$Cores = 2,
    [switch]$NoShortcut,
    [ValidateSet("auto", "ko", "en")][string]$Lang = "auto"
)
# 안내 문구 언어: 윈도우 표시 언어가 한국어면 한국어, 아니면 영어
$UseKorean = if ($Lang -eq "auto") { (Get-UICulture).TwoLetterISOLanguageName -eq "ko" } else { $Lang -eq "ko" }
function T([string]$textKo, [string]$textEn) { if ($UseKorean) { $textKo } else { $textEn } }
$ErrorActionPreference = "Continue"   # 외부 도구가 stderr 에 경고를 써도 멈추지 않게. 실패는 아래에서 직접 확인한다
$ProgressPreference = "SilentlyContinue"   # Invoke-WebRequest 진행 표시가 다운로드를 크게 느리게 만들어서 끔
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$root = $PSScriptRoot

# scrcpy 버전 고정 (공식 릴리스의 SHA-256)
$ScrcpyVersion = "v5.1"
$ScrcpySha256  = "c605b06a5875f54dcceecc499dcee0eca0e3102ecfacf738660c12dbcbdc78d4"
$Repo = "https://dl.google.com/android/repository"

function Step($n, $t) { Write-Host ""; Write-Host "[$n/7] $t" -ForegroundColor Cyan }
function Ok($t)   { Write-Host "  ✓ $t" -ForegroundColor Green }
function Warn($t) { Write-Host "  ! $t" -ForegroundColor Yellow }
function Fail($t) { Write-Host ""; Write-Host "  ✗ $t" -ForegroundColor Red; exit 1 }

function Get-File($url, $dest) {
    Write-Host ("  " + (T "받는 중" "Downloading") + ": $url")
    try { Invoke-WebRequest -Uri $url -OutFile $dest -UseBasicParsing -ErrorAction Stop } catch { Fail ((T "다운로드 실패" "Download failed") + ": $url ($($_.Exception.Message))") }
}

# sdkmanager/avdmanager 는 .bat 이라 ';' 가 들어간 패키지 이름이 쪼개진다. 패키지 목록 파일로 넘긴다.
function Invoke-SdkManager([string[]]$Packages) {
    $list = Join-Path $env:TEMP "clareme_pkgs.txt"
    [IO.File]::WriteAllLines($list, $Packages)
    & $sdkmanager "--sdk_root=$SdkRoot" "--package_file=$list"
    if ($LASTEXITCODE -ne 0) { Fail (T "SDK 패키지 설치에 실패했습니다." "Failed to install SDK packages.") }
}

Write-Host (T "Clareme 설치를 시작합니다." "Setting up Clareme.") -ForegroundColor White
Write-Host ("  " + (T "SDK 위치" "SDK location") + ": $SdkRoot")
Write-Host ("  " + (T "가상기기" "Virtual device") + ": $AvdName (Android API $Api, RAM ${RamMB}MB, CPU $Cores)")

# ---------------------------------------------------------------
Step 1 (T "PC 확인" "Checking this PC")
if (-not [Environment]::Is64BitOperatingSystem) { Fail (T "64비트 윈도우가 필요합니다." "64-bit Windows is required.") }
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
if ($cpu.VirtualizationFirmwareEnabled -eq $false -and -not (Get-CimInstance Win32_ComputerSystem).HypervisorPresent) {
    Fail (T "BIOS 에서 CPU 가상화(Intel VT-x / AMD SVM)가 꺼져 있습니다. BIOS 에서 켠 뒤 다시 실행해 주세요." "CPU virtualization (Intel VT-x / AMD SVM) is disabled in BIOS. Enable it and run setup again.")
}
Ok "CPU: $($cpu.Name.Trim())"

$java = Get-Command java -ErrorAction SilentlyContinue
$javaOk = $false
if ($java) {
    $v = (cmd /c "java -version 2>&1" | Select-Object -First 1) -as [string]
    if ($v -match '"(\d+)') { $javaOk = [int]$Matches[1] -ge 17 }
    if ($javaOk) { Ok ((T "자바" "Java") + ": $v") }
}
if (-not $javaOk) {
    Warn (T "Android SDK 도구를 실행하려면 자바 17 이상이 필요합니다." "Java 17 or later is required to run the Android SDK tools.")
    Write-Host ("    " + (T "아래 명령으로 설치한 뒤, 새 PowerShell 창에서 setup.ps1 을 다시 실행해 주세요." "Install it with the command below, then run setup.ps1 again in a new PowerShell window."))
    Write-Host "    winget install Microsoft.OpenJDK.21"
    exit 1
}
$free = (Get-PSDrive ((Split-Path $SdkRoot -Qualifier).TrimEnd(':'))).Free / 1GB
if ($free -lt 10) { Warn ((T "디스크 여유 공간이 {0:N1}GB 입니다. 10GB 이상을 권장합니다." "Only {0:N1}GB of free disk space. 10GB or more is recommended.") -f $free) } else { Ok ((T "디스크 여유 {0:N0}GB" "{0:N0}GB free disk space") -f $free) }

# ---------------------------------------------------------------
Step 2 (T "Android SDK 명령줄 도구" "Android SDK command-line tools")
$sdkmanager = Join-Path $SdkRoot "cmdline-tools\latest\bin\sdkmanager.bat"
$avdmanager = Join-Path $SdkRoot "cmdline-tools\latest\bin\avdmanager.bat"
if (Test-Path $sdkmanager) {
    Ok (T "이미 설치되어 있습니다." "Already installed.")
} else {
    $tmp = Join-Path $env:TEMP "clareme_setup"; New-Item -ItemType Directory -Force $tmp | Out-Null
    $xmlPath = Join-Path $tmp "repository2-3.xml"
    Get-File "$Repo/repository2-3.xml" $xmlPath
    [xml]$x = Get-Content $xmlPath -Raw
    $pkg = $x.SelectSingleNode("//*[local-name()='remotePackage'][@path='cmdline-tools;latest']")
    $arc = $pkg.SelectNodes(".//*[local-name()='archive']") | Where-Object { $_.SelectSingleNode("*[local-name()='host-os']").InnerText -eq "windows" } | Select-Object -First 1
    if (-not $arc) { Fail (T "구글 저장소 목록에서 윈도우용 명령줄 도구를 찾지 못했습니다." "Could not find the Windows command-line tools in Google's repository list.") }
    $file = $arc.SelectSingleNode(".//*[local-name()='url']").InnerText
    $sha1 = $arc.SelectSingleNode(".//*[local-name()='checksum']").InnerText
    $zip = Join-Path $tmp $file
    Get-File "$Repo/$file" $zip
    if ((Get-FileHash $zip -Algorithm SHA1).Hash.ToLower() -ne $sha1.ToLower()) { Fail ((T "체크섬이 맞지 않습니다" "Checksum mismatch") + ": $file") }
    Ok (T "체크섬 확인" "Checksum verified")
    $ex = Join-Path $tmp "clt"; if (Test-Path $ex) { Remove-Item $ex -Recurse -Force }
    Expand-Archive $zip $ex -ErrorAction Stop
    New-Item -ItemType Directory -Force (Join-Path $SdkRoot "cmdline-tools") | Out-Null
    $dest = Join-Path $SdkRoot "cmdline-tools\latest"; if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
    Move-Item (Join-Path $ex "cmdline-tools") $dest
    Ok ((T "설치" "Installed") + ": $dest")
}
$env:ANDROID_HOME = $SdkRoot

# ---------------------------------------------------------------
Step 3 (T "Android SDK 라이선스" "Android SDK license")
Write-Host ("  " + (T "구글의 Android SDK 라이선스가 나오면 읽고, 동의하면 y 를 입력해 주세요. (이 단계나 다음 설치 단계에서 나옵니다)" "When Google's Android SDK license is shown, read it and type y to accept. (It appears in this step or the next one.)")) -ForegroundColor White
Write-Host ("  " + (T "(동의하지 않으면 설치를 진행할 수 없습니다)" "(Setup cannot continue without accepting it.)"))
& $sdkmanager "--sdk_root=$SdkRoot" --licenses
if ($LASTEXITCODE -ne 0) { Fail (T "라이선스에 동의하지 않아 설치를 멈춥니다." "License not accepted. Setup stopped.") }

# ---------------------------------------------------------------
Step 4 (T "에뮬레이터와 시스템 이미지 (약 2GB 다운로드)" "Emulator and system image (about 2GB download)")
$image = "system-images;android-$Api;google_apis_playstore;x86_64"
Invoke-SdkManager @("platform-tools", "emulator", $image)
$imgDir = Join-Path $SdkRoot "system-images\android-$Api\google_apis_playstore\x86_64"
if (-not (Test-Path (Join-Path $imgDir "system.img"))) { Fail ((T "시스템 이미지 설치를 확인하지 못했습니다" "Could not verify the system image") + ": $imgDir") }
Ok (T "설치 완료" "Installed")

$accel = & (Join-Path $SdkRoot "emulator\emulator.exe") -accel-check 2>&1 | Out-String
if ($accel -match "usable") { Ok (T "가속 사용 가능" "Hardware acceleration available") }
else {
    Warn (T "에뮬레이터 가속을 쓸 수 없습니다. 관리자 PowerShell 에서 아래 명령을 실행하고 재부팅해 주세요." "Emulator acceleration is not available. Run the command below in an administrator PowerShell and reboot.")
    Write-Host "    Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform -All"
}

# ---------------------------------------------------------------
Step 5 (T "가상기기 만들기" "Creating the virtual device")
$avdHome = if ($env:ANDROID_AVD_HOME) { $env:ANDROID_AVD_HOME } else { Join-Path $env:USERPROFILE ".android\avd" }
$cfgPath = Join-Path $avdHome "$AvdName.avd\config.ini"
if (Test-Path $cfgPath) {
    Ok ((T "이미 있습니다" "Already exists") + ": $AvdName" + (T " (설정만 다시 맞춥니다)" " (re-applying settings)"))
} else {
    "no" | & cmd /c "`"$avdmanager`" create avd -n $AvdName -k `"$image`" -d pixel_7"
    if (-not (Test-Path $cfgPath)) { Fail (T "가상기기를 만들지 못했습니다." "Failed to create the virtual device.") }
    Ok ((T "생성" "Created") + ": $AvdName")
}
$set = [ordered]@{
    "PlayStore.enabled" = "yes"; "hw.ramSize" = "${RamMB}M"; "hw.cpu.ncore" = "$Cores"
    "hw.gpu.enabled" = "yes"; "hw.gpu.mode" = "host"; "hw.keyboard" = "yes"; "showDeviceFrame" = "no"
    "fastboot.forceColdBoot" = "yes"; "fastboot.forceFastBoot" = "no"
}
# 기기 이름(pixel_7)을 지워 펀치홀 표시를 없애고, 임시 데이터 경로 설정을 지워 데이터가 남게 한다
$lines = Get-Content $cfgPath | Where-Object { $_ -notmatch '^(hw\.device\.(name|hash2|manufacturer)|disk\.dataPartition\.path)=' }
foreach ($k in $set.Keys) { $lines = $lines | Where-Object { $_ -notmatch ("^" + [regex]::Escape($k) + "=") } }
$lines += $set.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }
Set-Content $cfgPath $lines -Encoding ascii
Ok ((T "가벼운 설정 적용" "Applied light settings") + " (RAM ${RamMB}MB, CPU $Cores" + (T ", 펀치홀 없음, 매번 새로 부팅)" ", no camera cutout, cold boot every time)"))

# ---------------------------------------------------------------
Step 6 "scrcpy $ScrcpyVersion"
$scrcpyDir = Join-Path $root "bin\scrcpy"
if (Test-Path (Join-Path $scrcpyDir "scrcpy.exe")) {
    Ok (T "이미 있습니다." "Already present.")
} else {
    $tmp = Join-Path $env:TEMP "clareme_setup"; New-Item -ItemType Directory -Force $tmp | Out-Null
    $zip = Join-Path $tmp "scrcpy-win64-$ScrcpyVersion.zip"
    Get-File "https://github.com/Genymobile/scrcpy/releases/download/$ScrcpyVersion/scrcpy-win64-$ScrcpyVersion.zip" $zip
    if ((Get-FileHash $zip -Algorithm SHA256).Hash.ToLower() -ne $ScrcpySha256) { Fail (T "scrcpy 체크섬이 맞지 않습니다." "scrcpy checksum mismatch.") }
    Ok (T "SHA-256 확인" "SHA-256 verified")
    $ex = Join-Path $tmp "scrcpy"; if (Test-Path $ex) { Remove-Item $ex -Recurse -Force }
    Expand-Archive $zip $ex -ErrorAction Stop
    New-Item -ItemType Directory -Force (Join-Path $root "bin") | Out-Null
    Move-Item (Join-Path $ex "scrcpy-win64-$ScrcpyVersion") $scrcpyDir
    Ok ((T "설치" "Installed") + ": $scrcpyDir")
}

# ---------------------------------------------------------------
Step 7 (T "Clareme 빌드" "Building Clareme")
& (Join-Path $root "scripts\build.ps1")
if (-not (Test-Path (Join-Path $root "bin\Clareme.exe"))) { Fail (T "Clareme 빌드에 실패했습니다." "Failed to build Clareme.") }
$exe = Join-Path $root "bin\Clareme.exe"

# 설정 파일에 SDK 위치와 가상기기 이름 기록 (이미 있으면 그 두 줄만 바꿈)
$cfgDir = Join-Path $env:APPDATA "Clareme"; New-Item -ItemType Directory -Force $cfgDir | Out-Null
$ini = Join-Path $cfgDir "settings.ini"
$old = if (Test-Path $ini) { Get-Content $ini -Encoding UTF8 | Where-Object { $_ -notmatch '^(sdk|avd|ram_mb|cores)=' } } else { @("# Clareme settings") }
$new = @($old) + @("sdk=$SdkRoot", "avd=$AvdName", "ram_mb=$RamMB", "cores=$Cores")
[IO.File]::WriteAllLines($ini, $new, (New-Object Text.UTF8Encoding $false))

if (-not $NoShortcut) {
    $ws = New-Object -ComObject WScript.Shell
    $lnk = $ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath("Desktop")) "Clareme.lnk"))
    $lnk.TargetPath = $exe; $lnk.WorkingDirectory = (Split-Path $exe); $lnk.Save()
    Ok (T "바탕화면 바로가기 생성" "Desktop shortcut created")
}

Write-Host ""
$target = if ($NoShortcut) { $exe } else { T "바탕화면의 Clareme" "Clareme on your desktop" }
Write-Host ((T "설치가 끝났습니다. {0} 를 실행하세요." "Setup complete. Start {0}.") -f $target) -ForegroundColor Green
Write-Host (T "처음 켤 때는 Play 스토어에서 구글 계정으로 로그인해야 앱을 받을 수 있습니다." "On first launch, sign in to the Play Store with a Google account to install apps.")
