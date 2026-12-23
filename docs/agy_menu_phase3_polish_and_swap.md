# AGY 작업 지시서 — Night Castle Menu UI 리메이크 Phase 3: 슬롯 UI 보정 · 무기 슬롯 장착 플로우 통일 · 인게임 무기 스왑 & HUD 연동

## 작업 목표

Phase 2 플레이테스트 피드백 3건을 반영해 메뉴 UI를 완성하고, Phase 3 범위인 **인게임 주/보조 무기 스왑 입력·키 리바인드·HUD 표시**를 구현한다.

1. **`MenuItemSlot` 하이라키 렌더 순서 수정**: 선택 하이라이트(`SelectedHighlight`)가 아이템 아이콘을 가리지 않도록 아이콘과 배지 순서를 바로잡는다.
2. **장착 배지 `Image` 컴포넌트 전환**: 무기의 `M`/`S` 및 바이블의 방향키 `BadgeText`(TMP)를 `BadgeIcon`(`Image`)으로 교체하고 인스펙터에서 커스텀 스프라이트를 바로 지정할 수 있게 노출한다.
3. **무기 장착 플로우를 바이블과 동일하게 통일**: MRU 자동 밀어내기 대신, **상단 무기 그리드 선택 → 하단 `[주무기]`/`[보조무기]` 슬롯 선택 장착** 방식으로 바이블과 100% 같은 조작감으로 통일한다.
4. **인게임 무기 스왑 키 입력 & 리바인드**: `Player/WeaponSwap` 액션 추가, `InputManager` 핸들러 + 안전 가드 구현, 키보드/게임패드 리바인드 UI 연동.
5. **인게임 HUD 주/보조 무기 표시**: `InGameUI.prefab`에 주무기/보조무기 아이콘 + 스왑 키 글리프 HUD 추가 및 `DataBase.OnWeaponChanged` 실시간 연동.
6. **완료 산출물**: 코드/프리팹 수정 + 작업 로그 `docs/logs/menu_phase3_swap_and_polish_log.md` 생성.

---

## 0. 사전 조사 (수정 전 필수 확인)

1. `Assets/Resources/Prefabs/UI/Menu.prefab` 내 `MenuItemSlot_01..12` 자식 구조 및 `WeaponLoadoutStrip` 구조 확인.
2. `Assets/Resources/InputActions/ActionMaps.inputactions`의 `Player` 액션맵과 `InputManager.cs`, `RebindUI.cs`, `KeySettingManager.cs`의 액션 바인딩·저장 방식 확인.
3. `Assets/Resources/Prefabs/UI/InGameUI.prefab`과 `InGameUIManager.cs`의 `mToggleObjects` (`CanvasGroup[]`) 계층 및 기존 HUD 배치(체력/정신력/스태미나/바이블 UI 위치)를 확인해 무기 HUD가 기존 요소와 겹치지 않는 위치를 확정한다.
4. `Assets/Resources/Prefabs/UI/Option.prefab`(타이틀 씬 옵션)에도 `Keyboard`/`Gamepad` 키 리바인드 목록이 있다면 `Menu.prefab`의 `System`과 동일하게 `WeaponSwap` 버튼을 동기화해야 하는지 확인한다.

---

## 1. Phase 2 UI 마무리 3건 (`Menu.prefab` & `Assets/Scripts/UI/Menu/`)

### 1-1. `MenuItemSlot_01..12` 하이라키 렌더 순서 수정
- Unity UGUI는 하이라키 **아래쪽 자식이 더 위(전면)에 렌더링**된다.
- 현재 `SelectedHighlight`가 `IconImage`보다 아래에 있어 선택된 슬롯의 아이콘을 가리는 문제가 있으므로, `Menu.prefab`의 `MenuItemSlot_01..12` 전체 자식 순서를 아래 순서로 통일한다:
  1. `SelectedHighlight` *(최하단 레이어 — 아이콘 뒤 배경 하이라이트)*
  2. `DimOverlay` *(또는 비활성화 후 `IconImage.color`로 톤다운 처리; 딤을 아이콘 위에 씌우려면 `IconImage` 바로 아래 배치하되 불투명도 `alpha ≈ 0.45` 이하 유지)*
  3. `IconImage` *(아이템 아이콘이 `SelectedHighlight` 위에 선명하게 표시)*
  4. `BadgeIcon` *(최상단 코너 레이어 — 아이콘 위 우하단 코너에 장착 배지 표시)*
- **검증**: 무기·바이블·성석 3개 탭 모두에서 슬롯 선택 시 아이콘이 가려지지 않고 하이라이트 배경 위에 또렷하게 표시되어야 한다.

### 1-2. `BadgeText`(TMP) → `BadgeIcon`(`Image`) 컴포넌트 전환
- `Menu.prefab`의 `MenuItemSlot_01..12`에서 `BadgeText` (`TextMeshProUGUI`, `LocalizedFont`)를 제거하고 **`BadgeIcon` (`Image`)** 오브젝트로 교체한다:
  - `RectTransform`: 우하단 코너 앵커(`Anchor Min/Max = (1, 0)`, `Pivot = (1, 0)`, 크기 약 `32×32`~`40×40`, 안쪽 여백 `4~6px`)
  - `Image`: `Preserve Aspect = true`, `Raycast Target = false`
- `Assets/Scripts/UI/Menu/MenuItemSlotView.cs` 수정:
  - `badgeText` 필드 제거 → `[SerializeField] private Image badgeIcon;` 추가
  - `Bind(...)`의 `string equipBadge` 매개변수를 **`Sprite equipBadgeSprite`**로 변경:
    - `equipBadgeSprite != null`이면 `badgeIcon.sprite = equipBadgeSprite; badgeIcon.gameObject.SetActive(true);`
    - `null`이면 `badgeIcon.gameObject.SetActive(false);`
- `Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs` 수정:
  - 인스펙터에서 추후 커스텀 픽셀아트 배지 스프라이트를 바로 지정할 수 있도록 `[Header("Equip Badge Sprites")]` 6개 필드 추가:
    ```csharp
    [Header("Equip Badge Sprites")]
    [SerializeField] private Sprite weaponMainBadgeSprite;
    [SerializeField] private Sprite weaponSubBadgeSprite;
    [SerializeField] private Sprite bibleUpBadgeSprite;
    [SerializeField] private Sprite bibleRightBadgeSprite;
    [SerializeField] private Sprite bibleDownBadgeSprite;
    [SerializeField] private Sprite bibleLeftBadgeSprite;
    ```
  - 스프라이트가 아직 미할당(`null`)이어도 예외 없이 안전하게 동작해야 한다.

### 1-3. 무기 장착 플로우를 바이블과 동일한 "그리드 → 하단 슬롯" 방식으로 통일
- **`Assets/Scripts/Manager/DataBase.cs` 확장**:
  - 기존 `EquipWeaponToMain(Item)` 외에 슬롯 인덱스 지정 메서드 추가:
    ```csharp
    // slotIndex: 0 = Main(주무기), 1 = Sub(보조무기)
    public void EquipWeaponToSlot(Item weapon, int slotIndex)
    ```
    - `slotIndex == 0` (주무기):
      - `weapon`이 현재 `subEquippedWeapon`과 동일 ID면 `SwapEquippedWeapon()` 실행
      - 아니면 `EquipWeapon(weapon); ChangeAnimationLayer();` (기존 `subEquippedWeapon`은 유지, `OnWeaponChanged` 발행)
    - `slotIndex == 1` (보조무기):
      - `weapon`이 현재 `equippedWeapon`과 동일 ID면 무시(주무기는 비울 수 없음)
      - 아니면 `subEquippedWeapon = weapon;` + `OnWeaponChanged?.Invoke(equippedWeapon, subEquippedWeapon);`
- **`Assets/Scripts/UI/Menu/WeaponLoadoutStrip.cs` 인터랙티브 슬롯화**:
  - `[주무기]`(0번)와 `[보조무기]`(1번) 카드에 각각 `Button` + 선택 하이라이트(`ISelectHandler`)를 부여하고, 두 슬롯 간 **좌/우 명시적 네비게이션 (`Main ↔ Sub`, 상/하 `null`)**을 설정한다.
  - 하단에 바이블 탭의 안내 문구와 동일한 스타일로 안내 텍스트(`TXT_MENU_WEAPON_HELP`: 예 `"무기를 장착할 슬롯을 선택하세요."`)를 배치한다.
- **`MenuUnifiedContentPanel.cs` & `MenuUIController.cs` 무기 탭 플로우 (바이블 탭과 100% 동일)**:
  1. **상단 1×5 무기 그리드에서 클릭**:
     - **이미 `SUB`(보조무기)에 장착된 무기 클릭**: 즉시 보조무기 해제(`DataBase.Instance.ClearSubWeapon()`) + `confirm` SFX + 그리드/하단 카드 갱신 + 현재 무기 슬롯 포커스 유지.
     - **이미 `MAIN`(주무기)에 장착된 무기 클릭**: 주무기는 비울 수 없으므로 `cancel` SFX 재생 후 유지.
     - **미장착 무기 클릭**: 해당 무기를 `pendingWeaponForEquip`으로 저장 + 톤다운 표시 + `confirm` SFX + **하단 `WeaponLoadoutStrip`의 `[주무기]`(0번) 슬롯으로 포커스 이동** (`isSelectingWeaponEquipSlot = true`).
  2. **하단 `[주무기]` / `[보조무기]` 슬롯 탐색 및 클릭**:
     - `[주무기]` 슬롯 선택(호버) 시: `MenuDetailPanel` 및 하단 스탯바에 `pendingWeaponForEquip`을 주무기에 장착했을 때의 `ATK`/`DEF` 증감 미리보기 표시.
     - `[보조무기]` 슬롯 선택(호버) 시: 현재 주무기 스탯 유지 표시(변화 없음).
     - 슬롯 클릭 시: `DataBase.Instance.EquipWeaponToSlot(pendingWeaponForEquip, slotIndex)` 실행 + `confirm` SFX + 그리드 배지 및 하단 카드 갱신 + `isSelectingWeaponEquipSlot = false` + **원래 선택했던 상단 무기 슬롯으로 포커스 복귀**.
  3. **하단 슬롯 선택 중 `Cancel(SPACE)` 입력 (`MenuUIController.ExitSubMenu`)**:
     - 무기 슬롯 선택 모드(`isSelectingWeaponEquipSlot`) 또는 바이블 장착 슬롯 선택 모드(튜토리얼 게이트가 차단하지 않을 때)에서 `Cancel` 입력 시 서브메뉴 전체를 나가지 않고 **선택만 취소하여 원래 상단 그리드 슬롯으로 포커스 복귀**한다.

---

## 2. 인게임 무기 스왑 키 입력 & 리바인드

### 2-1. `Assets/Resources/InputActions/ActionMaps.inputactions`
- `Player` 액션맵에 신규 액션 **`WeaponSwap`** (`type: Button`) 추가:
  - Keyboard 기본 바인딩: `<Keyboard>/v` (`groups: "PC;KeyBoard"`)
  - Gamepad 기본 바인딩: `<Gamepad>/leftTrigger` (`groups: ";GamePad"`)

### 2-2. `Assets/Scripts/Manager/InputManager.cs`
- `OnWeaponSwap(InputAction.CallbackContext context)` 구현 및 `PlayerInput` 이벤트 연결:
  - `if (!context.performed) return;`
  - **안전 가드**:
    - `IsTutorialGateActive()` 시 리턴
    - `MenuService.HasActiveMenu` 시 리턴
    - `PopupUI.HasInstance && PopupUI.Instance.IsAnyPopupActive` 시 리턴
    - `DialogUI` / `MapUI` / `SmithManager` / `LaboratoryManager` 활성 시 리턴
    - 플레이어 사망, 피격 경직, 캐스팅 중, 또는 공격 애니메이션 도중에는 스왑 차단 (`PlayerController` / `Animator` 상태 확인 후 기존 `OnAttack`/`OnMagicUse`와 동일한 수준으로 가드)
  - 실행:
    ```csharp
    if (DataBase.Instance != null && DataBase.Instance.SwapEquippedWeapon())
    {
        SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
    }
    ```

### 2-3. 키/패드 리바인드 UI 확장
- `Menu.prefab`의 `System/OptionCanvas/Keyboard` 및 `Gamepad` (사전 조사 4번에서 `Option.prefab`도 동일 구조라면 함께 반영):
  - 기존 6개 버튼(`Attack`, `Jump`, `Bible`, `Menu`, `Dash`, `Map`) 아래에 **`WeaponSwapButton`** (`BindingButton.cs` + `LocalizedFont`, 액션 경로 `"Player/WeaponSwap"`, 로컬라이제이션 키 `LABEL_KEY_WEAPON_SWAP`) 추가.
  - 상/하 `Navigation` 연결 및 `Reset` / `Close` 버튼과의 네비게이션 체인 유지.
  - `RebindUI`의 저장(`SaveKeyConfig`) 및 초기화(`ResetAllBinding`)에 자동 포함되는지 확인.

---

## 3. 인게임 HUD 주/보조 무기 표시 (`InGameUI.prefab`)

### 3-1. 신규 컴포넌트 `Assets/Scripts/UI/InGameWeaponHUD.cs`
- 필드:
  - `[SerializeField] private Image mainWeaponIcon;`
  - `[SerializeField] private Image subWeaponIcon;`
  - `[SerializeField] private GameObject subWeaponSlotRoot;` *(또는 빈 슬롯 프레임 유지 + 아이콘만 비활성)*
  - `[SerializeField] private TMP_Text swapKeyGlyphText;` *(`InputGlyphLabel.AttachOrGet`으로 `"Player/WeaponSwap"` 글리프 자동 표시)*
- 동작:
  - `OnEnable()`: `DataBase.Instance.OnWeaponChanged += HandleWeaponChanged;` 구독 + 현재 `DataBase.Instance.equippedWeapon` / `subEquippedWeapon`으로 즉시 1회 `Refresh(...)` 호출.
  - `OnDisable()`: 이벤트 구독 해제.
  - `Refresh(Item mainWeapon, Item subWeapon)`:
    - `mainWeapon` 아이콘: `Parser.Instance.GetSprite(mainWeapon.itemSprite, Parser.Instance.itemSprites)`
    - `subWeapon` 아이콘: 유효하면 스프라이트 표시 + `swapKeyGlyphText` 활성; 미장착(`null` 또는 `itemId == 0`)이면 `subWeaponIcon.gameObject.SetActive(false)` + 스왑 키 글리프 톤다운 또는 숨김.

### 3-2. `Assets/Resources/Prefabs/UI/InGameUI.prefab` & `InGameUIManager.cs`
- 기존 HUD 요소(체력/정신력/스태미나 게이지, 바이블 캐스팅, 미니맵/시계 등)와 겹치지 않는 코너(예: 좌하단 또는 기존 상태 아이콘 옆)에 `WeaponHUD` 컨테이너 배치.
- 기존 UI 프레임 스프라이트(`ui_backRect.png`, `ui_button_default.png`) 재사용: 주무기 슬롯(메인 크기) + 옆/우하단에 보조무기 슬롯(약 70~75% 크기) + 스왑 키 글리프.
- **`InGameUIManager.mToggleObjects` (`CanvasGroup[]`)** 하위 또는 배열에 `WeaponHUD`를 포함해 레터박스/컷신 연출 시 다른 HUD와 함께 자동 페이드 아웃/인 되도록 연동.

---

## 4. 로컬라이제이션 키 추가 (`KR, EN, JP, CHS, CHT` + Source)

기존 키와 중복되지 않는 신규 키만 추가한다:
- `TXT_MENU_WEAPON_HELP` (`무기를 장착할 슬롯을 선택하세요.` / `Select a slot to equip the weapon.` / ...)
- `LABEL_KEY_WEAPON_SWAP` (`무기 교체` / `Swap Weapon` / `武器切替` / `切換武器` / `切换武器`)

---

## 5. 정적 검증 및 플레이테스트 체크리스트

### 정적 검증 (필수)
- [ ] `dotnet build Assembly-CSharp.csproj --no-restore` 컴파일 오류 0건, 신규/수정 파일 경고 0건
- [ ] `Menu.prefab` / `InGameUI.prefab` YAML 무결성 검증 (중복/댕글링 `fileID` 0건, Missing Script 0건)
- [ ] `MenuItemSlot_01..12` 전체 자식 순서 확인 (`SelectedHighlight` < `IconImage` < `BadgeIcon`) 및 `BadgeText` 잔존 0건 확인
- [ ] `ActionMaps.inputactions` JSON 문법 무결성 및 `Player/WeaponSwap` Keyboard+Gamepad 바인딩 확인

### 에디터 플레이테스트 확인 항목
- [ ] 무기·바이블·성석 탭에서 슬롯 선택 시 아이콘이 하이라이트에 가려지지 않음
- [ ] `MenuUnifiedContentPanel` 인스펙터에 6종 `BadgeSprite` 필드가 정상 노출되고, 스프라이트 미할당 상태에서도 에러 없이 동작
- [ ] **무기 장착 플로우**: 미장착 무기 클릭 → 하단 `[주무기]`/`[보조무기]` 선택 → 장착 후 상단 그리드 복귀, 보조무기 클릭 시 해제, 하단 선택 중 `SPACE`로 취소 복귀
- [ ] **인게임 스왑**: `V` 키 / 게임패드 `LT`로 주/보조 무기 즉시 전환 + 애니메이션 레이어/공격 방식/스탯 정상 반영 + `InGameUI` HUD 아이콘 즉시 교체
- [ ] **키 리바인드**: `System → 키보드/게임패드 설정`에서 `무기 교체` 키 변경 → 저장 → HUD 글리프 즉시 갱신 및 변경된 키로 스왑 동작

---

## 6. 필수 작업 로그 작성

작업 완료 후 **`docs/logs/menu_phase3_swap_and_polish_log.md`**를 생성해 아래 항목을 기록한다.

```markdown
# Menu UI 리메이크 Phase 3 작업 로그 (UI 보정 · 무기 슬롯 플로우 · 인게임 스왑 & HUD)

- 작업 일시: YYYY-MM-DD
- 대상 브랜치/커밋:
- 작업 결과 요약: (성공 / 부분 완료 / 보류)

## 1. 생성 / 수정 파일 목록
- 신규 생성:
- 수정:

## 2. Phase 2 UI 보정 결과
- `MenuItemSlot_01..12` 최종 자식 순서 및 `BadgeIcon`(`Image`) 전환 요약
- `MenuUnifiedContentPanel` 인스펙터 노출 `BadgeSprite` 6종 목록
- 무기 장착 플로우(그리드 → 하단 `[주무기]`/`[보조무기]` 슬롯 + 취소 복귀) 구현 요약

## 3. 인게임 무기 스왑 & 키 리바인드 결과
- `ActionMaps.inputactions` 추가 액션 및 기본 바인딩
- `InputManager.OnWeaponSwap` 가드 조건 요약
- 리바인드 UI 반영 범위 (`Menu.prefab` / `Option.prefab`)

## 4. 인게임 HUD 연동 결과
- `InGameUI.prefab` 내 `WeaponHUD` 위치/계층 및 `mToggleObjects` 연동 여부
- `InGameWeaponHUD.cs` 이벤트 구독 및 글리프 표시 요약

## 5. 정적 검증 결과 및 남은 수동 작업
- 컴파일 / 프리팹 YAML / Missing Script 검증 결과
- 인스펙터에서 사용자가 직접 연결할 항목 (예: 6종 `BadgeSprite` 에셋 할당)
```
