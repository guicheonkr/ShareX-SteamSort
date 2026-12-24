[English](README.md) | [한국어](README.ko.md)

# ShareX-SteamSort

[![Fairy](https://img.shields.io/badge/Fairy-%ED%9B%84%EC%9B%90-FF6B9D?style=flat-square)](https://fairy.hada.io/@steamsort)

**Steam 오버레이 없이 ShareX로 스크린샷 캡처 후 Steam 라이브러리에 실시간 저장합니다!**

ShareX(`ShareX-Classic` / `ShareX-HDR`)에서 쓰던 단축키, 이미지 포맷, 편집 기능은 그대로 유지하면서 게임 스크린샷만 Steam 스크린샷 관리자에 깔끔하게 모아줍니다:

- **Steam 오버레이 불필요** — Steam 게임 내 오버레이를 끈 상태에서도 **Steam 재시작 없이 라이브러리에 즉시 반영**됩니다. (Steam이 꺼져 있어도 안전하게 폴더 저장으로 자동 전환됩니다.)
- **게임 화면만 똑똑하게 분리** — Steam 게임 중 찍은 스크린샷만 Steam으로 보내고, 그 외 모든 캡처는 기존 ShareX 폴더에 그대로 남깁니다.
- **`ShareX-HDR`로 선명한 HDR 캡처** — [`ShareX-HDR`](https://github.com/GotoFinal/ShareX-HDR)과 함께 쓰면 HDR 게임 캡처 시 밝기가 깨지는 문제 없이 톤매핑된 스크린샷을 Steam에 모을 수 있습니다 *(HDR 처리 자체는 `ShareX-HDR`의 성과입니다)*.
- **안전하고 가벼운 동작** — 게임에 DLL을 인젝션하거나 Valve 바이너리를 동봉하지 않으며, 낮은 백그라운드 CPU 우선순위(`BelowNormal`)로 동작합니다.

![ShareX-SteamSort Demo](docs/demo.gif)

---

## 빠른 선택 (3초 가이드)

| 사용 환경 | 추천 다운로드 ([최신 릴리즈](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)) |
| :--- | :--- |
| 이미 `ShareX-Classic` 또는 `ShareX-HDR`을 사용 중인 경우 | **`Setup-ShareX-SteamSort.exe`** (설치형·포터블 ShareX 겸용 1회용 설정 도구) |
| 4K HDR·클립보드·토스트·모던 이미지 편집기 메모리/스레드 누수 수정 + 단일 관리 메인 창 미리보기까지 원하는 경우 | **패치판 `ShareX-HDR` + SteamSort 통합 빌드** (설치본 또는 포터블) |

---

## 주요 기능

- **Steam 오버레이 없이 Steam 라이브러리 연동**
  - Steam 오버레이가 꺼진 상태에서도 설치 경로와 프로세스 트리를 기반으로 게임을 감지해, ShareX의 단축키·이미지 포맷·작업 흐름을 그대로 유지하면서 스크린샷을 Steam 스크린샷 관리자에 저장합니다(Steam 클라우드 업로드에도 바로 활용할 수 있습니다).
  - [`ShareX-HDR`](https://github.com/GotoFinal/ShareX-HDR)과 함께 사용하면 톤매핑된 HDR 캡처도 동일한 방식으로 Steam 라이브러리에 모아 관리할 수 있으며, HDR 게임 캡처 시 밝기가 깨지는 문제까지 해결됩니다. *(참고: HDR 캡처 및 톤매핑·밝기 깨짐 해결은 본 프로젝트가 아닌 `ShareX-HDR` 자체의 성과이며, HDR 환경에서 매우 유용하고 중요한 내용이라 함께 소개합니다.)*
- **게임 캡처와 일반 캡처 분리**
  - 백그라운드에 Steam 게임이 실행 중이더라도 **현재 포그라운드(활성) 창이 실제 게임 프로세스에 속할 때만** 스크린샷을 Steam으로 보냅니다.
  - 바탕화면, 웹 브라우저, 메신저, 런처 UI 캡처는 일반 ShareX 출력 폴더에 그대로 남습니다.
- **다중 런처 및 다중 게임 엣지 케이스 대응**
  - Steam 네이티브 게임, **EA App(`EALink` 브릿지 AppID 처리)**, **Ubisoft Connect**, 실행 중인 여러 게임 간 전환, `steamapps\common` 외부에 설치된 게임을 다루는 4단계 감지 파이프라인을 사용합니다. *(Steam의 모든 엣지 케이스가 테스트된 것은 아닙니다—새로운 케이스를 발견하면 제보해 주세요!)*
- **양쪽 사본 유지 또는 단일 관리 중 선택**
  - **1. 원본 보존 (양쪽 사본 유지)**: ShareX 폴더에 원본 파일을 유지하면서 Steam에 스크린샷을 등록합니다.
  - **2. 단일 관리 (ShareX 원본 삭제)**: 임시 ShareX 파일을 삭제해 Steam 스크린샷 폴더에만 사본 1부를 남깁니다.
  - 단일 관리 모드에서는 Steam JPEG와 200px 썸네일이 모두 생성된 것을 확인한 뒤에만 ShareX 원본을 삭제합니다. (실패 시 오류 로그만 남기고 ShareX 원본은 보존합니다.)
- **동봉된 Valve 바이너리 없음 & 낮은 백그라운드 부하**
  - `steam_api64.dll`을 **동봉하거나 재배포하지 않습니다**. 대신 설치 시 또는 첫 캡처 시 내 PC의 Steam 라이브러리에서 Valve 서명이 확인된 정품 `steam_api64.dll`을 자동으로 찾아 로컬에 캐시하며, 게임과의 경합을 피하기 위해 `BelowNormal` 프로세스 우선순위로 백그라운드 변환/등록을 실행합니다.
- **기존 ShareX 설정 보존**
  - 동작 연결에 필요한 최소 필드만 병합하기 전에 `ApplicationConfig.json`을 백업하며, 기존 이미지 포맷(PNG/JPG), 파일명 규칙, 단축키는 그대로 유지합니다.
- **패치판 `ShareX-HDR + SteamSort` 통합 빌드**
  - 반복적인 4K HDR 캡처 시 발생하는 D3D11/WinRT 스레드 및 LOH 메모리 누수 수정, 클립보드 GDI `HBITMAP`·토스트/작업 이미지 메모리 누수 수정, 모던 이미지 편집기(`ShareX.ImageEditor`) 종료 시 비트맵·타이머·이벤트 메모리 누수 수정, 지연 썸네일 패널 생성, 단일 관리 모드 및 파일 이름·위치를 변경하는 기타 외부 동작(External Actions)을 위한 출력 경로 추적(`SHAREX_OUTPUT_PATH=`), 그리고 `%ShareXAppDir%` 포터블 지원을 포함합니다. *(`ShareX-HDR` 및 `ShareX-Classic` 업스트림에도 제출됨.)*

---

## 설치 방법

### 1. 기존 ShareX 설치 환경용 설정 도구 ([최신 릴리즈](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
이미 `ShareX-Classic`이나 `ShareX-HDR`을 사용 중이라면 **`Setup-ShareX-SteamSort.exe`** 1개만 있으면 됩니다(설치형과 포터블 ShareX 모두 지원).
*(1회용 설정 유틸리티입니다: Windows 레지스트리나 시작 메뉴에 등록되지 않으며, `Scripts\` 복사와 `ApplicationConfig.json` 업데이트만 수행합니다. Windows 10/11에 기본 포함된 .NET Framework 4.8로 동작하므로 별도 런타임 설치가 필요 없습니다.)*
1. [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)에서 `Setup-ShareX-SteamSort.exe`를 다운로드합니다.
2. **ShareX 폴더(`ShareX.exe`가 있는 위치)**로 파일을 옮깁니다:
   - 설치형: 보통 `C:\Program Files\ShareX`
   - 포터블: 압축을 푼 ShareX 폴더
3. `Setup-ShareX-SteamSort.exe`를 더블클릭해 실행합니다.
   - ShareX가 현재 실행 중이면 먼저 ShareX를 종료하라는 안내가 표시됩니다.
   - `Program Files` 폴더인 경우 `Scripts\` 생성을 위해 UAC 권한 창이 1회 표시될 수 있습니다. (포터블 폴더는 관리자 권한 상승 없이 바로 실행됩니다.)
4. `[1]`(원본 보존 — 양쪽 사본 유지) 또는 `[2]`(단일 관리 — Steam 폴더만)를 선택합니다. *(도구를 다시 실행하면 언제든 `1 ↔ 2`를 전환할 수 있습니다.)*
5. 완료 후 `Setup-ShareX-SteamSort.exe`는 삭제해도 되며, `Scripts\` 폴더(`SteamSort.ps1`, `SteamShotWorker.exe`, 그리고 발견된 경우 로컬에 캐시된 `steam_api64.dll`)는 유지하세요.

### 2. 패치판 `ShareX-HDR` + SteamSort 통합 빌드 ([최신 릴리즈](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
4K HDR·클립보드·토스트·모던 이미지 편집기 메모리/스레드 누수 수정, 출력 경로 추적(`SHAREX_OUTPUT_PATH=`), `%ShareXAppDir%` 포터블 변수 지원을 포함합니다.
- **2-1. 설치본**: `ShareX-HDR-<버전>-Patched-SteamSort-<리비전>-setup-x64.exe`
  - 기본 설치 경로: `C:\Program Files\ShareX`
  - 설치 중 `1. Keep original screenshot in ShareX folder as well (-KeepOriginal)`(원본 보존) 또는 `2. Single copy in Steam folder only (delete ShareX original)`(단일 관리) 선택
- **2-2. 포터블**: `ShareX-HDR-<버전>-Patched-SteamSort-<리비전>-portable-x64.zip`
  - 압축을 풀고 `ShareX.exe` 실행 (기본값: `1. 원본 보존 (-KeepOriginal)`; `%ShareXAppDir%`를 사용하므로 폴더를 옮겨도 계속 동작함)

---

<details>
<summary><strong>왜 만들었나요? (제작 배경)</strong></summary>

1. **Steam 기본 스크린샷은 Steam 오버레이가 필요함**
   - Steam의 기본 스크린샷 단축키(`F12`)는 **Steam 인게임 오버레이**가 켜져 있어야만 동작합니다.
   - `ShareX-SteamSort`는 오버레이를 끈 상태에서 게임 스크린샷을 Steam 라이브러리에 저장하는 대안으로 제작되었습니다.
   - 또한 ShareX(`ShareX-Classic` / `ShareX-HDR`)의 캡처 및 편집 기능을 사용하면서도 게임 스크린샷을 Steam의 게임별 스크린샷 관리자 안에 정리해 둘 수 있습니다.
2. **게임 스크린샷과 일반 캡처 분리**
   - ShareX만 사용하면 인게임 스크린샷과 일반 바탕화면 캡처(브라우저, 메신저, 문서)가 모두 같은 날짜 기준 폴더(`Screenshots\yyyy-MM`)로 들어갑니다.
   - 이 도구는 Steam 규칙(`yyyyMMddHHmmss_1.jpg` + `thumbnails\`)에 맞게 캡처를 분류·변환·서식화하는 과정을 자동화합니다.
3. **단순 분류 스크립트의 엣지 케이스**
   - Steam의 `RunningAppID` 레지스트리 값에만 의존하면 Alt+Tab 브라우저 캡처가 게임 폴더로 잘못 분류되거나, **EA App(`EALink`)** 및 **Ubisoft Connect** 같은 외부 런처로 실행한 게임과 동시에 여러 게임이 실행 중인 경우를 잘못 분류하거나 놓칠 수 있습니다.
4. **ShareX 메인 창 미리보기 보존 (*패치판 ShareX-HDR 통합 빌드*)**
   - *이는 `SteamSort` 스크립트 자체가 아니라 패치판 `ShareX-HDR` 통합 빌드에 적용되는 사항입니다.*
   - 외부 스크립트가 원본 스크린샷 파일을 이동하면 패치되지 않은 ShareX는 메인 창의 최근 캡처 미리보기에서 이동된 파일을 찾지 못합니다. 패치판 통합 빌드는 출력 경로 추적(`SHAREX_OUTPUT_PATH=`)을 사용해 파일을 이동한 뒤에도 미리보기가 계속 동작합니다.

</details>

<details>
<summary><strong>어떻게 동작하나요? (4단계 감지 및 실시간 API 파이프라인)</strong></summary>

1. **ShareX 캡처**: ShareX가 캡처한 이미지를 저장하면 `BelowNormal` CPU 우선순위로 외부 동작(`SteamSort.ps1`)을 실행합니다. *(`이미지를 파일로 저장하기`가 꺼져 있으면 실행되지 않습니다.)*
2. **포그라운드 창 및 게임 판별 (4단계)**:
   - 포그라운드 창이 비-게임 또는 런처 프로세스(`steam.exe`, `eadesktop.exe`, `ubisoftconnect.exe`, `epicgameslauncher.exe`, `explorer.exe`, `sharex.exe` 등)인 경우 즉시 종료합니다(파일은 ShareX 폴더에 유지됨).
   - 실행 중인 Steam 앱 후보와 순서대로 대조합니다: **① 포그라운드 EXE 설치 경로 → ② 부모 프로세스 트리 → ③ `GameOverlayUI` / `steam2ea://` 명령줄 인자 → ④ 로드된 Steam 오버레이 DLL(`gameoverlayrenderer*.dll`)** *(4단계는 `-SkipOverlayDllScan` 또는 `$EnableTier4OverlayScan = $false`로 비활성화할 수 있습니다)*.
3. **Steam 실시간 등록 및 폴더 폴백**:
   - 빠른 연사 중 파일명 충돌을 막기 위해 네임드 뮤텍스를 사용합니다. JPG/JPEG 캡처는 재인코딩 없이 전달되며, PNG 및 기타 포맷은 JPEG(품질 95)로 변환됩니다. (ShareX 내 원본 파일은 제자리에서 수정되지 않습니다.)
   - **로컬 Valve DLL 탐색**: `steam_api64.dll`을 동봉하는 대신, `SetupTool`(설치 시) 또는 `SteamSort`(첫 캡처 시)가 로컬 Steam 라이브러리에 이미 설치된 Valve 서명 64비트 호환 `steam_api64.dll`을 찾아 `Scripts\`(또는 `Scripts\`가 읽기 전용이면 `<ShareX 개인 폴더>\SteamSort\steam_api64.dll`) 아래에 사본을 캐시합니다.
   - **1순위 (실시간 등록)**: `Scripts\SteamShotWorker.exe`가 로컬 `steam_api64.dll`을 동적 로드하고 `ISteamScreenshots::AddScreenshotToLibrary`를 호출해, Steam이 `userdata\<AccountID>\760\remote\<AppID>\screenshots\`에 JPEG와 200px 썸네일을 기록하고 `screenshots.vdf`를 즉시 갱신하도록 합니다.
   - **2순위 (폴백 — 폴더 배치)**: Steam이 꺼져 있거나, 비-Steam 바로가기이거나, 권한 수준이 다르거나, PC에 호환 `steam_api64.dll`이 없거나, `-FolderOnly`가 켜져 있는 경우 `yyyyMMddHHmmss_1.jpg`(`_2`, `_3`...) 형식과 `thumbnails\`의 200px 썸네일로 파일이 직접 기록됩니다. *(폴백 스크린샷은 Steam을 재시작한 후 나타납니다.)*
4. **원본 정리 및 ShareX 미리보기 추적**:
   - 단일 관리 모드에서는 Steam JPEG와 썸네일이 모두 존재하는지 확인한 뒤에만 ShareX 원본을 삭제합니다.
   - 패치판 `ShareX-HDR` 빌드에서는 `SHAREX_OUTPUT_PATH=`가 Steam 스크린샷 폴더 내 새 경로를 보고하여, 단일 관리 모드에서도 **ShareX 메인 창 미리보기와 파일 목록**이 온전히 유지됩니다.
   - 패치되지 않은 `ShareX-Classic` / `ShareX-HDR`에서도 단일 관리 모드는 Steam에 정상적으로 저장되지만, ShareX 메인 창 내부의 최근 항목 미리보기만 이동된 경로로 갱신되지 않습니다.

</details>

<details>
<summary><strong>설정 및 옵션 (원본 보존, 폴더 전용, 4단계 스캔 건너뛰기)</strong></summary>

- **원본 보존 / 단일 관리 전환 (`-KeepOriginal`)**:
  - **변경 방법 (아래 두 가지 방법 중 하나 선택)**
    - **설정 도구 사용**: ShareX 폴더에서 `Setup-ShareX-SteamSort.exe`를 다시 실행하고 `[1]`(원본 보존) 또는 `[2]`(단일 관리)를 선택합니다.
    - **ShareX UI에서 직접 변경**: **`작업 설정 > 동작 > SteamSort 선택 > 편집 > 인자`**로 이동해 `-KeepOriginal`을 추가하거나 제거합니다.
      - 스크립트 경로는 `"<ShareX 폴더>\Scripts\SteamSort.ps1"` 형식을 사용하며 ShareX 설치 위치에 따라 달라집니다(또는 통합 빌드의 `"%ShareXAppDir%\Scripts\SteamSort.ps1"`, `SetupTool`이 자동으로 유지/감지함).
      - **기존 스크립트 경로는 그대로 유지한 채 `-KeepOriginal`만 추가하거나 제거하세요:**
      - **1. `-KeepOriginal` 있음 → 원본 보존 (양쪽 사본 유지)** (스크립트 경로 뒤, `"$input"` 앞에 위치):
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX 폴더>\Scripts\SteamSort.ps1" -KeepOriginal "$input"
        ```
      - **2. `-KeepOriginal` 없음 → 단일 관리 (ShareX 원본 삭제)**:
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX 폴더>\Scripts\SteamSort.ps1" "$input"
        ```
  - **저장 위치**: `ApplicationConfig.json` 내 `DefaultTaskSettings > ExternalPrograms > SteamSort > Args` (설치형: `Documents\ShareX\ApplicationConfig.json`, 포터블: `<ShareX 폴더>\ShareX\ApplicationConfig.json`).
- **Steam 포맷 및 화질** ([SteamSort.ps1](SteamSort.ps1) 상단에서 설정 가능):
  - `yyyyMMddHHmmss_1.jpg` (1초 내 연사 시 `_2`, `_3`), JPG 입력 무손실 복사, PNG/BMP/TIFF용 JPEG 품질 95 변환, 200px 썸네일(`thumbnails\`, 품질 90).
- **폴더 전용 모드 (`-FolderOnly`)**:
  - Steam이 실행 중일 때는 기본적으로 Steamworks API 실시간 등록을 시도합니다. API를 호출하지 않고 폴더 직접 배치만 강제하려면 `인자`에 `-FolderOnly`를 추가하거나 [SteamSort.ps1](SteamSort.ps1)에서 `$UseSteamApi = $false`로 설정하세요.
- **4단계 모듈 스캔 비활성화 (`-SkipOverlayDllScan`)**:
  - 안티치트에 민감한 게임에서 `CreateToolhelp32Snapshot` 모듈 열거를 완전히 피하고(1–3단계만 사용) 싶다면 `인자`에 `-SkipOverlayDllScan`을 추가하거나 [SteamSort.ps1](SteamSort.ps1)에서 `$EnableTier4OverlayScan = $false`로 설정하세요.
- **기존 설정 보존**:
  - 이미지 포맷, 파일명 패턴, 단축키는 건드리지 않고 그대로 유지합니다. (`Setup-ShareX-SteamSort.exe`는 `AutoCheckUpdate`도 변경하지 않고 유지하며, 패치판 통합 빌드만 패치된 바이너리가 덮어씌워지지 않도록 `AutoCheckUpdate = false`를 설정합니다.)

</details>

<details>
<summary><strong>소스에서 직접 빌드하기 (외부 의존성 없음)</strong></summary>

Windows 10/11에 기본 포함된 `.NET Framework 4.8` 컴파일러(`csc.exe`)만 있으면 외부 SDK나 NuGet 패키지 없이 [build.ps1](build.ps1)로 `SteamShotWorker.exe`와 단일 실행 파일 `Setup-ShareX-SteamSort.exe`를 빌드할 수 있습니다:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- 출력 바이너리는 `dist\`에 생성됩니다.

</details>

---

## 참고 및 제한사항

- **Steam에 스크린샷이 표시되는 시점**: Steam이 실행 중일 때 소유한 Steam 게임의 경우(Steam 라이브러리나 `Scripts\`에 호환되는 Valve 서명 `steam_api64.dll`이 있을 때) Steamworks API를 통해 **Steam 재시작 없이 즉시** 표시됩니다. 폴더 폴백이 사용된 경우(Steam 미실행, 비-Steam 바로가기, 권한 불일치, 호환되는 로컬 `steam_api64.dll` 없음, 또는 `-FolderOnly`)에는 **Steam을 재시작**해야 스크린샷 관리자에 표시됩니다.
- **권장 캡처 모드 (`전체 화면` / `활성 창 캡처`)**: `영역 캡처`를 사용하거나 저장 전 ShareX 이미지 편집기를 거치면 `SteamSort.ps1`이 실행될 때 포커스가 일시적으로 `ShareX.exe`에 머물러 스크린샷이 일반 ShareX 폴더에 남을 수 있습니다. 안정적인 게임 감지를 위해 전체 화면 또는 활성 창 캡처를 사용하세요.
- **권한 수준 일치 (실시간 등록용)**: Windows IPC는 `steam.exe`와 `ShareX.exe`가 동일한 권한 수준(둘 다 일반 사용자 또는 둘 다 관리자 권한)으로 실행되어야 하며, 그렇지 않으면 `SteamSort`가 자동으로 폴더 모드로 폴백합니다.
- **ShareX 메인 창 미리보기**: 패치되지 않은 `ShareX-Classic` / `ShareX-HDR`에서 `[2] 단일 관리`를 사용해도 Steam에는 정상적으로 저장되지만, ShareX 메인 창에서 이동된 경로를 미리볼 수는 없습니다. 메인 창 미리보기를 유지하려면 `[1] 원본 보존`이나 패치판 통합 빌드를 사용하세요.
- **단축키별 작업 덮어쓰기**: 특정 단축키에서 `기본 작업 설정 사용`이 꺼져(`작업 설정 덮어쓰기`) 있다면, 해당 단축키의 `촬영 뒤 할 일` 아래에서 `동작 실행하기`가 켜져 있는지 확인하세요.
- **오류 및 폴백 로그**: 오류와 API 폴백 사유는 ShareX의 `Logs\steam_sort_error.log`에 기록됩니다.

---

## 보안 및 안티치트 FAQ

- **VAC이나 안티치트 제재(밴)를 유발할 수 있나요?**
  - **어떠한 게임 파일, 메모리, 렌더링 파이프라인도 수정하거나 후킹하지 않습니다.** `ShareX-SteamSort`는 게임에 어떠한 DLL도 인젝션하지 않습니다.
  - 1–3단계는 실행 중인 Steam AppID를 식별하기 위해 포그라운드 창/프로세스 메타데이터(EXE 경로, 프로세스 트리, 명령줄)만 읽습니다. 1–3단계가 일치하지 않을 때만 4단계가 읽기 전용 모듈 이름 확인(`gameoverlayrenderer*.dll`)을 시도하며, 커널 안티치트가 프로세스 검사를 제한하면(`Access Denied`) `SteamSort`는 이를 안전하게 건너뛰고 게임에 간섭 없이 반환합니다.
  - 모듈 열거를 아예 시도하지 않으려면 ShareX 인자에 `-SkipOverlayDllScan`을 전달하거나([SteamSort.ps1](SteamSort.ps1)에서 `$EnableTier4OverlayScan = $false`로 설정) 할 수 있습니다.
  - 실시간 등록은 별도의 도우미 프로세스(`SteamShotWorker.exe`)에서 Valve의 표준 `ISteamScreenshots::AddScreenshotToLibrary` API를 호출합니다.
- **Windows SmartScreen이나 백신이 경고를 표시하는 이유는 무엇인가요?**
  - 릴리즈 바이너리는 **서명되지 않은 오픈소스 빌드**이며, `SetupTool`이 ShareX가 PowerShell(`-ExecutionPolicy Bypass -WindowStyle Hidden`)을 호출하도록 구성합니다. [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)의 **SHA-256 체크섬**으로 파일 무결성을 검증하거나, 이 저장소의 모든 소스 파일을 검토하거나, [build.ps1](build.ps1)로 로컬에서 직접 컴파일할 수 있습니다.

---

<p align="right"><strong>프로젝트 후원: <a href="https://fairy.hada.io/@steamsort">Fairy</a></strong></p>

---

## 라이선스 및 출처

- 이 저장소의 스크립트 및 설정 도구 소스(`SteamSort.ps1`, `SteamShotWorker/`, `SetupTool/`, `build.ps1`)는 [MIT License](LICENSE)로 라이선스됩니다.
- 이 저장소나 릴리즈 에셋에는 **Valve Corporation 바이너리(`steam_api64.dll`)를 동봉하거나 재배포하지 않으며**, 실시간 등록은 Steam 라이브러리에 이미 설치된 로컬 Valve 서명 `steam_api64.dll`을 동적으로 로드합니다(없는 경우 폴더 모드로 깔끔하게 폴백합니다).
- 통합 빌드의 패치판 `ShareX-HDR` 애플리케이션은 **GPL v3**로 라이선스되며, 코드 링크가 아니라 오직 외부 프로세스 실행(ShareX `동작(External Action)`)을 통해서만 `ShareX-SteamSort`(MIT)를 실행합니다. [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR) 기반의 전체 수정 소스 아카이브(`ShareX-HDR-<버전>-Patched-<리비전>-source.zip`)는 통합 바이너리와 함께 [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)에 공개되어 있습니다(개별 ShareX 패치는 [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR) PR [#26](https://github.com/GotoFinal/ShareX-HDR/pull/26)–[#34](https://github.com/GotoFinal/ShareX-HDR/pull/34) 및 [ShareX/ShareX-Classic](https://github.com/ShareX/ShareX-Classic) Issue [#5](https://github.com/ShareX/ShareX-Classic/issues/5)–[#10](https://github.com/ShareX/ShareX-Classic/issues/10)을 통해 업스트림에도 제출됨).
- 관련 프로젝트: [ShareX/ShareX-Classic](https://github.com/ShareX/ShareX-Classic) · [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR)
- 고지 사항: AI의 도움을 받아 구현되었으며, 모든 변경 사항은 로컬에서 검토·빌드·검증되었습니다.
