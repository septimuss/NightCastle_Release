# Menu UI 리메이크 Phase 3 작업 로그 (UI 보정 · 무기 슬롯 플로우 · 인게임 스왑 & HUD)

- 작업 일시: 2026-12-23
- 대상 브랜치/커밋: `main` (`ee44365`)
- 작업 결과 요약: **성공** (컴파일 오류 0건, 신규/수정 파일 경고 0건, `Menu.prefab` / `InGameUI.prefab` / `InputManager.prefab` / `Title.unity` YAML 무결성 & Missing Script 0건, `ActionMaps.inputactions` JSON 무결성 검증 완료)

---

## 1. 생성 / 수정 파일 목록

### 신규 생성
- `Assets/Scripts/UI/InGameWeaponHUD.cs` (및 `.meta`)
- `docs/logs/menu_phase3_swap_and_polish_log.md`

### 수정
- `Assets/Scripts/Manager/DataBase.cs` (`EquipWeaponToSlot` 추가)
- `Assets/Scripts/Manager/InputManager.cs` (`OnWeaponSwap` 구현 및 안전 가드 추가)
- `Assets/Scripts/UI/Menu/MenuItemSlotView.cs` (`BadgeText` → `BadgeIcon` `Image` 전환)
- `Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs` (6종 `BadgeSprite` 인스펙터 노출 + 무기 그리드 → 하단 `[주무기]`/`[보조무기]` 슬롯 장착 플로우)
- `Assets/Scripts/UI/Menu/WeaponLoadoutStrip.cs` (`Main`/`Sub` 카드 인터랙티브 `Button`화, 좌/우 Explicit 네비게이션, 선택 하이라이트, 안내 문구 `HelpText`)
- `Assets/Scripts/UI/Menu/MenuDetailPanel.cs` (`ShowWeaponPreview(Item, bool previewAsMain)` 추가 — 보조무기 호버 시 스탯 변화 없음 표시)
- `Assets/Scripts/UI/Menu/MenuUIController.cs` (`ExitSubMenu`에서 무기 슬롯 선택 모드 `Cancel` 취소 복귀 처리)
- `Assets/Scripts/UI/Menu/MenuTabButtonView.cs` (`IDeselectHandler` 옵션 콜백 추가)
- `Assets/Scripts/UI/KeySettingManager.cs` (`weaponSwapLabel` 필드 및 `LABEL_KEY_WEAPON_SWAP` 로컬라이즈 반영)
- `Assets/Scripts/UI/DialogUI.cs` (`HasInstance` 정적 프로퍼티 추가)
- `Assets/Scripts/Map/MapUI.cs` (`HasInstance` 정적 프로퍼티 추가)
- `Assets/Scripts/Data/StringText.cs` (`TXT_MENU_WEAPON_HELP`, `LABEL_KEY_WEAPON_SWAP` 추가)
- `Assets/Resources/InputActions/ActionMaps.inputactions` (`Player/WeaponSwap` 액션 및 Keyboard/Gamepad 바인딩 추가)
- `Assets/Resources/Prefabs/System/InputManager.prefab` (`Player/WeaponSwap` → `InputManager.OnWeaponSwap` 이벤트 배선)
- `Assets/Resources/Prefabs/UI/Menu.prefab` (`MenuItemSlot_01..12` 렌더 순서/`BadgeIcon`, `WeaponLoadoutStrip` 인터랙티브 카드/`HelpText`, `Keyboard`/`Gamepad` `WeaponSwapButton` 추가)
- `Assets/Resources/Prefabs/UI/InGameUI.prefab` (좌하단 `WeaponHUD` 배치 및 `InGameUIManager.mToggleObjects` 연동)
- `Assets/Scenes/Title.unity` (타이틀 키보드/게임패드 리바인드 목록에 `WeaponSwapButton` 및 `weaponSwapLabel` 동기화)
- `Assets/Localization/Source/StringText.csv` 및 `Assets/Resources/Localization/{KR,EN,JP,CHS,CHT}/StringText.csv` (`4017 TXT_MENU_WEAPON_HELP`, `4018 LABEL_KEY_WEAPON_SWAP`)
- `Assembly-CSharp.csproj` (`InGameWeaponHUD.cs` 포함)

---

## 2. Phase 2 UI 보정 결과

### `MenuItemSlot_01..12` 최종 자식 순서 및 `BadgeIcon`(`Image`) 전환
- 12개 슬롯 전체의 자식 렌더 순서를 아래 순서로 통일(아래쪽 자식이 전면 렌더링):
  1. `SelectedHighlight` *(아이콘 뒤 배경 하이라이트)*
  2. `DimOverlay` *(배경 톤다운, 아이콘 자체는 `IconImage.color`로 톤다운)*
  3. `IconImage` *(아이템 아이콘 — 선택 하이라이트 위에 선명하게 표시)*
  4. `BadgeIcon` *(최상단 우하단 코너 `Image`, `Anchor (1,0)`, `Pivot (1,0)`, `pos (-6, 6)`, `size (36, 36)`, `PreserveAspect = true`, `RaycastTarget = false`)*
- 기존 `BadgeText` (`TextMeshProUGUI` + `LocalizedFont`) 완전 제거(잔존 0건).

### `MenuUnifiedContentPanel` 인스펙터 노출 `BadgeSprite` 6종
- `weaponMainBadgeSprite`
- `weaponSubBadgeSprite`
- `bibleUpBadgeSprite`
- `bibleRightBadgeSprite`
- `bibleDownBadgeSprite`
- `bibleLeftBadgeSprite`
- 미할당(`null`) 상태에서도 예외 없이 `BadgeIcon`을 비활성 유지하며 정상 동작.

### 무기 장착 플로우 통일 (그리드 → 하단 `[주무기]`/`[보조무기]` 슬롯)
- **`DataBase.EquipWeaponToSlot(Item weapon, int slotIndex)`**:
  - `slotIndex == 0` (주무기): 대상이 현재 보조무기면 `SwapEquippedWeapon()` 실행, 아니면 `EquipWeapon(weapon)` + `ChangeAnimationLayer()` (기존 보조무기 유지).
  - `slotIndex == 1` (보조무기): 대상이 현재 주무기면 무시, 아니면 `subEquippedWeapon = weapon` + `OnWeaponChanged` 발행.
- **조작 플로우**:
  - 상단 그리드에서 **미장착 무기 클릭** → `pendingWeaponForEquip` 저장 + 톤다운 + 하단 `WeaponLoadoutStrip` `[주무기]`(0번) 슬롯으로 포커스 이동.
  - 상단 그리드에서 **이미 `SUB` 장착 무기 클릭** → `ClearSubWeapon()` 즉시 해제 + `confirm` SFX + 포커스 유지.
  - 상단 그리드에서 **이미 `MAIN` 장착 무기 클릭** → `cancel` SFX 후 유지(주무기 비우기 불가).
  - 하단 `[주무기]`/`[보조무기]` 슬롯 좌/우 탐색: `[주무기]` 호버 시 예상 최종 `ATK`/`DEF` 증감 미리보기, `[보조무기]` 호버 시 현재 주무기 스탯 유지(변화 없음) 표시.
  - 하단 슬롯 클릭 → `EquipWeaponToSlot` 장착 완료 + 원래 상단 무기 슬롯으로 포커스 복귀.
  - 하단 슬롯 선택 중 `Cancel(SPACE)` 입력 → 서브메뉴를 나가지 않고 선택만 취소하여 원래 상단 무기 슬롯으로 포커스 복귀.

---

## 3. 인게임 무기 스왑 & 키 리바인드 결과

- **`ActionMaps.inputactions`**:
  - `Player` 액션맵에 `WeaponSwap` (`type: Button`, `id: e4a7c8b1-92d5-4f3a-b610-7c2e9a4d5f81`) 추가.
  - 기본 바인딩: Keyboard `<Keyboard>/v` (`PC;KeyBoard`), Gamepad `<Gamepad>/leftTrigger` (`;GamePad`).
- **`InputManager.OnWeaponSwap` 안전 가드**:
  - `context.performed` 체크
  - 튜토리얼 게이트(`IsTutorialGateActive()`), 메뉴(`MenuService.HasActiveMenu`), 팝업(`PopupUI.IsAnyPopupActive`), 대화(`DialogUI`), 지도(`MapUI.isMapVisible`), 대장간(`SmithManager.IsEnhanceUIActive`), 연구소(`LaboratoryManager.IsEnhanceUIActive`) 활성 시 차단
  - 플레이어 사망(`db.isPlayerDead || pc.dead`), 입력 차단(`db.isInputBlocked`), 피격(`pc.damaged`), 근접 공격 중(`pc.inputattack`), 활 조준 중(`pc.isAiming`), 대시 중(`pc.dashing`), 바이블 캐스팅 중(`animator.GetBool("cast") || pc.castFinished`) 차단
  - 통과 시 `DataBase.Instance.SwapEquippedWeapon()` 호출 후 성공 시 `confirm` SFX 재생.
- **리바인드 UI 반영 범위**:
  - `Option.prefab`에는 키 리바인드 UI가 없고 `Title.unity`에 `KeySettingManager`(Keyboard/Gamepad)가 배치되어 있음을 확인하여, **`Menu.prefab`과 `Title.unity` 양쪽 모두**의 Keyboard/Gamepad `KeyList`에 `WeaponSwapButton` (`actionPath: Player/WeaponSwap`, `y = -240`) 및 `KeySettingManager.weaponSwapLabel`을 동기화했다.
  - `Menu.prefab`의 Explicit 네비게이션 체인(`MapButton ↔ WeaponSwapButton ↔ Close/Reset`) 연결 완료. `RebindUI`의 `SaveKeyConfig` 및 `ResetAllBinding`에 자동 포함.

---

## 4. 인게임 HUD 연동 결과

- **`InGameUI.prefab` `WeaponHUD` 계층 및 배치**:
  - 위치: 좌하단 코너(`Anchor (0, 0)`, `Pivot (0, 0)`, `pos (32, 32)`, `size (240, 140)`) — 좌상단 HP/SP/Soul/Stamina, 상단 중앙 `ClockBar`, 우상단 상태 아이콘, 하단 중앙 `BossHpBar`(`x = 435..1485`)와 비겹침.
  - 구성: `MainWeaponSlot` (`110×110`, `ui_backRect.png`) + `SubWeaponSlot` (`82×82`, 약 75% 크기) + `SwapKeyGlyphText` (`SubWeaponSlot` 상단 중앙).
  - **`InGameUIManager.mToggleObjects`** (`CanvasGroup[]`)에 `WeaponHUD`의 `CanvasGroup`(`fileID: 7400000000000000003`)을 추가하여 레터박스/컷신 연출 시 다른 HUD와 함께 자동 숨김/표시 연동.
- **`InGameWeaponHUD.cs`**:
  - `OnEnable`/`Start`에서 `DataBase.Instance.OnWeaponChanged` 구독 + 초기 1회 `Refresh()`, `OnDisable`/`OnDestroy`에서 안전 해제.
  - `InputGlyphLabel.AttachOrGet(swapKeyGlyphText)`로 `"Player/WeaponSwap"` 글리프를 자동 표시하고, 보조무기 미장착 시 `subWeaponIcon` 비활성 + 스왑 키 글리프 톤다운(`alpha = 0.35`).

---

## 5. 정적 검증 결과 및 남은 수동 작업

### 정적 검증 결과
- **컴파일**: `dotnet build Assembly-CSharp.csproj --no-restore` — **오류 0건**, 신규/수정 파일 경고 **0건**.
- **`Menu.prefab`**: YAML 오브젝트 1,267개, 중복/댕글링/계층 불일치/Missing Script **0건**, `MenuItemSlot_01..12` 자식 순서 `[SelectedHighlight, DimOverlay, IconImage, BadgeIcon]` 일치, `BadgeText` **0건**, 6종 `BadgeSprite` 필드 및 2개 `WeaponSwapButton` 확인.
- **`InGameUI.prefab`**: YAML 오브젝트 319개, 중복/댕글링/계층 불일치/Missing Script **0건**, `WeaponHUD` `CanvasGroup`의 `mToggleObjects` 등록 확인.
- **`Title.unity`**: YAML 오브젝트 485개, 중복/댕글링/계층 불일치/Missing Script **0건**, 2개 `WeaponSwapButton` + `weaponSwapLabel` 확인.
- **`InputManager.prefab` & `ActionMaps.inputactions`**: JSON 문법 무결성 통과, `Player/WeaponSwap` (`e4a7c8b1-92d5-4f3a-b610-7c2e9a4d5f81`)의 `<Keyboard>/v` & `<Gamepad>/leftTrigger` 바인딩 및 `OnWeaponSwap` 이벤트 배선 확인.

### 남은 수동 작업 (Unity 에디터)
- `Menu.prefab` → `UI/Main/UnifiedContentPanel` (`MenuUnifiedContentPanel`) 인스펙터의 **`Equip Badge Sprites`** 6종(`weaponMainBadgeSprite`, `weaponSubBadgeSprite`, `bibleUpBadgeSprite`, `bibleRightBadgeSprite`, `bibleDownBadgeSprite`, `bibleLeftBadgeSprite`)에 원하는 커스텀 픽셀아트 스프라이트 할당.
- Unity 에디터에서 1920×1080 뷰 기준으로 메뉴 무기/바이블/성석 슬롯 하이라이트·장착 플로우, 인게임 `V` / `LT` 스왑 + `WeaponHUD` 위치/크기, 키보드/게임패드 리바인드 저장 및 HUD 글리프 갱신 플레이테스트 진행.

---

## 6. Phase 3.1 핫픽스 결과 (공중 무기 스왑 차단 및 HUD 비활성화 표시)

### 수정 파일
- `Assets/Scripts/Manager/InputManager.cs`
- `Assets/Scripts/UI/SmithManager.cs`
- `Assets/Scripts/UI/LaboratoryManager.cs`
- `Assets/Scripts/UI/InGameWeaponHUD.cs`
- `Assets/Resources/Prefabs/UI/InGameUI.prefab`

### 구현 요약
1. **단일 판정 메서드 `InputManager.CanSwapWeaponNow()` 통합 + 공중 차단 추가**:
   - 기존 `OnWeaponSwap` 내부 가드를 `public bool CanSwapWeaponNow()`로 추출하고 `OnWeaponSwap`은 `if (!context.performed || !CanSwapWeaponNow()) return;`만 검사하도록 단순화.
   - 보조무기 미장착(`!DataBase.Instance.HasSubWeapon`), UI/튜토리얼/강화창 활성, 플레이어 사망/입력차단/피격/공격/활 조준/대시/바이블 캐스팅에 더해 **공중 차단 가드**(`pc.inAir || pc.airDashing || pc.doubleJumping || !pc.GetGrounded() || !animator.GetBool("grounded")`)를 추가.
   - `SmithManager.IsAnyEnhanceUIActive`, `LaboratoryManager.IsAnyEnhanceUIActive` 정적 활성 프로퍼티(`SubsystemRegistration` 초기화 포함)를 도입해 `LateUpdate` 매 프레임 조회 시 `FindFirstObjectByType` 호출 및 GC 할당 0 보장.
2. **`InGameWeaponHUD` 스왑 불가 시각 비활성화**:
   - `mainSlotFrame`, `subSlotFrame`, `enabledColor`, `disabledColor`, `dimMainSlotWhenSwapDisabled` 직렬화 필드 추가 및 `InGameUI.prefab`의 `WeaponHUD` 컴포넌트에 `MainWeaponSlot`/`SubWeaponSlot` `Image` 참조 연결 완료.
   - `LateUpdate()`에서 `lastCanSwapState` 캐시와 달라질 때만 `ApplySwapAvailabilityVisual(bool canSwap)`를 호출하고, `Refresh()` 마지막에도 1회 즉시 반영해 초기 프레임 튐 방지.
   - 스왑 불가 시 `subWeaponIcon`·`subSlotFrame`을 `disabledColor`(어두운 톤), `swapKeyGlyphText`를 `disabledColor`(`alpha = 0.45f`)로 전환(옵션 `dimMainSlotWhenSwapDisabled == true` 시 주무기 슬롯도 함께 톤다운), 가능 시 `enabledColor`(`alpha = 1f`)로 즉시 복원.

### 정적 검증 결과
- **컴파일**: `dotnet build Assembly-CSharp.csproj --no-restore` — **오류 0건**, 신규/수정 파일 경고 **0건**.
- **`InGameUI.prefab`**: YAML 오브젝트 319개, 중복/댕글링/계층 불일치/Missing Script **0건**, `mainSlotFrame`(`7400000000000000008`) 및 `subSlotFrame`(`7400000000000000016`) non-null 연결 확인.

