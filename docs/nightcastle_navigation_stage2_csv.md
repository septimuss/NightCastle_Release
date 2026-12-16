# Night Castle | 2단계: StringText.csv 본문 그리프 동적 치환 작업지시서

## 목표, 범위 및 역할 분담

1단계(`NightCastle_Navigation_v2.md`)에서 구축한 `InputGlyphManager`를 확장하여, `StringText.csv` 본문(튜토리얼 안내, 아이템 설명 등)에 하드코딩된 키·패드 아이콘도 현재 조작 장치와 리바인딩 상태에 맞게 실시간 동적 표시되도록 전환한다.

### 불변 규칙
- 1단계에서 완료된 메뉴·지도·예배당 네비게이션 동작과 `InputGlyphLabel`의 기존 동작을 깨뜨리지 않는다.
- 튜토리얼 진행 조건·트리거·아이템 기능 및 UI 레이아웃은 변경하지 않는다.
- 키 안내가 아닌 일반 장식/아이콘 `<sprite>` 태그(예: 재화, 상태 아이콘 등)는 절대 건드리지 않는다.

### 작업 역할 분담 (Agy vs. 리소스 작업자)

| 담당 | 책임 범위 | 금지 / 주의 사항 |
|---|---|---|
| **Agy (CSV 데이터 + 코드 구현)** | `StringText.csv`의 키 안내 문자열을 `{GLYPH:...}` 토큰으로 변환, `InputGlyphManager` 토큰 치환 API 및 본문용 `InputGlyphText` 구현, 튜토리얼/아이템 UI 연결, `InputGlyphAuditTool` 확장 | `font_image.asset` 및 스프라이트 텍스처 수정 금지. Git LFS 포인터 및 씬/프리팹 YAML 수동 편집 금지(런타임 코드 연결 우선). `StringText.csv`의 기존 인코딩·구분자·따옴표·`\n` 이스케이프 규칙 훼손 금지. |
| **사용자 (리소스/최종 검수)** | 확장된 `Audit Input Glyphs` 리포트에 새로 잡힌 누락 그리프(`key_down`, `pad_down` 등)만 `font_image.asset`에 추가 | 코드·CSV 추가 수정 없이 스프라이트 이름만 맞추면 자동 반영된다. |

---

## 0. 구현 전 필수 실사 (Agy Pre-flight Audit)

Agy는 수정 전에 아래 4가지를 저장소에서 먼저 확인한다.

1. **`StringText.csv` 전수 스캔**
   - `TXT_TUTO_BASIC`, `TXT_TUTO_MENU`, `TXT_TUTO_BIBLE`, `ITEM_DESC_1`, `ITEM_DESC_12`를 포함해 `StringText.csv` 전체에서 `<sprite name="key_` 또는 `<sprite name="pad_`가 포함된 모든 행과 언어 컬럼을 추출한다.
   - 각 `<sprite>`가 실제로 어떤 입력 액션을 의미하는지 `ActionMaps.inputactions`의 실제 액션 경로와 1:1 대조한다 (예: 공격 = `Player/Attack`, 점프 = `Player/Jump`, 앉기 = 별도 액션인지 `Player/Move`의 `down` 파트인지 확인).
   - `StringText.csv`의 파일 인코딩(UTF-8 BOM 유무), 줄바꿈(CRLF/LF), 셀 내 줄바꿈 표기(`\n` 리터럴 vs 실제 개행)를 확인하고 동일 형식을 유지한다.
2. **해당 문자열을 표시하는 UI 스크립트 전수 확인**
   - 추출된 CSV 키들이 실제로 어떤 UI 스크립트와 `TMP_Text`에 대입되는지(예: 튜토리얼 팝업, 인벤토리 아이템 설명, 바이블 설명 등) 모두 찾는다.
   - 해당 UI가 `Parser`에서 텍스트를 가져와 `TMP_Text.text`에 대입하는 지점을 확인한다.
3. **기존 `InputGlyphManager` 공개 API 확인**
   - 1단계에서 구현된 `GetGlyphMarkup(string actionPath)`와 경로 정규화·매핑 테이블·누락 폴백 로직을 확인해 중복 구현 없이 재사용한다.
4. **방향키 단일 방향(`앉기` 등) 바인딩 구조 확인**
   - `ActionMaps.inputactions`에서 `앉기`가 독립 액션인지, 아니면 `Player/Move` 2DVector Composite의 `down` 파트인지 확인한다.

---

## 1. `StringText.csv` 데이터 변환 규칙

고정 `<sprite>`와 장치 병기 접속사(`또는`, `or`, `または` 등)를 제거하고, 액션 경로 기반의 **토큰 문법**으로 통일한다.

### 토큰 문법
- **일반 액션**: `{GLYPH:Map/Action}`
  - 예: `{GLYPH:Player/Attack}`, `{GLYPH:Player/Jump}`, `{GLYPH:UI/Confirm}`
- **2DVector 중 특정 1방향만 표시할 때 (예: 앉기/위/아래)**: `{GLYPH:Map/Action:part}`
  - 지원 파트명: `up`, `down`, `left`, `right` (소문자 통일)
  - 예: `앉기`가 `Player/Move`의 아래 방향이라면 `{GLYPH:Player/Move:down}` (독립 액션이 있다면 `{GLYPH:Player/Crouch}` 등 실제 액션 경로 사용)

### 변환 예시 (모든 언어 컬럼에 동일 규칙 적용)

| 구분 | 변환 전 (기존 CSV) | 변환 후 (수정 CSV) |
|---|---|---|
| 한국어 | `공격 : <sprite name="pad_a"> 또는 <sprite name="key_z">\n점프 : <sprite name="pad_b"> 또는 <sprite name="key_spc">\n앉기 : <sprite name="key_down">` | `공격 : {GLYPH:Player/Attack}\n점프 : {GLYPH:Player/Jump}\n앉기 : {GLYPH:Player/Move:down}` *(실제 액션 경로 기준)* |
| 영어 | `Attack : <sprite name="pad_a"> or <sprite name="key_z">\nJump : <sprite name="pad_b"> or <sprite name="key_spc">` | `Attack : {GLYPH:Player/Attack}\nJump : {GLYPH:Player/Jump}` |

### CSV 편집 주의사항
- 모든 언어 컬럼(한국어·영어·일본어 등 존재하는 전체 컬럼)의 해당 행을 빠짐없이 변환한다.
- 토큰 주변의 문장, 조사, 콜론(`:`), `\n` 개행, 앞뒤 공백은 자연스럽게 유지하되 `"또는"`, `"or"` 등 중복 표기용 접속사만 깔끔히 제거한다.
- 키 안내가 아닌 `<sprite>` 태그나 일반 텍스트 행은 1글자도 변경하지 않는다.

---

## 2. 런타임 치환 엔진 확장 (`InputGlyphManager.cs`)

### `FormatTextWithGlyphs(string rawText)` 추가
- 입력 문자열이 `null`이거나 `{GLYPH:`를 포함하지 않으면 추가 할당 없이 원본을 즉시 반환한다 (성능 및 GC 최소화).
- 정규식 또는 경량 스캐너로 `{GLYPH:([^}]+)}` 토큰을 찾아 치환한다:
  1. `:`가 1개 포함(`Map/Action:part`)된 경우 → `GetGlyphMarkup(actionPath, partName)` 호출.
  2. `:`가 없는 경우(`Map/Action`) → 기존 `GetGlyphMarkup(actionPath)` 호출.
- **단일 방향 파트(`up`/`down`/`left`/`right`) 조회 규칙**:
  - **키보드 2DVector Composite**: 해당 액션의 키보드 Composite 자식 중 `binding.name`이 `partName`과 일치하는 바인딩의 `effectivePath`를 읽어 기존 매핑 테이블로 변환한다 (예: `keyboard/downArrow` → `key_down`).
  - **패드 Vector2 단일 바인딩 (`<Gamepad>/dpad` 또는 `<Gamepad>/leftStick`)**: Composite가 아닌 단일 Vector2 바인딩이라면 `gamepad/dpad/{part}` (우선) 또는 `gamepad/leftstick/{part}`로 정규화해 조회한다 (예: `gamepad/dpad/down` → `pad_down`, `gamepad/leftstick/down` → `pad_lstick_down`).
- **안전 폴백**:
  - 존재하지 않는 액션 경로가 토큰에 들어오면 예외를 던지지 않고 1회 `Debug.LogWarning`을 기록한 뒤 `<noparse>[ActionName]</noparse>`으로 표시한다.
  - 그리프가 `font_image.asset`에 미등록이면 1단계와 동일한 `<noparse>[실제키이름]</noparse>` 폴백 및 1회 경고 규칙을 따른다.

---

## 3. 본문용 동적 표시 컴포넌트 (`InputGlyphText.cs`) 및 UI 연결

`Parser`에서 문자열을 가져오는 시점에만 1회 치환하면 **튜토리얼이나 아이템 설명 창을 열어 둔 상태에서 장치를 바꾸거나 키를 리바인딩했을 때 즉시 바뀌지 않는다.** 따라서 원본 템플릿을 기억하고 자동 갱신하는 본문 전용 컴포넌트를 추가한다.

### `InputGlyphText.cs` 설계
- 대상 `TMP_Text`에 런타임으로 부착(`GetComponent<InputGlyphText>() ?? tmp.gameObject.AddComponent<InputGlyphText>()`)한다.
- **원본 템플릿 보관 (Pure Rebuild)**:
  - `SetTemplate(string rawTemplate)` 또는 `SetLocalizationKey(string locKey)`로 치환 전 원본(또는 번역 키)을 보관하고 즉시 `Refresh()`를 호출한다.
  - 매 `Refresh()`마다 원본 템플릿에 `InputGlyphManager.FormatTextWithGlyphs(...)`를 적용해 `TMP_Text.text`에 대입한다. 절대 이미 치환된 `TMP_Text.text`를 다시 파싱하지 않는다.
- **생명주기**:
  - `OnEnable()`에서 `InputGlyphManager.OnGlyphsChanged` 및 언어 변경 이벤트를 구독하고 즉시 `Refresh()`한다.
  - `OnDisable()` 및 `OnDestroy()`에서 구독을 해제한다.
  - 기존 포커스(`EventSystem`)나 레이아웃을 건드리지 않는다.

### 기존 UI 스크립트 연결
- 0단계 실사에서 찾은 모든 튜토리얼 UI, 인벤토리 아이템 설명 UI, 바이블 설명 UI 등에서 `targetText.text = Parser.GetText(key)` 형태로 직접 대입하던 지점을 `InputGlyphText` 경유(`SetLocalizationKey(key)` 또는 `SetTemplate(rawText)`)로 교체한다.
- 동적으로 설명이 바뀌는 화면(예: 인벤토리에서 다른 아이템 슬롯을 선택할 때마다 설명 갱신)에서도 선택이 바뀔 때마다 새 템플릿/키를 `InputGlyphText`에 넘기도록 연결한다.

---

## 4. `InputGlyphAuditTool.cs` 검증 범위 확장

기존 `Tools/Night Castle/Audit Input Glyphs` 메뉴에 아래 2가지 검사를 추가한다.

1. **CSV 토큰 정합성 검사**:
   - `StringText.csv`의 모든 `{GLYPH:...}` 토큰을 파싱해, 해당 액션 경로(및 `:part` 방향)가 `ActionMaps.inputactions`에 실제로 존재하는지 검증한다.
   - 잔여 하드코딩 검사: `StringText.csv`에 아직 치환되지 않은 `<sprite name="key_` 또는 `<sprite name="pad_` 패턴이 남아 있으면 행 키와 컬럼명을 경고로 출력한다.
2. **신규 필요 그리프 리포트**:
   - `StringText.csv` 토큰에서 새로 요구되는 스프라이트 이름(예: `key_down`, `pad_down` 등)을 `font_image.asset`과 대조해 누락 목록에 함께 표시한다.

---

## 5. 검수 순서 및 통과 기준

1. **튜토리얼 본문 실시간 전환**: 튜토리얼 안내가 화면에 떠 있는 상태에서 키보드 → 패드 → 키보드로 조작한다. `공격 / 점프 / 앉기` 아이콘이 즉시 전환되고, `"또는"` 같은 중복 텍스트가 남지 않는다.
2. **리바인딩 반영**: 키 설정에서 공격·점프·이동 키를 변경한 뒤 튜토리얼 및 아이템 설명을 연다. 변경된 실제 키 아이콘이 표시된다.
3. **아이템 설명 전환 & 언어 변경**: 인벤토리에서 `ITEM_DESC_1`, `ITEM_DESC_12` 등 설명이 있는 아이템과 일반 아이템을 번갈아 선택하고, 언어를 변경해 본다. 이전 아이템의 텍스트가 남거나 그리프가 깨지지 않는다.
4. **단일 방향 토큰 검증**: `앉기` 안내가 4방향 전체(`key_dir`)가 아니라 아래 방향 단일 아이콘(`key_down` / `pad_down`)으로 정확히 표시된다.
5. **1단계 회귀 테스트**: 메뉴·지도·예배당 네비게이션이 1단계와 동일하게 정상 작동한다.
6. **최종 Audit 게이트**: `Tools/Night Castle/Audit Input Glyphs` 실행 시 잘못된 `{GLYPH:...}` 토큰 **0건**, 잔여 하드코딩 키 `<sprite>` **0건**, 지원 키 기준 누락 그리프 **0건**을 확인한다.
