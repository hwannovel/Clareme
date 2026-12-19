# Third-party components / 외부 구성 요소

This repository does not contain any files from the components below.
`setup.ps1` downloads them from their official sources during setup.

이 저장소에는 아래 구성 요소의 파일이 들어 있지 않습니다. `setup.ps1` 이 설치할 때 각 공식 배포처에서 직접 받습니다.

## Android SDK (command-line tools, emulator, platform-tools, system image)

- Provider: Google LLC
- Source: https://dl.google.com/android/repository/
- License: Android Software Development Kit License Agreement and related terms.
  The user must accept the license shown during setup. Clareme does not redistribute these files.
- System images that include Google Play are subject to Google's terms.

Android and Google Play are trademarks of Google LLC.

## scrcpy

- Provider: Genymobile and contributors
- Source: https://github.com/Genymobile/scrcpy/releases (setup.ps1 verifies v5.1 by SHA-256)
- License: Apache License 2.0 — https://github.com/Genymobile/scrcpy/blob/master/LICENSE
- Clareme does not modify scrcpy; it only launches the executable.
