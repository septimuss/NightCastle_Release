# [AGY 지시서] NightCastle Track 2 — 비율 방어 공식($K=100$) · 무기 `%` 승산 모델 · 5일 계단식 CSV 리밸런싱

- **대상 저장소**: `septimuss/NightCastle_Release` (기준 커밋 `904f711`)
- **선행 조건**: Track 1(`nightcastle_track1_bugfix_functional_agy.md` — 활 `bowBaseDamage` 제거 등) 적용 완료 또는 동시 적용
- **트랙 범위**:
  1. `StatsManager.DamageCaculator` 비율 피해감소 공식($K = 100$) 전환
  2. 무기 공격력 적용 방식을 **가산(`+`) → `%` 배율 승산(`×`)**으로 전환 (`DataBase.cs`, `MenuDetailPanel.cs`)
  3. `Weapon.csv` 교체 (전 무기 `DEF = 0`, 정수 `%` 배율, 강화당 `+1.5%`, 정체 `+0` 0회, 확정 DPS 비율 적용)
  4. `Stats.csv` 교체 (Enock Lv 1~30 `ATK/DEF/MP` 복리 성장, 일반 몹 18종+변종 3종 Lv 1~6, 보스 6종 Lv 1~6)

## 명시적 제외 사항 (Do Not Touch)

1. **`Assets/Resources/Stats.csv` 중 Enock(ID `101`) Lv 31~99 행 및 NPC/인트로/테스트 행(`111`, `999`, `102`, `112`)**: 의도된 테스트·연출 데이터이므로 원본 그대로 보존한다.
2. **`Assets/Scripts/Data/DifficultySettings.cs`**: 현행 배율(Easy `HP 0.75 / ATK 0.80`, Hard `HP 1.25 / ATK 1.20`)이 $K=100$ 공식에서 전 구간 선형 작동하므로 수정하지 않는다.
3. **보스 공격 패턴 `damageMultiplier`, 적별 `bodyDamageRatio`, Body HP 10개 맵 배치**: Track 3(사용자 직접 튜닝) 영역이므로 건드리지 않는다.
4. **`DataBase.cs` 소울 상한/레벨업 초기화, `EnemyController.cs` 스프라이트 매핑**: 정책상 현행 유지한다.

## Task 1. 비율 피해감소 공식($K=100$) 적용 (`StatsManager.cs`)

### 수정 대상
- `Assets/Scripts/Combat/StatsManager.cs` (`DamageCaculator`, 246~269행)

### 구현 지침
- 기존 단순 감산(`_atk - _def`)을 비율 피해감소 공식($\text{ATK} \times \frac{K}{K + \text{DEF}}$, $K = 100$)으로 교체한다.
- 마법 공격(`_magic == true`)은 대상 방어력의 50%만 적용한다.
- 몸통 접촉(`_body == true`)은 기존과 동일하게 `0.5f` 배율을 유지한다(적 컨셉별 `bodyDamageRatio` 개별 튜닝은 Track 3 사용자 담당).

```csharp
private const float DefenseConstantK = 100f;

public int DamageCaculator(int _atk, int _def, bool _magic, bool _body)
{
    float effectiveDef = Mathf.Max(0f, _def);
    if (_magic)
    {
        // 마법이면 방어력 절반 적용
        effectiveDef *= 0.5f;
    }

    float mitigation = DefenseConstantK / (DefenseConstantK + effectiveDef);
    float rawDamage = Mathf.Max(0f, _atk) * mitigation;

    if (_body)
    {
        // 몸통 접촉 기본 배율 유지 (적별 세부 조정은 Track 3 사용자 담당)
        rawDamage *= 0.5f;
    }

    int damage = Mathf.RoundToInt(rawDamage);
    return Mathf.Max(1, damage);
}
```

## Task 2. 무기 `%` 배율 승산 모델 적용 (`DataBase.cs`, `MenuDetailPanel.cs`)

### 설계 의도
- Lv 1~5 대장간 미개방 구간 및 남는 소울을 몰아서 강화하는 플레이 패턴을 지원하기 위해, **에녹 기본 `ATK`가 주력 5일 복리 성장을 전담**하고 `Weapon.csv`의 `ATK` 값은 **정수 `%` 배율**로 곱해 최종 `playerStats.atk`를 산출한다(`100` = `100%`, `258` = `258%`).
- `DataBase.CalculateAtk(int)`는 버프/아이템 가산 등에서 계속 사용되므로 시그니처와 동작을 건드리지 않고, 무기 장착 및 미리보기 경로만 승산 헬퍼를 사용한다.

### 1) `Assets/Scripts/Manager/DataBase.cs`
- 승산 헬퍼 `ApplyWeaponAtkMultiplier(int baseAtk, int weaponAtkPercent)`를 추가하고, `EquipWeapon()`(1247~1255행)과 `PreviewWeaponEquipStats()`(1380~1418행)에 동일하게 적용한다.

```csharp
private static int ApplyWeaponAtkMultiplier(int baseAtk, int weaponAtkPercent)
{
    if (weaponAtkPercent <= 0)
    {
        return Mathf.Max(0, baseAtk);
    }
    return Mathf.Max(1, Mathf.RoundToInt(baseAtk * (weaponAtkPercent / 100f)));
}
```

- **`EquipWeapon(Item _weapon)` (1247~1255행 수정)**:

```csharp
// 무기 레벨에 따른 스탯 적용 (ATK는 % 배율 승산, DEF는 기존 가산 유지)
int weaponLevel = GetWeaponLevel(_weapon.itemId);
if (Parser.Instance.weaponDict.TryGetValue((_weapon.itemId, weaponLevel), out Weapon weaponData))
{
    playerStats.atk = ApplyWeaponAtkMultiplier(playerStats.atk, weaponData.atkValue);
    CalculateDef(weaponData.defValue);
}

ForwardToStats();
```

- **`PreviewWeaponEquipStats(Item candidateWeapon)` (1380~1418행 수정)**:

```csharp
int curWeaponAtkPct = 100;
int curWeaponDef = 0;
if (equippedWeapon != null &&
    equippedWeapon.itemId != 0 &&
    Parser.Instance != null &&
    Parser.Instance.weaponDict != null &&
    Parser.Instance.weaponDict.TryGetValue((equippedWeapon.itemId, GetWeaponLevel(equippedWeapon.itemId)), out Weapon curWeaponData))
{
    curWeaponAtkPct = curWeaponData.atkValue;
    curWeaponDef = curWeaponData.defValue;
}

int currentTotalAtk = hasBaseStats
    ? ApplyWeaponAtkMultiplier(baseAtk, curWeaponAtkPct)
    : playerStats.atk;
int currentTotalDef = hasBaseStats ? Mathf.Max(0, baseDef + curWeaponDef) : playerStats.def;

if (candidateWeapon == null || candidateWeapon.itemId == 0)
{
    return (currentTotalAtk, currentTotalDef, 0, 0);
}

int candWeaponAtkPct = 100;
int candWeaponDef = 0;
if (Parser.Instance != null &&
    Parser.Instance.weaponDict != null &&
    Parser.Instance.weaponDict.TryGetValue((candidateWeapon.itemId, GetWeaponLevel(candidateWeapon.itemId)), out Weapon candWeaponData))
{
    candWeaponAtkPct = candWeaponData.atkValue;
    candWeaponDef = candWeaponData.defValue;
}

int newAtk;
if (hasBaseStats)
{
    newAtk = ApplyWeaponAtkMultiplier(baseAtk, candWeaponAtkPct);
}
else
{
    float estimatedBase = curWeaponAtkPct > 0 ? currentTotalAtk / (curWeaponAtkPct / 100f) : currentTotalAtk;
    newAtk = Mathf.Max(1, Mathf.RoundToInt(estimatedBase * (candWeaponAtkPct / 100f)));
}

int newDef = hasBaseStats
    ? Mathf.Max(0, baseDef + candWeaponDef)
    : Mathf.Max(0, currentTotalDef - curWeaponDef + candWeaponDef);

return (newAtk, newDef, newAtk - currentTotalAtk, newDef - currentTotalDef);
```

### 2) `Assets/Scripts/UI/Menu/MenuDetailPanel.cs` (`RenderWeaponStats`, 235~239행)
- 무기 자체 공격력(`wAtk`)이 `%` 배율임을 플레이어가 직관적으로 알 수 있도록 `%` 기호를 붙여 표시한다. (아래 줄의 `curTotalAtk → newTotalAtk`는 실제 적용되는 최종 정수 ATK이므로 `%`를 붙이지 않는다.)

```csharp
sb.Append('\n')
  .Append(lblAtk).Append(": ").Append(wAtk).Append("% ")
  .Append(FormatSignedPercentDelta(wDeltaAtk))
  .Append("   ")
  .Append(lblDef).Append(": ").Append(wDef).Append(' ').Append(FormatSignedDelta(wDeltaDef));
```

- `FormatSignedPercentDelta(int delta)`는 기존 `FormatSignedDelta`와 동일한 색상 규칙을 따르되 숫자 뒤에 `%`만 붙이도록 추가한다(예: `(+77%)`, `(-25%)`, `delta == 0`이면 빈 문자열).

## Task 3. `Assets/Resources/Weapon.csv` 교체 (정수 `%` 배율, 전 무기 `DEF = 0`)

### 수정 대상
- `Assets/Resources/Weapon.csv` (동반 산출물 `Weapon.csv`로 교체, 총 150행)

### 확정 설계 기준
- **전 무기 `DEF = 0`**, **강화 1레벨당 상대 `+1.5%`**: `round(Lv1_Pct * (1 + 0.015 * (Level - 1)))`
- 전 무기 Lv 1~30 매 강화마다 최소 `+1%` 이상 상승(`+0` 정체 **0회**), Lv 1~30 전 구간 DPS 비율 고정:

| Index / 무기 | 모션 주기 | `DEF` | Lv 1 배율 | Lv 15 배율 | Lv 30 배율 | 레벨당 상승폭 (`+0` 횟수) | 확정 DPS 비율 |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **15 twohands** | `1.017초` | `0` | `258%` | `312%` | `370%` | `+3~4%` (0회) | `110%` (`109.7%`) |
| **17 bow** | `0.767초` (창 기준) | `0` | `186%` | `225%` | `267%` | `+2~3%` (0회) | `105%` (`104.6%`) |
| **14 spear** | `0.767초` | `0` | `177%` | `214%` | `254%` | `+2~3%` (0회) | `100%` (`100.3%`) |
| **13 sword** | `0.433초` | `0` | `100%` | `121%` | `144%` | `+1~2%` (0회) | `100%` (`100.0%`) |
| **16 dagger** | `0.433초` | `0` | `75%` | `91%` | `108%` | `+1~2%` (0회) | `75%` (`75.0%`) |

## Task 4. `Assets/Resources/Stats.csv` 교체 (플레이어·일반 몹·보스 5일 복리 적용)

### 수정 대상
- `Assets/Resources/Stats.csv` (동반 산출물 `Stats.csv`로 교체, 총 269행)

### 확정 설계 기준
1. **플레이어 (`101 Enock`, Lv 1~30만 갱신 / Lv 31~99 원본 보존)**:
   - `MaxHP = 100`, `MaxSP = 100`
   - `ATK(L) = round(40 * 1.055^(L - 1))` → Lv 1: `40` / Lv 5: `50` / Lv 15: `85` / Lv 30: `189` (매 레벨 최소 `+2`, 정체 0회)
   - `DEF(L) = round(155 * 1.015^(L - 1) - 100)` → Lv 1: `55` / Lv 15: `91` / Lv 30: `139`
   - `MP(L)  = round(40 * 1.055^(L - 1))` → Lv 1: `40` / Lv 15: `85` / Lv 30: `189` (바이블 마법 데미지가 Enock ATK와 1:1 동일 복리)
2. **일반 몹 18종(`201~218`) + 변종 3종(`1208`, `1211`, `1213`) — Lv 1~6**:
   - 원본 Lv 1 기준 `MaxHP × 1.28^t`, `ATK × 1.23^t`, `DEF × 1.15^t` ($t = \text{Level} - 1$)
3. **보스 6종(`301~304`, `1001`, `1002`) — 전 보스 Lv 1~6 생성**:
   - 일반 몹과 동일한 5일 복리 비율(`HP × 1.28^t`, `ATK × 1.23^t`, `DEF × 1.15^t`) 적용:

| 보스 ID / 이름 | Lv 1 (HP / ATK / DEF) | Lv 3 · Day 10 (HP / ATK / DEF) | Lv 6 · Day 25+ (HP / ATK / DEF) |
| :--- | :---: | :---: | :---: |
| **301 Saber** | `2400 / 72 / 10` | `3932 / 109 / 13` | `8246 / 203 / 20` |
| **303 Assasin** | `2600 / 75 / 8` | `4260 / 113 / 11` | `8934 / 211 / 16` |
| **304 Angel** | `3200 / 80 / 12` | `5243 / 121 / 16` | `10995 / 225 / 24` |
| **302 Eligos** | `3600 / 85 / 14` | `5898 / 129 / 19` | `12370 / 239 / 28` |
| **1001 Boss** | `4000 / 78 / 12` | `6554 / 118 / 16` | `13744 / 220 / 24` |
| **1002 Boss** | `2800 / 78 / 10` | `4588 / 118 / 13` | `9621 / 220 / 20` |

## 검증 체크리스트 (QA)

| 번호 | 항목 | 검증 방법 | 통과 기준 |
| :--- | :--- | :--- | :--- |
| **1** | 무기 승산 & 미리보기 | Lv 1(Enock ATK 40)에서 Sword(`100%`) → TwoHands(`258%`) 교체 미리보기 및 장착 | 미리보기·장착 후 최종 `playerStats.atk` 모두 `40 → 103`으로 정확히 일치 |
| **2** | 강화 `+0` 정체 해소 | Dagger Lv 1~30 연속 강화 시 매 레벨 상세 UI `%` 변화 확인 | 29회 강화 모두 최소 `+1%` 이상 상승 (`75% → 108%`) |
| **3** | 무기 DEF 0 확인 | Sword, Spear 장착·교체 시 `playerStats.def` 확인 | 무기 교체와 무관하게 `def` 변동 없음 |
| **4** | 비율 방어 & 난이도 | Day 1·Day 15·Day 25에서 Easy/Normal/Hard 피격 데미지 비교 | Easy `-20%`, Hard `+20%` 선형 출력, 일반 몹 1데미지 현상 0건 |
| **5** | Lv 31+ 테스트 보존 | `Stats.csv` Enock Lv 31~99 행 diff 확인 | 원본과 1바이트도 변경되지 않음 |
