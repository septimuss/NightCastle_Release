# Phase 0: Localization Codebase Audit

> **대상 저장소**: `NightCastle_2026` (`septimuss/NightCastle_Release`)  
> **감사 범위**: 런타임 코드·에셋·씬 무수정(Read-Only) 전수 정적 감사  
> **목적**: Phase 1~5 다국어 데이터 분리 및 `Silver.asset` 폰트 분할의 기준선 확보

---

## 1. 기준 스냅샷

| 항목 | 실제 확인 값 | 근거 파일 |
|---|---|---|
| **Git Commit (`HEAD`)** | `801613f64db6b0b631442f80d629740712a06c18` | `git rev-parse HEAD` |
| **현재 로컬 브랜치** | `main` (선행 조건 `feat/localization-split` 분기 전 상태) | `git branch -a` |
| **Unity 버전** | `6000.3.2f1` (`6000.3.2f1 (a9779f353c9b)`) | `ProjectSettings/ProjectVersion.txt:1-2` |
| **`com.unity.ugui` 버전** | `2.0.0` (`source: builtin`) | `Packages/manifest.json:20`, `Packages/packages-lock.json:282-290` |
| **TextMeshPro 패키지** | 별도 `com.unity.textmeshpro` 항목 없음 (Unity 6부터 `com.unity.ugui` `2.0.0`에 내장 통합) | `Packages/manifest.json:1-56` |
| **Unity Localization 패키지** | `Packages/manifest.json`에 미포함 (`Assets/Locallize/`에 레거시 에셋 파일 6종 잔존) | `Packages/manifest.json:1-56`, `Assets/Locallize/` |
| **TMP 기본 폰트 (`TMP Settings`)** | GUID `468fb1cb60ac98247808a58cf5b1ee0d` (`Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset`) | `Assets/TextMesh Pro/Resources/TMP Settings.asset:27` |
| **TMP 전역 폴백 폰트** | `m_fallbackFontAssets: []` (0개), `m_matchMaterialPreset: 1`, `m_UseModernHangulLineBreakingRules: 0` | `Assets/TextMesh Pro/Resources/TMP Settings.asset:36-37, 52` |
| **`Silver.asset` 로컬 파일 현황** | 139,622,236 bytes (~133.2 MiB), `8192 x 8192` 단일 아틀라스 (`Silver Atlas`) | `Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset:1-16` |
| **CSV 규모** | `StringText.csv`: 헤더 포함 204줄 (데이터 203행, 7컬럼 `Index\|Enum\|EN\|JP\|KR\|CHT\|CHS`)<br>`DialogText.csv`: 헤더 포함 355줄 (데이터 354행, 9컬럼 `Index\|GroupID\|CharacterID\|Emotion\|EN\|JP\|KR\|CHT\|CHS`) | `Assets/Resources/StringText.csv:1-204`<br>`Assets/Resources/DialogText.csv:1-355` |

> **참고**: `StringText.csv`의 203개 키와 `EStringType` (`Assets/Scripts/Data/StringText.cs:13-218`, 203개 멤버)은 1:1 일치한다.

---

## 2. 핵심 클래스 참조 지도

### 2.1 `Parser.strings` 직접 접근 (외부 4개 파일, 10개 라인)

Phase 1~2에서 `Parser.strings` 구조 변경/캡슐화 시 반드시 함께 수정해야 하는 직접 필드 접근 지점이다.

| 파일 경로 | 라인 번호 | 접근 방식 / 특이사항 |
|---|---|---|
| `Assets/Scripts/Event/NarrationController.cs` | 55 | `foreach (var n in Parser.Instance.strings)`로 순회하며 `n.stringId == firstStringId + _add` (`Intro.unity:7787`에서 `firstStringId: 9001`)로 **숫자 ID(`stringId`) 기반 조회**. `Enum` 키가 아닌 정수 ID에 의존하므로 Phase 1~2에서 주의 필요. |
| `Assets/Scripts/Tutorial/TutorialTextFormatter.cs` | 169, 170, 172 | `parser.strings != null`, `parser.strings.Count > 0`, `parser.strings.Exists(x => x != null && x.stringType == enumValue)`로 사전 존재 검증 후 174행에서 `parser.FindStringByEnum(enumName)` 호출. |
| `Assets/Scripts/UI/InputGlyphLabel.cs` | 307, 308, 311 | `parser.strings != null`, `parser.strings.Count > 0`, `parser.strings.Find(x => x != null && x.stringType == enumValue)`로 직접 조회(`FindStringByEnum` 우회). |
| `Assets/Scripts/UI/InputGlyphText.cs` | 167, 168, 171 | `parser.strings != null`, `parser.strings.Count > 0`, `parser.strings.Find(x => x != null && x.stringType == enumValue)`로 직접 조회(`FindStringByEnum` 우회). |

### 2.2 `Parser.dialogs` 직접 접근 (외부 1개 파일, 3개 라인)

| 파일 경로 | 라인 번호 | 접근 방식 / 특이사항 |
|---|---|---|
| `Assets/Scripts/UI/DialogUI.cs` | 91, 97, 373 | 91행: `Parser.Instance.dialogs.Count` 읽기<br>97행: `Parser.Instance.dialogs.Find(x => x.dialogId == _groupId + i)`<br>373행: `SetTalk(int id)`에서 이미 구성한 `dialogList`의 `Message`를 쓰지 않고 `Parser.Instance.dialogs.Find(x => x.dialogId == _data.Index)`로 **재조회** |

### 2.3 `FindStringByEnum` 외부 호출처 (28개 파일, 122개 호출 라인)

| 파일 경로 | 호출 수 | 라인 번호 |
|---|---:|---|
| `Assets/Scripts/DemoEnd.cs` | 1 | L57 |
| `Assets/Scripts/Enemy/EnemyController.cs` | 1 | L181 |
| `Assets/Scripts/Event/EventController.cs` | 1 | L178 |
| `Assets/Scripts/Event/FirstChapelVisit.cs` | 6 | L110, L111, L121, L122, L215, L225 |
| `Assets/Scripts/Event/WaveManager.cs` | 2 | L203, L210 |
| `Assets/Scripts/Item/ItemInfo.cs` | 2 | L47, L48 |
| `Assets/Scripts/Level/ReturnController.cs` | 1 | L38 |
| `Assets/Scripts/Map/MapUI.cs` | 10 | L128, L129, L130, L131, L132, L133, L134, L135, L136, L137 |
| `Assets/Scripts/Npc/NpcController.cs` | 1 | L91 |
| `Assets/Scripts/Npc/TransmissionManager.cs` | 4 | L87, L88, L89, L90 |
| `Assets/Scripts/Tutorial/TutorialTextFormatter.cs` | 1 | L174 (`parser.FindStringByEnum(enumName)`) |
| `Assets/Scripts/UI/DialogUI.cs` | 2 | L356, L360 |
| `Assets/Scripts/UI/DifficultySelectionUI.cs` | 6 | L67, L69, L71, L72, L73, L75 |
| `Assets/Scripts/UI/EndingSceneManager.cs` | 1 | L50 |
| `Assets/Scripts/UI/InnManager.cs` | 9 | L39, L40, L41, L42, L89, L144, L151, L212, L314 |
| `Assets/Scripts/UI/KeySettingManager.cs` | 9 | L44, L45, L46, L47, L48, L49, L50, L51, L88 |
| `Assets/Scripts/UI/LaboratoryManager.cs` | 11 | L93, L94, L95, L96, L207, L258, L282, L301, L302, L352, L361 |
| `Assets/Scripts/UI/LastDaySceneManager.cs` | 1 | L109 |
| `Assets/Scripts/UI/LevelUp.cs` | 2 | L13 (**주의**: `"TXT_LEVEL_UP_QUESTION"`은 `EStringType`에 미존재), L22 |
| `Assets/Scripts/UI/Menu.cs` | 25 | L111~L135 |
| `Assets/Scripts/UI/MenuButtonSlot.cs` | 2 | L19, L20 |
| `Assets/Scripts/UI/OptionManager.cs` | 5 | L193, L194, L195, L196, L247 |
| `Assets/Scripts/UI/SaveSlotUI.cs` | 1 | L419 |
| `Assets/Scripts/UI/SmithManager.cs` | 10 | L92, L93, L94, L95, L206, L258, L277, L278, L333, L342 |
| `Assets/Scripts/UI/SystemMenu.cs` | 4 | L39, L40, L41, L42 |
| `Assets/Scripts/UI/TitleMenu.cs` | 1 | L231 |
| `Assets/Scripts/UI/TutorialTextManager.cs` | 1 | L165 |
| `Assets/Scripts/WorldTime/WorldTimeDisplay.cs` | 2 | L38, L39 |

#### `Parser` 내부 파싱/조회 특이사항 (`Assets/Scripts/Manager/Parser.cs`)
- **Stale 반환 버그 (`Parser.cs:81, 505-514`)**: `findStringText`가 인스턴스 필드로 선언되어 있어 `Enum.TryParse<EStringType>` 실패 시(예: `LevelUp.cs:13`의 미정의 키 `"TXT_LEVEL_UP_QUESTION"`) 직전 성공 호출의 문자열을 그대로 반환한다.
- **NRE 위험 (`Parser.cs:510-511`)**: `strings.Find(...)`가 `null`을 반환하면 `_string.stringText` 접근 시 `NullReferenceException` 발생.
- **CRLF 잔류 (`Parser.cs:399, 402, 433, 436`)**: `\n`으로만 split하고 `\r`을 제거하지 않아, Windows CRLF CSV의 마지막 컬럼(`CHS`: `row[6]`/`row[8]`) 끝에 `\r` 문자가 잔류한다.
- **`Parser.OnLanguageChanged` 외부 구독처 (3개 파일)**:
  - `Assets/Scripts/Tutorial/BibleTutorialController.cs:797, 798, 854`
  - `Assets/Scripts/UI/InputGlyphLabel.cs:340, 341, 351`
  - `Assets/Scripts/UI/InputGlyphText.cs:183, 184, 194`

### 2.4 `EStringType` 외부 참조처 (6개 파일, 코드 14개 라인 + Tooltip 1개)

| 파일 경로 | 라인 번호 | 용도 |
|---|---|---|
| `Assets/Scripts/Data/Item.cs` | 8, 9 | `public EStringType itemName;`, `public EStringType itemDesc;` |
| `Assets/Scripts/Enemy/EnemyController.cs` | 11, 239 | `[SerializeField] public EStringType bossName;` (보스 식별자 및 이름표시 공용 — **씬/프리팹에서 enum int 값으로 직렬화되므로 `EStringType` 기존 멤버 순서 변경 금지**), `if (EStringType.NAME_NIGHTKING == bossName)` |
| `Assets/Scripts/Steam/SteamAchievementManager.cs` | 126, 132, 136, 140, 144, 148, 152 | `RegisterBossKill(EStringType boss)`의 `switch` 분기 키(보스 처치 업적 판별에 사용) |
| `Assets/Scripts/Tutorial/TutorialTextFormatter.cs` | 171 | `Enum.TryParse(enumName, out EStringType enumValue)` |
| `Assets/Scripts/UI/InputGlyphLabel.cs` | 19 (Tooltip), 309 | `Enum.TryParse(localizationKey, out EStringType enumValue)` |
| `Assets/Scripts/UI/InputGlyphText.cs` | 169 | `Enum.TryParse(localizationKey, out EStringType enumValue)` |

*(정의/내부 참조: `Assets/Scripts/Data/StringText.cs:9, 13`, `Assets/Scripts/Manager/Parser.cs:226, 227, 407, 508`)*

### 2.5 `Parser.Instance` 전체 외부 참조 지도 (45개 파일, 활성 205라인 + 주석 1라인)

위 2.1~2.3의 다국어 문자열/대사 참조 외에, `Parser.Instance`는 게임 마스터 데이터·좌표·스프라이트·설정 저장에도 결합되어 있다.

| 구분 | 파일 경로 | 라인 번호 | 참조 멤버 |
|---|---|---|---|
| **언어/옵션 설정** | `Assets/Scripts/UI/OptionManager.cs` | 193-196, 209, 242, 247, 253-254, 256, 261, 268-269, 271, 315-316, 345 | `FindStringByEnum`, `currentLanguage`, `SaveGameConfig`, `StringTextParser` |
| **다국어 문자열/대사 전용** | `DemoEnd.cs` (L57), `EnemyController.cs` (L181), `EventController.cs` (L178), `MapUI.cs` (L128-137), `NpcController.cs` (L91), `TransmissionManager.cs` (L87-90), `DifficultySelectionUI.cs` (L67,69,71-73,75), `EndingSceneManager.cs` (L50), `KeySettingManager.cs` (L44-51,88), `LastDaySceneManager.cs` (L109), `LevelUp.cs` (L13,22), `Menu.cs` (L111-135), `MenuButtonSlot.cs` (L19-20), `SaveSlotUI.cs` (L419), `SystemMenu.cs` (L39-42), `TitleMenu.cs` (L231), `TutorialTextManager.cs` (L165), `WorldTimeDisplay.cs` (L38-39), `NarrationController.cs` (L55), `TutorialTextFormatter.cs` (L167), `InputGlyphLabel.cs` (L305), `InputGlyphText.cs` (L165) | 각 표 참조 | `FindStringByEnum`, `strings` |
| **다국어 + 마스터 데이터 혼용** | `Assets/Scripts/Event/FirstChapelVisit.cs` | 71, 73, 109, 110-111, 120, 121-122, 215, 225 | `itemDict`, `GetSprite`, `itemSprites`, `FindStringByEnum` |
| | `Assets/Scripts/Event/WaveManager.cs` | 183, 193, 203, 210 | `loadPos`, `FindStringByEnum` |
| | `Assets/Scripts/Item/ItemInfo.cs` | 29, 32, 47-48 | `itemDict`, `GetSprite`, `itemSprites`, `FindStringByEnum` |
| | `Assets/Scripts/Level/ReturnController.cs` | 38, 59 | `FindStringByEnum`, `loadPos` |
| | `Assets/Scripts/UI/DialogUI.cs` | 91, 97, 353, 356, 360, 373, 395, 399, 403 | `dialogs`, `characterInfos`, `FindStringByEnum`, `GetSprite`, `faceSprites` |
| | `Assets/Scripts/UI/InnManager.cs` | 39-42, 89, 144, 151, 212, 314, 350 | `FindStringByEnum`, `innPos` |
| | `Assets/Scripts/UI/LaboratoryManager.cs` | 93-96, 200, 207, 258, 282, 301-302, 352, 361, 428 | `FindStringByEnum`, `GetSprite`, `itemSprites`, `labsPos` |
| | `Assets/Scripts/UI/SmithManager.cs` | 92-95, 199, 206, 258, 277-278, 333, 342, 409 | `FindStringByEnum`, `GetSprite`, `itemSprites`, `smithPos` |
| **비-다국어(마스터/좌표/스프라이트 전용)** | `Assets/Scripts/Combat/StatsManager.cs` | 225(주석), 227 | `statsDict` |
| | `Assets/Scripts/Enemy/DropManager.cs` | 19 | `drops` |
| | `Assets/Scripts/Event/StartSceneBootstrapper.cs` | 36 | `introPos` |
| | `Assets/Scripts/Level/ChapelMoveController.cs` | 48 | `loadPos` |
| | `Assets/Scripts/Level/SceneMoveController.cs` | 76, 83, 135 | `chapelInfos`, `sceneMovesDict` |
| | `Assets/Scripts/Manager/DataBase.cs` | 159, 174, 181, 185, 250, 252, 617, 627, 646, 678, 682, 701, 782, 823, 884, 1209, 1219, 1392, 1399 | `initSPRegenInterval`, `itemDict`, `introCharacterId`, `startCharacterId`, `TryGetItemById`, `magicsDict`, `characterInfosDict`, `statsDict`, `expsDict`, `weaponDict` |
| | `Assets/Scripts/Manager/GameStateManager.cs` | 126, 133, 169, 180 | `introPos`, `innPos`, `startPos` |
| | `Assets/Scripts/Manager/NightEnemySpawnManager.cs` | 27 | `nightSpawns` |
| | `Assets/Scripts/Player/PlayerController.cs` | 846, 854, 864 | `GetSprite`, `itemSprites`, `magicsDict` |
| | `Assets/Scripts/Steam/SteamAchievementManager.cs` | 278, 285 | `itemDict` |
| | `Assets/Scripts/Tutorial/BibleTutorialController.cs` | 916, 918 | `itemDict` |
| | `Assets/Scripts/UI/BibleEquipSlot.cs` | 44 | `GetSprite`, `itemSprites` |
| | `Assets/Scripts/UI/FaceDisplay.cs` | 18, 20 | `characterInfos`, `GetSprite`, `faceSprites` |
| | `Assets/Scripts/UI/Inventory.cs` | 86, 108, 140, 165, 209, 223 | `GetSprite`, `itemSprites`, `magics`, `weaponDict` |

---

### 2.6 `DailogData.dialogTextEN` (실제 심볼: `DialogText.dialogTextEN`) 읽기/쓰기 및 직렬화 감사

> **심볼 불일치 발견**: 감사 지침에 표기된 `DailogData.dialogTextEN`은 실제 저장소에 존재하지 않는다.  
> - `UI.Dialogs.DailogData` (`Assets/Scripts/Data/DailogData.cs:16-30`)는 `MonoBehaviour` 팩토리로 직렬화 필드가 없으며 `SetDialogData(...)`가 문자열을 `UI.Dialogs.Dialog.Message` (`DailogData.cs:13`)에 대입한다.  
> - 실제 `dialogTextEN` 필드는 **`DialogText`** (`Assets/Scripts/Data/DialogText.cs:7-16`)에 정의되어 있다. (동일 클래스의 `dialogTextJP`(L14), `dialogTextKR`(L15)는 선언만 존재하고 코드 전체에서 읽기/쓰기 0건.)

| 구분 | 파일 경로 | 라인 번호 | 내용 |
|---|---|---|---|
| **선언** | `Assets/Scripts/Data/DialogText.cs` | 6-16 | `[System.Serializable] public class DialogText` 내부 `public string dialogTextEN;` (L13) |
| **쓰기 (5개 언어 전부 덮어쓰기)** | `Assets/Scripts/Manager/Parser.cs` | 447, 450, 453, 456, 459 | `StringTextParser(int _language)`의 `switch (_language)` `case 0..4`(EN/JP/KR/CHT/CHS) 모두 `_dialog.dialogTextEN = row[4..8]`에 대입. 즉 필드명은 `EN`이지만 실질적으로는 **"현재 선택 언어의 대사 본문"** 슬롯으로 쓰이고 있음. |
| **읽기 #1 (리스트 적재)** | `Assets/Scripts/UI/DialogUI.cs` | 100 | `DialogDataGenerete`에서 `dialogData.SetDialogData(..., _data.dialogTextEN)` 호출해 `Dialog.Message`에 저장 (이후 `SetTalk`에서 사용되지 않음). |
| **읽기 #2 (실제 출력)** | `Assets/Scripts/UI/DialogUI.cs` | 387 | `SetTalk(int id)`에서 L373 `Parser.Instance.dialogs.Find(x => x.dialogId == _data.Index)` 재조회 후 `StartDialog(_dialog.dialogTextEN, _text)`로 전달. |

#### 직렬화 여부 검증
- **C# 직렬화 가능 여부**: `DialogText`에 `[System.Serializable]`이 붙어 있고(`DialogText.cs:6`), `Parser.dialogs`가 `public List<DialogText>`(`Parser.cs:75`)이므로 Unity 직렬화 대상이다.
- **실제 씬/프리팹/에셋 YAML 검사**:
  - `Assets/Scenes/Title.unity:9191`의 `Parser` 컴포넌트에 `dialogs: []` (빈 리스트)로만 직렬화됨.
  - 저장소 전체 `.unity`, `.prefab`, `.asset` 파일에서 `dialogTextEN`, `dialogTextJP`, `dialogTextKR` 키가 직렬화된 사례는 **0건**.
  - `DailogData` 컴포넌트(GUID `eaf22b4ac5d9ae947a8503e42bd2cec4`)는 `Assets/Resources/Prefabs/UI/DialogUI.prefab` (L92, L268, L1243, L1368)에 부착되어 있으나 직렬화 필드가 없다.
- **결론**: Phase 1~2에서 `DialogText.dialogTextEN`을 `text` 등으로 리네이밍하거나 `DailogData` 의존을 정리해도 기존 에셋 직렬화 데이터 손실 위험은 없다.

---

### 2.7 `OptionManager` 호출 흐름 (`Assets/Scripts/UI/OptionManager.cs`)

#### 진입 및 씬/프리팹 배치
- **Title 씬**: `TitleMenu.Start()` (`TitleMenu.cs:47`) → `optionManager.Initialize(menuCanvas, optionBtn)`.  
  `TitleMenu.OnOption()` (`TitleMenu.cs:250-257`) → `MenuBtnToggle(false)`, `OptionBtnToggle(true)` → `TitleMenu.OnConfig()` (`TitleMenu.cs:262-266`) → `optionManager.OnOption()`.
- **인게임 시스템 메뉴**: `SystemMenu.OnEnable()` (`SystemMenu.cs:32`) → `optionManager.Initialize(menuCanvas, configBtn)`.  
  `SystemMenu.OnConfig()` (`SystemMenu.cs:67-72`) → `menu.inSystemMenu = true`, `OptionBtnToggle(false)` → `optionManager.OnOption()`.
- **`languageChangePopup` 직렬화 값**:
  - `Assets/Resources/Prefabs/UI/Option.prefab:4218`: `languageChangePopup: 0` (기본 프리팹은 즉시 적용)
  - `Assets/Scenes/Title.unity:9879-9880`: 프리팹 오버라이드로 `languageChangePopup: 1` (확인 팝업 활성)
  - `Assets/Resources/Prefabs/UI/Menu.prefab:11688`: `languageChangePopup: 1` (확인 팝업 활성)
- **UGUI 이벤트 바인딩**:
  - `TMP_Dropdown.onValueChanged` → `OptionManager.OnDropdownEvent` (`Menu.prefab:23373`, `Option.prefab:1111`)
  - 닫기 버튼 `onClick` → `OptionManager.OnCloseOption` (`Menu.prefab:20025`, `Option.prefab:3431`)

#### 언어 변경·확인·취소·즉시 적용·포커스 복구 전체 흐름

1. **초기화 (`Initialize`, L43-51)**: `menuCanvas`, `startBtn` 캐싱 → `LabelTextSetting()` (L191-201, `CONFIG_LANGUAGE`/`CONFIG_BGM`/`CONFIG_SFX`/`MAP_CLOSE`) → `CurrentLanguageDisplay()` (L203-227) → `LoadVolumeSettings()` (L348-372) → `SetFocusIndicators(false, false)`.
2. **옵션 창 열기 (`OnOption`, L229-236)**: `configBox.SetActive(true)` → `SetFocusIndicators(false, false)` → `CurrentLanguageDisplay()` → `LanguageDropdownSetting()` (L307-319: 3개 옵션 `English(EN)`, `Japanese(JP)`, `Korean(KR)`만 추가, CHT/CHS 주석 처리됨; `languageDropdown.value = dropdownValue = Parser.Instance.currentLanguage`; `languageDropdown.Select()`로 드롭다운에 포커스 부여) → `ApplyCurrentVolumeSettings(false)`.
3. **드롭다운 변경 (`OnDropdownEvent`, L321-324)**: `dropdownValue = languageDropdown.value;`만 임시 갱신(즉시 파싱하지 않음).
4. **옵션 창 닫기 (`OnCloseOption`, L238-280)**: 먼저 `ApplyCurrentVolumeSettings(true)`로 볼륨 저장 후 `dropdownValue != Parser.Instance.currentLanguage` 여부로 분기:
   - **분기 A — 언어 변경 + `languageChangePopup == true` (L244-265)**:
     - `TXT_OPTION_QUESTION` 조회 → `menuCanvas.interactable = false` → `PopupUI.Instance.SetCanvas(menuCanvas).PopupType(PopupType.select).SetMessage(confirmMessage)...Show()`.
     - **확인(`OnYes`, L252-259)**:
       1. `Parser.Instance.currentLanguage = dropdownValue;`
       2. `Parser.Instance.SaveGameConfig(dropdownValue, bgm, sfx);`
       3. `ApplyCurrentVolumeSettings(false);`
       4. `Parser.Instance.StringTextParser(dropdownValue);` → 내부 L466에서 `Parser.OnLanguageChanged?.Invoke(_language)` 발행
       5. `RefreshWorldTimeDisplayLanguage();` (L373-381, `WorldTimeDisplay.RefreshTimeLabels()`)
       6. `CompleteOptionClose();`
     - **취소(`OnNo`, L260-263)**:
       1. `Parser.Instance.SaveGameConfig(Parser.Instance.currentLanguage, bgm, sfx);` (기존 언어 유지)
       2. `CompleteOptionClose();`
   - **분기 B — 언어 변경 + `languageChangePopup == false` 즉시 적용 (L266-274)**:
     - 팝업 없이 `OnYes`와 동일한 6단계를 즉시 실행.
   - **분기 C — 언어 미변경 (L276-279)**:
     - 바로 `CompleteOptionClose();` 호출.
5. **종료 및 포커스 복구 (`CompleteOptionClose`, L282-305)**:
   - `SetFocusIndicators(false, false)` → `LabelTextSetting()` → `CurrentLanguageDisplay()`
   - `menuCanvas.interactable = true; menuCanvas.alpha = 1f;`
   - `PopupUI.Instance.ResetPopup();` — **중요**: `PopupUI.YesResult()`(L141)/`NoResult()`(L156)가 `selectPopup.SetActive(false)` 후 콜백을 실행하므로, 여기서 `ResetPopup()`이 호출되면 `lastSelectedObject = null`, `lastActiveCanvas = null`로 초기화되어(`PopupUI.cs:188-192`), 직후 실행되는 `PopupUI.RestoreUIState()`(`PopupUI.cs:165-178`)가 `startBtn.Select()` 포커스를 덮어쓰지 않는다.
   - `titleMenu != null` → `titleMenu.MenuBtnToggle(true)` (타이틀 메인 버튼 복구)
   - `systemMenu != null` → `systemMenu.OptionBtnToggle(true)` (시스템 메뉴 버튼 4종 복구)
   - `startBtn.Select();` (Title에서는 `optionBtn`, SystemMenu에서는 `configBtn`으로 포커스 복구)
   - `configBox.SetActive(false);`
   - `Inventory.Instance != null` → `Inventory.Instance.menu.StringParsing();`, `Inventory.Instance.menu.inSystemMenu = false;`

#### `OptionManager` 감사 특이사항 (Phase 2~4 참고)
- **CHT/CHS 비활성 주석**: `CurrentLanguageDisplay()` (L220-225) 및 `LanguageDropdownSetting()` (L313-314)에 `case 3`(CHT), `case 4`(CHS)가 주석 처리되어 있으며, `Parser.StringTextParser()` (L419-424, L455-460)는 이미 0~4(5개 언어)를 파싱한다.
- **언어 변경 직후 미갱신 UI**: `CompleteOptionClose()`가 `OptionManager.LabelTextSetting()`, `WorldTimeDisplay.RefreshTimeLabels()`, `Inventory.Instance.menu.StringParsing()`과 `Parser.OnLanguageChanged` 구독자(`InputGlyphLabel`, `InputGlyphText`, `BibleTutorialController`)만 갱신하며, **`SystemMenu.LabelTextSetting()`은 즉시 재호출되지 않아** 시스템 메뉴 4개 버튼(`SYS_GAME_CONFIG` 등)은 `OnSystemOpen()` 재진입 전까지 이전 언어 텍스트가 남는다.

---

### 2.8 `DialogUI` 조회 로직 및 타이핑/건너뛰기 구조 (`Assets/Scripts/UI/DialogUI.cs`)

#### 1) `GroupID + 순번` 조회 로직
- **생성 단계 (`DialogDataGenerete(int _groupId, bool _value, Action? action = null)`, L78-108)**:
  - `int length = Parser.Instance.dialogs.Count;` (L91), `add = 1; talkGroupIndex = _groupId;` (L92-93).
  - `for (int i = 0; length >= i; i++)` (L95) 안에서 매 반복마다 `Parser.Instance.dialogs.Find(x => x.dialogId == _groupId + i)` (L97) 수행 → **O(N²) 선형 탐색** (`dialogs.Count = 354` 기준 1회 호출당 최대 ~125,000회 비교).
  - `_data != null && _data.dialogGroupId == _groupId` (L98) 조건을 만족하는 행만 `dialogList.Add(dialogData.SetDialogData(...))` (L100)에 적재.
- **표시 단계 (`ShowDialog`, L222-228)**:
  - `currentDialogId = talkGroupIndex + add;` (`add`는 `1`부터 시작하므로 그룹 ID `1000`이면 `1001, 1002, ...` 순번을 가정).
  - `SetName(currentDialogId)` (L347-364), `SetFace(currentDialogId)` (L389-408), `SetTalk(currentDialogId)` (L365-388) 순차 호출.
  - `SetTalk(int id)`는 `dialogList`의 `_data.Message`를 사용하지 않고 L373에서 `Parser.Instance.dialogs.Find(x => x.dialogId == _data.Index)`로 다시 찾아 `StartDialog(_dialog.dialogTextEN, _text)` (L387) 호출.
- **종료 조건 및 갭 취약성 (`DialogNext`, L249-257)**:
  - `if (dialogList.Count == add)`이면 `BeginDialogEnd()`, 아니면 `add++` 후 `ShowDialog()`.
  - 따라서 특정 그룹 내 `dialogId`가 `_groupId + 1, _groupId + 2, ...` 연속 정수가 아니면 `currentDialogId`가 누락되어 빈 대사가 출력된다.
- **주요 호출처**: `DialogManager.cs:46-47`, `NPCDialogManager.cs:30-31` (경유: `InnManager.cs:83`, `LaboratoryManager.cs:111`, `SmithManager.cs:110`, `TransmissionManager.cs:217`), `BehaviourDialog.cs:20, 24, 57`, `BossEventController.cs:50, 94`, `EndChapelEvent.cs:62, 95, 143, 162, 183, 199, 216, 228`, `EventController.cs:54, 90, 120, 138`, `FirstChapelEvent.cs:42, 69`, `FirstChapelVisit.cs:68, 96, 131-132`, `SaberRoom.cs:19, 48`, `SecondChapelEvent.cs:17, 28`, `StartEvent.cs:40, 87, 102, 119`, `RebeccaDialog.cs:37-38`.

#### 2) `char` 단위 타이핑 및 `{GLYPH:...}` 이원화 처리 (`StartDialog`, L109-220)
- `StartDialog(string _dialog, TMP_Text _text)`는 `raw.IndexOf("{GLYPH:", StringComparison.Ordinal) >= 0` 여부(L133)로 두 경로로 분기한다.
  - **경로 A — 일반 대사 (`{GLYPH:` 미포함, L145-171)**:
    - 기존 `InputGlyphText`가 있으면 `Clear()`, `_text.maxVisibleCharacters = int.MaxValue`, `_text.text = ""` 초기화 후 `TypeSentence(raw, _text)` 실행.
    - `TypeSentence` (L157-171): `foreach (char letter in sentence)`로 `letter == '/' ? "\n" : letter`를 `_text.text += ...`로 **문자 1개씩 문자열 누적**하며 `WaitForSecondsRealtime(typingSpeed)` (`0.05f`) 대기.
    - **Phase 2~5 리스크**: `_text.text +=` 방식은 (1) TMP 리치 텍스트 태그(`<color>`, `<sprite>` 등)가 타이핑 도중 깨진 태그 문자열로 노출됨, (2) 매 글자마다 문자열 힙 할당 + TMP 메쉬 전체 재구성 발생, (3) UTF-16 서로게이트 페어(BMP 외 한자/기호) 분할 가능성 존재.
  - **경로 B — `{GLYPH:...}` 토큰 포함 대사 (L135-144, L173-220)**:
    - `ReplaceDialogLineBreaksOutsideGlyphTokens(raw)` (L190-220)로 `{GLYPH:Player/Move}` 내부 `/`는 보존하고 외부 `/`만 `\n`으로 변환.
    - `InputGlyphText.AttachOrGet(_text).SetTemplate(lineBrokenTemplate)` → `_text.ForceMeshUpdate()` → `_text.textInfo.characterCount` 산출 → `_text.maxVisibleCharacters = 0` 설정.
    - `TypeGlyphSentence` (L173-188): `_text.maxVisibleCharacters`를 `1`부터 `totalVisibleChars`까지 `typingSpeed` 간격으로 증가시키고 완료 시 `int.MaxValue` 복원.

#### 3) 건너뛰기(Skip) 처리 구조
| 입력/트리거 경로 | 호출 메서드 | 동작 |
|---|---|---|
| `nextButton.onClick` (`DialogUI.prefab:885`) | `DialogUI.DialogNext()` (L229-258) | `isTyping == true`이면 `SkipByDialogId(currentDialogId, false)`로 **현재 문장 즉시 완성만 수행**(원-탭 다음 대사 진행 방지). `isTyping == false`이면 다음 대사(`add++`) 또는 `BeginDialogEnd()`. |
| `InputManager.OnConfirm` (`InputManager.cs:738-744`)<br>`InputManager.OnSkip` (`InputManager.cs:806-817`) | `DialogUI.SkipByDialogId(currentDialogId, false)` (L281-321) | `typingRoutine` 중단 후, `{GLYPH:` 포함 시 `InputGlyphText.SetTemplate` + `maxVisibleCharacters = int.MaxValue`, 일반 문장 시 `currentText.text = currentFullSentence.Replace("/", "\n")` 즉시 완성. `isTyping = false`, `nextButton` 표시·포커스. (`advanceToNext == true` 경로는 코드 내 외부 호출 없음.) |
| `InputManager.OnSkipDialogId` (`InputManager.cs:819-830`) | `DialogUI.SkipCurrentDialogId()` (L324-345) | 현재 진행 중인 **대화 그룹 전체를 즉시 종료**하고 `BeginDialogEnd()` → `DialogEnd()` (`WaitForEndOfFrame` 후 `mDialogEndAction?.Invoke()`, `SetActive(false)`). |

---

## 3. 하드코딩 UI 문자열 스캔 (`Assets/Scripts/`)

`Assets/Scripts/` 전체 323개 C# 스크립트를 전수 스캔하여 `StringText.csv`·`DialogText.csv`를 거치지 않고 `TMP_Text`, `TMP_Dropdown`, `PopupUI` 등에 직접 대입되거나 폴백으로 노출되는 문자열을 분류했다.

### 3.1 고정 UI 문자열 (항상 노출 — 16건)

| # | 파일 경로 | 라인 | 대상 컴포넌트/API | 하드코딩 문자열 / 표현식 | 비고 |
|---:|---|---:|---|---|---|
| 1 | `Assets/Scripts/UI/Inventory.cs` | 211 | `bibleCost.text` (`TMP_Text`) | `"Cost: " + bible.cost.ToString()` | 바이블 선택 시 |
| 2 | `Assets/Scripts/UI/Inventory.cs` | 212 | `bibleLevel.text` (`TMP_Text`) | `"Level: " + currentLevel.ToString()` | 바이블 선택 시 |
| 3 | `Assets/Scripts/UI/Inventory.cs` | 221 | `weaponLevel.text` (`TMP_Text`) | `"Level: " + currentLevel.ToString()` | 무기 선택 시 |
| 4 | `Assets/Scripts/UI/Inventory.cs` | 226 | `weaponStats.text` (`TMP_Text`) | `$"ATK: {weaponData.atkValue} / DEF: {weaponData.defValue}"` | 무기 선택 시 |
| 5 | `Assets/Scripts/UI/LaboratoryManager.cs` | 215 | `levelText.text` (`TMP_Text`) | `(currentLevel >= MaxBibleLevel) ? "Lv:MAX" : $"Lv:{currentLevel}"` | 바이블 강화 목록 |
| 6 | `Assets/Scripts/UI/LaboratoryManager.cs` | 225 | `costText.text` (`TMP_Text`) | `"-"` | 최대 레벨 시 비용 표기 |
| 7 | `Assets/Scripts/UI/LaboratoryManager.cs` | 384 | `currentSoulText.text` (`TMP_Text`) | `$"Souls: {DataBase.Instance.currentSoul}"` | 연구소 보유 소울 |
| 8 | `Assets/Scripts/UI/SmithManager.cs` | 214 | `levelText.text` (`TMP_Text`) | `$"Lv:{currentLevel}"` | 무기 강화 목록 |
| 9 | `Assets/Scripts/UI/SmithManager.cs` | 364 | `currentSoulText.text` (`TMP_Text`) | `$"Souls: {DataBase.Instance.currentSoul}"` | 대장간 보유 소울 |
| 10 | `Assets/Scripts/UI/Menu.cs` | 333 | `topBarText.text` (`TMP_Text`) | `"MENU"` | 서브메뉴 복귀 시 상단 타이틀 |
| 11 | `Assets/Scripts/UI/OptionManager.cs` | 212, 215, 218 | `currentLan.text` (`TMP_Text`) | `"English(EN)"`, `"Japanese(JP)"`, `"Korean(KR)"` (L221, L224에 CHT/CHS 주석) | 현재 언어 표시 라벨 |
| 12 | `Assets/Scripts/UI/OptionManager.cs` | 310-312 | `languageDropdown.options` (`TMP_Dropdown`) | `"English(EN)"`, `"Japanese(JP)"`, `"Korean(KR)"` (L313-314에 CHT/CHS 주석) | 언어 드롭다운 항목 |
| 13 | `Assets/Scripts/Resolution/ResolutionController.cs` | 57-58 | `screenModeDropdown` (`TMP_Dropdown`) | `"Windowed"`, `"Fullscreen"` | 화면 모드 드롭다운 |
| 14 | `Assets/Scripts/Resolution/ResolutionController.cs` | 42 | `resolutionDropdown` (`TMP_Dropdown`) | `$"{mgr.Presets[i].width} x {mgr.Presets[i].height}"` (기본 라벨: `ResolutionManager.cs:27-29` `"1280 x 720"`, `"1600 x 900"`, `"1920 x 1080"`) | 해상도 프리셋 |
| 15 | `Assets/Scripts/WorldTime/DayDisplayManager.cs` | 47 | `dayText.text` (`TMP_Text`) | `"DAY " + days.ToString()` | 일자 전환 배너 (`LABEL_DAY` 미사용) |
| 16 | `Assets/Scripts/UI/PopupUI.cs` | 13 | `Popup.Message` 초기값 | `"Message"` | `SetMessage` 미호출 시 기본값 |

### 3.2 날짜/시간 및 숫자 포맷 (5건)

| # | 파일 경로 | 라인 | 대상 | 포맷 문자열 | 로캘 영향 |
|---:|---|---:|---|---|---|
| 1 | `Assets/Scripts/UI/SaveSlotUI.cs` | 158 | `view.dateText.text` | `summary.LastWriteTime.ToString("yyyy/MM/dd")` | 시스템 `CurrentCulture`의 날짜 구분자(`/`) 영향 가능 (`InvariantCulture` 미지정) |
| 2 | `Assets/Scripts/UI/SaveSlotUI.cs` | 159 | `view.timeText.text` | `summary.LastWriteTime.ToString("HH:mm")` | 24시간제 고정 (`InvariantCulture` 미지정) |
| 3 | `Assets/Scripts/UI/LaboratoryManager.cs` | 303 | `PopupUI.SetMessage` | `string.Format(template, enhanceCost.ToString("N0"))` | OS 로캘의 천단위 구분자 적용 |
| 4 | `Assets/Scripts/UI/SmithManager.cs` | 279 | `PopupUI.SetMessage` | `string.Format(template, enhanceCost.ToString("N0"))` | OS 로캘의 천단위 구분자 적용 |
| 5 | `Assets/Scripts/WorldTime/WorldTimeDisplay.cs` | 33-34, 43-44 | `time.SetText`, `days.SetText` | `Hours.ToString() + hour`, `days.ToString() + day` | 숫자+단위 어순 고정 (`StringText.csv`의 `LABEL_HOUR`, `LABEL_DAY` 결합) |

*(참고: UI 비노출 파일명 포맷 `ScreenshotCapture.cs:22` `yyyyMMdd_HHmmss`, 디버그 OnGUI `SteamDebugHUD.cs:221` `yyyy-MM-dd HH:mm:ss`는 실게임 TMP UI 아님)*

### 3.3 입력 키 이름 및 글리프 폴백 (6개 지점)

| # | 파일 경로 | 라인 | 대상 / 메서드 | 하드코딩 문자열 / 동작 |
|---:|---|---:|---|---|
| 1 | `Assets/Scripts/BindingButton.cs` | 29, 98, 105, 133, 148-152 | `tmpText.text` (`TextMeshProUGUI`) | 미바인딩 시 `emptyPlaceholder = "Unbound"`, 컴포지트 결합 `" + "`, 키 이름은 `InputControlPath.ToHumanReadableString(..., OmitDevice \| UseShortNames)` 영문 출력 |
| 2 | `Assets/Scripts/Manager/InputGlyphManager.cs` | 190-235 | `FallbackReadableNames` (42개 매핑) | 스프라이트 누락 시 영문 키명 폴백 (`"Space"`, `"Up"`, `"Down"`, `"Left"`, `"Right"`, `"LShift"`, `"LCtrl"`, `"Esc"`, `"Backspace"`, `"D-Pad"`, `"LStick"`, `"RStick"`, `"Start"`, `"Select"` 등) |
| 3 | `Assets/Scripts/Manager/InputGlyphManager.cs` | 471, 1522, 1582, 1656, 1695-1698 | `GetGlyphMarkup` 계열 → `TMP_Text` | `"<noparse>[Unbound]</noparse>"`, `"<noparse>[Arrows]</noparse>"`, `"?"`, `InputControlPath.ToHumanReadableString(...)` |
| 4 | `Assets/Scripts/Tutorial/TutorialBindingFormatter.cs` | 56, 61, 66, 71, 145, 150, 155, 160 | 기본 매개변수 `fallbackLabel` | `"Menu"`, `"Bible"`, `"Cancel"`, `"Confirm"` |
| 5 | `Assets/Scripts/UI/Menu.cs` | 168-169, 177-178 | `InputGlyphLabel.GlyphEntry` fallback | `"Confirm"`, `"Cancel"` (키: `KEY_CONFIRM`, `KEY_CANCEL`) |
| 6 | `Assets/Scripts/Map/MapUI.cs` | 187-188, 193, 199-200, 211-212, 236, 241, 246 | `InputGlyphLabel.GlyphEntry` fallback / separator | `"Navigation"`, `"Zoom In / Zoom Out"`, `"Close"`, `"Confirm"`, `"Cancel"`, 구분자 `" / "` |

### 3.4 로컬라이제이션 폴백 문자열 (CSV 미로드 또는 빈 셀 시 노출 — 6개 파일, 23건)

| # | 파일 경로 | 라인 | 조건 / 키 | 하드코딩 폴백 문자열 | 위험도 |
|---:|---|---:|---|---|---|
| 1 | `Assets/Scripts/UI/LaboratoryManager.cs` | 259-260 | `TXT_LAB_MAX_LEVEL`이 빈 문자열일 때 | `"최대 레벨에 도달해 더 이상 레벨업할 수 없습니다."` | **높음** — 현재 `StringText.csv:65`의 **CHT/CHS 셀이 비어 있어 중국어 모드에서 한국어 노출** |
| 2 | `Assets/Scripts/UI/InnManager.cs` | 317 | `TXT_INN_SAVED` / `TXT_SAVE_FAILED` 빈 문자열 시 | `"Your game has been saved."`, `"Failed to save the game."` | 낮음 (5개 언어 셀 모두 채워져 있음) |
| 3 | `Assets/Scripts/UI/TitleMenu.cs` | 195, 211 | `TXT_SAVE_FAILED` / `TXT_SAVE_LOAD_FAILED` 예외·빈 문자열 시 | `"Failed to save the game."`, `"Failed to load the game."` | 낮음 |
| 4 | `Assets/Scripts/UI/SaveSlotUI.cs` | 131-134, 300, 407, 409, 411 | `BTN_CLOSE`, `TXT_SAVE_SLOT_*`, `TXT_SAVE_LOAD_FAILED` | `"Close"`, `"Empty"`, `"LEVEL {0}"`, `"Failed to load the game."`, `"Overwrite slot {0}?"`, `"Select New Game Slot"`, `"Select Continue Slot"`, `"Select Save Slot"` (8건) | 낮음 |
| 5 | `Assets/Scripts/Tutorial/TutorialTextFormatter.cs` | 13, 18, 22-23, 28, 32, 38, 44, 50, 96, 111-119 | `TXT_TUTO_BIBLE_STEP_1..8`, `ITEM_NAME_25`, `TXT_TUTO_VIDEO_CONFIRM`, `TXT_TUTO_DIR_*` | 영문 튜토리얼 문구 10건 + `"Holy Ray"` + `"Up (↑)"`, `"Right (→)"`, `"Down (↓)"`, `"Left (←)"` (총 14개 리터럴; 화살표 `↑→↓←` 포함) | 낮음 (CSV 5개 언어 채워져 있음) |
| 6 | `Assets/Scripts/DemoEnd.cs` | 62 | `Parser` 예외 시 | `"(no stringId)"` 또는 `stringId` 원문 | 낮음 |

### 3.5 크레딧 문자열 (`Graphics: 刹那` 등) 검증 결과

- **`Assets/Scripts/` 내 하드코딩 여부**: **없음 (0건)**.  
  크레딧 문자열은 `EndingController.cs:20` → `EndingSceneManager.cs:50` (`Parser.Instance.FindStringByEnum(stringIds[i])`) 경로로 `StringText.csv`에서 로드되며, `Assets/Scenes/Ending.unity:316-321` 및 `Assets/Scenes/Timeover.unity:830-835`의 `endingStringIDs`에 `TXT_ENDING_1`~`TXT_ENDING_5`가 등록되어 있다.
- **Phase 3 폰트 분할 핵심 위험 (`Assets/Resources/StringText.csv:50-54`)**:
  - `2038 | TXT_ENDING_1`: `Planning & Scenario: Septimus` / `企画 シナリオ：Septimus` / `기획&시나리오 : Septimus` / `企劃＆劇本：Septimus` / `企划＆剧本：Septimus`
  - `2039 | TXT_ENDING_2`: **`Graphics: 刹那`** (EN) / **`グラフィック：刹那`** (JP) / **`그래픽 : 刹那`** (KR) / **`圖像：刹那`** (CHT) / **`美术：刹那`** (CHS)
  - `2040 | TXT_ENDING_3`: `Programming: agla78` / ...
  - `2041 | TXT_ENDING_4`: `Music: Septimus` / ...
  - `2042 | TXT_ENDING_5`: `THANK YOU FOR PLAYING!` / ...
  - **`StringText.csv`(203행)와 `DialogText.csv`(354행) 전체에서 EN/KR 컬럼에 한자(`刹那`, U+5239·U+90A3)가 포함된 유일한 행이 `TXT_ENDING_2`이다.** Phase 3에서 언어별 폰트 아틀라스를 분리할 때 EN/KR 전용 아틀라스에 `刹那` 글리프를 명시 포함하거나 공용 폴백 전략을 세우지 않으면 크레딧에서 두부(`□□`)가 발생한다.

### 3.6 (참고) 비-TMP 디버그 UI (`OnGUI`)
- `Assets/Scripts/Steam/SteamDebugHUD.cs` (L94-117, L190-267): `GUI`/`GUILayout` 기반 개발용 업적 디버거. 한국어 하드코딩 문자열 및 `DateTimeOffset` `"yyyy-MM-dd HH:mm:ss"` 포맷(L221)을 포함하나 `TMP_Text`/`UnityEngine.UI.Text` 런타임 UI에는 해당하지 않는다.

---

## 4. 빈 셀 15행 호출부 대조

`StringText.csv`와 `DialogText.csv` 전체를 전수 검사한 결과, 빈 언어 셀이 존재하는 행은 아래 15행이 전부이며, 이 중 **13행은 실제 코드·씬에서 활성 호출**되고 **2행은 미사용**이다.

### 요약
- **전체 대상**: 15행 (UI 3행 + Dialog 12행)
- **활성 호출**: **13행** (UI 1행 + Dialog 12행) — 이 중 Dialog 2행(`4311`, `5301`)은 테스트용 플레이스홀더 텍스트가 실제 씬에 연결됨
- **미사용**: **2행** (UI `TXT_TUTO_BIBLE`, `TXT_INN_QUESTION_ALERT`)

### 상세 대조표

| 구분 | ID / 키 | CSV 위치 | 빈 컬럼 | 호출 여부 | 실제 호출부 (코드 / 씬 / 프리팹 근거) | 비고 |
|---|---|---|---|---|---|---|
| **UI** | `2020` / `TXT_TUTO_BIBLE` | `StringText.csv:32` | **JP, KR** | **미사용** | `StringText.cs:45` enum 정의만 존재. C#·씬·프리팹 참조 0건.<br>*(참고: `Chapel.unity:13005, 13015, 13066~13162`의 `2020`은 `DialogText.csv` GroupID로 무관)* | 신규 `BibleTutorialController` + `TXT_TUTO_BIBLE_STEP_1~8`으로 대체된 레거시 키 |
| **UI** | `2053` / `TXT_LAB_MAX_LEVEL` | `StringText.csv:65` | **CHT, CHS** | **활성 호출** | `Assets/Scripts/UI/LaboratoryManager.cs:258` (`currentBibleLevel >= MaxBibleLevel(10)`일 때 호출) | L259-260에 한국어 하드코딩 폴백이 있어 CHT/CHS에서 한국어 출력됨 |
| **UI** | `2054` / `TXT_INN_QUESTION_ALERT` | `StringText.csv:66` | **CHT, CHS** | **미사용** | `StringText.cs:79` enum 정의만 존재. `InnManager.cs` 포함 C#·씬·프리팹 참조 0건. | `InnManager.OnRest()`는 `TXT_INN_QUESTION_LASTDAY`(L144)와 `TXT_INN_QUESTION`(L151)만 사용 |
| **Dialog** | `4011` (`Group 4010`, Char `902`) | `DialogText.csv:280` | **CHT, CHS** | **활성 호출** | `Assets/Scenes/Smith.unity:2247` (`SmithManager.byeDialogId: 4010`) → `SmithManager.cs:139` (`OnLeaveButtonClicked`) → `NPCDialogManager.ShowUIDialog` (`SmithManager.cs:110`) | 세레네(대장간) 퇴장 대사 |
| **Dialog** | `4301` (`Group 4300`, Char `902`) | `DialogText.csv:295` | **CHT, CHS** | **활성 호출** | `Assets/Scenes/Smith.unity:2246` (`SmithManager.talkDialogId: 4300`) → `SmithManager.cs:131` (`OnTalkButtonClicked`) | 세레네 기본 대화 1/3 |
| **Dialog** | `4302` (`Group 4300`, Char `902`) | `DialogText.csv:296` | **CHT, CHS** | **활성 호출** | 동일 (`Smith.unity:2246`, `Group 4300` 연속 ID `+2`) | 세레네 기본 대화 2/3 |
| **Dialog** | `4303` (`Group 4300`, Char `902`) | `DialogText.csv:297` | **CHT, CHS** | **활성 호출** | 동일 (`Smith.unity:2246`, `Group 4300` 연속 ID `+3`) | 세레네 기본 대화 3/3 |
| **Dialog** | `4311` (`Group 4310`, Char `902`) | `DialogText.csv:298` | **CHT, CHS** | **활성 호출 (조건부)** | `Assets/Scenes/Smith.unity:2261-2272` (`NPCDialogManager.dialogRules[0]`: `baseDialogGroupId: 4300`, `contextKey: Serene`, `overrideDialogGroupId: 4310`, `priority: 101`, 조건 `WeaponLevelAtLeast(28)` item `15`(twohands) `>= 5`) | **주의**: EN/JP/KR 모두 `"weapon level 5 test"` 플레이스홀더 상태 |
| **Dialog** | `5011` (`Group 5010`, Char `903`) | `DialogText.csv:300` | **CHT, CHS** | **활성 호출** | `Assets/Scenes/Laboratory.unity:2249` (`LaboratoryManager.byeDialogId: 5010`) → `LaboratoryManager.cs:140` (`OnLeaveButtonClicked`) → `NPCDialogManager.ShowUIDialog` (`LaboratoryManager.cs:111`) | 라시드(연구소) 퇴장 대사 |
| **Dialog** | `5301` (`Group 5300`, Char `903`) | `DialogText.csv:313` | **CHT, CHS** | **활성 호출** | `Assets/Scenes/Laboratory.unity:2248` (`LaboratoryManager.talkDialogId: 5300`) → `LaboratoryManager.cs:132` (`OnTalkButtonClicked`) (오버라이드 규칙 미일치 시 기본 실행) | **주의**: EN/JP/KR 모두 `"talk base"` 플레이스홀더 상태 |
| **Dialog** | `5311` (`Group 5310`, Char `903`) | `DialogText.csv:314` | **CHT, CHS** | **활성 호출 (조건부)** | `Assets/Scenes/Laboratory.unity:2263-2274` (`NPCDialogManager.dialogRules[0]`: `"have heal"`, `baseDialogGroupId: 5300`, `contextKey: Rashid`, `overrideDialogGroupId: 5310`, `priority: 102`, 조건 `HasItem(25)` item `26`(heal)) | 라시드 치유의 기도 보유 시 대화 1/2 |
| **Dialog** | `5312` (`Group 5310`, Char `903`) | `DialogText.csv:315` | **CHT, CHS** | **활성 호출 (조건부)** | 동일 (`Laboratory.unity:2266`, `Group 5310` 연속 ID `+2`) | 라시드 치유의 기도 보유 시 대화 2/2 |
| **Dialog** | `5351` (`Group 5350`, Char `903`) | `DialogText.csv:316` | **CHT, CHS** | **활성 호출 (조건부)** | `Assets/Scenes/Laboratory.unity:2275-2286` (`NPCDialogManager.dialogRules[1]`: `"has enhance "`, `baseDialogGroupId: 5300`, `contextKey: Rashid`, `overrideDialogGroupId: 5350`, `priority: 106`, 조건 `HasItem(25)` item `30`(enhance)) | 라시드 희생 보유 시 대화 1/3 |
| **Dialog** | `5352` (`Group 5350`, Char `903`) | `DialogText.csv:317` | **CHT, CHS** | **활성 호출 (조건부)** | 동일 (`Laboratory.unity:2278`, `Group 5350` 연속 ID `+2`) | 라시드 희생 보유 시 대화 2/3 |
| **Dialog** | `5353` (`Group 5350`, Char `903`) | `DialogText.csv:318` | **CHT, CHS** | **활성 호출 (조건부)** | 동일 (`Laboratory.unity:2278`, `Group 5350` 연속 ID `+3`) | 라시드 희생 보유 시 대화 3/3 |

---

## 5. Phase 1~5 이행 시 추가 확인 사항

1. **런타임 동적 `TMP_Text` 생성 지점**: `TutorialOverlayUI.cs:827-835, 902-912` 및 `TutorialVideoUI.cs:851-861, 940-950`는 런타임에 `TextMeshProUGUI`를 코드로 생성하고 `InGameUIManager.Instance.tutorialText.font` 또는 `TMP_Settings.defaultFontAsset`을 할당한다. Phase 3~4의 폰트 교체/바인딩 설계 시 프리팹·씬 배치 오브젝트 외에 동적 생성 `TMP_Text`도 포함해야 한다.
2. **작업 전 선행 조건 확인**: 현재 워크스페이스는 `main` 브랜치 상태이며, `Assets/Sounds/BGM/*.mp3` 16개 파일에 기존 로컬 변경이 존재한다. Phase 1 진입 전 `feat/localization-split` 브랜치 분기 및 LFS 상태 정리가 필요하다.
