# Antigravity 작업 지시서: NPC 다이얼로그 조건 CSV(`NpcDialogInfo.csv`) 마이그레이션 및 1회성 출력(`PlayOnce`) 지원

## 1. 작업 목표 및 범위

로컬 Unity 프로젝트 루트(`NightCastle_Release`) 기준으로, 현재 각 씬의 `NPCDialogManager` 인스펙터(`dialogRules`)에 수동 입력되어 있는 NPC 다이얼로그 조건 및 출력 `DialogGroupId` 데이터를 외부 CSV 파일(`Assets/Resources/NpcDialogInfo.csv`)로 통합 마이그레이션하고, 런타임에 해당 CSV를 읽어 판정하도록 변경한다. 동시에 기존 `RebeccaChapelVisual.cs`의 1회성 스토리 대사 구조와 충돌하지 않도록 CSV 기반 1회성 출력 옵션(`PlayOnce`)을 안전하게 추가한다.

### 대상 범위 (In-Scope)
- **신규 데이터 파일**: `Assets/Resources/NpcDialogInfo.csv`
- **수정 대상 스크립트**: `Assets/Scripts/Manager/NPCDialogManager.cs`
- **기존 인스펙터 데이터 추출 대상 씬 (4개, 읽기 전용)**:
  - `Assets/Scenes/Inn.unity` (`InnManager` · `dialogContextKey = "Venka"`)
  - `Assets/Scenes/Laboratory.unity` (`LaboratoryManager` · `dialogContextKey = "Rashid"`)
  - `Assets/Scenes/Smith.unity` (`SmithManager` · `dialogContextKey = "Serene"`)
  - `Assets/Scenes/Rebecca.unity` (`TransmissionManager` · `dialogContextKey = "Rebecca"`)

### 비목표 (Non-Goals — 절대 수정 금지)
- 아래 5개 스크립트의 UI, 강화/휴식/전송/인게임 1회성 대사 재생 로직은 일절 수정하지 않는다.
  - `Assets/Scripts/UI/LaboratoryManager.cs`
  - `Assets/Scripts/UI/InnManager.cs`
  - `Assets/Scripts/UI/SmithManager.cs`
  - `Assets/Scripts/Npc/TransmissionManager.cs`
  - `Assets/Scripts/Npc/RebeccaChapelVisual.cs` *(Chapel 씬 레베카 1회성 대사 9종 `2100~2900` 및 `pray`↔`talk` 애니메이션은 기존 `TransmissionManager.EvaluatePendingFirstTimeDialogId()` / `RecordInteractionOnce()` 구조 유지)*
- `NPCDialogManager`의 기존 public/static 메서드 시그니처(`ShowUIDialog`, `ResolveDialogGroupIdForUI`, `ResolveDialogGroupId`, `EvaluateFirstTimeDialog`), `NPCDialogConditionType` 35종 enum 정의, `NPCDialogCondition.Evaluate()` 판정 로직, `priority` 우선순위 규칙(높은 값 우선, 동점 시 리스트 뒤쪽 우선)은 기존과 100% 동일하게 유지한다.
- `DialogUI`, `DialogText.csv`, `LocalizationManager`, `Parser.cs`, `DataBase` 세이브 포맷 및 위 4개 외 다른 씬/스크립트는 수정하지 않는다.
- 기존 4개 `.unity` 씬 파일은 인스펙터 데이터 추출 용도로만 읽으며, 씬 파일 자체는 불필요하게 수정하지 않는다.

---

## 2. 변경 파일 요약

| 경로 | 작업 | 역할 |
| :--- | :--- | :--- |
| `Assets/Resources/NpcDialogInfo.csv` | 신규 생성 | 4개 씬의 `NPCDialogManager.dialogRules`를 통합 저장하는 CSV (`PlayOnce` 칼럼 포함) |
| `Assets/Scripts/Manager/NPCDialogManager.cs` | 수정 | 인스펙터 입력 대신 `NpcDialogInfo.csv` 로드·파싱·캐싱, `PlayOnce` 체크 및 출력 시 1회 기록 |
| `Assets/Scenes/Inn.unity`, `Laboratory.unity`, `Smith.unity`, `Rebecca.unity` | 읽기 전용 | 기존 `NPCDialogManager.dialogRules` 데이터 전수 추출 원본 |

---

## 3. 단계별 구현 명세

### Step 1. 4개 씬에서 기존 `dialogRules` 전수 추출

1. **Git LFS 실제 파일 확인**:
   - `Assets/Scenes/Inn.unity`, `Assets/Scenes/Laboratory.unity`, `Assets/Scenes/Smith.unity`, `Assets/Scenes/Rebecca.unity`가 Git LFS 포인터 텍스트(`version https://git-lfs.github.com/spec/v1`)가 아닌 실제 Unity YAML 파일인지 먼저 확인한다.
   - 만약 포인터 상태라면 작업을 중단하고 `git lfs pull` 실행이 필요함을 보고한다.
2. **인스펙터 규칙 추출**:
   - 각 씬 YAML에서 `NPCDialogManager` 컴포넌트의 `dialogRules` 리스트를 순서대로 모두 추출한다.
   - 추출 항목: `ruleName`, `baseDialogGroupId`, `contextKey`, `overrideDialogGroupId`, `priority`, `conditions[]` (`conditionType`, `expectedBool`, `intValue`, `stringKey`, `compareValue`, `invert`).
   - 기존 인스펙터 규칙은 1회성 제한이 없었으므로 마이그레이션 시 모든 기존 규칙의 `PlayOnce` 값은 `false`로 기록한다.
3. **Enum 정수 → 문자열 이름 변환 (필수)**:
   - Unity YAML에는 `conditionType`이 정수 인덱스로 저장되어 있다. 반드시 `Assets/Scripts/Manager/NPCDialogManager.cs`에 정의된 `NPCDialogConditionType` enum 선언 순서(0-based)와 1:1 대조하여 **정확한 Enum 이름 문자열**(예: `HasItem`, `WeaponLevelAtLeast`, `BibleLevelAtLeast`, `ActivateImmotalKill`)로 변환해 CSV에 기록한다.
   - 추후 enum 변경 시 인덱스 밀림을 방지하기 위해 CSV에는 숫자가 아닌 Enum 이름을 저장한다.
4. **씬 간 규칙 충돌 및 `RebeccaChapelVisual` 가로채기 방지 (`ContextKey` · `BaseDialogGroupId` 보정)**:
   - 기존에는 각 씬에 별도의 `NPCDialogManager`가 배치되어 있었기 때문에, 특정 규칙의 `contextKey`가 비어 있어도 다른 씬에 영향을 주지 않았다.
   - 4개 씬의 규칙을 단일 CSV로 통합할 때, 원본 씬에서 `contextKey`가 비어 있는 규칙이 있다면 해당 씬 매니저의 실제 직렬화된 `dialogContextKey`(`Inn.unity` → `Venka`, `Laboratory.unity` → `Rashid`, `Smith.unity` → `Serene`, `Rebecca.unity` → `Rebecca`)를 명시적으로 채워 넣어 기존 씬별 격리 동작을 100% 보존한다.
   - **레베카 씬 주의**: `RebeccaChapelVisual.cs` 역시 `NPCDialogManager.ShowUIDialog(pendingId, true, OnOneTimeDialogFinished, "Rebecca")`를 호출한다. 따라서 `ContextKey = "Rebecca"`인 규칙은 `BaseDialogGroupId = 0`을 사용하지 않고 구체적인 `BaseDialogGroupId`(예: `2000`, `2020`)를 명시하여 `2100~2900` 인게임 1회성 대사를 실수로 가로채지 않도록 한다.

### Step 2. `Assets/Resources/NpcDialogInfo.csv` 스키마 및 생성 규칙

기존 `Assets/Resources/*.csv` 데이터 파일(`ChapelInfo.csv`, `CharacterInfo.csv`, `Config.csv`, `SceneMoveInfo.csv` 등)과 동일한 폴더 및 쉼표(`,`) 구분자 관례를 따른다.

- **파일 경로**: `Assets/Resources/NpcDialogInfo.csv`
- **인코딩 / 줄바꿈**: UTF-8 (BOM 없음 권장, 파서에서는 BOM 유무 모두 허용), LF 또는 CRLF
- **구분자**: 쉼표(`,`)
- **구조**: **1행 = 1조건(Condition)**. 하나의 `NPCDialogRule`에 AND 조건이 여러 개인 경우 동일한 `RuleId`로 여러 행을 연속 기록한다. 조건이 0개인 규칙은 `ConditionType`을 `Always`(또는 빈 값)로 1행 기록한다.
- **헤더 (0번 행)**:

```csv
RuleId,RuleName,ContextKey,BaseDialogGroupId,OverrideDialogGroupId,Priority,PlayOnce,ConditionType,ExpectedBool,IntValue,StringKey,CompareValue,Invert
```

- **컬럼 정의**:

| 컬럼명 | 타입 | 기본값 | 설명 |
| :--- | :--- | :--- | :--- |
| `RuleId` | `string` | (필수) | 규칙 묶음 식별자 (예: `R001`, `R002`). 같은 `RuleId` 행들의 조건은 하나의 `NPCDialogRule.conditions`에 AND로 묶임 |
| `RuleName` | `string` | `""` | 기존 인스펙터의 `ruleName` (쉼표 포함 시 큰따옴표로 감쌈) |
| `ContextKey` | `string` | `""` | NPC 컨텍스트 키 (`Venka`, `Rashid`, `Serene`, `Rebecca` 등) |
| `BaseDialogGroupId` | `int` | `0` | 기본 다이얼로그 그룹 ID (`0` 이하면 모든 기본 ID 대상. 단, `Rebecca`는 `0` 사용 지양) |
| `OverrideDialogGroupId` | `int` | `0` | 조건 충족 시 대체 출력할 다이얼로그 그룹 ID |
| `Priority` | `int` | `0` | 우선순위 (높을수록 우선, 동점 시 CSV 아래쪽 규칙 우선) |
| `PlayOnce` | `bool` | `false` | `true`이면 `DataBase.Instance.interactions`에 `OverrideDialogGroupId` 기록이 없을 때만 매칭되고, 실제 출력 시 1회 자동 기록 |
| `ConditionType` | `string` | `Always` | `NPCDialogConditionType` enum 이름 (대소문자 무시 파싱) |
| `ExpectedBool` | `bool` | `true` | `true`/`false` (bool·딕셔너리 조건 기대값) |
| `IntValue` | `int` | `0` | `itemId`, `interactionId`, `wallId`, `moverId`, `level`, `day`, `hour` 등 |
| `StringKey` | `string` | `""` | `bossId`, `shopId`, `wave` 등 문자열 키 |
| `CompareValue` | `int` | `1` | 개수·레벨 비교 기준값 (`>= compareValue`) |
| `Invert` | `bool` | `false` | `true`/`false` (최종 조건 판정 반전 여부) |

- **순서 보존**: 각 씬 내 `dialogRules`의 원래 순서를 그대로 유지하여 CSV에 기록한다(동일 `priority`일 때 리스트 뒤쪽 규칙이 우선하는 기존 규칙 유지).

### Step 3. `Assets/Scripts/Manager/NPCDialogManager.cs` 수정 명세

1. **인스펙터 규칙 입력 제거 및 CSV 단일 소스화**:
   - 기존 `[Header("Dynamic NPC Dialog Rules")] [SerializeField] private List<NPCDialogRule> dialogRules`의 인스펙터 직렬화를 제거하고(런타임 전용 필드로 전환하거나 캐시로 관리), 런타임 규칙은 오직 `Resources.Load<TextAsset>("NpcDialogInfo")`에서만 로드한다.
   - 기존 4개 씬에 `NPCDialogManager` 컴포넌트가 그대로 남아 있으므로, Unity가 구 `dialogRules` 직렬화 데이터를 자동으로 무시하며 씬 파일을 건드리지 않아도 정상 동작한다.
2. **CSV 로드 및 캐싱**:
   - 상수 정의: `private const string DialogInfoResourcePath = "NpcDialogInfo";`
   - `EnsureDialogRulesLoaded()` 헬퍼를 두고 `Awake()` 및 규칙 평가 진입 시 최초 1회 로드·캐싱한다.
   - `ResolveDialogGroupIdForUI(int defaultDialogGroupId, string contextKey = "")` 호출 시, 씬에 `NPCDialogManager` 인스턴스가 있으면 해당 인스턴스를 사용하고, 없더라도 CSV 캐시 기반으로 평가할 수 있도록 호환성을 보장한다.
   - 에디터/테스트 편의를 위해 `public void ReloadDialogRulesFromCsv()` 메서드를 제공한다.
3. **CSV 파싱 규칙 (안전성 보장)**:
   - 텍스트 앞의 UTF-8 BOM(`\uFEFF`) 제거 후 `\r\n` / `\n` 모두 처리.
   - 0번 행(헤더), 공백 행, `#`으로 시작하는 주석 행 스킵.
   - RFC 4180 스타일의 따옴표 처리 CSV 라인 분리기 구현(필드 내부에 `,`나 공백이 들어 있는 `RuleName` 대응).
   - 숫자 파싱은 `int.TryParse(..., NumberStyles.Integer, CultureInfo.InvariantCulture, out ...)` 사용.
   - 불리언 파싱은 `true`/`false` 외에 `1`/`0`도 안전하게 허용.
   - `ConditionType`이 비어 있으면 조건 추가를 생략(기존 `conditions.Count == 0` → `true`와 동일), 값이 있으면 `Enum.TryParse<NPCDialogConditionType>(raw, true, out var parsedType)`로 파싱하고 실패 시 `Debug.LogWarning` 후 해당 행 무시(런타임 예외 방지).
   - 동일 `RuleId`가 여러 행으로 나오면 먼저 생성된 `NPCDialogRule` 인스턴스의 `conditions` 리스트에 `NPCDialogCondition`을 순서대로 추가한다. 규칙 리스트 순서는 CSV에 `RuleId`가 처음 등장한 순서를 유지한다.
   - `Resources.Load<TextAsset>("NpcDialogInfo")`가 `null`이거나 유효 규칙이 0건이면 경고 로그만 남기고 `defaultDialogGroupId`를 그대로 반환한다.
4. **`PlayOnce` 1회성 출력 및 `RebeccaChapelVisual` 충돌 방지 구현 (필수)**:
   - `NPCDialogRule`에 `public bool playOnce;` 필드를 추가한다.
   - **매칭 단계 (`IsMatch`)**:
     - `playOnce == true`이고 `overrideDialogGroupId > 0`인 경우, `DataBase.Instance != null` 상태에서 `NPCDialogCondition.IsInteractionCompleted(DataBase.Instance, overrideDialogGroupId)`가 `true`이면 이미 출력된 1회성 대사이므로 `false`를 반환해 매칭에서 제외한다.
     - *(참고: 기존 `NPCDialogCondition.IsInteractionCompleted`를 `internal static`으로 열어 재사용하면 중복 구현 없이 일관되게 판별 가능.)*
   - **조회 vs 출력 분리 (부수효과 금지)**:
     - `ResolveDialogGroupId()`, `ResolveDialogGroupIdForUI()`, `EvaluateFirstTimeDialog()`는 **순수 조회(read-only)**로 유지하며, 절대 `DataBase.Instance.interactions`에 기록하지 않는다.
     - 내부적으로 매칭된 `NPCDialogRule`까지 반환하는 `private NPCDialogRule ResolveMatchingRule(int defaultDialogGroupId, string contextKey)` 헬퍼를 두고, `ResolveDialogGroupId()`는 ID만 반환한다.
   - **실제 출력 시 1회 기록 (`ShowUIDialog`)**:
     - `ShowUIDialog(int defaultDialogGroupId, bool pauseGame, Action action = null, string contextKey = "")`에서만 `ResolveMatchingRule`로 최종 선택된 `bestRule`을 확인한다.
     - `bestRule != null && bestRule.playOnce && bestRule.overrideDialogGroupId > 0`일 때, `DataBase.Instance != null && DataBase.Instance.interactions != null`이고 `IsInteractionCompleted(DataBase.Instance, bestRule.overrideDialogGroupId)`가 `false`인 경우에만 아래 형식으로 1회 기록한다(기존 `SmithManager`/`LaboratoryManager`의 `first` 및 `TransmissionManager.RecordInteractionOnce()`와 동일한 저장 포맷·중복 방지).
       ```csharp
       var interaction = new Interaction
       {
           id = bestRule.overrideDialogGroupId,
           active = false,
           loop = false
       };
       DataBase.Instance.interactions.Add(interaction);
       ```
     - `RebeccaChapelVisual`이 호출하는 `2100~2900` 대사는 이미 `TransmissionManager.RecordInteractionOnce(pendingId)`로 기록된 뒤 `ShowUIDialog`를 호출하므로, `NPCDialogManager` 쪽 중복 체크에 의해 이중 추가되지 않으며 기존 동작에 전혀 영향을 주지 않는다.
5. **기존 판정 로직 100% 유지**:
   - `NPCDialogCondition.Evaluate()`, `NPCDialogCondition.EvaluateInternal()`, `NPCDialogConditionType` 35종 enum은 기존 로직을 한 줄도 바꾸지 않는다.

---

## 4. 완료 후 검증 체크리스트

작업 완료 후 아래 항목을 모두 확인하고 결과를 보고한다.

1. **데이터 마이그레이션 대조표**:
   - `Inn.unity`, `Laboratory.unity`, `Smith.unity`, `Rebecca.unity` 4개 씬에서 추출한 원본 `dialogRules` 개수·조건 개수와 `Assets/Resources/NpcDialogInfo.csv`의 행/규칙 수가 1:1 일치하는지 표로 정리해 보고.
   - 각 규칙의 `conditionType` 원본 정수값 → 변환된 `NPCDialogConditionType` 이름 매핑이 정확한지 검증.
   - 기존 마이그레이션 규칙의 `PlayOnce`가 모두 `false`인지, `Rebecca` 규칙에 `BaseDialogGroupId = 0`이 없는지 확인.
2. **변경 범위 검증 (`git status` / `git diff`)**:
   - 변경된 파일이 `Assets/Resources/NpcDialogInfo.csv`와 `Assets/Scripts/Manager/NPCDialogManager.cs`(및 `.meta` 파일)뿐인지 확인.
   - `LaboratoryManager.cs`, `InnManager.cs`, `SmithManager.cs`, `TransmissionManager.cs`, `RebeccaChapelVisual.cs` 및 4개 `.unity` 씬 파일이 수정되지 않았는지 확인.
3. **동작 및 `PlayOnce` / `RebeccaChapelVisual` 비충돌 검증**:
   - Unity 컴파일 오류 및 경고 없음 확인.
   - 4개 씬(`Inn`, `Laboratory`, `Smith`, `Rebecca`)에서 기존 인스펙터 조건과 동일한 게임 상태일 때 `ResolveDialogGroupId()`가 동일한 `overrideDialogGroupId`를 반환하는지 검증.
   - `PlayOnce = true` 테스트 규칙에서:
     - `ResolveDialogGroupId()` 단독 호출 시 `DataBase.Instance.interactions`에 기록이 추가되지 않음(순수 조회).
     - `ShowUIDialog()` 1회 호출 시 `overrideDialogGroupId`가 출력되고 `DataBase.Instance.interactions`에 1회만 등록됨.
     - 2회차 호출 시 해당 규칙이 매칭에서 제외되어 다음 우선순위 규칙 또는 `BaseDialogGroupId`로 정상 폴백됨.
   - Chapel 씬에서 `RebeccaChapelVisual`의 기존 1회성 대사(`2100~2900`) 재생 및 `pray`↔`talk` 애니메이션 전환이 기존과 동일하게 동작하는지 확인.