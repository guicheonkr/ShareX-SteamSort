# Security Policy / 보안 정책

[English](#english) | [한국어](#한국어)

---

## English

### Supported Versions

Security fixes are provided for the latest release line only.

| Version | Supported |
| :--- | :--- |
| `v21.0.6-steamsort-r1` (latest) | :white_check_mark: |
| Older versions | :x: |

### Reporting a Vulnerability

If you discover a security vulnerability in **ShareX-SteamSort** (`SteamSort.ps1`, `SteamShotWorker`, or `SetupTool`), please do **not** disclose exploit details in a public issue.

- Prefer **GitHub Security Advisories** (`Security` tab → `Report a vulnerability`) when available.
- If private vulnerability reporting is not enabled on the repository yet, open a minimal issue requesting a private contact channel without sharing exploit payloads, personal Windows usernames, or Steam account IDs.

Please include:
- Affected component and version (e.g., `Setup-ShareX-SteamSort.exe`, `SteamSort.ps1`, or patched `ShareX-HDR` integrated build)
- Steps to reproduce or impact summary
- Suggested remediation (if known)

### Verification & Trust Notes

- Release binaries are **unsigned open-source builds**. Verify downloads against the **SHA-256 checksums** in [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest) or build locally with [build.ps1](build.ps1).
- No Valve Corporation binaries (`steam_api64.dll`) are bundled or redistributed; live registration verifies `WinVerifyTrust` Authenticode signatures on a local Valve-signed DLL discovered from your Steam library.
- For VAC / anti-cheat questions and `-SkipOverlayDllScan`, see [Security & Anti-Cheat FAQ](README.md#security--anti-cheat-faq).

---

## 한국어

### 지원 버전

보안 수정은 최신 릴리즈 버전에만 제공됩니다.

| 버전 | 지원 여부 |
| :--- | :--- |
| `v21.0.6-steamsort-r1` (최신) | :white_check_mark: |
| 이전 버전 | :x: |

### 취약점 제보 방법

**ShareX-SteamSort**(`SteamSort.ps1`, `SteamShotWorker`, `SetupTool`)에서 보안 취약점을 발견한 경우, 공개 이슈에 악용 세부 정보를 올리지 **마세요**.

- 가능한 경우 **GitHub Security Advisories**(`Security` 탭 → `Report a vulnerability`)를 이용해 주세요.
- 비공개 취약점 제보가 아직 활성화되지 않은 경우, 악용 코드·개인 Windows 사용자 이름·Steam 계정 ID 없이 비공개 연락 수단을 요청하는 최소한의 이슈를 열어 주세요.

포함해 주시면 좋은 정보:
- 영향받는 구성 요소 및 버전 (예: `Setup-ShareX-SteamSort.exe`, `SteamSort.ps1`, 또는 패치판 `ShareX-HDR` 통합 빌드)
- 재현 절차 또는 영향 요약
- 권장 해결 방법 (알고 있는 경우)

### 검증 및 신뢰 안내

- 릴리즈 바이너리는 **서명되지 않은 오픈소스 빌드**입니다. [Releases](https://github.com/guicheonkr/ShareX-SteamSort/releases/latest)의 **SHA-256 체크섬**으로 무결성을 검증하거나 [build.ps1](build.ps1)로 로컬에서 직접 빌드할 수 있습니다.
- Valve Corporation 바이너리(`steam_api64.dll`)는 동봉하거나 재배포하지 않으며, 실시간 등록 시 Steam 라이브러리에서 탐색한 로컬 Valve 서명 DLL의 `WinVerifyTrust` Authenticode 서명을 검증합니다.
- VAC / 안티치트 관련 안내 및 `-SkipOverlayDllScan` 옵션은 [보안 및 안티치트 FAQ](README.ko.md#%EB%B3%B4%EC%95%88-%EB%B0%8F-%EC%95%88%ED%8B%B0%EC%B9%98%ED%8A%B8-faq)를 참고하세요.
