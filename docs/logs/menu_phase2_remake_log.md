# Menu UI 리메이크 Phase 2 작업 로그 (공통 UI 셸 · 무기 2슬롯 · 바이블 10개/상세 스탯)

- 작업 일시: 2026-12-23
- 대상 브랜치/커밋: `main` (`ee44365`)
- 작업 결과 요약: **성공** (컴파일 오류 0건, 신규/수정 파일 경고 0건, `Menu.prefab` YAML 무결성/Missing Script 0건, 레거시 스크립트 9종 + 미사용 프리팹 1종 정리 완료)

---

## 1. 생성 / 수정 / 삭제 파일 목록

### 신규 생성
- `Assets/Scripts/UI/Menu/MenuUIController.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/MenuItemSlotView.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/MenuDetailPanel.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/WeaponLoadoutStrip.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/BibleEquipPanel.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/GridSlotNavigator.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu/MenuTabButtonView.cs` (및 `.meta`)
- `Assets/Scripts/UI/Menu.meta` + Phase 1 인터페이스 `.cs.meta` 3종
- `docs/logs/menu_phase2_remake_log.md`

### 수정
- `Assets/Scripts/Data/SaveData.cs`
- `Assets/Scripts/Manager/DataBase.cs`
- `Assets/Scripts/Manager/GameStateManager.cs`
- `Assets/Scripts/Data/StringText.cs`
- `Assets/Resources/Prefabs/UI/Menu.prefab`
- `Assets/Localization/Source/StringText.csv`
- `Assets/Resources/Localization/{KR,EN,JP,CHS,CHT}/StringText.csv` (5개 언어)

### 삭제 (외부 참조 0건 검증 후 제거)
- `Assets/Scripts/UI/Menu.cs` (+ `.meta`)
- `Assets/Scripts/UI/Inventory.cs` (+ `.meta`)
- `Assets/Scripts/UI/WeaponSlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/ItemSlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/BibleSlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/BibleEquipSlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/MenuButtonSlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/BodySlot.cs` (+ `.meta`)
- `Assets/Scripts/UI/StoneSlot.cs` (+ `.meta`)
- `Assets/Resources/Prefabs/UI/ItemSlot.prefab` (+ `.meta`) *(삭제된 `ItemSlot.cs`를 유일하게 참조하던 미사용 프리팹 — Missing Script 방지를 위해 동시 삭제)*

---

## 2. DataBase / SaveData 무기 2슬롯 구현 결과

### 추가된 필드 / 이벤트 / 메서드 시그니처
- **`SaveData.cs`**:
  - 기존 `public Item saveEquipedWeapon;` 유지
  - 신규 `public Item saveSubWeapon;` 추가
- **`DataBase.cs`**:
  - `public Item subEquippedWeapon;`
  - `public bool HasSubWeapon => subEquippedWeapon != null && subEquippedWeapon.itemId != 0;`
  - `public event Action<Item, Item> OnWeaponChanged;` *(매개변수: `(mainWeapon, subWeapon)` — `EquipWeapon`, `EquipWeaponToMain`, `SwapEquippedWeapon`, `ClearSubWeapon` 시 발행)*
  - `public void EquipWeaponToMain(Item weapon)` — MRU 2슬롯 플로우:
    - 이미 주무기이면 리턴
    - 현재 보조무기이면 `SwapEquippedWeapon()` 호출 (Main ↔ Sub 즉시 스왑)
    - 미장착 무기이면 기존 유효 주무기를 `subEquippedWeapon`으로 이동 후 `EquipWeapon(weapon)` + `ChangeAnimationLayer()`
  - `public bool SwapEquippedWeapon()` — 보조무기가 유효할 때만 Main ↔ Sub 스왑 + `EquipWeapon()` + `ChangeAnimationLayer()` 실행 후 `true` 반환 (보조무기 미장착 시 `false` 반환)
  - `public void ClearSubWeapon()` — `subEquippedWeapon = null` 및 `OnWeaponChanged` 발행
  - `public (int newAtk, int newDef, int deltaAtk, int deltaDef) PreviewWeaponEquipStats(Item candidateWeapon)` — `DataBase.EquipWeapon()`의 `statsDict[(id, level)] + weaponDict[(weaponId, GetWeaponLevel)]` (0 하한 클램프 포함) 실제 계산식을 그대로 반영해 예상 최종 `ATK`/`DEF` 및 증감치 반환

### 구 세이브(`saveSubWeapon == null`) 하위 호환 처리
- `ResetGameData()`에서 `subEquippedWeapon = null;` 초기화.
- `ApplySaveData()`에서 `savedata.saveSubWeapon`이 `null`이거나 Unity `JsonUtility` 기본 역직렬화 객체(`itemId == 0`)인 경우 `null`로 정규화.
- `RefreshSavedItemsFromMaster()`에서 `subEquippedWeapon`을 `Parser.Instance.TryGetItemById()`로 마스터 `Item` 재바인딩하고, 주무기와 동일 ID인 경우 중복 방지를 위해 `null`로 정리.

### `SmithManager` / `PlayerCombat` 호환 확인
- `PlayerCombat.cs:32`: 항상 `DataBase.Instance.equippedWeapon.itemSubType`(= Main 무기)을 참조하므로 수정 없이 100% 호환.
- `SmithManager.cs:331`: 강화 시 `weaponLevels[weaponId]`를 갱신하며, 주무기는 즉시 `EquipWeapon()`, 보조무기는 추후 `SwapEquippedWeapon()` 시 `EquipWeapon()`이 `GetWeaponLevel()`을 동적 조회하므로 수정 없이 100% 호환.

---

## 3. 공통 메뉴 UI 및 Prefab 리메이크 요약

### `Menu.prefab` 최종 계층 요약
- **Root `Menu`** (`Canvas` Overlay, `SortingOrder = 2`, `CanvasScaler 1920x1080`, `MenuUIController.cs`):
  - `UI` (초기 비활성)
    - `Main`
      - `BackGround` *(기존 유지)*
      - `LeftBox` *(기존 4탭 아이콘·스프라이트 유지, `MenuButtonSlot` 및 인스펙터 다중 `onClick` 체인 제거 → `MenuUIController.Awake()`에서 코드 바인딩 + `MenuTabButtonView` 부착, `SystemMenu` 이식 유지)*
      - `StatsBox` *(기존 초상화/레벨/SOUL/HP/SP/ATK/DEF + `LocalizedFont` 그대로 유지, `MenuUIController`에 연결)*
      - `UnifiedContentPanel` (`MenuUnifiedContentPanel.cs`, `1000×960`, `ui_edgeSlice.png`):
        - `GridContainer` (`GridLayoutGroup`, 사전 배치된 12개 `MenuItemSlot_01..12` 풀 공유 — 무기 `1×5`, 성석 `3×4`, 바이블 최대 10개 `2×5` 자동 전환 및 부족 시 동적 확장)
        - `WeaponLoadoutStrip` (`WeaponLoadoutStrip.cs`, 무기 탭 전용 하단 비인터랙티브 모듈 — `MAIN` ⇄ `SUB` 카드 + 최종 `ATK/DEF` 변화 요약)
        - `BibleEquipPanel` (`BibleEquipPanel.cs`, 바이블 탭 전용 하단 모듈 — 기존 4방향 화살표 스프라이트·D-pad 네비게이션을 이식한 `BibleSlotUp/Right/Down/Left` + `HelpText`)
      - `System` *(기존 `OptionCanvas`, `GameConfig`, `KeyboardSetting`, `GamepadSetting`, `Return Title`, `Keyboard`, `Gamepad`, `Config` 서브트리 무변경 이식)*
      - `TextBox` (`MenuDetailPanel.cs`, `600×960`, `ui_edgeSlice.png`):
        - `Name` (주황, `InputGlyphText`), `Description` (흰색, `InputGlyphText`)
        - `StatBlock` / `StatLinesText` (무기: 레벨·장착 태그·무기 스탯 증감·최종 스탯 미리보기 / 바이블: 현재 레벨 `Magic.csv` 전체 유효 수치 / 성석: 숨김)
        - `KeyGuideBox` (`KeyGuideRow_Confirm`, `KeyGuideRow_Cancel`)
    - `TopBar` / `TitleText` *(기존 유지)*

### 바이블 스탯 실제 계산식 검증 결과
- `PlayerController.MagicCast()` 코드 검증 결과:
  - `holyray(25)`, `megido(27)`, `barrier(28)`, `bounce(29)`: `Mathf.RoundToInt(magic.damageRatio * stats.mp)` → `Damage: {damageRatio * 100}%` 표기
  - `heal(26)`: `DataBase.HpRegene(magic.hpRecovery, 10)`이 `hpRecovery`를 최대 HP 대비 총 회복 비율(%)로 계산 → `HP Heal: +{hpRecovery}%` + `Duration` + `Interval` 표기
  - `enhance(30, 희생)`: `EnhanceCacurate(atk, -def)`로 `atkRatio`는 증가, `defRatio`는 **감소(디버프)**로 적용됨을 확인 → `ATK: +{atkRatio * 100}%` (초록), **`DEF: -{defRatio * 100}%` (빨강)**, `Duration: {duration}s` 표기
  - 기존 `Parser.Instance.magics.Find(...)`(1레벨 고정) 버그를 `Parser.Instance.magicsDict.TryGetValue((bible.itemId, DataBase.Instance.GetBibleLevel(bible.itemId)), ...)`로 교체 완료.

### 수정된 기존 버그 2건
1. **키 가이드 겹침 버그(`Z확인`/`SPACE취소`)**: 겹치던 `MenuKeyIcon` + `MenuKey` 구조를 폐기하고, `KeyGuideRow_Confirm` / `KeyGuideRow_Cancel` 2행에 각각 단일 `InputGlyphLabel`(`GlyphEntry.ForAction(..., "  ")`)을 적용해 글리프 길이에 무관하게 겹침 원천 차단.
2. **TopBar 텍스트 잔존 버그**: `MenuUIController.OpenMenu()` 및 `ExitSubMenu()`에서 `topBarText`를 항상 `LABEL_MENU_TITLE`로 명시 설정하도록 수정.

### 로컬라이제이션 추가 키 목록 (`4008~4016`, `EStringType` 및 5개 언어 + Source 반영)
- `LABEL_MENU_TITLE` (`메뉴` / `MENU` / `メニュー` / `選單` / `菜单`)
- `LABEL_MAIN_WEAPON` (`주무기` / `MAIN` / `メイン` / `主武器` / `主武器`)
- `LABEL_SUB_WEAPON` (`보조무기` / `SUB` / `サブ` / `副武器` / `副武器`)
- `LABEL_COST` (`소모 SP` / `SP Cost` / `消費SP` / `消耗 SP` / `消耗 SP`)
- `LABEL_DAMAGE_RATIO` (`피해 배율` / `Damage` / `威力倍率` / `傷害倍率` / `伤害倍率`)
- `LABEL_HP_RECOVERY` (`HP 회복` / `HP Heal` / `HP回復` / `HP 回復` / `HP 恢复`)
- `LABEL_SP_RECOVERY` (`SP 회복` / `SP Heal` / `SP回復` / `SP 回復` / `SP 恢复`)
- `LABEL_DURATION` (`지속 시간` / `Duration` / `持続時間` / `持續時間` / `持续时间`)
- `LABEL_TICK` (`발동 주기` / `Interval` / `発動間隔` / `觸發間隔` / `触发间隔`)

---

## 4. 정적 검증 결과

- **컴파일 결과**: `dotnet build Assembly-CSharp.csproj --no-restore` — **오류 0건**, 신규/수정 파일 경고 **0건**
- **프리팹 YAML 무결성 / Missing Script 검사**:
  - `Menu.prefab`: 오브젝트 1,184개, 중복 `fileID` 0건, 댕글링 내부 참조 0건, Missing Script 0건, `PopupUI`/`PopupBox`/`SelectPopupBox` 0건
  - `PopupUI.prefab`: 오브젝트 54개, 중복/댕글링/Missing Script 0건
  - `MenuUIController`, `MenuUnifiedContentPanel`, `MenuDetailPanel`, `WeaponLoadoutStrip`, `BibleEquipPanel`의 모든 직렬화 참조 non-null 확인, `MenuItemSlotView` 12개 배치 확인
- **레거시 스크립트 삭제 및 잔존 참조 확인**: 삭제된 9종 스크립트 + `ItemSlot.prefab`에 대한 코드/씬/프리팹 참조 **0건** 확인

---

## 5. Phase 3(인게임 무기 스왑 입력 & HUD) 인계 사항

1. **인게임 무기 스왑 진입점 & 이벤트 (이미 준비 완료)**:
   - 입력 핸들러(`InputManager` 등)에서 호출할 공용 API: **`bool swapped = DataBase.Instance.SwapEquippedWeapon();`**
     - 보조무기 미장착(`!DataBase.Instance.HasSubWeapon`) 시 아무 부작용 없이 `false`를 반환하므로, `true`일 때만 스왑 SFX/이펙트를 재생하면 된다.
     - 내부에서 `EquipWeapon(nextMain)` + `ChangeAnimationLayer()` + `OnWeaponChanged` 발행을 모두 처리한다.
   - 주의: 공격 애니메이션 도중 또는 사망/메뉴/대화/튜토리얼 게이트 활성 상태에서의 스왑 허용 여부는 Phase 3 입력 핸들러에서 가드해야 한다.
   - HUD 실시간 갱신 이벤트: **`DataBase.Instance.OnWeaponChanged += (Item mainWeapon, Item subWeapon) => ...`**
     - 메뉴에서 주/보조 무기를 변경할 때도 동일 이벤트가 발행되므로, HUD는 이 이벤트 구독 + 초기 `OnEnable`/씬 로드 시 1회 동기화만으로 메뉴·인게임 스왑 양쪽 모두 자동 반영된다.
2. **`InGameUIManager` HUD 연동 참고 포인트**:
   - 무기 아이콘 스프라이트 조회는 메뉴와 동일하게 `Parser.Instance.GetSprite(weapon.itemSprite, Parser.Instance.itemSprites)`를 사용한다.
   - `InGameUIManager.cs`의 `mToggleObjects` (`CanvasGroup[]`)는 레터박스/컷신 연출 시 숨겨야 하는 HUD 그룹이므로, 신규 주/보조 무기 HUD 슬롯도 `mToggleObjects` 하위 또는 배열에 포함해 연출 중 자동 숨김이 동작하도록 맞추는 것을 권장한다.
   - 기존 슬롯 프레임 스프라이트(`ui_backRect.png`: `guid: 1d9f458c618014a48bfeef4ff86f00f3`, `ui_button_default.png`: `guid: 268b1f0e10a91b24da221825a1a9b212`)와 `InputGlyphLabel`을 재사용하면 UI 톤과 키 리바인드 글리프가 자연스럽게 통일된다.
3. **에디터 수동 확인 권장 항목**:
   - Unity 에디터에서 `Menu.prefab`을 열어 1920×1080 프리뷰로 `UnifiedContentPanel`(`WeaponLoadoutStrip`, `BibleEquipPanel`)과 `TextBox`(`DetailPanel`의 `StatBlock` 및 `KeyGuideBox`)의 폰트 크기·여백을 눈으로 1회 점검 후 플레이테스트 진행.
   - 체크리스트: TopBar `"MENU"` 복원, 키 가이드 비겹침, 무기 MRU 장착/스왑 및 스탯 미리보기 일치, 성석 3×4 2D 네비게이션, 바이블 2×5 그리드 + 레벨별 `Magic.csv` 수치(`희생` DEF `-` 부호 포함), 시스템 탭, 첫 채플 바이블 튜토리얼 완주.

---

## 6. 핫픽스 기록 — `Menu.prefab` GridLayoutGroup Missing Script 및 슬롯 배치 수정 (2026-12-23)

### 배경 및 복구
- 직전 쓰기 도중 NUL(`0x00`)로 손상되었던 `Assets/Scripts/UI/Menu/MenuUnifiedContentPanel.cs`와 `Assets/Resources/Prefabs/UI/Menu.prefab`을 `git HEAD`(`ee44365`) 원본 프리팹 자산과 Phase 2 스크립트 계약 기준으로 전면 재구축하면서 핫픽스 항목을 일괄 반영했다.

### 적용 내역
1. **`GridContainer` `GridLayoutGroup` Missing Script 복구**:
   - `git show ee44365:Assets/Resources/Prefabs/UI/Menu.prefab`(LFS)의 `InventoryBox`에서 검증한 Unity 6000.3.2f1 `GridLayoutGroup` 스크립트 참조(`{fileID: 11500000, guid: 8a8695521f0d02e499659fee002a26c2, type: 3}`)를 `UnifiedContentPanel/GridContainer`에 적용.
   - `MenuUnifiedContentPanel.gridLayout`이 해당 `GridLayoutGroup`(`fileID: 7100000000000000013`)을 정확히 참조하도록 배선.
   - `Menu.prefab` 전체 `MonoBehaviour.m_Script` 28종(427개 인스턴스)을 `Assets/Scripts` 및 `Library/PackageCache`(`com.unity.ugui`) `.meta` 기준으로 전수 검사하여 미존재/Missing GUID **0건** 확인.
2. **`GridContainer` 여백 및 탭별 높이·셀 배치 보정**:
   - `GridContainer` `RectTransform`을 `UnifiedContentPanel`(1000×960) 금색 테두리 안쪽으로 여백 확보(`AnchorMin (0, 1)`, `AnchorMax (1, 1)`, `Pivot (0.5, 1)`, `AnchoredPosition (0, -24)`, `SizeDelta.x = -48` → 좌/우/상 `24px`, 실폭 `952px`).
   - `GridLayoutGroup`: `m_Padding` 상하좌우 `24`, `m_ChildAlignment = MiddleCenter(4)`, `m_Constraint = FixedColumnCount(1)`.
   - `MenuUnifiedContentPanel.OpenTab(int tabIndex)`에서 탭별 높이·컬럼·셀/간격을 명시 적용 + `LayoutRebuilder.ForceRebuildLayoutImmediate()` 호출:
     - **무기 탭 (`1×5`)**: `height = 330`, `constraintCount = 5`, `cellSize = (150, 150)`, `spacing = (32, 24)` (`WeaponLoadoutStrip` `952×560`과 22px 분리).
     - **바이블 탭 (`2×5`, 최대 10개)**: `height = 350`, `constraintCount = 5`, `cellSize = (132, 132)`, `spacing = (36, 22)` (`BibleEquipPanel` `952×540`과 22px 분리, 4방향 슬롯·안내문구 비겹침).
     - **성석 탭 (`3×4`, 12개)**: 하단 모듈 숨김, `height = 896`, `constraintCount = 4`, `cellSize = (160, 160)`, `spacing = (64, 56)` (중앙 균형 정렬).
3. **우측 `StatBlock` 내부 여백 보정**:
   - `TextBox/StatBlock/StatLinesText` `RectTransform`을 스트레치(`AnchorMin (0, 0)`, `AnchorMax (1, 1)`, `AnchoredPosition (0, 0)`, `SizeDelta (-40, -40)`)로 설정하여 상/하/좌/우 **20px** 안쪽 여백 적용.

### 검증 결과
- **`Menu.prefab` 정적 무결성**: YAML 오브젝트 1,232개, 중복 `fileID` **0건**, 댕글링 내부 참조 **0건**, `RectTransform` 부모-자식 불일치 **0건**, Missing Script GUID **0건**, `PopupBox`/`SelectPopupBox` **0건**, `MenuItemSlot_01..12` 12개 확인.
- **컴파일 검증**: `dotnet build Assembly-CSharp.csproj --no-restore` — **오류 0건**, `Assets/Scripts/UI/Menu/` 신규/수정 파일 경고 **0건**.

