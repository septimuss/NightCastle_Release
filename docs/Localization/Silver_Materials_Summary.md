# Phase 0/4: Silver Font & Materials Summary

> 생성 시각: `2026-12-17 19:27:15`  
> 스캔 도구: `Tools/Localization/Phase 0 - Scan Silver Font References` (Read-Only)

## 0. Phase 4 레거시 `Silver.asset` 참조 0건 게이트 점검

| 검증 항목 | 현재 값 | 목표 기준 | 판정 |
|---|---|---|---|
| **`TMP_Text` 레거시 Silver 참조** | `0`건 | `0`건 | **PASS** |
| **에셋 원시 GUID(`468fb1cb60ac98247808a58cf5b1ee0d`) 잔여 참조** | `1`개 파일 | `0`건 (Scene/Prefab/Material/TMP Settings 포함) | **FAIL** |
| **런타임 스크립트(`Assets/Scripts/`) 레거시 Silver 참조** | `0`건 | `0`건 | **PASS** |
| **`TMP Settings.asset` 기본 폰트** | `Silver_Latin` | `Silver_Latin` (Silver 아님) | **PASS** |
| **레거시 `Silver.asset` 위치** | `Assets/Localization/Archive/Silver.asset` | `Resources/` 외부 격리 (`Assets/Localization/Archive/` 등) | **PASS** |
| **`DOSGothic SDF` 보존 건수** | `57`건 | `57`건 유지 | **PASS** |
| **Phase 4 종합 판정** | **PENDING** | 전 항목 PASS | **FAIL** |

## 1. 조사 대상 및 스캔 개요

- **Silver.asset 경로**: `Assets/Localization/Archive/Silver.asset` (GUID: `468fb1cb60ac98247808a58cf5b1ee0d`)
- **Silver.asset 기본 머티리얼**: `Silver Material`
- **스캔 범위**: Prefab `391`개, Scene `42`개 (비활성 오브젝트 및 중첩 프리팹 포함)
- **전체 `TMP_Text` 컴포넌트 수**: `289`개
- **Silver 참조 `TMP_Text` 총계**: `0`개 (Prefab `0`개 / Scene `0`개 / 비활성 `0`개)
- **상세 CSV**: `Docs/Localization/Silver_References.csv`

## 2. TMP Settings 현황 (`Assets/TextMesh Pro/Resources/TMP Settings.asset`)

- **에셋 로드 여부**: `Found`
- **기본 폰트 (`m_defaultFontAsset`)**: `Silver_Latin` (`Assets/Resources/Localization/Fonts/Silver_Latin.asset`, GUID: `917972f350c04f74885b17a81dd9728f`, Silver 여부: `No`)
- **전역 폴백 폰트 (`m_fallbackFontAssets`)**: `(없음 — 0개)`

## 3. 발견된 고유 Silver 머티리얼 목록 및 Phase 3 `{StyleKey}` 제안

| Material Name | Asset Path | Shader Name | Active TMP Keywords | Default? | Total Uses (Prefab / Scene) | Discovery Reason | Suggested `{StyleKey}` |
|---|---|---|---|---|---:|---|---|
| `Silver Material` | `Assets/Localization/Archive/Silver.asset (Sub-Asset)` | `TextMeshPro/Bitmap` | (None) | Yes | 0 (0 / 0) | Silver.asset 기본 내장 머티리얼 | `""` (기본) |

## 4. 참고: 비-Silver 폰트 사용 `TMP_Text` 분포

| Font Name | `TMP_Text` Count |
|---|---:|
| `Silver_Latin` | 225 |
| `DOSGothic SDF` | 57 |
| `Silver_LangNames` | 7 |

## 5. 원시 GUID(`468fb1cb60ac98247808a58cf5b1ee0d`) 및 런타임 스크립트 잔여 참조 (1건)

| # | Category | Path | Line | Details |
|---:|---|---|---:|---|
| 1 | `TMP Settings` | `Assets/TextMesh Pro/Resources/TMP Settings.asset` | 27 | GUID 1회 출현 (최초 L27: `m_defaultFontAsset: {fileID: 11400000, guid: 468fb1cb60ac98247808a58cf5b1ee0d, type: 2}`) |
