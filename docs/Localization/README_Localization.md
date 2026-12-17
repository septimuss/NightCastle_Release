# NightCastle Localization Operations Guide

> **대상 프로젝트**: `NightCastle_2026` (`septimuss/NightCastle_Release`, Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)  
> **1차 마일스톤 활성 언어**: `EN(0)`, `JP(1)`, `KR(2)` (`CHT(3)`, `CHS(4)`는 분리·검증 완료, `Enabled=0` 대기)

이 문서는 코드 수정 없이 번역 수정·신규 언어 확장·폰트 아틀라스 갱신을 수행하기 위한 로컬라이제이션 운영 가이드입니다.

---

## 1. 디렉터리 구조

| 경로 | 빌드 포함 | 역할 |
|---|:-:|---|
| `Assets/Localization/Source/` | 아니오 | 통합 편집 원본 CSV (`StringText.csv`, `DialogText.csv`). 번역 편집은 항상 이 경로에서만 수행 |
| `Assets/Localization/Characters/` | 아니오 | 폰트 키별 결정론적 문자셋 (`Characters_{FontKey}.txt`). TMP Font Asset Creator의 `Character File` 입력용 |
| `Assets/Resources/Localization/` | **예** | 런타임 언어 설정(`LanguageConfig.csv`) 및 언어별 분리 CSV(`{Code}/StringText.csv`, `{Code}/DialogText.csv`) |
| `Assets/Resources/Localization/Fonts/` | **예** | 분할 런타임 폰트 에셋 (`Silver_Latin`, `Silver_JP`, `Silver_KR`, `Silver_LangNames`) — 모두 `TextMeshPro/Bitmap`, `Static` |
| `Assets/Localization/Archive/` | 아니오 | 레거시 통합 `Silver.asset`(139.6 MB) 보관용 격리 경로 *(삭제한 경우 Git 이력 `main` 또는 `f7d42ad`에서 복구 가능)* |
| `Docs/Localization/` | 아니오 | 파이프라인·글리프·참조 스캔 리포트(`Validation_Report.md`, `Glyph_Coverage_Report.md`, `Character_Sources_Report.csv`, `Silver_Materials_Summary.md`, `Font_Migration_DryRun.md`) |

### 현재 언어 설정 (`Assets/Resources/Localization/LanguageConfig.csv`)

```text
ID|Code|DisplayName|Font|Enabled
0|EN|English|Silver_Latin|1
1|JP|日本語|Silver_JP|1
2|KR|한국어|Silver_KR|1
3|CHT|繁體中文|Silver_CHT|0
4|CHS|简体中文|Silver_CHS|0
```

> **주의**: `ID`는 `option.json`에 영구 저장되므로 기존 `0~4`의 `ID`는 절대 재할당하거나 변경하지 마세요.

---

## 2. Unity Editor 메뉴 (`Tools > Localization`) 실행 순서 및 역할

| 메뉴 | 스크립트 | 역할 및 산출물 |
|---|---|---|
| `1. Export Per-Language CSVs` | `LocalizationExporter.cs` | `Assets/Localization/Source/`의 통합 CSV를 검증·분리해 `Assets/Resources/Localization/{Code}/`에 UTF-8(No BOM)·LF로 결정론적 출력. 파싱 오류 시 기존 산출물을 덮어쓰지 않음 |
| `2. Validate Localization Data` | `LocalizationValidator.cs` | 통합 원본↔분리 산출물 1:1 일치, 중복 `Index`/`Enum`, `EStringType` 대응, 빈 셀(`Warning`), `<sprite name="...">` 존재 여부를 검사해 `Docs/Localization/Validation_Report.md` 생성 |
| `3. Extract Character Sets` | `LocalizationCharacterExtractor.cs` | `LanguageConfig.csv`의 `Font` 키별 문자셋(`Characters_{FontKey}.txt`)과 `Silver_LangNames`를 UTF-32/NFC 기준으로 추출하고 `Docs/Localization/Character_Sources_Report.csv` 생성 |
| `4. Dry-Run Silver Font Migration` | `LocalizationFontMigrationTool.cs` | 프로젝트 전체 `TMP_Text`의 Silver 대상 및 `useLanguageNamesFont` 자동 판정 결과를 무수정 스캔(`Docs/Localization/Font_Migration_DryRun.md`) |
| `5. Apply Silver Font Migration (Pilot Only)` | `LocalizationFontMigrationTool.cs` | 파일럿 4종(`Option.prefab`, `Menu.prefab`, `DialogUI.prefab`, `Title.unity`)에만 `LocalizedFont` 부착 |
| `6. Apply Silver Font Migration (All Project Assets)` | `LocalizationFontMigrationTool.cs` | 전체 Prefab·Scene의 Silver `TMP_Text`에 `LocalizedFont` 부착 + 직렬화 폰트/머티리얼(`MeshRenderer` 포함)을 `Silver_Latin`/`Silver_LangNames`로 교체 (`DOSGothic SDF` 57건 및 `TMP_SpriteAsset` 무변경) |
| `7. Validate Font Glyph Coverage` | `LocalizationGlyphValidator.cs` | 활성 언어 폰트 + `Silver_LangNames`의 글리프 커버리지와 크레딧 `刹那`(`U+5239`, `U+90A3`) 출력 가능 여부를 검사해 `Docs/Localization/Glyph_Coverage_Report.md` 생성 |
| `Phase 0 - Scan Silver Font References` | `LocalizationReferenceScanner.cs` | 레거시 `Silver.asset`(GUID `468fb1cb60ac98247808a58cf5b1ee0d`)의 씬·프리팹·머티리얼·`TMP Settings`·런타임 스크립트 잔여 참조 0건 및 `DOSGothic SDF` 57건 보존 검증 |

---

## 3. 번역 수정 및 신규 언어 추가 절차 (코드 수정 없음)

### A. 기존 언어(`EN`, `JP`, `KR`) 번역 수정 시
1. `Assets/Localization/Source/StringText.csv` 또는 `DialogText.csv` 편집 (파이프 `|` 구분자, 줄바꿈은 리터럴 `\n` 또는 대사 `/` 유지).
2. Unity 메뉴 **`1. Export → 2. Validate → 3. Extract Character Sets`** 순차 실행 (`Validation_Report.md` Error 0건 확인).
3. 새 문자가 추가되어 `Characters_{FontKey}.txt`에 diff가 생겼다면 `Font Asset Creator`로 해당 폰트 에셋만 재생성한 뒤 **`7. Validate Font Glyph Coverage`**에서 Missing 0건 확인.

### B. 신규 언어 추가 또는 비활성 언어(`CHT`, `CHS`) 활성화 시
1. **원본 CSV 번역 입력**
   - `CHT`/`CHS` 활성화: `Assets/Localization/Source/StringText.csv`, `DialogText.csv`의 기존 `CHT`/`CHS` 열 빈 셀 및 `DUMMY` 번역 완료.
   - 신규 언어(예: `FR`) 추가: 두 원본 CSV 헤더 끝에 새 코드 열(`FR`)을 추가하고 번역 입력.
2. **`LanguageConfig.csv` 등록**
   - `Assets/Resources/Localization/LanguageConfig.csv`에 새 행 추가 (기존 `0~4` ID 유지, 신규 언어는 `5`부터 부여).
   - 자국어 `DisplayName`(예: `Français`)과 `Font` 키 지정(라틴 계열 유럽어는 기존 `Silver_Latin` 공유 가능, 신규 CJK/키릴 등은 전용 `FontKey` 지정).
3. **데이터 분리·검증·문자셋 추출**
   - Unity 메뉴 **`1. Export Per-Language CSVs` → `2. Validate Localization Data` → `3. Extract Character Sets`** 순차 실행.
   - `Docs/Localization/Validation_Report.md`에서 Error 0건 확인.
4. **폰트 에셋 생성/갱신 (`Window > TextMeshPro > Font Asset Creator`)**
   - 기존 폰트(`Silver_Latin`, `Silver_KR`, `Silver_JP`)와 **동일한 설정**으로 생성:
     - `Source Font File`: `Silver.ttf`
     - `Sampling Point Size`: 기존 `Custom Size` 동일 값
     - `Padding` / `Render Mode`: 기존 **Bitmap/Raster** 계열 동일 설정(SDF 사용 금지), `Packing Method = Optimum`, `Atlas Population Mode = Static`, 동일 `Filter Mode`
     - `Character Set`: `Characters from File` → `Assets/Localization/Characters/Characters_{FontKey}.txt`
     - `Excluded Characters = 0` 확인 후 `Assets/Resources/Localization/Fonts/{FontKey}.asset`에 저장
   - 자국어 `DisplayName`에 새 문자가 추가된 경우 `Characters_Silver_LangNames.txt`로 `Silver_LangNames.asset`도 함께 갱신.
5. **글리프 커버리지 검증 및 활성화**
   - `LanguageConfig.csv`에서 대상 언어의 `Enabled`를 `1`로 전환.
   - Unity 메뉴 **`7. Validate Font Glyph Coverage`** 실행 → `Docs/Localization/Glyph_Coverage_Report.md`에서 대상 폰트 및 `Silver_LangNames` **Missing 0건**(크레딧 `刹那` 포함) 확인.
   - Play Mode에서 옵션 드롭다운 표시 및 언어 전환 확인.

> **참고 (신규 UI 프리팹/씬 추가 시)**: 새로 만든 `TMP_Text`에 분할 폰트를 적용하려면 `LocalizedFont` 컴포넌트를 부착하세요(언어 드롭다운/언어명 표시는 `useLanguageNamesFont = true`, 일반 텍스트는 `false`). `DOSGothic SDF` 같은 비-Silver 특수 폰트는 `LocalizedFont`를 붙이지 않습니다.

---

## 4. 런타임 동작 규칙 요약

- **안전한 초기 언어 진입**: `option.json`이 없거나 저장된 ID가 `Enabled=0` 또는 미존재 ID이면 자동으로 `EN(0)`으로 진입합니다.
- **원자적 언어/폰트 전환 순서**: ① 대상 언어 CSV + EN 폴백 CSV + 대상 `TMP_FontAsset` 스테이징 로드 → ② CSV 실패 시 기존 언어·폰트 유지 → ③ `Parser` 데이터·Dictionary 교체 → ④ `FontManager` 활성 폰트 교체 및 등록된 모든 `LocalizedFont`(`font` + `fontSharedMaterial`) 선행 갱신 + 이전 폰트 `Resources.UnloadUnusedAssets()` → ⑤ `Parser.OnLanguageChanged` 발행 → ⑥ 성공 언어 ID만 `option.json` 저장(`bgmVolume`, `sfxVolume`, `bindingsJson` 보존).
- **EN 폴백**: 선택 언어 셀이 비어 있거나 행이 누락되면 `EN` 본문을 반환하며, `EN`에도 없거나 미정의 Enum 키는 키 문자열/대사 ID를 반환하고 최초 1회만 경고를 출력합니다.
- **스프라이트 에셋 보호**: `FontManager.ApplyFontTo`는 `TMP_Text.spriteAsset`을 절대 수정하지 않아 `font_image` 입력 글리프 및 `{GLYPH:...}` 렌더링이 유지됩니다.

---

## 5. 후속 정리 권장 항목 (Phase 0 감사 기록, 1차 마일스톤 범위 외)

아래 3건은 1차 로컬라이제이션 분리 범위 외의 기존 게임 데이터/스크립트 잔여 이슈로, 추후 콘텐츠/코드 정비 시 함께 처리하는 것을 권장합니다.

1. **`Assets/Scripts/UI/LevelUp.cs:13` 미정의 키 `"TXT_LEVEL_UP_QUESTION"`**: `EStringType` 및 `StringText.csv`에 정의되지 않은 키입니다. Phase 2 수정으로 더 이상 직전 문자열(stale) 반환이나 NRE는 발생하지 않으나, 실제 사용 팝업이라면 키를 정의하거나 호출부를 정리해야 합니다.
2. **대사 `4311`, `5301` 플레이스홀더 문구 검수**: `DialogText.csv`의 `4311` (`Group 4310`, `"weapon level 5 test"`)과 `5301` (`Group 5300`, `"talk base"`)은 각각 `Smith.unity`와 `Laboratory.unity`에 활성 연결되어 있으므로 정식 대사로 교체 또는 트리거 점검이 필요합니다.
3. **`Assets/Scripts/UI/LaboratoryManager.cs:259-260` 한국어 하드코딩 폴백 정리**: `TXT_LAB_MAX_LEVEL` 빈 셀일 때 한국어 리터럴(`"최대 레벨에 도달해 더 이상 레벨업할 수 없습니다."`)을 대입하는 레거시 분기가 남아 있습니다. 현재는 `Parser`의 `EN` 폴백으로 빈 문자열이 반환되지 않아 차단되지만, 추후 영문/키 기반 폴백 정리 또는 `CHT`/`CHS` 번역 완료 시 제거하는 것이 깔끔합니다.
