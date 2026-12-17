# PHASE_03_Font_Pilot.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: `Silver_Materials_Summary.md`에서 확인된 단일 `TextMeshPro/Bitmap` 머티리얼 구조를 바탕으로 `FontManager`·`LocalizedFont`·동적 `TMP_Text` 바인딩·에디터 마이그레이션 도구를 구현하고, **EN(`Silver_Latin`) · KR(`Silver_KR`) · 드롭다운(`Silver_LangNames`) 파일럿 화면을 기준 스크린샷과 1:1 검증**한다.
- **선행 조건**: `PHASE_02` Unity Play Mode 회귀 테스트 통과 및 커밋 완료, `Docs/Localization/Silver_Materials_Summary.md` 확보

## 1. Phase 0 스캔 결과로 확정된 핵심 사실

- Silver 참조 `TMP_Text`: 총 **232개** (Prefab 151 / Scene 81 / 비활성 161)
- 고유 Silver 머티리얼: **`Silver Material` 1종뿐** (`Silver.asset` 기본 내장 Sub-Asset, Shader: `TextMeshPro/Bitmap`, 커스텀 Outline/Shadow `.mat` 0건)
- 비-Silver 폰트: **`DOSGothic SDF` 57개** → 마이그레이션 대상에서 **반드시 제외**
- 동적 생성 `TMP_Text`: `TutorialOverlayUI.cs:827-835, 902-912`, `TutorialVideoUI.cs:851-861, 940-950` → 코드 레벨에서 `LocalizedFont` 또는 `FontManager` 연동 필수

## 2. 절대 제약 (Guardrails)

1. **직렬화 파일 직접 편집 금지**: `.unity`, `.prefab`, `.asset`, `.mat` 파일을 텍스트/YAML로 직접 수정하지 않는다. 씬·프리팹 변경은 반드시 `PrefabUtility`, `SerializedObject`, `EditorSceneManager`를 사용하는 Editor 스크립트로만 수행한다.
2. **Phase 3 범위 제한**: `TMP Settings.asset` 기본 폰트 교체와 기존 `Silver.asset` 이동은 **Phase 4** 작업이므로 이번 단계에서 건드리지 않는다.
3. **`DOSGothic SDF` 보호**: `GUID 468fb1cb60ac98247808a58cf5b1ee0d`(`Silver.asset`)를 참조하는 `TMP_Text`만 대상으로 삼으며 `DOSGothic SDF` 57개는 절대 변경하지 않는다.
4. **기존 `TMP_SpriteAsset` 유지**: `font_image`, `EmojiOne`, `ui_num_re` 스프라이트 에셋 참조와 `{GLYPH:...}` 렌더링이 깨지지 않도록 `TMP_Text.spriteAsset`은 건드리지 않는다.

## 3. 사람(Unity Editor) 선행 작업: 파일럿 폰트 3종 생성

> 아래 3개 에셋을 Unity `Font Asset Creator`에서 수동 생성한 뒤 `Assets/Resources/Localization/Fonts/`에 저장한다. (코드 작성과 병렬 진행 가능)

1. **원본 설정 확인**: 기존 `Silver.asset` Inspector의 `Source Font File`, `Sampling Point Size`, `Padding`, `Render Mode`(반드시 **Bitmap/Raster** 계열, SDF 사용 금지), `Atlas Texture Filter Mode`(Point 여부)를 그대로 맞춘다.
2. **파일럿 3종 생성** (`Character Set = Characters from File`, `Packing Method = Optimum`, `Atlas Population Mode = Static`):
   - `Assets/Resources/Localization/Fonts/Silver_Latin.asset` ← `Assets/Localization/Characters/Characters_Silver_Latin.txt` (129자, 512×512 또는 1024×1024 시작)
   - `Assets/Resources/Localization/Fonts/Silver_KR.asset` ← `Assets/Localization/Characters/Characters_Silver_KR.txt` (726자, 1024×1024 시작, 부족 시 2048×2048)
   - `Assets/Resources/Localization/Fonts/Silver_LangNames.asset` ← `Assets/Localization/Characters/Characters_Silver_LangNames.txt` (19자, 256×256)
3. **생성 직후 확인**: `Font Asset Creator` 결과 창에서 `Missing Characters`(원본 TTF 미지원)와 `Excluded Characters`(아틀라스 공간 부족)를 구분해 기록한다.

## 4. 에이전트(`agy`) 구현 항목

### 4.1 `Assets/Scripts/Localization/FontManager.cs`
- **경로 규칙**: `Assets/Resources/Localization/Fonts/{FontKey}` (`Resources.Load<TMP_FontAsset>("Localization/Fonts/" + fontKey)`)
- **역할**:
  - `CurrentFontKey` (`string`), `CurrentFontAsset` (`TMP_FontAsset`), `LanguageNamesFontAsset` (`TMP_FontAsset`, `"Silver_LangNames"`) 관리
  - `TryLoadFont(string fontKey, out TMP_FontAsset fontAsset)`: 전환 전 스테이징 로드 지원(에셋 미존재 시 `false` 반환, 기존 폰트 유지)
  - `ApplyLoadedFont(string fontKey, TMP_FontAsset fontAsset)`: 활성 폰트 교체 후 등록된 모든 활성 `LocalizedFont`에 즉시 반영
  - `ApplyFontTo(TMP_Text target, bool useLanguageNamesFont = false)`: `target.font = asset;`과 함께 **`target.fontSharedMaterial = asset.material;`**을 명시적으로 함께 교체 (`TextMeshPro/Bitmap` 아틀라스 텍스처 불일치 방지)
  - **메모리 정리**: 이전 언어 폰트와 새 `FontKey`가 다를 경우, 이전 폰트 참조를 해제하고 `Resources.UnloadUnusedAssets()`를 트리거할 수 있도록 구현(`Silver_LangNames`와 현재 활성 폰트는 유지)
  - 파일럿 단계 호환: 대상 `FontKey` 에셋이 아직 `Resources/Localization/Fonts/`에 없는 언어(예: Phase 3 시점의 `Silver_JP`)로 전환 시 크래시 없이 경고 로그를 남기고 기존 폰트를 안전하게 유지

### 4.2 `Assets/Scripts/Localization/LocalizedFont.cs`
- `TMP_Text`와 같은 오브젝트에 부착되는 경량 `MonoBehaviour`
- 직렬화 필드:
  - `[SerializeField] private bool useLanguageNamesFont = false;` — `true`이면 언어 전환과 무관하게 항상 `Silver_LangNames`를 적용(옵션 드롭다운 항목·라벨용)
- 생명주기:
  - `OnEnable()`: `FontManager`에 등록하고 현재 활성 폰트(또는 `Silver_LangNames`)를 즉시 적용(비활성 메뉴 재오픈·씬 전환·동적 프리팹 대응)
  - `OnDisable()`: `FontManager` 등록 해제
  - `RefreshFont()`: `FontManager.ApplyFontTo(targetText, useLanguageNamesFont)` 실행

### 4.3 `LocalizationManager` / `Parser` 전환 순서 고정
언어 변경 시 이벤트 구독 순서에 의존하지 않도록 아래 순서를 명시적으로 보장한다.
1. 대상 언어 CSV(StringText, DialogText) + EN 폴백 CSV + 대상 `TMP_FontAsset`을 임시 버퍼에 로드
2. 필수 CSV 로드 실패 시 즉시 중단하고 기존 언어·폰트 유지 (파일럿 단계에서 아직 미생성된 폰트 에셋은 경고 후 기존 폰트 유지 옵션 허용)
3. `Parser` 데이터(`strings`, `dialogs`, Dictionary)와 `FontManager` 활성 폰트를 원자적으로 교체
4. **등록된 모든 `LocalizedFont`에 새 폰트·머티리얼을 먼저 적용**
5. `OnLanguageChanged` 이벤트 발행(UI 텍스트·레이아웃 갱신)
6. 성공한 언어 ID만 `option.json`에 저장

### 4.4 런타임 동적 생성 `TMP_Text` 연동
`Phase0_CodeAudit.md` 5.1에서 식별된 아래 2개 스크립트의 동적 `TextMeshProUGUI` 생성 지점에 `LocalizedFont`를 부착(또는 `FontManager.ApplyFontTo` 호출)해 런타임 언어 전환 시에도 폰트가 동기화되도록 보강한다.
- `Assets/Scripts/Tutorial/TutorialOverlayUI.cs` (L827-835, L902-912 부근)
- `Assets/Scripts/Tutorial/TutorialVideoUI.cs` (L851-861, L940-950 부근)

### 4.5 `Assets/Editor/Localization/LocalizationFontMigrationTool.cs`
Phase 3 파일럿 적용과 Phase 4 전체 마이그레이션에 공용으로 쓸 수 있는 Editor 도구를 작성한다.
- **메뉴 3종**:
  1. `Tools/Localization/4. Dry-Run Silver Font Migration` — 프로젝트 전체에서 `Silver.asset`(GUID `468fb1cb60ac98247808a58cf5b1ee0d`) 참조 `TMP_Text` 232건을 스캔하고, `LocalizedFont` 부착 예정 목록과 `useLanguageNamesFont = true` 자동 판정 대상을 `Docs/Localization/Font_Migration_DryRun.md`로 출력(파일 무수정)
  2. `Tools/Localization/5. Apply Silver Font Migration (Pilot Only)` — 파일럿 검증용 대표 에셋(예: `Title.unity`, `Option.prefab`, `Menu.prefab`, `DialogUI.prefab`)에만 `LocalizedFont` 부착(이미 부착된 경우 멱등 유지)
  3. `Tools/Localization/6. Apply Silver Font Migration (All Project Assets)` — Phase 4에서 실행할 전체 씬·프리팹 일괄 부착(Phase 3에서는 실행하지 않음)
- **자동 판정 규칙**:
  - `OptionManager`의 `languageDropdown`(Caption Text, Item Text)과 `currentLan`에 연결된 `TMP_Text`는 `useLanguageNamesFont = true`로 자동 설정
  - `DOSGothic SDF`를 사용하는 57개 `TMP_Text`는 엄격히 제외
  - `PrefabUtility.LoadPrefabContents` / `SaveAsPrefabAsset` 및 `EditorSceneManager` 사용, 변경 없는 에셋은 dirty/save하지 않아 불필요한 Git diff 방지

## 5. 테스트 및 정적 검증 (agy 자체 수행)

1. `Assets/Scripts/` 및 `Assets/Editor/Localization/` 전체 컴파일 에러·신규 경고 0건 검증.
2. 단위/스모크 테스트:
   - `FontManager`의 `TryLoadFont` 실패 시 기존 폰트 유지 및 `ApplyFontTo` 호출 시 `font` + `fontSharedMaterial` 동시 갱신 확인
   - 전환 순서 검증: `LocalizedFont` 갱신이 `OnLanguageChanged` 구독자 콜백보다 **항상 먼저** 실행됨을 테스트로 증명
   - `LocalizedFont`의 `useLanguageNamesFont == true`일 때 언어 전환 시에도 `Silver_LangNames` 유지 확인

## 6. 완료 보고 형식 (agy 출력 기준)

1. 추가·수정한 파일 목록 및 컴파일/테스트 통과 결과
2. 동적 생성 `TMP_Text`(`TutorialOverlayUI`, `TutorialVideoUI`) 적용 내역
3. Unity Editor에서 파일럿 적용 및 시각 비교를 수행할 절차 4단계

## 7. 완료 게이트 (Human / Unity Editor 확인)

- [ ] Unity에서 `Silver_Latin.asset`, `Silver_KR.asset`, `Silver_LangNames.asset` 생성 완료 (`TextMeshPro/Bitmap`, `Static`)
- [ ] `4. Dry-Run Silver Font Migration` 리포트에서 Silver 232건 대상 확인 및 `DOSGothic SDF` 57건 제외 확인
- [ ] `5. Apply Silver Font Migration (Pilot Only)` 실행 후 Play Mode에서 EN ↔ KR 전환 테스트
- [ ] Phase 0 기준 스크린샷과 비교해 한글·영문·숫자·입력 아이콘(`font_image`)·행간·픽셀 선명도·드롭다운 자국어 표시(`English`, `日本語`, `한국어`)가 동일한지 확인 후 Phase 3 커밋
