# [AGY 지시서] NightCastle Track 1 — 기능적 버그 수정 및 소울 드랍 최적화

- **대상 저장소**: `septimuss/NightCastle_Release` (기준 커밋 `904f711`)
- **트랙 범위**: 전투 수치(CSV)·데미지 공식 리밸런싱과 분리된 **순수 기능적 버그 수정, 히든 스탯 제거, 오브젝트 풀 성능 개선**
- **선행 원칙**: 아래 **명시적 제외(Do Not Touch)** 항목은 의도된 디자인이거나 별도 트랙(Track 2 / 사용자 수동 작업)에서 다루므로 절대 수정하지 않는다.

---

## 명시적 제외 사항 (Do Not Touch)

1. **`Assets/Resources/Stats.csv` (플레이어 Lv 31~99 행 및 전체 수치)**: Lv 50~99 이상치는 의도된 테스트 데이터이므로 수정하지 않는다. (CSV 밸런싱은 Track 2에서 별도 진행)
2. **`Assets/Scripts/Manager/DataBase.cs` (`CalculateSoul`, `LevelUp`의 소울 상한/초기화 로직)**: 소울이 `maxSoul`에 도달하면 예배당 귀환을 유도하는 의도된 디자인이므로 기존 상한 및 초기화 방식을 유지한다.
3. **`Assets/Scripts/Enemy/EnemyController.cs` (보스 스프라이트 배열/티어 매핑)**: 동일 스프라이트 중복 등록으로 해결 중이므로 수정하지 않는다.
4. **`Assets/Scripts/Combat/StatsManager.cs` (`DamageCaculator`) 및 `bodyDamageRatio`**: 데미지 공식 개편은 Track 2, `bodyDamageRatio` 개별 적용은 사용자 담당이므로 본 지시서에서 건드리지 않는다.
5. **Body HP 아이템 배치 / 보스 공격 패턴 `damageMultiplier`**: 사용자 직접 수정 영역이므로 건드리지 않는다.

---

## Task 1. 대장간 무기 최대 강화 레벨(30) 상한 검증 추가

### 문제 원인
- `Assets/Resources/Weapon.csv`는 모든 무기가 **Lv 1~30**까지만 정의되어 있다.
- 그러나 `Assets/Scripts/UI/SmithManager.cs`의 `ShowEnhanceConfirmPopup()`(287행)은 `currentWeaponLevel >= playerLevel`만 검사한다.
- 테스트 데이터나 예외 상황으로 플레이어 레벨이 31 이상일 때 Lv 30 무기를 추가 강화하면 `DataBase.EquipWeapon()`에서 `weaponDict.TryGetValue((itemId, 31), ...)`가 실패해 무기 공격력이 통째로 누락된다.

### 수정 대상
- `Assets/Scripts/UI/SmithManager.cs` (`ShowEnhanceConfirmPopup`, 279~305행)

### 구현 지침
1. 클래스 상단에 `private const int MaxWeaponLevel = 30;` 상수를 추가한다.
2. `ShowEnhanceConfirmPopup()`의 레벨 상한 조건을 다음과 같이 보강한다.

```csharp
private const int MaxWeaponLevel = 30;

private void ShowEnhanceConfirmPopup()
{
    if (selectedWeapon.itemId == 0) return;

    int currentWeaponLevel = DataBase.Instance.GetWeaponLevel(selectedWeapon.itemId);
    int playerLevel = DataBase.Instance.playerStats.level;

    // 무기 테이블 최대 레벨(30) 또는 에녹의 현재 레벨 상한 체크
    if (currentWeaponLevel >= MaxWeaponLevel || currentWeaponLevel >= playerLevel)
    {
        string levelLimitMessage = Parser.Instance.FindStringByEnum("TXT_SMITH_LEVEL_FAIL");

        canvas.interactable = false;
        isPopupActive = true;

        PopupUI.Instance.SetCanvas(canvas)
            .PopupType(PopupType.message)
            .SetMessage(levelLimitMessage)
            .OnClose(() => {
                isPopupActive = false;
                canvas.interactable = true;
                PopupUI.Instance.ResetPopup();
                FocusWeaponButton();
            })
            .Show();
        return;
    }
    // 이하 기존 강화 확인 팝업 로직 유지
}
```

---

## Task 2. 마법 캐스팅 시간 프레임 독립화 (`Time.deltaTime` 적용)

### 문제 원인
- `Assets/Scripts/Player/Behaviour/BehaviourEnochCasting.cs`의 `OnStateUpdate()`(30행)에서 `entry.controller.currentCastTime += 2f;`가 `Time.deltaTime` 없이 매 프레임 고정 가산된다.
- 60fps 기준 초당 `120`씩 차오르지만, 144Hz 환경에서는 초당 `288`씩 차올라 마법 시전 속도가 **2.4배** 빨라지는 프레임 의존 버그가 발생한다.

### 수정 대상
- `Assets/Scripts/Player/Behaviour/BehaviourEnochCasting.cs` (9~45행)

### 구현 지침
1. 기존 60fps 체감(`2f * 60 = 120f/sec`)을 그대로 보존하도록 `public float castFillPerSecond = 120f;` 필드를 추가한다.
2. `OnStateUpdate()`에서 `Time.deltaTime`을 곱해 누적한다.

```csharp
public float castDelay;
public float castFillPerSecond = 120f; // 기존 60fps * 2f = 120f/sec 기준 보존
private float timer;

override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
{
    if (timer <= 0f)
    {
        if (animator.GetBool("cast"))
        {
            entry.controller.currentCastTime += castFillPerSecond * Time.deltaTime;
            if (entry.controller.currentCastTime >= entry.controller.castTime)
            {
                entry.controller.CheckCastableMagic();
            }
        }
        else
        {
            animator.SetBool("cast", false);
        }
    }
    else
    {
        timer -= Time.deltaTime;
    }
}
```

---

## Task 3. 활 발사체 히든 스탯(`bowBaseDamage`) 제거 및 배열 경계 버그 수정

### 문제 원인
- `DataBase.EquipWeapon()`(1249~1255행)에서 이미 장착 무기(`Weapon.csv`)의 `atkValue`가 `playerStats.atk` → `statsManager.stats.atk`에 합산된다.
- 그럼에도 `Assets/Scripts/Player/PlayerCombat.cs`(8행, 26행)에서 `int damage = bowBaseDamage + statsManager.stats.atk;`로 `bowBaseDamage = 50`을 추가 가산하고 있다.
- 이 `+50`은 무기 상세정보 UI(`MenuDetailPanel`)에 표시되지 않는 사실상 **히든 스탯**이며, 활의 실제 무기 공격력 성장을 왜곡한다.
- 또한 24행 `projectiles.Length >= bowProjectileId`는 `>=` 오프바이원 버그로, `projectiles.Length == 0`일 때도 통과할 위험이 있다.

### 수정 대상
- `Assets/Scripts/Player/PlayerCombat.cs` (6~29행)

### 구현 지침
1. `bowBaseDamage` 필드를 제거하거나(직렬화 호환이 필요하면 미사용 처리 대신 깔끔히 제거 후 프리팹/씬 인스펙터 확인) 활 발사체 피해 계산에서 제외한다.
2. `FireBowProjectile()`이 실제 장착 무기 공격력이 반영된 `statsManager.stats.atk`를 그대로 사용하도록 수정한다.
3. 배열 경계 검사를 `bowProjectileId >= 0 && projectiles.Length > bowProjectileId`로 수정한다.

```csharp
[Header("Bow Settings")]
public int bowProjectileId = 0; // 활 발사체 ID

public void FireBowProjectile(float dir, float speedX, float speedY)
{
    if (projectiles != null && bowProjectileId >= 0 && projectiles.Length > bowProjectileId)
    {
        int damage = statsManager.stats.atk;
        RangeAttack(bowProjectileId, damage, Mathf.Sign(speedX), Mathf.Abs(speedX), speedY);
    }
}
```

- **참고**: `DaggerAttack()`(17~21행)은 이미 `daggerBaseDamage = 0`이므로 동일하게 `statsManager.stats.atk` 기반 동작을 유지한다.

---

## Task 4. 10소울 단위 프리팹(`SoulItem10`) 지원 및 보스 소울 드랍 분배

### 문제 원인
- `Assets/Scripts/Manager/DataBase.cs`의 `CreateSoul()`(1593~1600행)은 `soulAmount`만큼 루프를 돌며 `"SoulItem"` 오브젝트를 **1소울당 1개**씩 스폰한다.
- `SoulInfo.cs`(103행)도 `DataBase.Instance.CalculateSoul(1);`이 하드코딩되어 있다.
- 보스 처치 시 50~100개 이상의 소울을 드랍하면 물리 연산(`Rigidbody2D`), `TrailRenderer`, `SoundManager` SFX가 동시에 대량 발생해 프레임 드랍 및 풀 고갈 부담이 크다.

### 수정 대상
1. `Assets/Scripts/Item/SoulInfo.cs`
2. `Assets/Scripts/Manager/DataBase.cs` (`CreateSoul`, 1593~1600행)
3. `Assets/Scripts/Manager/ObjectPoolManager.cs` (풀 존재 여부 확인 헬퍼 추가)
4. **[Unity 에디터 작업]** `SoulItem10` 프리팹 생성 및 `ObjectPoolManager` 등록

### 구현 지침

#### 1) `Assets/Scripts/Item/SoulInfo.cs`
- 인스펙터에서 소울 가치를 지정할 수 있도록 `soulValue` 필드를 추가하고, 기본값은 `1`로 유지해 기존 `SoulItem` 프리팹과의 하위 호환을 보장한다.

```csharp
[Header("Soul Value")]
[SerializeField] private int soulValue = 1;
```

- `TryPickup()`(103행)의 하드코딩된 `1`을 `Mathf.Max(1, soulValue)`로 교체한다.

```csharp
SoundManager.Instance.PlaySound2D("getSoul", 0f, false, SoundType.SFX);
DataBase.Instance.CalculateSoul(Mathf.Max(1, soulValue));
ReleaseObject(); // 풀 반환
```

#### 2) `Assets/Scripts/Manager/ObjectPoolManager.cs`
- `SoulItem10` 프리팹이 아직 씬의 `ObjectPoolManager`에 등록되지 않았을 때 예외가 나지 않도록 `HasPool(string _name)` 헬퍼를 추가한다.

```csharp
public bool HasPool(string _name)
{
    return objectPoolDic.ContainsKey(_name);
}
```

#### 3) `Assets/Scripts/Manager/DataBase.cs` (`CreateSoul`, 1593~1600행)
- `SoulItem10` 풀이 등록되어 있으면 `soulAmount / 10`개만큼 `SoulItem10`을 스폰하고, 나머지(`soulAmount % 10`)만 `SoulItem`으로 스폰한다.
- `SoulItem10` 풀이 미등록 상태이면 기존처럼 `SoulItem`으로 폴백한다.

```csharp
private const string SoulItemPoolName = "SoulItem";
private const string LargeSoulItemPoolName = "SoulItem10";
private const int LargeSoulUnit = 10;

public void CreateSoul(Vector2 _pos, int _min, int max)
{
    int soulAmount = Random.Range(_min, max + 1);
    if (soulAmount <= 0 || ObjectPoolManager.instance == null)
    {
        return;
    }

    bool canSpawnLarge = ObjectPoolManager.instance.HasPool(LargeSoulItemPoolName);
    int largeCount = canSpawnLarge ? soulAmount / LargeSoulUnit : 0;
    int smallCount = soulAmount - (largeCount * LargeSoulUnit);

    for (int i = 0; i < largeCount; i++)
    {
        ObjectPoolManager.instance.GetGo(LargeSoulItemPoolName, _pos);
    }
    for (int i = 0; i < smallCount; i++)
    {
        ObjectPoolManager.instance.GetGo(SoulItemPoolName, _pos);
    }
}
```

#### 4) Unity 에디터 후속 작업 (프리팹 및 풀 등록)
1. 기존 `SoulItem` 프리팹을 복제하여 이름을 정확히 **`SoulItem10`**으로 저장한다.
2. `SoulItem10`의 `SoulInfo` 컴포넌트에서 **`soulValue = 10`**으로 설정한다.
3. 시각적 구분을 위해 `SoulItem10`의 스케일(예: `1.35x ~ 1.5x`) 또는 색상/트레일 컬러를 1소울과 구분되게 조정한다.
4. `ObjectPoolManager`의 `objectInfos` 배열에 `SoulItem10` 프리팹을 추가한다(권장 초기 풀 크기: `count = 30`).

---

## 검증 체크리스트 (QA)

| 번호 | 항목 | 검증 방법 | 통과 기준 |
| :--- | :--- | :--- | :--- |
| **1** | 무기 Lv 30 상한 | 플레이어 Lv 31+ 상태에서 대장간 Lv 30 무기 강화 시도 | `TXT_SMITH_LEVEL_FAIL` 팝업 출력, 강화 차단, 장착 스탯 유지 |
| **2** | 캐스팅 프레임 독립 | `Application.targetFrameRate` 60 vs 144로 캐스팅 완료 시간 측정 | 두 환경 간 시전 완료 시간 오차 `±5%` 이내 |
| **3** | 활 실제 무기 ATK | Lv 1 활 장착 시 UI 표시 ATK와 실제 화살 적중 데미지 비교 | 기존 `+50` 히든 데미지 없이 UI 표시 `playerStats.atk` 기준 데미지 출력 |
| **4** | 10소울 드랍 분배 | 55소울 드랍 보스 처치 시 스폰 오브젝트 수 및 획득량 확인 | `SoulItem10` 5개 + `SoulItem` 5개 = 총 10개 스폰, 획득 시 `+55` 정확 반영 |
| **5** | 미등록 풀 폴백 | `SoulItem10`을 풀에서 제거한 상태로 20소울 드랍 테스트 | 에러 없이 `SoulItem` 20개 스폰으로 안전 폴백 |
