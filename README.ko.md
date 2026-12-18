[English](README.md) | [한국어](README.ko.md)

# ShareX-SteamSort

**Steam 오버레이 없이 Steam 스크린샷을 찍어 라이브러리에 자동 등록**하는 ShareX(`ShareX-Classic` / `ShareX-HDR`) 연동 도구입니다.

ShareX로 게임 화면을 캡처하면, 현재 활성 창이 Steam 게임인지 판별해 Steamworks API(`ISteamScreenshots::AddScreenshotToLibrary`)로 Steam 라이브러리에 **즉시 등록**합니다. Steam을 재시작하지 않아도 Steam 스크린샷 관리자에서 바로 확인할 수 있으며, API 등록이 불가능한 환경(Steam 미실행·비-Steam 게임·권한 불일치·호환 로컬 `steam_api64.dll` 미존재 등)에서는 Steam 표준 스크린샷 폴더(`userdata\<AccountID>\760\remote\<AppID>\screenshots`)에 JPG 본문과 200px 썸네일을 직접 배치하는 방식으로 자동 폴백합니다.

![ShareX-SteamSort Demo](docs/demo.gif)

---

## 3초 설치 선택 가이드

| 현재 사용 환경 | 추천 다운로드 ([최신 릴리즈](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)) |
| :--- | :--- |
| 기존 `ShareX-Classic` 또는 `ShareX-HDR` 사용 중 | **`Setup-ShareX-SteamSort.exe`** (설치판·포터블 겸용 1회용 설정 도구) |
| 4K HDR 메모리·스레드 누수 수정 + 단일 관리 미리보기 유지까지 원할 때 | **패치판 `ShareX-HDR` + SteamSort 통합본** (설치본 / 포터블) |

---

## 어떤 도움을 주나요?

- **Steam 오버레이 없이 Steam 라이브러리 연동**
  - Steam 오버레이를 켜지 않은 상태에서도(Steam 설치 경로 기반 게임 판별) ShareX의 단축키·캡처 포맷·편집 기능을 그대로 쓰면서, 결과물을 Steam 스크린샷 관리자에 자동 저장합니다. (클라우드 업로드에도 활용할 수 있습니다.)
  - `ShareX-HDR`과 함께 사용하면 HDR 환경에서의 톤매핑 캡처 결과물도 동일한 방식으로 Steam 라이브러리에 모아 관리할 수 있습니다.
- **게임 화면과 일반 화면 분리**
  - Steam 게임이 백그라운드에 켜져 있더라도 **현재 포그라운드(활성) 창이 실제 게임 프로세스일 때만** Steam 폴더로 보냅니다.
  - 바탕화면, 웹 브라우저, 메신저 등 Steam 게임 외의 창을 캡처했을 때는 일반 ShareX 저장 경로 폴더에 그대로 남깁니다.
- **복잡한 런처·다중 게임 환경에서의 변수 대응**
  - Steam 네이티브 게임뿐 아니라 **EA App(`EALink` 브릿지 AppID 대응)**, **Ubisoft Connect** 등 외부 런처를 거치는 게임, 여러 게임을 동시에 실행하며 전환하는 상황, `steamapps\common` 외부에 설치된 게임까지 4단계 판별 로직으로 실제 게임의 `AppID`를 추적합니다. *(Steam 내 모든 변수 케이스를 확인한 것은 아니므로, 새롭게 확인되는 변수가 있다면 제보해주세요!)*
- **원본 보존 혹은 단일 관리 선택**
  - **1. 원본 보존(둘 다 보관)**: Steam 스크린샷 폴더에 저장하면서 ShareX 기존 저장 경로의 원본 파일도 함께 유지합니다.
  - **2. 단일 관리(원본 정리)**: ShareX 폴더의 임시 원본을 삭제하여 Steam 스크린샷 폴더에만 1부를 남깁니다.
  - 단일 관리(원본 정리)를 선택한 경우, Steam 본문 JPG와 200px 썸네일이 모두 정상 생성된 것을 확인한 뒤에 ShareX 캡처 원본을 정리합니다. (실패 시에는 오류 로그만 남기고 ShareX 원본을 삭제하지 않습니다.)
- **Valve DLL 비동봉 & 낮은 백그라운드 점유율**
  - `steam_api64.dll`을 배포 파일에 **동봉/재배포하지 않고**, 설치 또는 첫 캡처 시 내 PC의 Steam 라이브러리에서 정품 Valve 서명된 `steam_api64.dll`을 자동 탐색·복제해 사용합니다. 또한 변환·등록 작업을 `BelowNormal` 우선순위로 실행해 게임 프레임에 미치는 영향을 최소화합니다.
- **기존 ShareX 설정 유지**
  - 설치 시 기존 `ApplicationConfig.json`을 백업한 뒤 동작 연결에 필요한 최소 항목만 갱신하며, 기존 저장 포맷(PNG/JPG), 파일명 규칙, 단축키 설정은 변경하지 않습니다.
- **패치판 통합본 지원 (`ShareX-HDR + SteamSort`)**
  - 패치판 `ShareX-HDR` 통합본에는 4K HDR 연속 캡처 시 D3D11/WinRT 스레드 및 메모리 누적 수정과 함께, 이동 모드 및 그 외 `'동작'` 기능을 통한 파일명 변경 및 파일 위치 변경 후에도 출력 경로 추적(`SHAREX_OUTPUT_PATH=`)이 적용됩니다. *(해당 내용은 `ShareX-HDR`, `ShareX-Classic`에도 제보하였습니다.)*

---

## 적용 방법

### 1. 기존 ShareX용 설정 도구 ([최신 Releases 다운로드](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
이미 `ShareX-Classic`이나 `ShareX-HDR`을 사용 중이라면 **`Setup-ShareX-SteamSort.exe`** 파일 1개로 설치판·포터블판 모두 설정할 수 있습니다.
*(이 도구는 레지스트리나 시작 메뉴에 등록되지 않으며, `Scripts\` 폴더 배치와 `ApplicationConfig.json` 갱신만 수행하는 1회용 설정 도구입니다. Windows 10/11 기본 내장 .NET Framework 4.8로 동작하므로 별도 런타임 설치가 필요 없습니다.)*
1. [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)에서 `Setup-ShareX-SteamSort.exe`를 다운로드합니다.
2. **ShareX가 설치된 폴더(`ShareX.exe`가 있는 폴더)**로 파일을 옮깁니다.
   - 일반 설치판: 보통 `C:\Program Files\ShareX`
   - 포터블판: 압축을 푼 ShareX 폴더
3. `Setup-ShareX-SteamSort.exe`를 더블클릭해 실행합니다.
   - ShareX가 실행 중이면 설정 충돌 방지를 위해 먼저 종료해 달라는 안내가 표시됩니다.
   - `Program Files` 폴더인 경우 `Scripts` 폴더 생성을 위해 관리자 권한 허용 창이 1회 표시될 수 있습니다. (포터블 폴더에서는 관리자 권한 요청 없이 바로 실행됩니다.)
4. `[1]`(원본 보존 — 둘 다 보관) 또는 `[2]`(단일 관리 — 스팀 폴더로 이동)를 선택합니다. (설정 도구를 다시 실행해 언제든 `1 ↔ 2` 방식을 바꿀 수 있습니다.)
5. 완료 후 `Setup-ShareX-SteamSort.exe`는 지워도 되며, 새로 생성된 `Scripts\` 폴더(`SteamSort.ps1`, `SteamShotWorker.exe`, 자동 탐지 시 복제된 `steam_api64.dll`)는 유지하세요.

### 2. 패치판 `ShareX-HDR` + SteamSort 통합본 ([최신 Releases 다운로드](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest))
HDR 메모리/스레드 누수 수정, 출력 경로 추적(`SHAREX_OUTPUT_PATH=`), `%ShareXAppDir%` 포터블 변수 패치가 포함된 통합 배포본입니다.
- **2-1. 설치본**: `ShareX-HDR-<버전>-Patched-SteamSort-setup-x64.exe`
  - 기본 설치 경로: `C:\Program Files\ShareX`
  - 설치 중 `1. Keep original screenshot in ShareX folder as well (-KeepOriginal)`(원본 보존) / `2. Single copy in Steam folder only (delete ShareX original)`(단일 관리) 선택
- **2-2. 포터블**: `ShareX-HDR-<버전>-Patched-SteamSort-portable-x64.zip`
  - 압축을 풀고 `ShareX.exe` 실행 (기본값: `1. 원본 보존 (-KeepOriginal)`, 폴더를 이동해도 `%ShareXAppDir%`로 경로 자동 유지)

---

<details>
<summary><strong>왜 만들었나요? (배경)</strong></summary>

1. **Steam 기본 스크린샷의 오버레이 강제**
   - Steam 기본 스크린샷(`F12`)은 **Steam 게임 내 오버레이(Steam Overlay)가 켜져 있어야만** 동작합니다.
   - 오버레이 없이 게임 스크린샷을 찍어 Steam 라이브러리에 남기기 위한 대안으로 제작하였습니다.
   - 또한 ShareX(`ShareX-Classic` / `ShareX-HDR`)의 캡처 및 편집 기능을 사용하면서, 결과물을 Steam 게임별 스크린샷 관리자에도 함께 남기고자 할 때 활용할 수 있습니다.
2. **게임 스크린샷과 일반 캡처의 분리 필요성**
   - ShareX만 사용하면 게임 중에 찍은 스크린샷과 웹페이지·메신저·문서 등 일반 캡처가 모두 날짜 폴더(`Screenshots\yyyy-MM`)에 함께 저장됩니다.
   - Steam 표준 폴더 규칙(`yyyyMMddHHmmss_1.jpg` + `thumbnails\`)에 맞춰 수동으로 분류·변환해야 하는 과정을 자동화하기 위해 만들었습니다.
3. **분류 스크립트 변수**
   - Steam 레지스트리(`RunningAppID`)만 보고 파일을 옮기면 **게임을 켜둔 채 Alt+Tab으로 찍은 브라우저 화면까지 게임 폴더로 들어가거나**, **EA App(`EALink`)·Ubisoft Connect 같은 외부 런처 경유 게임 / 다중 게임 동시 실행 환경 등에서** 잘못된 `AppID`로 분류되거나 누락될 수 있습니다.
4. **ShareX 내 최근 목록 미리보기 유지 (*패치판 ShareX-HDR 통합본 해당*)**
   - *이 항목은 SteamSort 스크립트가 아닌 패치판 ShareX-HDR 통합본에 적용된 개선 사항입니다.*
   - 외부 스크립트가 원본 파일을 이동할 경우, 순정 ShareX에서는 ShareX 메인 창(최근 캡처 목록)의 미리보기에서 이동된 파일 경로를 찾지 못하는 문제가 발생할 수 있습니다. 패치판 통합본에서는 출력 경로 추적(`SHAREX_OUTPUT_PATH=`)을 통해 이동 후에도 미리보기를 유지할 수 있습니다.

</details>

<details>
<summary><strong>어떻게 동작하나요? (4단계 판별 및 실시간 등록 구조)</strong></summary>

1. **ShareX 캡처 완료**: 사용자가 ShareX로 화면을 캡처해 파일이 저장되면 외부 동작(`SteamSort.ps1`)이 `BelowNormal` 우선순위로 실행됩니다. (`'이미지를 파일로 저장하기'`가 OFF된 경우 실행되지 않습니다.)
2. **활성 창 및 게임 판별 (4단계)**:
   - 포그라운드 창이 Steam 게임이 아닌 경우(`steam.exe`, `eadesktop.exe`, `ubisoftconnect.exe`, `epicgameslauncher.exe`, `explorer.exe`, `sharex.exe` 등) 즉시 종료해 기존 ShareX 경로를 유지합니다.
   - 실행 중인 Steam 후보 앱과 비교해 **① 포그라운드 EXE 설치 경로 → ② 부모 프로세스 트리 → ③ `GameOverlayUI` / `steam2ea://` 실행 인자 → ④ Steam 오버레이 DLL(`gameoverlayrenderer*.dll`) 로드 여부** 순으로 실제 `AppID`를 확정합니다. *(4단계는 `-SkipOverlayDllScan` 또는 `$EnableTier4OverlayScan = $false`로 끌 수 있습니다.)*
3. **Steam 실시간 등록 및 폴백 배치**:
   - 네임드 뮤텍스로 연사 시 충돌을 막고, ShareX 이미지 포맷이 JPG/JPEG인 경우 재압축 없이 그대로 사용하며 PNG 등 비-JPG 파일은 JPEG 품질 95로 변환합니다. (ShareX 경로의 원본은 수정되지 않고 보존됩니다.)
   - **로컬 Valve DLL 자동 탐색**: `steam_api64.dll`을 배포판에 동봉하지 않고, 설치 시(`SetupTool`) 또는 첫 캡처 시 내 PC의 Steam 라이브러리에서 Valve 서명이 확인된 64비트 호환 `steam_api64.dll`을 찾아 `Scripts\`(쓰기 권한이 없으면 `Documents\ShareX\SteamSort\`)에 로컬 복제해 사용합니다.
   - **1순위 (실시간 등록)**: `Scripts\SteamShotWorker.exe`가 로컬 `steam_api64.dll`을 동적 로드해 Steamworks API(`AddScreenshotToLibrary`)로 실행 중인 Steam에 즉시 등록합니다. Steam이 `userdata\<AccountID>\760\remote\<AppID>\screenshots\`에 본문과 200px 썸네일을 생성하고 `screenshots.vdf`에 바로 반영합니다.
   - **2순위 (자동 폴백)**: Steam이 꺼져 있거나 비-Steam 게임, 권한 불일치, PC 내 호환 `steam_api64.dll` 미보유, 또는 `-FolderOnly` 옵션을 사용한 경우에는 `yyyyMMddHHmmss_1.jpg`(`_2`, `_3`...) 규칙에 따라 Steam 표준 폴더와 `thumbnails\`에 직접 배치합니다. (폴백 배치된 스크린샷은 Steam 재시작 시 반영됩니다.)
4. **원본 정리 및 ShareX 미리보기 처리**:
   - 원본을 정리(이동)하도록 설정한 경우에도, Steam 본문과 200px 썸네일 생성이 모두 완료된 것을 확인한 뒤에 ShareX 경로의 원본 파일 삭제가 진행됩니다.
   - 패치판 `ShareX-HDR`에서는 원본을 정리하도록 설정하여도 `SHAREX_OUTPUT_PATH=`를 통해 Steam 표준 스크린샷 폴더의 새 경로를 추적하므로, **ShareX 메인 창(최근 캡처 목록 및 미리보기 화면)**에서 미리보기가 정상 유지됩니다.
   - 패치판이 아닌 순정 `ShareX-Classic` / 순정 `ShareX-HDR`에서 원본을 정리하도록 설정한 경우에는, 이동된 새 경로가 ShareX에 전달되지 않아 **ShareX 메인 창 내 미리보기만 표시되지 않을 뿐**, Steam 폴더 저장 및 썸네일 생성 등 실제 동작 수행에는 문제가 없습니다.

</details>

<details>
<summary><strong>주요 설정 및 동작 옵션 (원본 보존, 폴더 전용, 4단계 스캔 끄기)</strong></summary>

- **원본 보존 / 단일 관리 전환 (`-KeepOriginal` 옵션)**:
  - **변경 방법 (택 1 — 아래 두 방법 중 하나만 수행하면 됩니다)**
    - **설정 도구로 변경**: ShareX 폴더에 있는 `Setup-ShareX-SteamSort.exe`를 다시 실행해 `[1]`(원본 보존) 또는 `[2]`(단일 관리)를 선택합니다.
    - **ShareX UI에서 직접 변경**: **`작업 설정 > 동작 > SteamSort 선택 > 편집 > 인자`**에서 `-KeepOriginal`을 추가하거나 제거합니다.
      - 인자의 스크립트 경로는 `"<ShareX 폴더>\Scripts\SteamSort.ps1"` 형식이며, PC의 설치 위치(예: `C:\Program Files\ShareX`, 사용자 지정 경로, 포터블 폴더)나 통합본(`"%ShareXAppDir%\Scripts\SteamSort.ps1"`, `SetupTool`이 `ShareX.dll`을 통해 자동 유지/감지)에 따라 다를 수 있습니다.
      - 따라서 **기존에 입력되어 있는 경로는 유지하고 `-KeepOriginal` 위치만 넣거나 빼세요.**
      - **1. `-KeepOriginal` 있음 → 원본 보존 (둘 다 보관)** (Steam 폴더 + ShareX 경로 원본 둘 다 보관, 스크립트 경로 뒤·`"$input"` 앞에 위치):
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX 폴더>\Scripts\SteamSort.ps1" -KeepOriginal "$input"
        ```
      - **2. `-KeepOriginal` 없음 → 단일 관리 (원본 정리)** (Steam 폴더 저장 후 ShareX 경로 원본 삭제):
        ```text
        -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "<ShareX 폴더>\Scripts\SteamSort.ps1" "$input"
        ```
  - **적용 위치**: `ApplicationConfig.json` (일반 설치판: `Documents\ShareX\ApplicationConfig.json`, 포터블판: `<ShareX폴더>\ShareX\ApplicationConfig.json`) 내 `DefaultTaskSettings > ExternalPrograms > SteamSort` 항목의 `Args`에 저장됩니다.
- **Steam 표준 규격 & 화질** ([SteamSort.ps1](SteamSort.ps1) 상단 사용자 설정 구역에서 조정 가능):
  - `yyyyMMddHHmmss_1.jpg` 형식(1초 내 연사 시 `_2`, `_3` 증가), JPG 원본 재압축 없는 직복사, 비-JPG(PNG/BMP/TIFF 등) JPEG 품질 95 변환 및 200px 썸네일(`thumbnails\`, 품질 90) 생성.
- **폴더 직접 배치 전용 모드 (`-FolderOnly` 옵션)**:
  - 기본적으로 Steam 실행 중에는 Steamworks API로 실시간 등록을 시도합니다. 만약 API 호출 없이 기존 폴더 직접 배치 방식만 사용하고 싶다면, ShareX UI(`작업 설정 > 동작 > SteamSort 선택 > 편집 > 인자`)에 `-FolderOnly`를 추가하거나 [SteamSort.ps1](SteamSort.ps1) 상단의 `$UseSteamApi = $false`로 변경할 수 있습니다.
- **4단계 오버레이 DLL 스캔 비활성화 (`-SkipOverlayDllScan` 옵션)**:
  - 안티치트 민감 게임에서 모듈 목록 조회(`CreateToolhelp32Snapshot`) 시도 자체를 완전히 끄고 1~3단계 판별만 사용하고 싶다면, ShareX 인자에 `-SkipOverlayDllScan`을 추가하거나 [SteamSort.ps1](SteamSort.ps1) 상단의 `$EnableTier4OverlayScan = $false`로 설정할 수 있습니다.
- **기존 ShareX 설정 유지**:
  - 기존 사용자의 포맷(PNG/JPG), 파일명 규칙, 단축키 설정은 변경하지 않습니다. (기존 ShareX용 설정 도구는 `AutoCheckUpdate`도 그대로 유지하며, 패치판 통합본만 패치 덮어쓰기 방지를 위해 `AutoCheckUpdate = false`가 적용됩니다.)

</details>

<details>
<summary><strong>소스에서 직접 빌드하기 (외부 의존성 없음)</strong></summary>

Windows 10/11 기본 내장 `.NET Framework 4.8` 컴파일러(`csc.exe`)만 있으면 별도 SDK나 NuGet 패키지 없이 [build.ps1](build.ps1)로 `SteamShotWorker.exe`와 단일 실행 파일 `Setup-ShareX-SteamSort.exe`를 직접 빌드할 수 있습니다:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- 빌드 결과물은 `dist\` 폴더에 생성됩니다.

</details>

---

## 참고 및 제한사항

- **Steam 라이브러리 반영 시점**: Steam이 실행 중이고 소유한 정식 Steam 게임이며 PC 내 호환되는 정품 `steam_api64.dll`이 있는 경우, Steamworks API를 통해 **Steam 재시작 없이 즉시 반영**됩니다. Steam이 꺼져 있거나 비-Steam 게임·권한 불일치·PC 내 호환 DLL 미보유·`-FolderOnly` 사용 등으로 폴더 폴백이 동작한 경우에는 **Steam을 재시작하면** 스크린샷 관리자에 자동 등록됩니다.
- **권장 캡처 방식 (`전체 화면` / `활성 창 캡처`)**: `영역 캡처(Capture region)`나 저장 전 ShareX 이미지 편집기를 경유하는 경우, `SteamSort.ps1`이 실행되는 순간 포그라운드 창이 일시적으로 `ShareX.exe`로 잡혀 일반 ShareX 폴더에 저장될 수 있습니다. 게임 스크린샷 자동 분류에는 전체 화면 또는 활성 창 캡처 단축키 사용을 권장합니다.
- **권한 일치 (실시간 등록 조건)**: Steamworks API 통신 특성상 `steam.exe`와 `ShareX.exe`의 실행 권한(일반 권한 / 관리자 권한)이 서로 다르면 실시간 등록이 실패하고 자동으로 폴더 폴백 방식으로 전환됩니다.
- **ShareX 메인 창 미리보기**: `[2] 단일 관리(원본 정리)` 모드를 순정 `ShareX-Classic` / 순정 `ShareX-HDR`에서 사용하면 이동된 새 경로가 ShareX에 전달되지 않아 ShareX 메인 창 내 미리보기만 표시되지 않으며, 실제 Steam 저장 및 썸네일 생성 동작은 정상 수행됩니다. 메인 창 미리보기까지 유지하려면 `[1] 원본 보존(둘 다 보관)`을 선택하거나 출력 경로 추적 패치가 적용된 통합본을 사용하세요.
- **단축키별 작업 설정 덮어쓰기를 사용하는 경우**: ShareX는 기본적으로 각 단축키가 `기본 작업 설정`을 상속받아 동작합니다. 만약 `단축키 설정`에서 특정 단축키의 `기본 작업 설정 사용`을 끄고(`작업 설정 덮어쓰기`) 개별 설정을 쓰고 있다면, 해당 단축키의 `촬영 뒤 할 일 > 동작 실행하기`가 켜져 있어야 `SteamSort`가 실행됩니다.
- **오류 및 폴백 로그**: 실행 중 문제가 발생하거나 실시간 API 등록 실패로 폴더 폴백이 동작한 경우 원인이 ShareX의 `Logs\steam_sort_error.log`에 기록됩니다.

---

## 보안 및 안티치트 FAQ

- **VAC이나 커널 안티치트 제재(밴) 위험은 없나요?**
  - **게임 파일·메모리·렌더링 파이프라인을 전혀 수정하거나 후킹하지 않으며**, 게임에 어떤 DLL도 인젝션하지 않습니다.
  - 1~3단계는 포그라운드 창의 EXE 경로·프로세스 트리·실행 인자 등 읽기 전용 메타데이터만 확인합니다. 1~3단계에서 모두 못 찾은 경우에만 4단계가 `gameoverlayrenderer*.dll` 로드 여부를 확인하며, 커널 안티치트가 조회를 제한하더라도(`Access Denied`) 오류나 게임 간섭 없이 조용히 건너뜁니다.
  - 모듈 열거 시도 자체를 원치 않는다면 ShareX 인자에 `-SkipOverlayDllScan`을 추가해 4단계를 비활성화할 수 있습니다.
  - 실시간 등록 역시 게임 프로세스 내부가 아닌 별도 보조 프로세스(`SteamShotWorker.exe`)가 Valve 공식 `ISteamScreenshots::AddScreenshotToLibrary` API를 호출합니다.
- **Windows SmartScreen이나 백신 경고가 뜨는 이유는 무엇인가요?**
  - 개인 오픈소스 배포본이라 코드 서명이 없는 `.exe`이며, ShareX 동작 연결을 위해 PowerShell(`-ExecutionPolicy Bypass -WindowStyle Hidden`)을 호출합니다. 의심스러운 경우 [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)에 기재된 **SHA-256 체크섬**으로 무결성을 검증하거나, 이 저장소의 소스를 확인한 뒤 [build.ps1](build.ps1)로 직접 빌드해 사용하실 수 있습니다.

---

## 라이선스 및 출처

- 이 저장소의 스크립트 및 설정 도구 소스(`SteamSort.ps1`, `SteamShotWorker/`, `SetupTool/`, `build.ps1`)는 [MIT License](LICENSE)를 따릅니다.
- 이 저장소 및 릴리즈 바이너리에는 **Valve Corporation의 독점 파일(`steam_api64.dll`)을 동봉·재배포하지 않으며**, 실행 환경의 로컬 Steam 라이브러리에 이미 설치된 Valve 서명 `steam_api64.dll`을 동적 로드하거나 미존재 시 폴더 모드로 폴백합니다.
- 통합본(`ShareX-HDR Patched + SteamSort`)에 포함된 ShareX 본체는 **GPL v3** 라이선스를 따르며, `ShareX-SteamSort`(MIT)와는 코드 링크가 아닌 외부 프로세스 실행(ShareX `동작(External Action)`)으로 분리되어 있습니다. [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR) 기반 수정 전체 소스 아카이브(`ShareX-HDR-<버전>-Patched-source.zip`)는 통합본 바이너리와 함께 [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)에 공개되어 있으며, 개별 ShareX 패치는 [guicheonkr/ShareX-HDR](https://github.com/guicheonkr/ShareX-HDR) PR([#26](https://github.com/GotoFinal/ShareX-HDR/pull/26), [#27](https://github.com/GotoFinal/ShareX-HDR/pull/27), [#28](https://github.com/GotoFinal/ShareX-HDR/pull/28))에도 제출되어 있습니다.
- 관련 프로젝트: [ShareX/ShareX-Classic](https://github.com/ShareX/ShareX-Classic) · [GotoFinal/ShareX-HDR](https://github.com/GotoFinal/ShareX-HDR)
- 개발 안내: AI 도구의 도움을 받아 구현하였으며, 모든 변경 사항은 로컬 환경에서 검토·빌드·검증되었습니다.
