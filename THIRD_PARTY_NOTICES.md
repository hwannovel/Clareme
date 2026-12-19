# 외부 구성 요소

Clareme 저장소에는 아래 구성 요소의 파일이 들어 있지 않습니다.
`setup.ps1` 이 설치할 때 각 공식 배포처에서 직접 받습니다.

## Android SDK (명령줄 도구, 에뮬레이터, platform-tools, 시스템 이미지)

- 제공: Google LLC
- 받는 곳: https://dl.google.com/android/repository/
- 라이선스: Android Software Development Kit License Agreement 등.
  설치 중 표시되는 라이선스에 사용자가 직접 동의해야 하며, Clareme 는 이 파일들을 다시 배포하지 않습니다.
- Google Play 가 포함된 시스템 이미지는 Google 의 약관을 따릅니다.

Android, Google Play 는 Google LLC 의 상표입니다.

## scrcpy

- 제공: Genymobile 및 기여자
- 받는 곳: https://github.com/Genymobile/scrcpy/releases (setup.ps1 은 v5.1 을 SHA-256 으로 확인)
- 라이선스: Apache License 2.0 — https://github.com/Genymobile/scrcpy/blob/master/LICENSE
- Clareme 는 scrcpy 를 수정하지 않고 실행 파일로 호출만 합니다.
