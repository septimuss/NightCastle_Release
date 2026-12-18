# Night Castle 다국어 시스템 구조 및 신규 언어 추가 가이드

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)
- **기준 상태**: 1차 마일스톤(`EN`, `JP`, `KR` 3개 언어 분리 및 `Silver.asset` 아틀라스 분할) 완료 및 `main` 머지 완료
- **목적**: 개편된 다국어 런타임·에디터 파이프라인 구조를 기록하고, 향후 **C# 코드 수정 없이** 신규 언어를 추가·검증하는 표준 절차를 정리한다.

## 1. 변경된 구조 요약 (Before vs. After)

| 영역 | 변경 전 (레거시) | 변경 후 (현재 구조) |
|---|---|---|
| **번역 원본 및 로딩** | `Assets/Resources/{StringText,DialogText}.csv` 통합 파일을 런타임에 직접 읽고 `switch` 열 번호로 파싱 | 편집 원본은 `Assets/Localization/Source/`로 격리(빌드 미포함). 에디터 도구가 `Assets/Resources/Localization/{Code}/`로 단일 언어 CSV 자동 생성 |
| **언어 설정** | `Parser.cs`와 `OptionManager.cs`에 언어 코드·표시명·인덱스 하드코딩 | `Assets/Resources/Localization/LanguageConfig.csv`에서 영구 ID(`0~4`), 코드, 자국어 표시명, `FontKey`, `Enabled`를 통합 관리 |
| **TMP 폰트 아틀라스** | 139.6 MB 단일 `Silver.asset` (`8192×8192`, `TextMeshPro/Bitmap`) 상시 로드 | 문자 집합별 4개 정적 Bitmap 에셋으로 분리(4종 합계 45.4 MB). 런타임에는 활성 언어 폰트 1종 + 드롭다운 전용 `Silver_LangNames`(0.54 MB)만 상주 |
| **폰트 참조 관리** | 씬·프리팹 232곳이 `Silver.asset`을 직접 참조 (`TMP Settings` 기본 폰트도 `Silver`) | 대상 `TMP_Text` 232곳에 `LocalizedFont` 부착(비-Silver `DOSGothic SDF` 57곳 보존). `TMP Settings` 기본 폰트는 `Silver_Latin`, 레거시 `Silver.asset` 참조 0건 |
| **오류·빈 셀 처리** | 미정의 키 조회 시 직전 문자열 반환(stale 버그), NRE 위험, CRLF `\r` 잔류 | Dictionary 기반 독립 반환, 빈 셀·누락 키는 `EN` 자동 폴백(행 삭제 없이 `DialogUI` `GroupID + 순번` 보호), UTF-8 No BOM / LF 통일 |

### 분리된 폰트 에셋 현황 (1차 마일스톤 기준)

| 폰트 에셋 (`Assets/Resources/Localization/Fonts/`) | 용도 | 추출 문자 수 | 파일 크기 |
|---|---|---:|---:|
| `Silver_Latin.asset` | `EN` (및 향후 라틴권 공용) | 129자 | 2.16 MB |
| `Silver_KR.asset` | `KR` (한국어) | 726자 | 8.73 MB |
| `Silver_JP.asset` | `JP` (일본어) | 948자 | 34.00 MB |
| `Silver_LangNames.asset` | 옵션 언어 드롭다운 전용(자국어 표기) | 19자 | 0.54 MB |

> 모든 에셋은 기존 `Silver.asset`과 동일한 `TextMeshPro/Bitmap` 셰이더, `Static` 아틀라스 모드, 기본 내장 머티리얼 1종 구조를 사용한다. 기존 139.6 MB `Silver.asset`은 현재 작업 트리에서 제거되었으며, 필요 시 Git LFS 이력에서 언제든 복구할 수 있다.

## 2. 디렉터리 및 핵심 컴포넌트 구조

```text
Assets/
├── Localization/
│   ├── Source/                          # [편집 원본] 빌드 미포함
│   │   ├── StringText.csv               # Index|Enum|EN|JP|KR|CHT|CHS...
│   │   └── DialogText.csv               # Index|GroupID|CharacterID|Emotion|EN|JP|KR|CHT|CHS...
│   └── Characters/                      # [자동 생성] Font Asset Creator 입력용
│       └── Characters_{FontKey}.txt
├── Resources/
│   └── Localization/                    # [런타임 로드 대상]
│       ├── LanguageConfig.csv           # 영구 ID, 코드, 자국어명, FontKey, Enabled
│       ├── {Code}/                      # EN, JP, KR, CHT, CHS...
│       │   ├── StringText.csv           # Index|Enum|Text
│       │   └── DialogText.csv           # Index|GroupID|CharacterID|Emotion|Text
│       └── Fonts/
│           ├── Silver_Latin.asset
│           ├── Silver_KR.asset
│           ├── Silver_JP.asset
│           └── Silver_LangNames.asset
├── Scripts/
│   ├── Localization/
│   │   ├── LanguageDefinition.cs        # LanguageConfig.csv 파서 및 모델
│   │   ├── LocalizationManager.cs       # 언어 로드·스테이징·원자적 전환 제어
│   │   ├── FontManager.cs               # FontKey별 로드/적용 및 이전 폰트 언로드
│   │   └── LocalizedFont.cs             # TMP_Text 폰트·머티리얼 자동 동기화
│   ├── Manager/Parser.cs                # 기존 공개 API 유지 + 분리 CSV/EN 폴백
│   ├── UI/OptionManager.cs              # Enabled=1 동적 드롭다운, 영구 ID 매핑
│   ├── UI/SystemMenu.cs                 # 언어 변경 직후 버튼 4종 즉시 갱신
│   └── Tutorial/                        # TutorialOverlayUI, TutorialVideoUI 동적 TMP 연동
└── Editor/Localization/                 # 에디터 전용 분리·검증·추출·마이그레이션 도구
```

### 런타임 언어 전환 순서 (고정)
1. 선택 언어의 `StringText.csv`·`DialogText.csv`, `EN` 폴백 데이터, 대상 `TMP_FontAsset`을 임시 버퍼에 먼저 로드한다. (실패 시 기존 언어·폰트 유지)
2. `Parser`의 `strings`·`dialogs`·내부 Dictionary와 `FontManager`의 활성 폰트를 원자적으로 교체한다.
3. 등록된 모든 활성 `LocalizedFont`에 `font`와 `fontSharedMaterial`을 먼저 적용한다. (`useLanguageNamesFont == true`인 드롭다운 요소는 항상 `Silver_LangNames` 유지)
4. `OnLanguageChanged` 이벤트를 발행해 UI 텍스트와 레이아웃(`SystemMenu`, `WorldTimeDisplay`, `Inventory`, `InputGlyphLabel` 등)을 갱신한다.
5. 전환이 성공한 영구 ID만 `option.json`에 저장한다. (기존 `BGM`, `SFX`, `bindingsJson` 유지, 비활성·미존재 ID 진입 시 `EN(0)`으로 안전 폴백)

## 3. Unity Editor 파이프라인 메뉴 (`Tools > Localization`)

| 메뉴 항목 | 역할 | 주요 산출물 |
|---|---|---|
| `1. Export Per-Language CSVs` | `Assets/Localization/Source/` 원본을 헤더 코드 기준으로 언어별 단일 파일로 분리 (결정론적 출력, 오류 시 기존 파일 보존) | `Assets/Resources/Localization/{Code}/*.csv` |
| `2. Validate Localization Data` | 원본↔산출물 1:1 일치, 중복 키, `EStringType` 정합성, 빈 셀(Warning), `<sprite>` 유효성 검증 | `Docs/Localization/Validation_Report.md` |
| `3. Extract Character Sets` | `FontKey`별 고유 문자 추출(유효 TMP 태그 제외, NFC 정규화, 서로게이트 안전, 하드코딩 UI 문자·`刹那` 포함) | `Assets/Localization/Characters/Characters_{FontKey}.txt`, `Docs/Localization/Character_Sources_Report.csv` |
| `4. Dry-Run` / `5. Pilot` / `6. All Project Assets` | 신규 씬·프리팹 추가 시 Silver 참조 `TMP_Text`에 `LocalizedFont` 부착 검사/적용 | `Docs/Localization/Font_Migration_DryRun.md` |
| `7. Validate Font Glyph Coverage` | 생성된 TMP 에셋(+로컬 폴백) 기준 실제 출력 가능 여부 및 크레딧 `刹那` 검사 | `Docs/Localization/Glyph_Coverage_Report.md` |
| `Phase 0 - Scan Silver Font References` | 레거시 `Silver.asset` GUID 잔여 참조 0건 및 `DOSGothic SDF` 보존 감사 | `Docs/Localization/Silver_Materials_Summary.md` |

## 4. 신규 언어 추가 방법 (C# 코드 수정 불필요)

### 경우 A. 이미 열이 존재하는 언어 활성화 (`CHT` 번체 / `CHS` 간체)

`StringText.csv`와 `DialogText.csv`에 이미 `CHT`·`CHS` 열이 포함되어 있으므로 아래 순서만 밟으면 됩니다.

1. **빈 셀 번역 보완**: `Assets/Localization/Source/StringText.csv`(2행: `TXT_LAB_MAX_LEVEL`, `TXT_INN_QUESTION_ALERT`)와 `DialogText.csv`(12행: `4011`~`5353`)의 빈 셀을 채운다.
2. **파이프라인 실행**: Unity에서 `1. Export → 2. Validate → 3. Extract Character Sets`를 순서대로 실행해 `Validation_Report.md`의 Error 0건 및 빈 셀 해소 여부를 확인한다.
3. **TMP 폰트 에셋 생성**: `Window → TextMeshPro → Font Asset Creator`에서 아래 두 에셋을 `Assets/Resources/Localization/Fonts/`에 생성한다.
   - `Silver_CHT.asset` ← `Characters_Silver_CHT.txt`
   - `Silver_CHS.asset` ← `Characters_Silver_CHS.txt`
   - 기존 `Silver_Latin`/`Silver_KR`/`Silver_JP`와 **동일한 `Custom Size`, `Padding`, `Bitmap/Raster Render Mode`, `Optimum`, `Static`, `Filter Mode`**를 사용한다.
   - 원본 Silver TTF에 없는 한자(`Missing Characters`)가 나오면 보조 폰트(예: `Fusion Pixel Font`)로 누락 글자만 별도 TMP 에셋으로 만들어 해당 언어 폰트의 `Fallback Font Assets`에 연결한다.
4. **활성화 및 글리프 검증**: `Assets/Resources/Localization/LanguageConfig.csv`에서 `CHT`/`CHS`의 `Enabled`를 `0` → `1`로 변경한 뒤 `7. Validate Font Glyph Coverage`를 실행해 Missing 0건(`刹那` 포함)을 확인한다.
5. **화면 검수**: Play Mode 및 플레이어 빌드에서 중국어 전환, 대사, 크레딧, 옵션 드롭다운 표시를 확인한다.

### 경우 B. 완전히 새로운 언어 추가 (예: `FR` 프랑스어, `DE` 독일어, `ES` 스페인어, `RU` 러시아어)

1. **통합 원본 CSV에 열 추가**:
   - `Assets/Localization/Source/StringText.csv`와 `DialogText.csv` 헤더 맨 끝에 언어 코드를 추가(예: `|FR`)하고 모든 행의 번역을 입력한다.
   - 기존 행 순서와 빈 행을 절대 삭제하지 않는다. 본문에 파이프(`|`)나 실제 줄바꿈(Enter)을 넣지 말고, 개행은 기존 규칙대로 `\n` 또는 대사 구분자 `/`를 유지한다.
2. **`LanguageConfig.csv` 등록**:
   - `Assets/Resources/Localization/LanguageConfig.csv`에 새 행을 추가한다.
   - **영구 ID 규칙**: 기존 ID `0~4`는 절대 변경하거나 재사용하지 않으며, 신규 언어는 `5`부터 순차 부여한다.
   - **FontKey 지정**: 영어·프랑스어·독일어·스페인어·포르투갈어 등 라틴권은 **`Silver_Latin`을 공유**하고, 키릴권(`RU` 등)은 `Silver_Cyrillic`처럼 새 `FontKey`를 지정한다.
   - 검수 전에는 `Enabled`를 `0`으로 두고 등록한다.
   ```text
   5|FR|Français|Silver_Latin|0
   6|DE|Deutsch|Silver_Latin|0
   9|RU|Русский|Silver_Cyrillic|0
   ```
3. **파이프라인 실행**: `1. Export → 2. Validate → 3. Extract Character Sets`를 실행한다.
4. **폰트 에셋 생성 및 갱신**:
   - **`Silver_LangNames.asset` 필수 재생성**: `LanguageConfig.csv`에 새 자국어 `DisplayName`(예: `Français`, `Русский`)이 추가되었으므로 `Characters_Silver_LangNames.txt`로 반드시 재생성한다.
   - **언어 본문 폰트**:
     - 라틴권 언어 추가 시 `Characters_Silver_Latin.txt`에 새 문자(악센트 등)가 늘었으면 `Silver_Latin.asset`을 재생성한다.
     - 새 문자 체계(`Silver_Cyrillic` 등)는 `Characters_Silver_Cyrillic.txt`로 신규 생성해 `Assets/Resources/Localization/Fonts/`에 저장한다.
5. **글리프 검증 및 활성화**:
   - `7. Validate Font Glyph Coverage`로 Missing 0건을 확인한다.
   - `LanguageConfig.csv`에서 `Enabled`를 `1`로 변경하고, 특히 독일어·프랑스어·러시아어처럼 단어 길이가 긴 언어는 버튼·설명창 텍스트 잘림과 줄바꿈을 Play Mode에서 검수한다.

## 5. 운영 시 반드시 지켜야 할 주의사항

- **편집은 항상 `Assets/Localization/Source/`에서만**: `Assets/Resources/Localization/{Code}/` 아래 파일은 자동 생성 산출물이므로 직접 수정하지 않는다. 수정 후 반드시 `1. Export`로 덮어쓴다.
- **`Font Asset Creator` 설정 고정**: `Sampling Point Size`는 반드시 **`Custom Size`**로 기존과 같은 숫자를 입력한다(`Auto Sizing` 사용 시 언어별 픽셀 크기가 달라짐). 생성 후 `Excluded Characters = 0`, `Atlas Population Mode = Static`, 하위 Atlas 텍스처 `Filter Mode` 일치 여부를 확인한다.
- **Unity `.asset` 수정 후 저장**: `TMP Settings.asset`이나 폰트 에셋 Inspector를 수정한 뒤에는 `Ctrl+S` 대신 **`File → Save Project`**로 디스크에 반영한다.
- **`EStringType` 기존 멤버 순서 변경 금지**: `EnemyController.bossName` 등이 씬·프리팹에 정수 값으로 직렬화되어 있으므로, 새 UI 키를 추가할 때는 반드시 `EStringType` 맨 끝에만 추가한다.
- **향후 데이터 정리 참고 항목 (1차 범위 외)**:
  - `DialogText.csv`의 `4311`·`5301` 행에 남아 있는 테스트 문구(`"weapon level 5 test"`, `"talk base"`) 검수
  - `LevelUp.cs:13`의 미정의 키 `"TXT_LEVEL_UP_QUESTION"` 정리
  - `LaboratoryManager.cs:259-260`의 한국어 하드코딩 폴백 정리(현재는 런타임 `EN` 폴백으로 차단됨)
