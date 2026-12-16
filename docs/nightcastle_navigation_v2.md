# Night Castle | 네비게이션 그리프 동적 표시 작업지시서 (보강판 v2)

## 목표, 범위 및 역할 분담

현재 조작 중인 장치에서 실제로 눌러야 할 키를 기존 조작 안내에 동적으로 표시한다. 메뉴를 열어 둔 상태(`Time.timeScale == 0` 포함)에서도 장치 전환과 키 변경이 즉시 반영되어야 한다.

### 불변 규칙
- 기존 UI 배치와 외형, 메뉴 이동과 포커스, 액션 맵 전환 순서, 키 설정의 중복 처리·연동·저장 규칙은 변경하지 않는다.
- 그리프 표시 코드는 바인딩을 새로 적용하거나 입력을 소비(consume)하지 않는다.

### 작업 역할 분담 (Agy vs. 리소스 작업자)

| 담당 | 책임 범위 | 금지 / 주의 사항 |
|---|---|---|
| **Agy (코드 구현)** | `InputGlyphManager.cs`, `InputGlyphLabel.cs`, 기존 스크립트 연결, 그리프 누락 점검용 Editor 유틸리티 구현 | `font_image.asset` 및 스프라이트 텍스처 수정 금지. Git LFS 포인터 파일(`.prefab`, `.asset` 등) 직접 수정·파싱 시도 금지. 씬/프리팹 YAML 수동 편집 금지(런타임 코드 연결 우선, 인스펙터 수동 연결이 불가피한 항목은 작업 완료 보고에 별도 체크리스트로 명시). |
| **사용자 (리소스/최종 연결)** | Agy가 제공한 네이밍 계약 및 Audit 리포트에 맞춰 `font_image.asset`에 누락 그리프 등록, 필요 시 프리팹 인스펙터 확인 | 코드 수정 없이 스프라이트 이름 계약만 맞추면 자동 반영되도록 설계한다. |

---

## 0. 구현 전 필수 코드 실사 (Agy Pre-flight Audit)

Agy는 코드를 작성하기 전에 아래 6가지를 저장소에서 먼저 확인하고, 확인된 실제 구조에 맞춰 구현해야 한다. 추측으로 하드코딩하지 않는다.

1. **바인딩 단일 진실 공급원(SSOT) 확인**
   - `InputManager.Instance.playerInput.actions`와 `RebindUI.actions`가 런타임에 **동일한 `InputActionAsset` 인스턴스**를 참조하는지 확인한다 (`PlayerInput`이 에셋을 런타임 복제하는 경우 `RebindUI`가 원본 에셋만 수정해 불일치가 생길 수 있음).
   - `InputGlyphManager`는 반드시 실제 입력과 리바인딩 오버라이드가 반영되는 동일한 `InputActionAsset` 참조를 읽는다.
2. **Control Scheme 실제 명칭 확인**
   - `Assets/Resources/InputActions/ActionMaps.inputactions`의 `controlSchemes` 이름(예: `Keyboard`, `Keyboard&Mouse`, `Gamepad` 등)과 각 바인딩의 `groups` 문자열을 확인한다.
3. **`Map/ZoomIn` · `Map/ZoomOut` 실제 키 바인딩 순서 확인**
   - 기존 표의 `− / =`가 실제 `ActionMaps.inputactions`에서 `Map/ZoomIn` = `minus` / `Map/ZoomOut` = `equals`인지, 반대(`equals` / `minus`)인지 확인한다. 런타임에는 항상 액션 경로로 동적 조회하므로 표시 순서가 실제 동작과 어긋나지 않게 연결한다.
4. **기존 UI 구조 및 TMP Sprite Asset 연결 방식 확인**
   - `Menu.cs`, `MapUI.cs`, `ChapelSelectionUI.cs`에서 기존 고정 아이콘이 `TMP_Text` 내부 `<sprite>` 태그인지, 별도 `UnityEngine.UI.Image` 오브젝트인지 확인한다. 별도 `Image`라면 그리프 동적 표시 활성화 시 이중 노출되지 않도록 비활성화 처리한다.
   - 일반 지도 안내와 예배당 선택 안내가 **서로 다른 `TMP_Text` 오브젝트**인지, **동일 `TMP_Text`를 공유**하는지 확인한다.
   - `font_image.asset`이 TMP Default Sprite Asset으로 설정되어 있는지 확인하고, 아니라면 `TMP_Text.spriteAsset` 할당 또는 `<sprite="font_image" name="...">` 형식을 사용한다.
5. **로컬라이제이션(Parser) 갱신 경로 확인**
   - 언어 변경 시 `StringParsing()` 또는 번역 갱신 콜백이 어디서 호출되는지 확인하여, `TMP_Text.text` 쓰기 지점을 `InputGlyphLabel` 하나로 통일한다.
6. **`font_image.asset` 등록 스프라이트 확인 방식**
   - `font_image.asset`이 Git LFS 포인터라면 텍스트 파싱을 시도하지 말고, 섹션 4의 Editor Audit 유틸리티에서 `TMP_SpriteAsset.spriteCharacterTable`을 직접 읽어 대조한다.

---

## 1. 화면별 액션 지정 및 바인딩 조회 규칙

아래 기본값은 `Assets/Resources/InputActions/ActionMaps.inputactions` 기준이다. 런타임에는 실제 `InputActionAsset`에서 전체 액션 경로(`"Map/Action"`)로 조회한다. 기존 액션명 `Cancle`과 번역 키 `KEY_CANCEL`은 철자가 서로 다르므로 기존 이름을 그대로 유지한다.

| 기존 안내 | 조회할 액션 | 키보드 기본값 | 패드 기본값 |
|---|---|---|---|
| 인벤토리·바이블·시스템 메뉴 확인 / 취소 | `UI/Confirm` · `UI/Cancle` | Z / Space | A / B |
| 메뉴 방향 선택 | `UI/Navigate` | 방향키 | 십자키 또는 왼쪽 스틱 |
| 지도 이동 | `Map/Navigate` | 방향키 | 십자키 |
| 지도 확대 / 축소 | `Map/ZoomIn` · `Map/ZoomOut` | `ActionMaps` 실측값(`−` / `=`) | 왼쪽 스틱 위 / 아래 |
| 지도 닫기 | `Map/Cancle` | M | LB |
| 예배당 이동 | `ChapelSelection/Navigate` | 방향키 | 십자키 |
| 예배당 확인 / 취소 | `ChapelSelection/Confirm` · `ChapelSelection/Cancle` | Z / Space | A / B |

### 화면 분리 및 연동 규칙
- 같은 지도 패널에서도 일반 지도와 예배당 선택의 안내 액션이 다르다. 지도 닫기에 `UI/Cancle`을 재사용하지 않는다.
- 키 설정에서 공격과 확인이 연동되더라도 확인 안내는 항상 최종 `UI/Confirm`의 현재 바인딩을 읽는다.

### 바인딩 조회 알고리즘 (엣지 케이스 대응)
- **장치별 고정 인덱스 금지**: 항상 `action.bindings`를 순회하며 현재 장치 스킴과 일치하는 바인딩을 찾는다.
- **`binding.groups` 파싱**: `groups`는 세미콜론(`;`)으로 구분된 복수 스킴 문자열(예: `"Keyboard&Mouse;Touch"`)일 수 있으므로 `Split(';')` 후 정확 일치(대소문자 무시)로 판별한다. 단순 `==` 또는 `Contains` 비교를 쓰지 않는다.
- **Composite(2DVector) 바인딩 처리**:
  - Unity Input System에서 Composite 부모(`isComposite == true`)는 `groups`가 비어 있고 자식(`isPartOfComposite == true`)에 `groups`가 들어 있다. 반드시 자식 바인딩의 `groups`와 `effectivePath`를 검사해 현재 장치에 속하는 Composite인지 판별한다.
  - 키보드 2DVector의 `up`/`down`/`left`/`right` 4방향 `effectivePath`가 정확히 `upArrow`/`downArrow`/`leftArrow`/`rightArrow` 묶음일 때만 방향키 공통 그리프(`key_dir`)를 반환한다.
  - **비표준 방향키 리바인딩 폴백**: 사용자가 4방향을 WASD로 바꾸거나 일부 방향만 변경한 경우 `key_dir`를 쓰지 않고, 실제 바인딩된 4개 키의 그리프(미등록 시 `<noparse>` 폴백)를 `Up/Down/Left/Right` 또는 `W/A/S/D` 순서로 조합해 표시한다.
- **패드 다중 바인딩 우선순위 (`UI/Navigate` 등)**:
  - 동일 액션·동일 패드 스킴에 `<Gamepad>/dpad`와 `<Gamepad>/leftStick`이 함께 바인딩되어 있으면 2개를 중복 출력하지 않고 **1개의 대표 그리프**만 출력한다.
  - 우선순위: `dpad` 바인딩이 존재하면 `pad_dir` 우선 사용, `dpad` 없이 `leftStick`만 존재하면 `pad_lstick`(또는 지정된 공통 방향 그리프) 사용.
- **빈 오버라이드 건너뛰기**: `string.IsNullOrEmpty(binding.effectivePath)`인 바인딩은 무시하고 다음 유효 바인딩을 조회한다.

---

## 2. 공통 조회와 표시 분리

### `InputGlyphManager.cs` 추가

#### 생명주기 및 초기화
- `InputManager`와 동일한 영구 생명주기(`DontDestroyOnLoad`)를 가진다.
- 프리팹 수동 연결이 누락되더라도 동작하도록 `InputManager` 초기화 시 `GetComponent<InputGlyphManager>() ?? gameObject.AddComponent<InputGlyphManager>()`로 자동 확보한다.
- `InputManager.LoadKeyConfig()` 완료 직후 `NotifyBindingsChanged()`를 호출한다. 표시기가 늦게 생성된 경우에도 `InputGlyphLabel.OnEnable()` 시점에 최신 상태를 직접 조회한다.

#### 활성 장치 추적 및 전환 필터
- **초기 장치**: `playerInput.currentControlScheme`이 유효하면 채택하고, 비어 있거나 초기화 전이면 기본값 `Keyboard`로 시작한다.
- **실시간 추적**: `PlayerInput.onControlsChanged`에만 의존하지 않고 `InputSystem.onActionChange` (`InputActionChange.ActionPerformed`) 등 실제 수행된 입력의 `control.device`를 확인해 장치를 갱신한다.
- **전환을 무시해야 하는 입력 (깜빡임 방지)**:
  1. 키/버튼을 뗄 때(`Canceled` 단계, `0` 값, `Vector2.zero`).
  2. 아날로그 스틱·트리거의 미세 입력(드리프트): `Vector2.sqrMagnitude < 0.25f` (크기 `0.5f` 미만) 또는 축 입력 `Mathf.Abs(value) < 0.5f`.
  3. 마우스 커서 이동(`delta`, `position`) — 패드 조작 중 마우스가 살짝 움직여 아이콘이 키보드로 튀는 현상 방지.
  4. `RebindUI`가 키 입력을 대기 중(Interactive Rebinding 진행 중)일 때의 임시 입력.
  5. 패드 연결(`InputDeviceChange.Added` / `Reconnected`) 이벤트 자체.
- **패드 분리 복귀**: `InputSystem.onDeviceChange`에서 `Removed` 또는 `Disconnected` 발생 시, 현재 활성 장치가 Gamepad이고 사용 가능한 Gamepad가 더 이상 없을 때(`Gamepad.all.Count == 0` 또는 현재 사용 패드 분리 후 대체 패드 부재)에만 Keyboard로 복귀한다.

#### 경로 정규화 및 그리프 매핑
- **디바이스 프리픽스 정규화**: `<XInputController>/...`, `<DualShockGamepad>/...`, `<DualSenseGamepadHID>/...`, `<SwitchProControllerHID>/...` 등 모든 Gamepad 파생 경로는 공통 `<gamepad>/...`로 정규화한다 (현재 단일 패드 그리프 세트 기준).
- **키보드 경로 정규화**: `<Keyboard>/#(z)` 같은 레이아웃 독립 표기는 `#(...)`를 벗겨 `z`로 통일하고 전체 소문자로 정규화한다.
- **정확 일치(Exact Match) 딕셔너리 조회**: 정규화된 경로를 `Dictionary<string, string>`으로 1:1 매핑한다. 문자열 부분 일치(`Contains("leftStick")` 등)를 절대 사용하지 않아 `leftstick/up`, `leftstick/down`과 클릭 입력 `leftstickpress`(`pad_l3`)를 엄격히 구분한다.
- **동일 프레임 배칭(Coalescing)**:
  - 장치 전환이나 `RebindUI.OnBindingChanged`가 한 프레임에 여러 번 발생(연동·교환·초기화)해도 즉시 여러 번 UI를 다시 그리지 않는다.
  - `isDirty = true` 플래그만 세우고 **`LateUpdate()`에서 프레임당 1회만** `OnGlyphsChanged` 이벤트를 발행한다 (`WaitForSeconds` 같은 코루틴은 `Time.timeScale == 0` 메뉴 상태에서 멈추거나 비활성 오브젝트 예외를 유발하므로 사용하지 않는다).
- **확장 가능한 공개 API**: 추후 `StringText.csv` 본문 치환에 재사용할 수 있도록 `GetGlyphMarkup(string actionPath)`와 `GetCurrentDeviceType()`을 공개 메서드로 제공한다.

---

### `InputGlyphLabel.cs` 추가

- 기존 안내 `TMP_Text` 오브젝트에 연결한다 (프리팹 YAML 편집 대신 각 UI 컨트롤러 초기화에서 `GetComponent<InputGlyphLabel>() ?? targetText.gameObject.AddComponent<InputGlyphLabel>()` 방식으로 런타임 부착 가능).
- **단일 쓰기 지점(Pure Rebuild)**:
  - 절대 현재 `TMP_Text.text`를 읽어서 앞에 그리프를 덧붙이거나 치환(Read-Modify-Write)하지 않는다.
  - 매 `Refresh()`마다 `Parser(번역 키)` + `InputGlyphManager.GetGlyphMarkup(actionPath)`로부터 전체 문자열을 순수하게 새로 조립해 `TMP_Text.text`에 대입한다.
  - 기존 코드(`Menu.cs` 등)에서 해당 `TMP_Text.text`에 직접 대입하던 코드는 제거하거나 `InputGlyphLabel.Refresh()` 호출로 교체해, 언어 변경 시 그리프가 사라지거나 두 번 삽입되지 않게 한다.
- **다중 행 및 공유 TMP 모드 전환 지원**:
  - 확인·취소가 하나의 `TMP_Text`에 들어가는 경우 항목 배열/리스트(`(actionPath, localizationKey)`)를 받아 한 번에 조합한다.
  - 일반 지도와 예배당 선택이 같은 `TMP_Text`를 공유하는 구조라면 `SetEntries(...)`로 현재 표시 항목을 교체하고 즉시 `Refresh()`하여, 숨겨진 쪽의 갱신 이벤트가 보이는 쪽을 덮어쓰지 않게 한다.
- **생명주기**:
  - `OnEnable()`에서 `InputGlyphManager.OnGlyphsChanged`와 언어 변경 이벤트를 구독하고 즉시 `Refresh()`한다.
  - `OnDisable()` 및 `OnDestroy()`에서 모든 구독을 해제해 씬 전환 시 `MissingReferenceException` 및 메모리 누수를 방지한다.
  - 장치나 바인딩이 변경될 때 `EventSystem.current.currentSelectedGameObject` 등 기존 UI 선택(포커스) 상태를 건드리지 않는다.

---

## 3. 기존 코드 연결 지점

| 위치 | 작업 내용 | 주의 사항 |
|---|---|---|
| `Assets/Scripts/Manager/InputManager.cs` | 초기화 시 `InputGlyphManager` 자동 확보, `LoadKeyConfig()` 복원 완료 후 `NotifyBindingsChanged()` 호출 | InputManager 프리팹은 Git LFS 포인터이므로 YAML 수정 금지. |
| `Assets/Scripts/UI/RebindUI.cs` | 기존 `OnBindingChanged`를 `InputGlyphManager`에 연결. 리바인딩 대기 시작/종료(취소 포함) 상태를 `InputGlyphManager`에 전달 | 연동·교환·초기화 다중 이벤트는 `LateUpdate()`에서 1회 배칭. 리바인딩 취소 시 확정된 기존 값 유지. |
| `Assets/Scripts/UI/Menu.cs` | `StringParsing()`의 `uiKeyText`와 기존 고정 아이콘 확인. `KEY_CONFIRM`, `KEY_CANCEL`을 유지하며 `InputGlyphLabel`로 출력 일원화 | 별도 고정 `Image` 아이콘이 있으면 비활성화. 하위 탭(인벤토리·바이블·시스템)이 같은 안내를 공유하면 중복 부착하지 않고 1회만 연결. |
| `Assets/Scripts/Map/MapUI.cs` | `ShowMapControl()`, `ShowChapelControl()`에서 해당 그룹의 `InputGlyphLabel.Refresh()`(공유 TMP라면 `SetEntries` + `Refresh`) 명시 호출 | `CanvasGroup.alpha` 전환은 `OnEnable`을 호출하지 않으므로 반드시 명시 갱신 필요. |
| `Assets/Scripts/UI/ChapelSelectionUI.cs` | 지도에서 예배당 선택 진입 시 예배당 액션(`ChapelSelection/*`)이 표시되는지 연결 | **이미 지도가 열린 상태**에서 예배당 선택으로 진입·복귀하는 경로 모두 갱신 보장. |

---

## 4. 그리프 네이밍 계약 및 누락 점검 도구

기존 `Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset`의 등록 이름(`key_z`, `key_spc`, `pad_a`, `pad_b`, `key_dir`, `pad_dir` 등)을 우선 재사용한다.

### 사용자 ↔ Agy 표준 네이밍 계약 (주요 혼동 방지 항목)
실제 `font_image.asset`에 이미 존재하는 이름이 있다면 기존 이름을 우선 따르고, 신규 추가가 필요한 항목은 아래 규칙으로 맞춘다.

| 입력 경로 (정규화 후) | 권장 스프라이트 이름 | 비고 |
|---|---|---|
| `keyboard/space` | `key_spc` | 기존 에셋 이름 유지 |
| `keyboard/z`, `keyboard/m` 등 영문·숫자 | `key_z`, `key_m`, `key_0`~`key_9` | 소문자 통일 |
| `keyboard/minus` | `key_minus` (또는 기존 `key_-`) | `equals`와 혼동 금지 |
| `keyboard/equals` | `key_equals` (또는 기존 `key_+` 확인) | `key_+` 그림이 실제 키 표기와 일치하는지 사용자 확인 필요 |
| `keyboard` 2DVector 표준 방향키 | `key_dir` | 4방향이 정확히 화살표 묶음일 때만 사용 |
| `gamepad/dpad` | `pad_dir` | 십자키 공통 |
| `gamepad/leftstick/up` · `down` | `pad_lstick_up` · `pad_lstick_down` | 클릭용 `pad_l3` 절대 사용 금지 |
| `gamepad/leftstickpress` | `pad_l3` | 왼쪽 스틱 클릭 전용 |
| `gamepad/leftshoulder` | `pad_lb` | 지도 닫기 패드 기본값 |
| `gamepad/buttonSouth` · `buttonEast` | `pad_a` · `pad_b` | 기존 에셋 이름 유지 |

### 개발 중 미등록 그리프 폴백 규칙
- `InputGlyphManager`는 `<sprite name="...">`을 생성하기 전 `font_image.asset`에 해당 이름이 실제로 존재하는지(`GetSpriteIndexFromName(name) >= 0`) 검사한다.
- 미등록 시 이전 키나 기본 키로 되돌리지 않고, `<noparse>[실제키이름]</noparse>`으로 임시 표시한다 (TMP 리치텍스트 태그 깨짐 방지).
- 누락된 `(정규화경로 -> 기대스프라이트명)`은 `HashSet<string>`으로 세션당 1회만 `Debug.LogWarning`을 출력한다.

### Agy 필수 산출물: 그리프 누락 자동 점검 Editor 도구
- `Assets/Editor/InputGlyphAuditTool.cs`를 함께 작성해 Unity 상단 메뉴 `Tools/Night Castle/Audit Input Glyphs`를 제공한다.
- 실행 시 아래 항목을 자동 대조하여 Console에 리포트를 출력한다:
  1. `ActionMaps.inputactions`의 전체 대상 액션 + 리바인딩 허용 키 목록에서 매핑 테이블이 기대하는 모든 `spriteName`.
  2. `Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset`의 `spriteCharacterTable`에 실제 등록된 이름 목록.
  3. **[정상 매칭 / 누락된 스프라이트(작업 필요) / 매핑 테이블 미등록 경로]** 3분류 리스트.
- 사용자는 이 리포트의 **누락된 스프라이트** 목록만 보고 `font_image.asset`에 추가하면 코드 수정 없이 누락 0건을 달성할 수 있다.

---

## 5. 검수 순서 및 통과 기준

1. **장치 실시간 전환 & 포커스 유지**: 메뉴를 연 채(`Time.timeScale == 0` 상태 포함) 키보드 → 패드 → 키보드로 조작한다. 확인·취소가 `Z/Space` → `A/B` → `Z/Space`로 즉시 바뀌고 현재 포커스된 버튼이 유지된다.
2. **리바인딩 연동·교환·취소**: 키 설정에서 키를 교환한 뒤 원래 액션과 연동 액션을 각각 확인한다. 설정 화면을 닫기 전에도 즉시 반영되고, 리바인딩 대기 중 ESC 등으로 취소하면 이전 값이 유지된다.
3. **영속성·언어·재진입**: 기본값 초기화, 저장 후 재실행, 언어 변경, 메뉴 재진입, 씬 전환 후 메뉴 오픈을 확인한다. 장치별 설정이 섞이거나 그리프가 중복·소실되지 않고 Console 에러(`MissingReferenceException` 등)가 0건이어야 한다.
4. **지도 ↔ 예배당 전환**: 일반 지도와 예배당 선택을 번갈아 연다 (지도가 이미 열린 상태에서 예배당 선택 진입 포함). 이동·확대·축소·확인·닫기 안내가 각 화면에서 실제 작동하는 입력과 100% 일치한다.
5. **패드 유휴·드리프트·마우스 스침·분리**: 패드 조작 중 마우스를 살짝 움직이거나 스틱 미세 입력(0.5 미만)이 있을 때 아이콘이 깜빡이지 않는다. 사용 중인 패드를 분리하면 키보드 안내로 복귀한다.
6. **비표준 방향키 리바인딩**: 방향키 일부 또는 전체를 다른 키(예: WASD)로 바꿨을 때 `key_dir`가 아닌 실제 바인딩된 키 조합으로 표시된다.
7. **최종 그리프 무결성 게이트**: `Tools/Night Castle/Audit Input Glyphs` 실행 결과 지원 키 기준 누락 그리프가 **0건**이어야 한다.

### 후속 적용 (2단계 범위)
공통 안내 검수가 끝나면 `StringText.csv`의 `TXT_TUTO_BASIC`, `TXT_TUTO_MENU`, `TXT_TUTO_BIBLE`, `ITEM_DESC_1`, `ITEM_DESC_12`에 들어 있는 고정 키 안내도 `InputGlyphManager.GetGlyphMarkup(...)` 기반으로 치환한다. 이 단계는 본문 속 입력 표기만 다루며 튜토리얼 진행 방식은 유지한다.
