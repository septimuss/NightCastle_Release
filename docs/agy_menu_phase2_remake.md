# AGY 작업 지시서 — Night Castle Menu UI 리메이크 Phase 2: 공통 UI 셸 구축 · 무기 Main/Sub 스왑 데이터 · 바이블 10개/상세 스탯

## 작업 목표

Phase 1(`docs/logs/menu_phase1_decoupling_log.md`)에서 외부 결합을 해제한 인터페이스를 기반으로 `Assets/Resources/Prefabs/UI/Menu.prefab`과 메뉴 스크립트를 전면 리메이크한다.

1. **공통 UI 아키텍처**: 무기(5개)·성석(12개)·바이블(최대 10개)이 동일한 `MenuItemSlotView` 프리팹, 공통 2D 그리드 네비게이터, 공통 우측 상세 패널(`MenuDetailPanel`)을 공유하고 **하단 장착/요약 영역만 탭별로 교체**되는 구조로 재설계한다.
2. **무기 Main/Sub 2슬롯(데이터·세이브·메뉴 장착 플로우)**: 별도 하단 장착 슬롯 포커스 이동 없이 상단 무기 그리드에서 직관적으로 주무기(Main)/보조무기(Sub)를 설정할 수 있게 하고, `DataBase`/`SaveData`에 하위 호환되는 2슬롯 구조와 Phase 3용 `SwapEquippedWeapon()` API를 구현한다. *(인게임 무기 교체 키 입력 및 HUD 표시는 Phase 3에서 진행)*
3. **무기 능력 변화 표시**: 무기 선택 시 현재 주무기 대비 `ATK`/`DEF` 증감치와 플레이어 최종 스탯 변화(`183 → 195`)를 명확히 표시한다.
4. **바이블 10개 대응 및 상세 성능 표기**: `2행×5열` 동적 그리드로 최대 10개 바이블을 수용하고, 기존 1레벨 고정 조회 버그를 수정하여 현재 레벨의 `Magic.csv` 세부 수치(`Cost`, `Damage`, `ATK`, `DEF`, `HPRecovery`, `SPRecovery`, `Duration`, `Tick`)를 모두 표기한다.
5. **기존 UI 버그 2건 동시 수정**: 우측 하단 키 가이드(`Z확인`/`SPACE취소`) 겹침 버그 및 메인 메뉴 복귀 시 TopBar 텍스트 잔존 버그를 수정한다.
6. **완료 산출물**: 코드/프리팹 리메이크 + Phase 3 인계용 작업 로그 `docs/logs/menu_phase2_remake_log.md` 생성.

---

## 0. 사전 조사 (수정 전 필수 확인)

1. **Phase 1 계약 재확인**: `IMenuController`, `IBibleTutorialMenuBridge`, `MenuService` 시그니처와 `docs/logs/menu_phase1_decoupling_log.md` 확인.
2. **기존 비주얼 에셋 GUID 확보**: 현재 `Menu.prefab`의 16비트 네이비/골드 프레임 스프라이트, 탭 아이콘 4종, 슬롯 프레임, 선택 하이라이트 스프라이트, `silver` TMP 폰트 및 머티리얼 GUID를 기록해 새 `Menu.prefab`에서 100% 재사용한다.
3. **바이블 실제 계산식 검증 (중요)**: `Assets/Scripts/Player/Behaviour/BehaviourEnochBible.cs`, `PlayerCombat.cs`, `DataBase.cs`에서 `Magic` 필드(`damageRatio`, `atkRatio`, `defRatio`, `hpRecovery`, `spRecovery`, `duration`, `tick`)가 실제로 어떻게 적용되는지 확인한다.
   - 특히 `enhance`(희생, ID 30)의 `defRatio`가 게임 내에서 **감소(디버프)**로 적용되는지 반드시 코드로 확인하고, 상세창 표기 부호(`-50%` vs `+50%`)를 실제 게임 동작과 일치시킨다.
4. **로컬라이제이션 키 확인**: `Assets/Resources/Localization/{KR,EN,JP,CHS,CHT}/StringText.csv`에서 기존 `LABEL_*`, `TXT_MENU_*`, `KEY_*` 키를 확인한다.

---

## 1. `DataBase.cs` & `SaveData.cs` 무기 2슬롯(Main/Sub) 확장

### 1-1. `Assets/Scripts/Data/SaveData.cs`
- 기존 `public Item saveEquipedWeapon;`은 **절대 삭제·개명하지 않는다** (구 세이브 하위 호환).
- 보조무기 저장 필드 추가:
  ```csharp
  public Item saveSubWeapon; // Missing in older saves: null (미장착)
  ```

### 1-2. `Assets/Scripts/Manager/DataBase.cs`
- 필드 추가:
  ```csharp
  public Item subEquippedWeapon; // 보조무기 슬롯 (없으면 null 또는 itemId == 0)
  ```
- 기존 `public Item equippedWeapon;`은 **항상 현재 주무기(Main)**를 가리키므로 `PlayerCombat.cs`와 `SmithManager.cs`는 수정 없이 100% 호환된다.
- 신규 메서드 추가:
  1. `public void EquipWeaponToMain(Item weapon)` — **MRU(최근 장착 우선) 2슬롯 플로우**:
     - `weapon == null || weapon.itemId == 0`이면 리턴
     - 이미 `equippedWeapon != null && equippedWeapon.itemId == weapon.itemId`이면 리턴 (이미 주무기)
     - 이미 `subEquippedWeapon != null && subEquippedWeapon.itemId == weapon.itemId`이면 `SwapEquippedWeapon()` 호출 (Main ↔ Sub 즉시 스왑)
     - 미장착 무기라면: 기존 `equippedWeapon`이 유효할 경우 `subEquippedWeapon = equippedWeapon;`으로 자동 이동 후, `EquipWeapon(weapon); ChangeAnimationLayer();` 실행
  2. `public void SwapEquippedWeapon()` — **Phase 3 인게임 토글 키 공용 진입점**:
     - `subEquippedWeapon == null || subEquippedWeapon.itemId == 0`이면 `false`/리턴
     - `Item prevMain = equippedWeapon; Item nextMain = subEquippedWeapon;`
     - `subEquippedWeapon = prevMain;`
     - `EquipWeapon(nextMain); ChangeAnimationLayer();`
  3. `public void ClearSubWeapon()` — `subEquippedWeapon = null;`
  4. `public (int newAtk, int newDef, int deltaAtk, int deltaDef) PreviewWeaponEquipStats(Item candidateWeapon)`:
     - 현재 `playerStats.atk`/`def`와 현재 `equippedWeapon`의 `(itemId, GetWeaponLevel)` `Weapon.csv` 스탯, 그리고 `candidateWeapon`의 `(itemId, GetWeaponLevel)` `Weapon.csv` 스탯을 비교해 장착 후 예상 최종 `ATK`/`DEF`와 증감치(`deltaAtk`, `deltaDef`)를 정확히 반환한다. *(주의: `DataBase.EquipWeapon()`의 `CalculateAtk`/`CalculateDef` 실제 계산식 — 스톤/버프 보정 포함 여부 — 을 그대로 반영해 오차가 없도록 구현)*
- 초기화·세이브·로드 반영:
  - 새 게임 초기화 시 `subEquippedWeapon = null;`
  - `Save` 시 `savedata.saveSubWeapon = subEquippedWeapon;`
  - `Load` 시 `subEquippedWeapon = savedata.saveSubWeapon;` (구 세이브에서 `null`이면 안전하게 미장착 유지; `itemId != 0`이면 `Parser.Instance.TryGetItemById`로 마스터 `Item` 재바인딩, 단 `equippedWeapon`과 동일 ID면 중복 방지를 위해 `null` 정리)
- `SmithManager.cs` 보완 확인: 대장간에서 보조무기 강화 후 스왑 시 `EquipWeapon()`이 `GetWeaponLevel()`을 동적 조회하므로 별도 수정이 필요 없는지 검증.

---

## 2. 공통 메뉴 UI 아키텍처 구축 (`Assets/Scripts/UI/Menu/`)

기존 `Menu.prefab`의 16비트 네이비/골드 3단 레이아웃(상단 TopBar + 좌측 4탭 + 중앙 컨텐츠 + 우측 DetailPanel)을 유지하면서 내부 코드를 완전히 새로 작성한다.

### 2-1. 신규 스크립트 구성 (`Assets/Scripts/UI/Menu/`)

1. **`MenuUIController.cs`** (`MonoBehaviour`, `IMenuController`, `IBibleTutorialMenuBridge`)
   - **자체 프리팹 로드 싱글톤**: `Resources.Load<MenuUIController>("Prefabs/UI/Menu")` + `DontDestroyOnLoad(gameObject)` + 앱 종료 가드 + `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
   - `Awake()`에서 `MenuService.Register(this, this)`, `OnDestroy()`에서 `MenuService.Unregister(this)`.
   - 좌측 탭 4개(`0: Equip`, `1: Stone/Inventory`, `2: Bible`, `3: System`) 버튼의 `onClick`을 **코드(`Awake`)에서 바인딩**한다 (인스펙터 다중 `onClick` 체인 완전 제거).
   - **상태 전환 규칙**:
     - `OpenMenu()`: `uiObject.SetActive(true)`, `StatsBox` 표시, 서브 패널 숨김, **`topBarText`를 `"MENU"`(또는 로컬라이즈 타이틀)로 명시적 설정(기존 `시스템` 잔존 버그 수정)**, `DisplayPlayerStats()` 갱신, 첫 번째 탭 버튼 선택, `OnMenuOpened?.Invoke()`.
     - `EnterSubMenu(int tabIndex)`: `TutorialInputGate` 검사 → `StatsBox` 숨김 → `tabIndex == 3`이면 이식된 `System` 서브트리 활성화 + `SystemMenu.OnSystemOpen()`, `0/1/2`이면 `MenuUnifiedContentPanel.OpenTab(tabIndex)` 호출 → `OnSubMenuEntered?.Invoke(tabIndex)`.
     - `ExitSubMenu()`: `TutorialInputGate` & `PopupUI.IsAnyPopupActive` & `IsInSystemSubMenu` 검사 → 바이블 장착 슬롯 선택 모드 중이라면 먼저 바이블 그리드로 복귀할지/서브메뉴를 나갈지 기존 튜토리얼 규칙과 동일하게 처리 → 서브 패널 숨김 → `StatsBox` 복귀 + `DisplayPlayerStats()` 재계산 → **`topBarText`를 `"MENU"`로 복원** → 진입했던 탭 버튼 포커스 복원 → `OnSubMenuExited?.Invoke()`.
     - `CloseMenu()`: `TutorialInputGate` 검사 → UI 숨김, ActionMap `"Player"` 복귀, `DataBase.Instance.PauseGame(false)`, `OnMenuClosed?.Invoke()`.
   - **`IBibleTutorialMenuBridge` 완전 구현**:
     - `GetMenuTabButtonRect(tabIndex)` / `GetMenuTabButton(tabIndex)`
     - `GetBibleSlotRect(bibleItemId)` / `GetBibleSlotObject(bibleItemId)`
     - `CollectBibleEquipSlotRects(buffer)` / `GetDefaultBibleEquipSlotObject()`
     - `SelectedBibleItemIdForEquip`, `RefreshBibleEquipSlots()`, `OnBibleSlotSelectedForEquip`, `OnBibleEquipped`

2. **`MenuItemSlotView.cs`** (무기·성석·바이블 공통 슬롯 컴포넌트)
   - 필드: `Button button`, `Image iconImage`, `Image frameImage`, `GameObject selectedHighlight`, `TMP_Text badgeText` (장착 상태 배지용), `Image dimOverlay` (또는 `iconImage.color` 조정).
   - 바인딩 API:
     ```csharp
     public void Bind(
         Item item,
         Sprite icon,
         bool isOwned,
         string equipBadge,     // 무기: "M"/"S", 바이블: "↑"/"→"/"↓"/"←", 성석: ""
         bool isDimmed,         // 바이블 장착 중 톤다운 등
         Action<MenuItemSlotView> onSelected,
         Action<MenuItemSlotView> onClicked);
     ```
   - `ISelectHandler.OnSelect`에서 `onSelected?.Invoke(this)` 호출, `button.onClick`에서 `onClicked?.Invoke(this)` 호출.
   - 미보유 슬롯 정책:
     - **무기/바이블**: 기존처럼 미보유 아이템은 비활성(또는 숨김) 처리하여 보유 항목만 포커스 이동.
     - **성석(12개)**: 기존처럼 12칸 프레임은 모두 유지하되 미보유 칸은 아이콘만 숨김(빈 슬롯 선택 시 상세창 초기화).

3. **`GridSlotNavigator.cs`** (공통 2D 그리드 네비게이션 유틸리티)
   - 활성 + `interactable` 슬롯 리스트와 `columns` 값을 받아 상/하/좌/우 `Navigation.Mode.Explicit`를 자동 배선한다.
   - 1행만 존재할 때(예: 무기 5개, `columns = 5`)는 좌/우 순환, 상/하 차단.
   - 2행 이상일 때(예: 바이블 최대 10개 `columns = 5`, 성석 12개 `columns = 4`)는 같은 열 기준 상/하 이동(마지막 행에 슬롯이 적으면 가장 가까운 열로 보정) 및 좌/우 이동 지원.

4. **`MenuUnifiedContentPanel.cs`** (무기·성석·바이블 공유 중앙 패널)
   - **상단 영역 (`GridContainer`)**: `GridLayoutGroup` 1개를 3개 탭이 공유. 탭 진입 시 `constraintCount`와 셀 크기/간격만 탭 프리셋에 맞게 전환하고 `MenuItemSlotView` 풀을 재바인딩한다.
     - **무기 탭 (`tabIndex == 0`)**: `item.csv`의 `EItemType.weapon` 전체(5개)를 `1행×5열` (`columns = 5`)로 바인딩.
       - 장착 배지: `MAIN` 무기는 `"M"`, `SUB` 무기는 `"S"` 표기.
       - 클릭 시: `DataBase.Instance.EquipWeaponToMain(item)` 호출 → 효과음(`confirm`) → 그리드 배지 + 하단 `WeaponLoadoutStrip` + 우측 `MenuDetailPanel` 즉시 갱신 → 포커스 유지.
     - **성석 탭 (`tabIndex == 1`)**: 조디악 스톤 12개(`itemId 1~12`)를 `3행×4열` (`columns = 4`)로 바인딩. 클릭 동작 없음, 선택 시 우측 상세창 표시.
     - **바이블 탭 (`tabIndex == 2`)**: `item.csv`의 `EItemType.bible` 전체(현재 8종, **최대 10종까지 자동 수용**)를 `2행×5열` (`columns = 5`)로 동적 바인딩.
       - 장착 배지: 4방향 슬롯(`0:↑`, `1:→`, `2:↓`, `3:←`)에 장착된 바이블은 해당 방향 배지 + 톤다운 표시.
       - 클릭 시: 이미 장착 중이면 해제(`TutorialInputGate.BlockBibleUnequip` / `CanClickBibleSlot` 검사 필수!), 미장착이면 `BibleEquipPanel`의 기본 방향 슬롯(`Up`)으로 포커스 이동 + `OnBibleSlotSelectedForEquip` 발행.
   - **하단 영역 (탭별 교체 슬롯 모듈)**:
     - **무기 탭 → `WeaponLoadoutStrip` 활성화**:
       - 비인터랙티브 장착 요약 카드: `[MAIN 아이콘 + 이름]` `⇄` `[SUB 아이콘 + 이름 (없으면 "-")]`
       - 선택된 무기 기준 스탯 변화 요약(또는 우측 상세 패널과 중복되지 않게 역할 분담: 하단은 **Main/Sub 장착 슬롯 현황 + 플레이어 최종 ATK/DEF 변화(`183 → 195`)**, 우측은 **선택 무기 자체 상세 + Main 대비 증감(`+12`)**).
     - **바이블 탭 → `BibleEquipPanel` 활성화**:
       - 기존 4방향 `Up(0)`, `Right(1)`, `Down(2)`, `Left(3)` 버튼 슬롯 + 하단 안내 문구(`TXT_MENU_BIBLE_HELP`).
       - 방향 슬롯 클릭 시: `TutorialInputGate.CanClickBibleEquipSlot()` 검사 → 기존 해당 방향 바이블 교체 → `DataBase.Instance.EquipBible(item, slotIndex)` → 그리드·4방향 슬롯 갱신 → 원래 선택했던 바이블 슬롯으로 포커스 복귀 → `OnBibleEquipped` 발행.
     - **성석 탭 → 하단 영역 비활성화** (`GridContainer`가 중앙 박스 전체를 깔끔하게 사용).

5. **`MenuDetailPanel.cs`** (우측 공통 상세 패널)
   - 상단: `nameText` (주황색, `InputGlyphText`), `descText` (흰색, `InputGlyphText`).
   - 중단: 타입별 동적 스탯 영역 (`statBlockRoot`):
     - **무기 선택 시**:
       - `Level: {level}` + 장착 태그 (`[MAIN]` / `[SUB]` / 미장착)
       - 무기 스탯: `ATK: {wAtk} ({deltaAtk})`, `DEF: {wDef} ({deltaDef})` — 상승 시 초록(`#6BFF7B`), 하락 시 빨강(`#FF6B6B`), 동일 시 회색(`#B0B8C8`)
       - 플레이어 최종 스탯 미리보기: `ATK {curAtk} → {newAtk}`, `DEF {curDef} → {newDef}`
     - **바이블 선택 시 (1레벨 고정 버그 수정)**:
       - `int level = DataBase.Instance.GetBibleLevel(item.itemId);`
       - `Parser.Instance.magicsDict.TryGetValue((item.itemId, level), out Magic magic)` (없으면 `(item.itemId, 1)` 폴백)
       - 기본 행: `Level: {level}`, `SP Cost: {magic.cost}`
       - 0이 아닌 유효 수치만 조건부 행 추가(사전 조사 3번의 실제 계산식 반영):
         - `magic.damageRatio > 0f`: 피해 배율 (예: `Damage: {magic.damageRatio * 100f:0}%`)
         - `magic.atkRatio != 0f`: 공격력 보정 (예: `ATK: +{magic.atkRatio * 100f:0}%`)
         - `magic.defRatio != 0f`: 방어력 보정 (실제 게임 내 증감 부호에 맞춰 표기)
         - `magic.hpRecovery > 0`: `HP Recovery: +{magic.hpRecovery}`
         - `magic.spRecovery > 0`: `SP Recovery: +{magic.spRecovery}`
         - `magic.duration > 0f`: `Duration: {magic.duration:0.#}s`
         - `magic.tick > 0f`: `Interval: {magic.tick:0.#}s`
     - **성석 선택 시**: `statBlockRoot` 비활성화 (이름 + 설명만 깔끔하게 표시).
   - **하단 키 가이드 겹침 버그 수정**:
     - 기존 스크린샷에서 `Z확인` / `SPACE취소`가 겹치던 `MenuKeyIcon` + `MenuKey` 오버랩 구조를 폐기한다.
     - `KeyGuideRow_Confirm` / `KeyGuideRow_Cancel` 각각을 `HorizontalLayoutGroup` (`spacing = 10~14px`, `childForceExpandWidth = false`) 또는 `InputGlyphLabel` 단일 행(`GlyphEntry.ForAction("UI/Confirm", "KEY_CONFIRM", "Confirm")`)으로 배치해 키 아이콘 길이가 `Z`든 `SPACE`든 텍스트와 절대 겹치지 않도록 보장한다.

---

## 3. `Menu.prefab` 재구성 및 레거시 정리

1. **`Assets/Resources/Prefabs/UI/Menu.prefab` 교체**:
   - 루트 `Menu`: `Canvas` (`SortingOrder = 2`, `1920x1080`, 기존 설정 동일) + `CanvasGroup` + `MenuUIController.cs`.
   - 기존 `System` 서브트리(`Keyboard`, `Gamepad`, `Config`, `SystemMenu`, `OptionManager`, `KeySettingManager`, `RebindUI`, `ResolutionController`)는 **내부 참조를 유지한 채 새 `Menu.prefab`으로 그대로 이식**한다.
   - 기존 `StatsBox` (초상화 `FaceDisplay`, 레벨, SOUL 게이지, HP/SP/ATK/DEF)의 비주얼과 `LocalizedFont` 구성을 그대로 유지하고 `MenuUIController`에 연결한다.
   - 기존 `EquipBox`, `InventoryBox`, `Bible`, `TextBox`는 새 `MenuUnifiedContentPanel` + `MenuDetailPanel` 계층으로 교체한다.
2. **부트스트랩 교체 (`Assets/Scripts/Manager/GameStateManager.cs`)**:
   - `Awake()`의 `inventory = Inventory.Instance;` → `MenuUIController.Instance` 프리워밍으로 교체하고 미사용 `public Inventory inventory;` 필드 제거.
3. **레거시 파일 정리**:
   - 프로젝트 전체 참조 0건 확인 후 삭제:
     - `Assets/Scripts/UI/BodySlot.cs`
     - `Assets/Scripts/UI/StoneSlot.cs`
     - 구 `Assets/Scripts/UI/Inventory.cs`, `Menu.cs`, `WeaponSlot.cs`, `ItemSlot.cs`, `BibleSlot.cs`, `BibleEquipSlot.cs`, `MenuButtonSlot.cs` *(단, 삭제 전 `grep`으로 외부 참조가 0건인지 반드시 재확인)*

---

## 4. 로컬라이제이션 키 추가

`Assets/Resources/Localization/{KR,EN,JP,CHS,CHT}/StringText.csv`에 필요한 신규 라벨 키를 추가하고, 코드에서도 키가 없을 경우 안전한 영문 폴백 문자열을 사용하도록 처리한다.

- 신규 키 예시 (기존 키와 중복되지 않는 것만 추가):
  - `LABEL_MENU_TITLE` (`메뉴` / `MENU` / ...)
  - `LABEL_MAIN_WEAPON` (`주무기` / `MAIN` / ...)
  - `LABEL_SUB_WEAPON` (`보조무기` / `SUB` / ...)
  - `LABEL_COST` (`소모 SP` / `SP Cost` / ...)
  - `LABEL_DAMAGE_RATIO` (`피해 배율` / `Damage` / ...)
  - `LABEL_HP_RECOVERY` (`HP 회복` / `HP Heal` / ...)
  - `LABEL_SP_RECOVERY` (`SP 회복` / `SP Heal` / ...)
  - `LABEL_DURATION` (`지속 시간` / `Duration` / ...)
  - `LABEL_TICK` (`발동 주기` / `Interval` / ...)

---

## 5. 정적 검증 및 플레이테스트 체크리스트

### 정적 검증 (필수)
- [ ] `dotnet build Assembly-CSharp.csproj --no-restore` 컴파일 오류 0건, 신규/수정 파일 경고 0건
- [ ] `Menu.prefab` YAML 무결성 검증 (중복/댕글링 `fileID` 0건, Missing Script 0건, `PopupUI` 미포함 확인)
- [ ] `MenuUIController`가 `IMenuController`, `IBibleTutorialMenuBridge`를 모두 구현하고 `MenuService.Register(this, this)`를 호출함
- [ ] `SaveData` 구 버전 세이브(`saveSubWeapon == null`) 로드 시 예외 0건 확인

### 에디터 플레이테스트 확인 항목
- [ ] 메뉴 열기/닫기 시 TopBar에 `"MENU"`가 정상 표시되고, `Z 확인` / `SPACE 취소` 키 가이드가 겹치지 않음
- [ ] **무기 탭**: 5개 아이콘 1×5 그리드 표시, 미장착 무기 클릭 시 `새 무기 → MAIN / 기존 MAIN → SUB` 전환, `SUB` 클릭 시 `MAIN ↔ SUB` 스왑, 우측 상세창의 `ATK`/`DEF` 증감 및 최종 플레이어 스탯 미리보기가 실제 장착 결과와 100% 일치
- [ ] **성석 탭**: 12개 아이콘 3×4 그리드 표시 및 상/하/좌/우 2D 네비게이션 정상 동작
- [ ] **바이블 탭**: 최대 10개 대응 2×5 그리드 표시, 레벨업된 바이블 선택 시 실제 현재 레벨의 `Magic.csv` 세부 스탯이 정확히 표기, 4방향 장착/교체/해제 정상 동작
- [ ] **시스템 탭**: 이식된 `Game Config` / `Keyboard` / `Gamepad` / `Return Title` 정상 동작 및 언어 변경 즉시 반영
- [ ] **바이블 튜토리얼**: 첫 채플 진입 바이블 튜토리얼 전체 시퀀스 정상 완주

---

## 6. 필수 작업 로그 작성 (Phase 3 인계용)

작업이 끝나면 **`docs/logs/menu_phase2_remake_log.md`** 파일을 생성하고 아래 형식으로 결과를 기록한다. Phase 3(인게임 무기 스왑 키 입력 · 리바인드 · HUD 주/보조 무기 표시) 지시서는 이 로그를 기준으로 작성한다.

```markdown
# Menu UI 리메이크 Phase 2 작업 로그 (공통 UI 셸 · 무기 2슬롯 · 바이블 10개/상세 스탯)

- 작업 일시: YYYY-MM-DD
- 대상 브랜치/커밋:
- 작업 결과 요약: (성공 / 부분 완료 / 보류)

## 1. 생성 / 수정 / 삭제 파일 목록
- 신규 생성:
- 수정:
- 삭제:

## 2. DataBase / SaveData 무기 2슬롯 구현 결과
- 추가된 필드 및 메서드 시그니처 (`subEquippedWeapon`, `EquipWeaponToMain`, `SwapEquippedWeapon`, `PreviewWeaponEquipStats` 등)
- 구 세이브(`saveSubWeapon == null`) 하위 호환 처리 요약
- `SmithManager` / `PlayerCombat` 호환 확인 결과

## 3. 공통 메뉴 UI 및 Prefab 리메이크 요약
- `Menu.prefab` 최종 계층 요약 (공통 슬롯 그리드 / 탭별 하단 모듈 / 우측 상세 패널 / 이식된 System 서브트리)
- 바이블 스탯 실제 계산식 검증 결과 (`enhance`의 `defRatio` 부호 포함)
- 수정된 기존 버그 2건(키 가이드 겹침, TopBar 잔존) 처리 결과
- 로컬라이제이션 추가 키 목록

## 4. 정적 검증 결과
- 컴파일 결과:
- 프리팹 YAML 무결성 / Missing Script 검사:
- 레거시 스크립트 삭제 및 잔존 참조 0건 확인:

## 5. Phase 3(인게임 무기 스왑 입력 & HUD) 인계 사항
- 인게임 스왑 시 호출해야 할 `DataBase` 진입점 및 이벤트 필요 여부(예: `OnWeaponChanged` 이벤트 추가 여부)
- `InGameUIManager` HUD 연동 시 참고할 스프라이트/레이아웃 포인트
- 발견된 이슈 또는 에디터 수동 확인 필요 항목
```
