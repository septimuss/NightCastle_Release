# SPEC 03: 튜토리얼 다국어 문구 및 실시간 키 바인딩 표시

- **선행 의존**: `SPEC_01_TUTORIAL_CORE_AND_INPUT_GATE.md`, `SPEC_02_BIBLE_TUTORIAL_FLOW.md`
- **목표**: `StringText.cs`와 `StringText.csv`(5개 언어: `EN|JP|KR|CHT|CHS`)에 바이블 8단계 및 영상 확인 안내 문구를 추가하고, 현재 키보드/게임패드 리바인딩 설정과 실제 장착 방향을 실시간으로 반영한다.

---

## 1. 파일 구성

### 신규 생성 (`Assets/Scripts/Tutorial/`)
1. `Assets/Scripts/Tutorial/TutorialTextFormatter.cs`

### 기존 수정
1. `Assets/Scripts/Data/StringText.cs` — `EStringType` enum에 신규 키 13개 추가
2. `Assets/Resources/StringText.csv` — 5개 언어(`EN|JP|KR|CHT|CHS`) 행 13개 추가 (구분자 `|`, 인덱스 `2101`~`2113`)
3. `Assets/Scripts/Tutorial/BibleTutorialController.cs` — 임시 하드코딩 문구를 `TutorialTextFormatter`로 교체하고, 장치 전환(`InputManager.OnDeviceChanged`)·리바인딩(`RebindUI.OnBindingChanged`) 시 현재 단계 텍스트 즉시 갱신

---

## 2. `StringText.cs` & `StringText.csv` 추가 명세

`Parser.cs:406`이 `row[1].ToEnum<EStringType>()`으로 파싱하므로, **`StringText.cs`의 `EStringType` enum과 `StringText.csv`의 `Enum` 컬럼 이름이 1글자도 틀리지 않게 일치**해야 한다.

### 2.1 `EStringType` 추가 항목 (`Assets/Scripts/Data/StringText.cs`)
`TXT_INN_QUESTION_LASTDAY` 아래에 다음 13개를 추가한다:
```csharp
TXT_TUTO_BIBLE_STEP_1,
TXT_TUTO_BIBLE_STEP_2,
TXT_TUTO_BIBLE_STEP_3,
TXT_TUTO_BIBLE_STEP_4,
TXT_TUTO_BIBLE_STEP_5,
TXT_TUTO_BIBLE_STEP_6,
TXT_TUTO_BIBLE_STEP_7,
TXT_TUTO_BIBLE_STEP_8,
TXT_TUTO_DIR_UP,
TXT_TUTO_DIR_RIGHT,
TXT_TUTO_DIR_DOWN,
TXT_TUTO_DIR_LEFT,
TXT_TUTO_VIDEO_CONFIRM,
```

### 2.2 `StringText.csv` 추가 행 (`Assets/Resources/StringText.csv`)
파일 끝(UTF-8 인코딩 유지, 구분자 `|`)에 아래 13개 행을 추가한다. 플레이스홀더 `{key}`, `{item}`, `{dir}`는 런타임에 `TutorialTextFormatter`가 치환한다.

```text
2101|TXT_TUTO_BIBLE_STEP_1|Press [{key}] to open the menu.|[{key}]を押してメニューを開いてください。|[{key}] 키를 눌러 메뉴를 여세요.|按下 [{key}] 開啟選單。|按下 [{key}] 打开菜单。
2102|TXT_TUTO_BIBLE_STEP_2|Open the Bible menu.|バイブルメニューを開いてください。|바이블 메뉴를 여세요.|開啟聖典選單。|打开圣典菜单。
2103|TXT_TUTO_BIBLE_STEP_3|Select {item}.|{item}を選択してください。|{item}을(를) 선택하세요.|選擇 {item}。|选择 {item}。
2104|TXT_TUTO_BIBLE_STEP_4|Equip it to any direction slot.|好きな方向スロットに装備してください。|원하는 방향에 장착하세요.|將其裝備至任意方向欄位。|将其装备到任意方向栏位。
2105|TXT_TUTO_BIBLE_STEP_5|Press [{key}] to return to the previous screen.|[{key}]を押して前の画面に戻ってください。|[{key}] 키를 눌러 이전 화면으로 돌아가세요.|按下 [{key}] 返回上一畫面。|按下 [{key}] 返回上一画面。
2106|TXT_TUTO_BIBLE_STEP_6|Press [{key}] to close the menu.|[{key}]を押してメニューを閉じてください。|[{key}] 키를 눌러 메뉴를 닫으세요.|按下 [{key}] 關閉選單。|按下 [{key}] 关闭菜单。
2107|TXT_TUTO_BIBLE_STEP_7|Hold [{key}] to begin casting.|[{key}]を長押しして詠唱してください。|[{key}] 버튼을 길게 눌러 영창하세요.|按住 [{key}] 開始詠唱。|按住 [{key}] 开始咏唱。
2108|TXT_TUTO_BIBLE_STEP_8|While holding [{key}], press {dir} to cast.|[{key}]を押したまま{dir}を入力して発動してください。|[{key}] 버튼을 누른 채 {dir} 방향을 입력하세요.|按住 [{key}] 的同時輸入 {dir} 方向鍵即可發動。|按住 [{key}] 的同时输入 {dir} 方向即可发动。
2109|TXT_TUTO_DIR_UP|Up (↑)|上 (↑)|위 (↑)|上 (↑)|上 (↑)
2110|TXT_TUTO_DIR_RIGHT|Right (→)|右 (→)|오른쪽 (→)|右 (→)|右 (→)
2111|TXT_TUTO_DIR_DOWN|Down (↓)|下 (↓)|아래 (↓)|下 (↓)|下 (↓)
2112|TXT_TUTO_DIR_LEFT|Left (←)|左 (←)|왼쪽 (←)|左 (←)|左 (←)
2113|TXT_TUTO_VIDEO_CONFIRM|Press [{key}] to continue.|[{key}]を押して続行してください。|[{key}] 키를 눌러 계속하세요.|按下 [{key}] 繼續。|按下 [{key}] 继续。
```

- **주의**: 기존 `TXT_TUTO_MENU` / `TXT_TUTO_BIBLE` 행은 호환성을 위해 CSV에서 삭제하지 않고 그대로 둔다(코드 호출만 SPEC 02에서 제거).

---

## 3. `TutorialTextFormatter.cs` 구현 명세

### 3.1 단계별 문자열 생성
- `public static string GetBibleStepText(BibleTutorialStep step, int equippedSlotIndex, TutorialDeviceKind device)`
  - `Parser.Instance.FindStringByEnum(...)`으로 현재 언어 템플릿을 조회한다.
  - 단계별 치환 규칙:
    - `Step 1`: `{key}` ← 메뉴 열기 바인딩 (`TutorialBindingFormatter.GetMenuKey(device)`)
    - `Step 2`: 치환 없음
    - `Step 3`: `{item}` ← `Parser.Instance.FindStringByEnum("ITEM_NAME_25")`
    - `Step 4`: 치환 없음
    - `Step 5`: `{key}` ← 취소 키 바인딩 (`TutorialBindingFormatter.GetCancelKey(device)`)
    - `Step 6`: `{key}` ← 취소 키 바인딩 (`TutorialBindingFormatter.GetCancelKey(device)`)
    - `Step 7`: `{key}` ← 바이블 영창 바인딩 (`TutorialBindingFormatter.GetBibleCastKey(device)`)
    - `Step 8`:
      - `{key}` ← 바이블 영창 바인딩 (`TutorialBindingFormatter.GetBibleCastKey(device)`)
      - `{dir}` ← 장착 슬롯(`0: TXT_TUTO_DIR_UP`, `1: TXT_TUTO_DIR_RIGHT`, `2: TXT_TUTO_DIR_DOWN`, `3: TXT_TUTO_DIR_LEFT`) + 해당 방향의 실제 바인딩 키가 조회되면 `위 (↑) [W]` 형태로 병기(게임패드일 경우 `위 (↑)` 또는 `[D-Pad Up]`).
- `public static string GetVideoConfirmText(TutorialDeviceKind device)`
  - `TXT_TUTO_VIDEO_CONFIRM`에서 `{key}`를 확인 키 바인딩(`TutorialBindingFormatter.GetConfirmKey(device)`)으로 치환한다.

### 3.2 실시간 갱신 연동
- `BibleTutorialController`와 `TutorialVideoUI`(대기 상태일 때)는 다음 두 이벤트를 구독해 현재 표시 중인 안내 문구를 즉시 갱신한다:
  1. `InputManager.Instance.OnDeviceChanged` — 키보드 ↔ 게임패드 전환 즉시 키 표기 갱신.
  2. `InputManager.Instance.rebindUI?.OnBindingChanged` — 키 리바인딩 변경 시 즉시 갱신.
- 언어 변경 시 `Parser.Instance.StringTextParser(currentLanguage)`가 `Parser.Instance.strings`를 재로드하므로, `GetBibleStepText`는 문자열을 정적 캐싱하지 않고 호출 시마다 `Parser.Instance.FindStringByEnum`으로 읽는다.

### 3.3 TMP 폰트/기호 안전성
- `↑`, `→`, `↓`, `←` 유니코드 화살표 문자가 프로젝트의 TMP 폰트 에셋(특히 EN/JP/KR/CHT/CHS 폴백 폰트)에 포함되어 있는지 확인한다.
- 만약 특정 언어 폰트에서 화살표 기호가 깨지면(□ 표시), `TXT_TUTO_DIR_*` 텍스트에서 괄호 기호를 제거하거나 TMP 기본 폴백 폰트 설정을 조정하도록 검수 항목에 기록한다.

---

## 4. 완료 검증 체크리스트

- [ ] `Parser.Instance.StringTextParser(lang)` 실행 시 5개 언어(`0:EN`, `1:JP`, `2:KR`, `3:CHT`, `4:CHS`) 모두 예외 없이 로드된다.
- [ ] 바이블 실습 1~8단계 문구에 `{key}`, `{item}`, `{dir}` 플레이스홀더 원문이 노출되지 않는다.
- [ ] Step 3에 `ITEM_NAME_25`(신성한 광선 / Holy Ray 등)가 현재 언어로 표시된다.
- [ ] 키 설정에서 메뉴/바이블/취소 키를 변경한 뒤 실습을 진행하면 변경된 키 이름이 안내 문구에 즉시 반영된다.
- [ ] 실습 도중 키보드에서 게임패드로(또는 반대로) 입력 장치를 바꾸면 안내 키 표기가 즉시 전환된다.
- [ ] Step 4에서 0~3번 슬롯 중 어디에 장착하든 Step 8 문구의 `{dir}`이 실제 장착한 방향과 일치한다.
