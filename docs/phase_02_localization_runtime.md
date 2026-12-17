# PHASE_02_Localization_Runtime.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: 기존 `Silver.asset` 폰트와 씬·프리팹을 건드리지 않은 상태에서, **언어별 분리 CSV 로딩·EN 폴백·`LanguageConfig.csv` 기반 옵션 드롭다운**으로 런타임을 전환한다.
- **선행 조건**: `PHASE_01` 검증 완료(`Validation_Report.md` Error 0건), `Docs/Localization/Phase0_CodeAudit.md` 확보

## 1. 절대 제약 (Guardrails)

1. **브랜치 확인**: 작업 시작 전 현재 브랜치가 `main`이라면 `git checkout -b feat/localization-split`으로 분기해 Phase 2 변경을 격리한다.
2. **에셋·씬 무수정**: `.unity`, `.prefab`, `.asset`, `.mat` 파일은 수정하지 않는다. 폰트 교체(`Silver_Latin`, `Silver_KR`, `Silver_JP`, `Silver_LangNames`)는 Phase 3에서 진행한다.
3. **레거시 원본 보존**: `Assets/Resources/StringText.csv`, `Assets/Resources/DialogText.csv`는 Phase 5 정리 전까지 삭제·이동하지 않는다.
4. **비-다국어 기능 보존**: `Parser.cs`의 마스터 데이터(`itemDict`, `statsDict`, `magicsDict`, `weaponDict`, 좌표, 스프라이트 등)와 `option.json`의 볼륨·`bindingsJson` 저장 구조는 변경하지 않는다.
5. **`EStringType` 순서 고정**: `EnemyController.bossName` 등 씬·프리팹에 int로 직렬화되어 있으므로 `EStringType` 기존 멤버의 이름과 순서를 절대 변경하지 않는다.

## 2. 구현 항목

### 2.1 신규 데이터 모델 및 매니저

1. **`Assets/Scripts/Localization/LanguageDefinition.cs`**
   - `ID` (`int`), `Code` (`string`), `DisplayName` (`string`), `FontKey` (`string`), `Enabled` (`bool`)
   - `Assets/Resources/Localization/LanguageConfig.csv`를 헤더 이름 기준으로 파싱하는 정적 로더 포함(UTF-8 BOM 제거, CRLF/LF 처리).
2. **`Assets/Scripts/Localization/LocalizationManager.cs`** (또는 `Parser`와 순환 의존 없는 경량 런타임 서비스)
   - `LanguageConfig.csv` 로드 및 활성 언어 목록(`Enabled == true`) 제공
   - 영구 ID(`0..4`) 조회 및 `TryGetById(int id, out LanguageDefinition def)` 제공
   - 저장된 ID가 존재하지 않거나 `Enabled == false`일 때 안전한 기본 언어(`EN`, ID `0`)로 진입
   - 언어 변경 단일 경로 제공: 대상 언어 2개 CSV + `EN` 폴백 CSV를 **임시 버퍼에 먼저 로드**한 뒤 성공 시에만 `Parser` 데이터를 원자적으로 교체하고 `OnLanguageChanged` 발행. 파일 누락/파싱 오류 시 기존 언어를 유지하고 에러 로그 출력.

### 2.2 `Assets/Scripts/Manager/Parser.cs` 리팩터링

감사(`Phase0_CodeAudit.md` 2.1~2.6)에서 확인된 실제 결합과 버그를 모두 해소한다.

- **공개 API 하위 호환 유지**: `Parser.Instance`, `currentLanguage`, `strings`, `dialogs`, `OnLanguageChanged`, `FindStringByEnum(string)`, `SaveGameConfig(...)`, `StringTextParser(int)` 시그니처 유지
- **분리 CSV 로딩**: `Assets/Resources/Localization/{Code}/StringText.csv`(`Index|Enum|Text`)와 `DialogText.csv`(`Index|GroupID|CharacterID|Emotion|Text`)를 헤더 코드 기준으로 파싱
  - BOM 제거, CRLF(`\r`) 완벽 제거(기존 `Parser.cs:399, 402, 433, 436`의 `CHS` 끝 `\r` 잔류 버그 해결)
  - `Parser.strings`와 `Parser.dialogs` 리스트도 계속 동기화해 아래 기존 직접 접근 지점이 깨지지 않게 유지:
    - `NarrationController.cs:55` (정수 `stringId == 9001 + _add` 조회)
    - `TutorialTextFormatter.cs:169-172`
    - `InputGlyphLabel.cs:307-311`, `InputGlyphText.cs:167-171`
    - `DialogUI.cs:91, 97, 373`
- **키 기반 조회 및 버그 수정**:
  - `stringByEnum` (`Dictionary<EStringType, StringText>`), `stringById` (`Dictionary<int, StringText>`), `dialogById` (`Dictionary<int, DialogText>`) 내부 인덱스 추가
  - `findStringText` 인스턴스 필드(`Parser.cs:81, 505-514`)를 제거하고 지역 변수로 반환해 **stale 값 반환 버그** 수정 (예: `LevelUp.cs:13`의 미정의 키 `"TXT_LEVEL_UP_QUESTION"`)
  - `strings.Find(...)`가 `null`일 때 발생하는 **NRE 위험**(`Parser.cs:510-511`) 제거
- **EN 폴백 정책**:
  - 선택 언어의 본문이 앞뒤 공백 제거 후 비어 있거나 행이 없으면 `EN` 본문 반환 (예: `LaboratoryManager.cs:258`의 `TXT_LAB_MAX_LEVEL` 빈 셀에서 한국어 하드코딩 폴백 노출 방지)
  - `EN`에도 없거나 미정의 Enum 키면 키 문자열 또는 대사 ID를 반환하고, 동일 누락 키 로그는 **최초 1회만** 출력(중복 스팸 방지)
- **`DialogText.dialogTextEN` 필드**:
  - 씬·프리팹 YAML 직렬화 0건이 확인되었으나, Phase 2에서는 `DialogUI.cs`와의 변경 범위를 최소화하기 위해 필드명을 유지하고 주석으로 "현재 선택 언어의 대사 본문"임을 명시한다.
- **`OptionManager` / `SystemMenu` 갱신 보강**:
  - `OnLanguageChanged` 발행 시점은 `strings`/`dialogs` 및 내부 Dictionary 교체가 완전히 끝난 뒤로 고정한다.

### 2.3 `Assets/Scripts/UI/OptionManager.cs` (및 `SystemMenu.cs`) 리팩터링

- **하드코딩 제거**: `CurrentLanguageDisplay()`(`L203-227`)와 `LanguageDropdownSetting()`(`L307-319`)의 고정 문자열과 주석 처리된 `case 3/4`를 제거하고, `LanguageConfig.csv`의 `Enabled == true` 항목으로 동적 구성한다.
- **드롭다운 인덱스 ↔ 영구 ID 매핑**: `dropdownOptions` 리스트를 유지해 `languageDropdown.value`(UI 순번)와 실제 저장 ID(`def.ID`)를 분리 매핑한다.
- **기존 흐름 100% 보존**:
  - `languageChangePopup == true`(확인 팝업) / `false`(즉시 적용) 양쪽 경로 모두 유지
  - 취소(`OnNo`) 시 기존 언어 유지 및 `option.json` 볼륨만 저장
  - `PopupUI.Instance.ResetPopup()`, `startBtn.Select()`, `titleMenu.MenuBtnToggle(true)`, `systemMenu.OptionBtnToggle(true)`, `Inventory.Instance.menu.StringParsing()` 포커스 복구 순서 유지
- **미갱신 버그 수정**: `CompleteOptionClose()`에서 `systemMenu != null`일 때 `systemMenu.LabelTextSetting()`을 호출해 인게임 시스템 메뉴 버튼 4종(`SYS_GAME_CONFIG` 등)이 언어 변경 직후 즉시 갱신되도록 보강한다.

### 2.4 (선택) `Parser` 정수 ID 안전 조회 확인
- `NarrationController.cs:55`가 `Parser.Instance.strings`에서 `stringId == firstStringId + _add`를 찾으므로, 분리 CSV의 `Index` 파싱과 `strings` 리스트 채우기가 기존과 1:1 동일한지 검증한다.

## 3. 테스트 및 정적 검증 (agy 자체 수행)

1. `Assets/Scripts/` 전체 컴파일 검증 (에러 0건, 신규 경고 최소화).
2. 단위/스모크 테스트(에디터 또는 독립 콘솔 하네스):
   - `LanguageConfig.csv` 파싱 및 비활성/존재하지 않는 저장 ID → `EN(0)` 폴백 확인
   - 분리 CSV 3개 언어(`EN`, `JP`, `KR`) 로드 후 `FindStringByEnum` 결과 일치 및 `TXT_TUTO_BIBLE(2020)`(JP/KR 빈 셀) → `EN` 폴백 확인
   - 미정의 키(`"TXT_LEVEL_UP_QUESTION"`) 조회 시 직전 문자열이 아니라 키 문자열 반환 및 NRE 0건 확인
   - `NarrationController`용 `stringId` `9001` 조회 정상 확인
   - `option.json`의 기존 `currentLanguage` (`0`, `1`, `2`, `3`, `4`, `99`) 매핑 안전성 확인

## 4. 완료 보고 형식 (agy 출력 기준)

1. 현재 Git 브랜치 및 변경/추가한 파일 목록
2. 자체 테스트 통과 결과(EN 폴백, stale 버그 수정, ID 매핑, `CRLF` 제거)
3. 사람이 Unity Play Mode에서 확인할 회귀 체크 4단계

## 5. 완료 게이트 (Human / Unity Editor 확인)

- [ ] Unity 컴파일 에러 0건 및 Play Mode 진입 성공
- [ ] 기존 `Silver.asset` 상태에서 Title 및 SystemMenu 옵션의 `EN → JP → KR → EN` 전환, 취소, 즉시 적용, 재시작 후 `option.json`·볼륨·키 바인딩 유지 확인
- [ ] 언어 변경 직후 `SystemMenu` 버튼 4종, `WorldTimeDisplay`, `Inventory` 메뉴, `DialogUI` 대사가 즉시 새 언어로 표시됨을 확인
- [ ] Phase 2 완료 커밋 생성

> **Phase 3 미리보기 (참고)**: Phase 0 스캔 결과 고유 Silver 머티리얼이 **1종**뿐임이 확인되어, Phase 3에서는 별도 Outline/Shadow `.mat` 복제 없이 `Silver_Latin`, `Silver_KR`, `Silver_JP`, `Silver_LangNames` 4개 기본 에셋 생성만으로 깔끔하게 진행할 수 있습니다.
