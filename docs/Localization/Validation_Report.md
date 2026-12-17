# Localization Validation Report

## 1. 요약 (Summary)

| 항목 | 결과 |
|---|---|
| **전체 판정** | **PASS (구조 오류 0건)** |
| **통합 원본 경로** | `Assets/Localization/Source/StringText.csv`, `Assets/Localization/Source/DialogText.csv` |
| **언어 설정 파일** | `Assets/Resources/Localization/LanguageConfig.csv` (5개 언어) |
| **StringText 행 수** | 203행 |
| **DialogText 행 수** | 354행 |
| **Error 합계** | **0건** |
| **Warning 합계** | **30건** (빈 셀: 30셀 / 15행, 기타: 0건) |
| **검사된 `<sprite name="...">` 태그** | 0건 (프로젝트 `TMP_SpriteAsset` 3개 대조) |

## 2. 언어별 산출물 1:1 검증 현황

| ID | Code | DisplayName | Font | Enabled | StringText 행 | StringText 1:1 | DialogText 행 | DialogText 1:1 | 빈 셀 (String / Dialog) |
|---:|---|---|---|---:|---:|---|---:|---|---|
| 0 | `EN` | English | `Silver_Latin` | 1 | 203 | PASS | 354 | PASS | 0 / 0 |
| 1 | `JP` | 日本語 | `Silver_JP` | 1 | 203 | PASS | 354 | PASS | 1 / 0 |
| 2 | `KR` | 한국어 | `Silver_KR` | 1 | 203 | PASS | 354 | PASS | 1 / 0 |
| 3 | `CHT` | 繁體中文 | `Silver_CHT` | 0 | 203 | PASS | 354 | PASS | 2 / 12 |
| 4 | `CHS` | 简体中文 | `Silver_CHS` | 0 | 203 | PASS | 354 | PASS | 2 / 12 |

## 3. 프로젝트 `TMP_SpriteAsset` 검사 대상

| 에셋 이름 | 에셋 경로 | 직접 등록 스프라이트 수 | 폴백 포함 고유 스프라이트 수 |
|---|---|---:|---:|
| `EmojiOne` | `Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset` | 16 | 16 |
| `font_image` | `Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset` | 135 | 135 |
| `ui_num_re` | `Assets/TextMesh Pro/Resources/Sprite Assets/ui_num_re.asset` | 10 | 10 |

## 4. Error 상세 목록 (0건)

- 없음 (구조·중복·`EStringType`·1:1 일치·`<sprite>` 오류 0건)

## 5. Warning 상세 목록 (30건)

| # | Category | Table | Language | Line | Key / Index | Details |
|---:|---|---|---|---:|---|---|
| 1 | `EmptyCell` | `StringText` | `JP` | 32 | `2020 / TXT_TUTO_BIBLE` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 2 | `EmptyCell` | `StringText` | `KR` | 32 | `2020 / TXT_TUTO_BIBLE` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 3 | `EmptyCell` | `StringText` | `CHT` | 65 | `2053 / TXT_LAB_MAX_LEVEL` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 4 | `EmptyCell` | `StringText` | `CHT` | 66 | `2054 / TXT_INN_QUESTION_ALERT` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 5 | `EmptyCell` | `StringText` | `CHS` | 65 | `2053 / TXT_LAB_MAX_LEVEL` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 6 | `EmptyCell` | `StringText` | `CHS` | 66 | `2054 / TXT_INN_QUESTION_ALERT` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — 런타임 EN 폴백 대상 |
| 7 | `EmptyCell` | `DialogText` | `CHT` | 280 | `4011 (Group 4010)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 8 | `EmptyCell` | `DialogText` | `CHT` | 295 | `4301 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 9 | `EmptyCell` | `DialogText` | `CHT` | 296 | `4302 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 10 | `EmptyCell` | `DialogText` | `CHT` | 297 | `4303 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 11 | `EmptyCell` | `DialogText` | `CHT` | 298 | `4311 (Group 4310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 12 | `EmptyCell` | `DialogText` | `CHT` | 300 | `5011 (Group 5010)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 13 | `EmptyCell` | `DialogText` | `CHT` | 313 | `5301 (Group 5300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 14 | `EmptyCell` | `DialogText` | `CHT` | 314 | `5311 (Group 5310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 15 | `EmptyCell` | `DialogText` | `CHT` | 315 | `5312 (Group 5310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 16 | `EmptyCell` | `DialogText` | `CHT` | 316 | `5351 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 17 | `EmptyCell` | `DialogText` | `CHT` | 317 | `5352 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 18 | `EmptyCell` | `DialogText` | `CHT` | 318 | `5353 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 19 | `EmptyCell` | `DialogText` | `CHS` | 280 | `4011 (Group 4010)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 20 | `EmptyCell` | `DialogText` | `CHS` | 295 | `4301 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 21 | `EmptyCell` | `DialogText` | `CHS` | 296 | `4302 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 22 | `EmptyCell` | `DialogText` | `CHS` | 297 | `4303 (Group 4300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 23 | `EmptyCell` | `DialogText` | `CHS` | 298 | `4311 (Group 4310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 24 | `EmptyCell` | `DialogText` | `CHS` | 300 | `5011 (Group 5010)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 25 | `EmptyCell` | `DialogText` | `CHS` | 313 | `5301 (Group 5300)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 26 | `EmptyCell` | `DialogText` | `CHS` | 314 | `5311 (Group 5310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 27 | `EmptyCell` | `DialogText` | `CHS` | 315 | `5312 (Group 5310)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 28 | `EmptyCell` | `DialogText` | `CHS` | 316 | `5351 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 29 | `EmptyCell` | `DialogText` | `CHS` | 317 | `5352 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
| 30 | `EmptyCell` | `DialogText` | `CHS` | 318 | `5353 (Group 5350)` | 앞뒤 공백 제거 후 비어 있음 (빈 셀) — GroupID+순번 보호를 위해 행 유지, 런타임 EN 폴백 대상 |
