# AGY 핫픽스 지시서 — Phase 3.1: 공중 무기 스왑 차단 및 스왑 불가 시 HUD 어둡게 비활성화

## 작업 목표

1. 공중(점프/낙하/이단점프/공중대시) 상태에서는 무기 스왑이 불가능하도록 가드를 추가한다.
2. 입력 가드와 HUD 표시가 어긋나지 않도록 `InputManager.CanSwapWeaponNow()` 단일 판정 메서드로 통합한다.
3. 무기 스왑이 불가능한 모든 상황(공중, 공격 애니메이션 중, 활 조준 중, 대시 중, 바이블 캐스팅 중, 피격, 사망, 입력 차단, 보조무기 미장착 등)에서 `InGameWeaponHUD`를 어둡게 비활성화 표시한다.

---

## 1. `Assets/Scripts/Manager/InputManager.cs` 수정

1. 기존 `OnWeaponSwap` 내부의 스왑 가능 조건을 **`public bool CanSwapWeaponNow()`** 메서드로 추출한다.
2. `CanSwapWeaponNow()`에 **공중 상태 차단 조건**을 추가한다 (`PlayerController.cs`의 실제 착지/공중 필드 확인 후 적용):
   - `DataBase.Instance == null || !DataBase.Instance.HasSubWeapon` → `false`
   - 기존 UI/상태 가드 유지: `IsTutorialGateActive()`, `MenuService.HasActiveMenu`, `PopupUI.IsAnyPopupActive`, `DialogUI`, `MapUI.isMapVisible`, `SmithManager.IsEnhanceUIActive`, `LaboratoryManager.IsEnhanceUIActive`
   - 기존 플레이어 가드 유지: `db.isPlayerDead || pc.dead`, `db.isInputBlocked`, `pc.damaged`, `pc.inputattack`, `pc.isAiming`, `pc.dashing`, `animator.GetBool("cast") || pc.castFinished`
   - **신규 공중 가드 추가**: `pc.inAir || pc.airDashing || !pc.IsGrounded() || (animator != null && !animator.GetBool("grounded"))` *(실제 `PlayerController.cs`의 착지 메서드/프로퍼티 시그니처 확인 후 컴파일 안전하게 연결)*
3. `OnWeaponSwap(InputAction.CallbackContext context)`는 `if (!context.performed || !CanSwapWeaponNow()) return;`만 검사한 뒤 `DataBase.Instance.SwapEquippedWeapon()` 및 `confirm` SFX를 호출하도록 단순화한다.
4. *(성능 주의)* `CanSwapWeaponNow()`는 `InGameWeaponHUD`에서 매 프레임 조회되므로 `FindFirstObjectByType<SmithManager>()` / `FindFirstObjectByType<LaboratoryManager>()` 같은 씬 탐색을 매 프레임 호출하지 않도록, **정적 활성 플래그(예: `SmithManager.IsAnyEnhanceUIActive`, `LaboratoryManager.IsAnyEnhanceUIActive`) 또는 캐시된 참조**를 사용해 GC/프레임 드랍 0을 보장한다.

---

## 2. `Assets/Scripts/UI/InGameWeaponHUD.cs` 수정

1. 스왑 불가 시 어둡게 표시할 직렬화 필드를 추가한다:
   ```csharp
   [Header("Swap Availability Visual")]
   [SerializeField] private Image mainSlotFrame;
   [SerializeField] private Image subSlotFrame;
   [SerializeField] private Color enabledColor = Color.white;
   [SerializeField] private Color disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.85f);
   [SerializeField] private bool dimMainSlotWhenSwapDisabled = false;
   ```
2. `LateUpdate()`에서 `bool canSwap = InputManager.Instance != null && InputManager.Instance.CanSwapWeaponNow();`를 조회하되, **`lastCanSwapState` 캐시와 달라졌을 때만** `ApplySwapAvailabilityVisual(canSwap)`를 호출한다 (불필요한 매 프레임 UI 리빌드 방지).
3. `ApplySwapAvailabilityVisual(bool canSwap)` 동작:
   - `canSwap == true`: `subWeaponIcon`, `subSlotFrame`, `swapKeyGlyphText`를 `enabledColor`(`alpha = 1f`)로 복원 (`mainWeaponIcon`/`mainSlotFrame`도 `enabledColor`).
   - `canSwap == false`:
     - `subWeaponIcon`(활성 상태일 때)과 `subSlotFrame`을 `disabledColor`로 어둡게 처리.
     - `swapKeyGlyphText`의 `color`를 어둡게(`disabledColor`, `alpha = 0.45f`) 처리.
     - `dimMainSlotWhenSwapDisabled == true`인 경우 `mainWeaponIcon`과 `mainSlotFrame`도 `disabledColor`로 함께 어둡게 처리.
4. `Refresh(Item mainWeapon, Item subWeapon)` 마지막에도 현재 `CanSwapWeaponNow()` 기준으로 `ApplySwapAvailabilityVisual`을 즉시 1회 반영해 초기 프레임 튀는 현상을 방지한다.
5. `Assets/Resources/Prefabs/UI/InGameUI.prefab`의 `WeaponHUD` 컴포넌트에 `mainSlotFrame` (`MainWeaponSlot`의 `Image`), `subSlotFrame` (`SubWeaponSlot`의 `Image`) 직렬화 참조를 연결한다.

---

## 3. 검증 및 로그 업데이트

- `dotnet build Assembly-CSharp.csproj --no-restore` 오류 0건, 경고 0건 확인.
- `InGameUI.prefab` YAML 무결성 및 `mainSlotFrame`/`subSlotFrame` non-null 참조 확인.
- 에디터 플레이테스트:
  - 지상 대기/이동 중: HUD 밝게 활성 + `V`/`LT` 스왑 정상 동작
  - 점프·낙하·이단점프·공중대시·지상대시·공격·활 조준·바이블 캐스팅 중: HUD 즉시 어둡게 비활성화 + `V`/`LT` 스왑 차단, 착지/동작 종료 즉시 밝게 복원
- 결과를 `docs/logs/menu_phase3_swap_and_polish_log.md` 하단에 `## 6. Phase 3.1 핫픽스 결과`로 추가 기록한다.
