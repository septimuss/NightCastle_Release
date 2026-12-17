# Phase 0: Silver Font & Materials Summary

> 생성 시각: `2026-12-17 18:08:10`  
> 스캔 도구: `Tools/Localization/Phase 0 - Scan Silver Font References` (Read-Only)

## 1. 조사 대상 및 스캔 개요

- **Silver.asset 경로**: `Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset` (GUID: `468fb1cb60ac98247808a58cf5b1ee0d`)
- **Silver.asset 기본 머티리얼**: `Silver Material`
- **스캔 범위**: Prefab `391`개, Scene `42`개 (비활성 오브젝트 및 중첩 프리팹 포함)
- **전체 `TMP_Text` 컴포넌트 수**: `289`개
- **Silver 참조 `TMP_Text` 총계**: `232`개 (Prefab `151`개 / Scene `81`개 / 비활성 `161`개)
- **상세 CSV**: `Docs/Localization/Silver_References.csv`

## 2. TMP Settings 현황 (`Assets/TextMesh Pro/Resources/TMP Settings.asset`)

- **에셋 로드 여부**: `Found`
- **기본 폰트 (`m_defaultFontAsset`)**: `Silver` (`Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset`, GUID: `468fb1cb60ac98247808a58cf5b1ee0d`, Silver 여부: `Yes`)
- **전역 폴백 폰트 (`m_fallbackFontAssets`)**: `(없음 — 0개)`

## 3. 발견된 고유 Silver 머티리얼 목록 및 Phase 3 `{StyleKey}` 제안

| Material Name | Asset Path | Shader Name | Active TMP Keywords | Default? | Total Uses (Prefab / Scene) | Discovery Reason | Suggested `{StyleKey}` |
|---|---|---|---|---|---:|---|---|
| `Silver Material` | `Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset (Sub-Asset)` | `TextMeshPro/Bitmap` | (None) | Yes | 232 (151 / 81) | Silver.asset 기본 내장 머티리얼 | `""` (기본) |

> **Phase 3 확인 포인트**: 위 표의 `Suggested {StyleKey}`를 검토·확정한 뒤, 언어별 폰트 프리셋 네이밍(`Silver_{Lang}_{StyleKey}` 등)의 기준으로 사용한다.

## 4. 참고: 비-Silver 폰트 사용 `TMP_Text` 분포

| Font Name | `TMP_Text` Count |
|---|---:|
| `DOSGothic SDF` | 57 |
