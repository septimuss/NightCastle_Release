# PHASE_04_Font_Migration.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: `Silver_JP`를 추가해 1차 3개 언어(`EN`, `KR`, `JP`) 분리를 완성하고, 프로젝트 전체 씬·프리팹(Silver 232건)을 `LocalizedFont`로 전환한 뒤 **기존 139.6 MB 통합 `Silver.asset` 참조 0건과 미표시 글리프 0건**을 달성한다.
- **선행 조건**: `PHASE_03` EN·KR 파일럿 시각 비교 통과 및 커밋 완료

## 1. 절대 제약 (Guardrails)

1. **직렬화 파일 직접 편집 금지**: `.unity`, `.prefab`, `.asset`, `.mat` 파일을 텍스트/YAML로 직접 수정하지 않는다. 전체 전환은 반드시 Phase 3에서 구현한 Editor 도구(`6. Apply Silver Font Migration (All Project Assets)`)로 실행한다.
2. **`DOSGothic SDF` 보호**: 비-Silver 폰트 `TMP_Text` 57개는 절대 변경하지 않는다.
3. **레거시 `Silver.asset` 즉시 삭제 금지**: Phase 5 플레이어 빌드·Profiler 검증이 끝날 때까지는 삭제하지 않고 `Resources` 밖 보관 폴더(`Assets/Localization/Archive/` 등)로만 이동한다(버전 관리에서 복구 가능 유지).
4. **코드 내 기존 `Silver.asset` 하드코딩 참조 제거**: C# 코드에서 `Silver` 이름을 직접 로드하는 곳이 있다면 확인해 `FontManager`로 대체한다.

## 2. 사람(Unity Editor) 작업: `Silver_JP` 생성

`Silver_Latin`, `Silver_KR`와 **완전히 동일한 설정**(`Custom Size`, 동일 `Padding`, 동일 `Bitmap/Raster Render Mode`, `Optimum`, `Static`, 동일 `Filter Mode`)으로 생성한다.

- **출력 경로**: `Assets/Resources/Localization/Fonts/Silver_JP.asset`
- **Character File**: `Assets/Localization/Characters/Characters_Silver_JP.txt` (948자)
- **권장 Atlas Resolution**: `1024 × 1024` (또는 `2048 × 2048`, `Excluded Characters = 0` 확인)
- **생성 직후 기록**: `Missing Characters`와 `Excluded Characters` 건수 기록

## 3. 에이전트(`agy`) 구현 항목

### 3.1 글리프 커버리지 검증기 (`Tools/Localization/7. Validate Font Glyph Coverage`)
`Assets/Editor/Localization/LocalizationGlyphValidator.cs` (또는 기존 `LocalizationValidator.cs` 확장)를 작성한다.

- **검사 대상**: `LanguageConfig.csv`에서 `Enabled == 1`인 3개 언어(`EN`→`Silver_Latin`, `KR`→`Silver_KR`, `JP`→`Silver_JP`) 및 `Silver_LangNames`
- **검사 방법**:
  - `Assets/Localization/Characters/Characters_{FontKey}.txt`의 모든 Unicode 코드 포인트(UTF-32 단위)에 대해 `TMP_FontAssetUtilities.GetCharacterFromFontAssets(unicode, fontAsset, fontAsset.fallbackFontAssetTable, true, ...)`로 실제 출력 가능 여부를 확인한다.
  - 특히 크레딧의 `刹那` (`U+5239`, `U+90A3`)가 `Silver_Latin`, `Silver_KR`, `Silver_JP` 모두에서 표시 가능한지 별도 체크 라인으로 출력한다.
- **출력**: `Docs/Localization/Glyph_Coverage_Report.md`
  - 폰트별 전체 문자 수, 포함 글리프 수, 폴백으로 해결된 글리프 수, **미표시(Missing) 문자 목록**(문자, `U+코드`, 최초 출처 키)

### 3.2 레거시 `Silver.asset` 참조 0건 검증 지원
`Assets/Editor/Localization/LocalizationReferenceScanner.cs`를 실행했을 때 아래 2가지를 한눈에 확인할 수 있도록 보강(또는 확인 메뉴 추가)한다.
- GUID `468fb1cb60ac98247808a58cf5b1ee0d`(`Silver.asset`)가 **씬, 프리팹, 머티리얼, `TMP Settings.asset`, 스크립트** 어디에도 남아 있지 않은지 검사
- `DOSGothic SDF` 57개가 이전과 동일하게 보존됐는지 카운트 출력

### 3.3 코드 레벨 잔여 Silver 참조 확인 및 정리
- `Assets/Scripts/` 전체에서 `"Silver"` 또는 `468fb1cb60ac98247808a58cf5b1ee0d` 문자열을 검색해 하드코딩 참조가 남아 있으면 `FontManager` 기반으로 정리한다.
- `FontManager`에서 `EN → KR → JP → EN` 순환 전환 시 이전 폰트 언로드(`Resources.UnloadUnusedAssets`)와 동적 프리팹(`TutorialOverlayUI`, `TutorialVideoUI`) 갱신이 예외 없이 동작하는지 정적 점검한다.

## 4. 사람(Unity Editor) 실행 순서: 전체 마이그레이션

에이전트 구현 완료 후 아래 순서대로 진행한다.

1. Unity 메뉴 **`Tools/Localization/6. Apply Silver Font Migration (All Project Assets)`** 실행
2. `Assets/TextMesh Pro/Resources/TMP Settings.asset` 선택 → **`Default Font Asset`**을 `Silver`에서 **`Silver_Latin`**으로 교체
3. 기존 `Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset`(및 `.meta`)를 **`Assets/Localization/Archive/`** 폴더로 이동 (Unity Project 창에서 드래그해 GUID 유지, `Resources` 밖으로 격리)
4. Unity 메뉴 **`Tools/Localization/7. Validate Font Glyph Coverage`** 실행 → `Glyph_Coverage_Report.md`에서 3개 활성 언어 + `Silver_LangNames` **Missing 0건** 확인
5. Unity 메뉴 **`Tools/Localization/Phase 0 - Scan Silver Font References`** 재실행 → **Silver 참조 0건**, **`TMP Settings.asset` 기본 폰트 `Silver_Latin`**, **`DOSGothic SDF` 57건 유지** 확인
6. `git status` / `git diff --stat` 확인 후 Phase 4 커밋

## 5. 완료 보고 형식 (agy 출력 기준)

1. 추가·수정한 파일 목록 및 컴파일 결과
2. 코드 내 잔여 `"Silver"` 하드코딩 참조 검색 결과
3. 사람이 Unity Editor에서 순서대로 누를 실행·검증 절차 요약

## 6. 완료 게이트 (Human / Unity Editor 확인)

- [ ] `Silver_JP.asset` 생성 완료 (`Bitmap/Raster`, `Static`, `Excluded = 0`)
- [ ] `6. Apply Silver Font Migration (All Project Assets)` 완료 및 `DOSGothic SDF` 57건 무변경 확인
- [ ] `TMP Settings.asset` 기본 폰트 → `Silver_Latin` 교체 및 레거시 `Silver.asset`의 `Resources` 외부 이동 완료
- [ ] `Glyph_Coverage_Report.md`에서 3개 활성 언어(`EN`, `KR`, `JP`) + `Silver_LangNames` **Missing 0건** (`刹那` 포함)
- [ ] `LocalizationReferenceScanner` 재실행 결과 기존 `Silver.asset` 참조 **0건** 확인 후 Phase 4 커밋
