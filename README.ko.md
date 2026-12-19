<p align="center"><img src="assets/clareme.png" width="96" alt="Clareme"></p>

<h1 align="center">Clareme</h1>

<p align="center"><a href="README.md">English</a> · <b>한국어</b></p>

<p align="center">광고 없는 가벼운 안드로이드 창 · 구글 공식 에뮬레이터 + scrcpy</p>

---

Clareme 는 구글의 **공식 Android 에뮬레이터**를 창 없이 띄우고, 그 화면을 **테두리 없는 창**으로 보여 주는 윈도우용 도구입니다.
웹페이지처럼 가볍게 앱 하나를 띄워 두고 쓰는 용도에 맞췄습니다.

- **광고·런처·상주 서비스 없음** — 끄면 아무것도 남지 않습니다
- **구글 공식 이미지만 사용** — 루팅하지 않고, 시스템 파일을 고치지 않습니다
- **테두리 없는 창** — 투명도, 자유 크기 조절, 항상 위
- **램·CPU 를 직접 지정** — 설정 창에서 바로 조절

> Clareme 는 Google 이나 Genymobile(scrcpy)과 관계없는 개인 프로젝트입니다.

## 화면

| 기능 | 방법 |
|---|---|
| 창 이동 | 상단바(시계 줄) 드래그, 또는 Ctrl+Alt+드래그 |
| 크기 조절 | 왼쪽·오른쪽·아래 가장자리 드래그 (안드로이드 화면이 창 모양에 맞춰짐) |
| 투명도 | Ctrl+Alt+↑/↓, Ctrl+Alt+마우스 휠, 트레이 메뉴 |
| 항상 위 | Ctrl+Alt+T |
| 창 크게/작게 | Ctrl+Alt+= / - |
| 빠른 종료 | Ctrl+Shift+Q (창이 즉시 사라지고 안드로이드는 뒤에서 정상 종료) |
| 종료 | Ctrl+Alt+Q, 트레이 메뉴 |
| 단축키 도움말 | Ctrl+Alt+H |
| 안드로이드 뒤로 / 홈 | 마우스 오른쪽 클릭 / 가운데 클릭, 또는 화면 아래 ◁ ○ □ |

## 필요한 것

- Windows 10/11 64비트
- CPU 가상화 켜짐 (BIOS 의 Intel VT-x / AMD SVM)
- 윈도우 기능 **하이퍼바이저 플랫폼** 켜짐 (설치 스크립트가 확인해 줍니다)
- 자바 17 이상 (Android SDK 도구 실행용) — `winget install Microsoft.OpenJDK.21`
- 디스크 약 8~10GB, 램 8GB 이상 권장

## 설치

```powershell
git clone https://github.com/hwannovel/Clareme.git
cd Clareme
powershell -ExecutionPolicy Bypass -File setup.ps1
```

설치 스크립트가 하는 일:

1. PC 가 에뮬레이터를 돌릴 수 있는지 확인
2. 구글 공식 서버에서 Android SDK 명령줄 도구를 받고 체크섬 확인
3. **Android SDK 라이선스 동의** (직접 읽고 `y` 입력)
4. 에뮬레이터와 Google Play 시스템 이미지(Android 14) 설치 — 약 2GB
5. 가상기기 `Clareme` 생성 (램 2GB, CPU 2코어, 매번 새로 부팅)
6. scrcpy 공식 배포본을 받고 SHA-256 확인
7. `bin\Clareme.exe` 빌드, 바탕화면 바로가기 생성

옵션 예: `setup.ps1 -RamMB 4096 -Cores 4 -Api 34 -AvdName Clareme -Lang ko`

구글 파일과 scrcpy 는 이 저장소에 들어 있지 않습니다. 모두 설치할 때 각 공식 배포처에서 받습니다.

## 처음 켠 뒤

1. Play 스토어에서 구글 계정으로 로그인
2. 한국어로 쓰려면: 설정 → System → Languages → 한국어 추가 후 맨 위로
3. 트레이 아이콘 오른쪽 클릭 → **설정** 에서 램, CPU, 투명도, 창 이름 등을 조절

## 설정

트레이 아이콘 오른쪽 클릭 → **설정**

| 항목 | 설명 |
|---|---|
| 램 / CPU 코어 | 가상기기 사양. 다음 실행부터 적용 |
| 3버튼 내비게이션 | ◁ ○ □ 버튼 표시 |
| 해상도 맞춤 | 창 모양에 맞춰 안드로이드 해상도를 바꿔 검은 여백 없이 채움 |
| 투명도 / 최대 프레임 / 항상 위 | 창 표시 방식 |
| 창 이름 / 아이콘 | 작업표시줄에 보이는 이름과 아이콘 |

화면 문구는 윈도우 표시 언어를 따라 한국어 또는 영어로 나옵니다. 고정하려면 설정 파일에 `language=ko` 또는 `language=en` 을 넣으세요.

설정 파일: `%APPDATA%\Clareme\settings.ini`

## 알아 둘 점

- **일부 앱은 에뮬레이터에서 실행되지 않습니다.** 금융·게임·유료 콘텐츠 앱 중에는 보안 정책상 에뮬레이터를 막는 앱이 있습니다. Clareme 는 이런 제한을 우회하지 않으며, 각 앱의 이용약관을 지켜 주세요.
- ARM 전용 앱은 번역 계층을 거쳐 실행되므로 처음 켤 때 느릴 수 있습니다.
- 빠른 부팅(스냅샷)을 쓰지 않습니다. 대신 끌 때 저장할 것이 없어 종료가 빠르고 안정적입니다. 켜는 데는 보통 20~50초 걸립니다.
- 서명되지 않은 실행 파일이라 처음 실행할 때 Windows SmartScreen 경고가 나올 수 있습니다. 직접 빌드한 파일이라면 [추가 정보] → [실행] 을 누르면 됩니다.

## 직접 빌드

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

.NET Framework 4 에 들어 있는 `csc.exe` 로 빌드하므로 Visual Studio 가 없어도 됩니다.
아이콘은 `scripts\make-icon.ps1` 로 다시 그릴 수 있습니다.

## 지우기

1. Clareme 종료
2. 저장소 폴더 삭제
3. `%APPDATA%\Clareme` 삭제
4. 가상기기 삭제: `%USERPROFILE%\.android\avd\Clareme.avd`, `Clareme.ini`
5. Android SDK 도 지우려면 `%LOCALAPPDATA%\Android\Sdk` 삭제 (다른 안드로이드 도구가 쓰고 있지 않은지 확인)

## 라이선스

Clareme 코드는 [MIT 라이선스](LICENSE)입니다. 사용하는 외부 구성 요소는 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 를 보세요.
