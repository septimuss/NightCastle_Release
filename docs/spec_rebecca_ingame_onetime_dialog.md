# AGY 수정 지시서: 레베카 1회성 대사 인게임 처리 및 말풍선 반복 플로우 변경

- **대상 저장소**: `septimuss/NightCastle_Release` (Unity)
- **목표**: 조건 달성형 1회성 대사(9종: `2100`, `2200`~`2900`)는 `Rebecca` 씬으로 이동하지 않고 기존 빌드처럼 `Chapel` 씬(인게임)에서 말풍선 → 대사 → 복귀를 반복 처리하며, 남은 1회성 대사가 없을 때(말풍선 없음)에만 `Rebecca` 씬으로 진입하도록 변경한다.

## 1. 목표 플로우

1. 조건 달성으로 1회성 대사가 1개 이상 트리거됨 (`DataBase.Instance.interactions`에 미기록).
2. `Chapel` 씬의 레베카 오브젝트에 말풍선(`pray = false`, `talk` 트리거) 표시.
3. 플레이어가 레베카와 인터렉션 시 `Rebecca` 씬으로 이동하지 않고 **인게임에서 바로 1회성 다이얼로그 시작**.
4. 다이얼로그 종료 후 인게임(`Player` 조작)으로 복귀.
5. 미출력 1회성 대사가 여전히 남아 있으면 **다시 말풍선 표시**.
6. 남은 1회성 대사가 없을 때까지 2~5를 반복하고, **말풍선이 없는 상태(`pendingId == 0`)에서 인터렉션하면 기존 플로우대로 `Rebecca` 씬에 진입**.

## 2. 수정 대상 파일

1. `Assets/Scripts/Npc/RebeccaChapelVisual.cs` — 말풍선 갱신 + 인게임 1회성 대사 실행/복귀 로직 담당
2. `Assets/Scripts/Level/SceneMoveController.cs` — `Rebecca` 씬 이동 전 `RebeccaChapelVisual`의 1회성 대사 우선 처리 훅 추가
3. `Assets/Scripts/Npc/TransmissionManager.cs` — `EnsureInteractionRecorded` 공용 헬퍼화 및 `Rebecca` 씬 `Start()`에서 9종 1회성 대사 분기 제거
4. `Assets/Scenes/Chapel.unity` — 레베카 오브젝트의 `InteractionManager.loop = true` 설정 확인

## 3. 상세 구현 명세

### 3.1 `Assets/Scripts/Npc/RebeccaChapelVisual.cs`
기존 말풍선 표시 전용 컴포넌트에 **인게임 1회성 대사 재생 및 종료 복귀 기능**을 추가한다.

1. **추가 필드**:
   - `[SerializeField] private string dialogContextKey = "Rebecca";`
   - `[SerializeField] private float dialogDelay = 0f;` (필요 시 0~0.2초 조정 가능, 기본 `0f` 또는 `0.1f`)
   - `private InteractionManager interactionManager;`
   - `private bool isPlayingDialog = false;`
   - `Awake()`에서 `TryGetComponent(out animator);`와 `TryGetComponent(out interactionManager);` 캐싱.

2. **말풍선 갱신 (`UpdateIdleAnimation()`) 보강**:
   - `pendingId != 0`:
     - `animator.SetBool("pray", false);`
     - `animator.SetTrigger("talk");`
   - `pendingId == 0`:
     - `animator.ResetTrigger("talk");` (이전 트리거 잔존 방지)
     - `animator.SetBool("pray", true);`

3. **우선순위 1회성 대사 실행 메서드 추가 (`public bool TryStartPendingDialog()`)**:
   - 이미 대사 재생 중(`isPlayingDialog == true`)이면 `return true;` (씬 이동 차단).
   - `EvaluatePendingFirstTimeDialogId(...)`로 현재 미출력 1회성 대사 `pendingId` 조회.
   - `pendingId == 0`이면 `return false;` → 호출자인 `SceneMoveController`가 그대로 `Rebecca` 씬으로 이동.
   - `pendingId != 0`이면:
     1. `isPlayingDialog = true;`
     2. `TransmissionManager.RecordInteractionOnce(pendingId);` (즉시 1회성 기록)
     3. `if (interactionManager != null && interactionManager.triggercollider != null) interactionManager.triggercollider.enabled = false;`
     4. `DataBase.Instance.PauseGame(true);`
     5. `InputManager.Instance.SwitchActionMap("UI");`
     6. `StartCoroutine(PlayOneTimeDialogRoutine(pendingId));`
     7. `return true;` (씬 이동 차단)

4. **대사 재생 코루틴 및 종료 복귀 (`PlayOneTimeDialogRoutine` / `OnOneTimeDialogFinished`)**:
   ```csharp
   private IEnumerator PlayOneTimeDialogRoutine(int dialogId)
   {
       if (dialogDelay > 0f)
       {
           yield return new WaitForSecondsRealtime(dialogDelay);
       }
       NPCDialogManager.ShowUIDialog(dialogId, true, OnOneTimeDialogFinished, dialogContextKey);
   }

   private void OnOneTimeDialogFinished()
   {
       isPlayingDialog = false;
       DataBase.Instance.PauseGame(false);
       InputManager.Instance.SwitchActionMap("Player");

       if (interactionManager != null && interactionManager.triggercollider != null)
       {
           interactionManager.triggercollider.enabled = true;
       }

       // 남은 1회성 대사가 있으면 다시 말풍선 표시, 없으면 pray 상태로 복귀
       UpdateIdleAnimation();
   }
   ```
   - **주의**: `RebeccaChapelVisual`이 `interactionManager.OnInteractionTriggered`를 직접 구독하지 않는다. `SceneMoveController`가 단일 진입점으로 `TryStartPendingDialog()`를 먼저 호출해 이벤트 실행 순서 충돌을 원천 차단한다.

### 3.2 `Assets/Scripts/Level/SceneMoveController.cs`
- `private RebeccaChapelVisual rebeccaChapelVisual;` 필드 추가 및 `Awake()`에서 `TryGetComponent(out rebeccaChapelVisual);` 캐싱.
- `HandleInteraction()` 최상단에 아래 가드 추가:
  ```csharp
  private void HandleInteraction()
  {
      if (rebeccaChapelVisual != null && rebeccaChapelVisual.TryStartPendingDialog())
      {
          return;
      }

      InputManager.Instance.SaveCurrentActionMap();
      SceneMoveDataGenerate();
  }
  ```
- 다른 상점(`Inn`, `Smith`, `Laboratory`)이나 일반 포탈에는 `RebeccaChapelVisual`이 없으므로 기존 동작에 영향이 없다.

### 3.3 `Assets/Scripts/Npc/TransmissionManager.cs`
1. **공용 1회성 기록 헬퍼 공개**:
   - 기존 `private void EnsureInteractionRecorded(int dialogId)`를 `public static void RecordInteractionOnce(int dialogId)`로 승격(기존 내부 호출도 동일 메서드 사용)해 `RebeccaChapelVisual`과 기록 로직을 공유한다.
2. **`Start()`에서 9종 1회성 대사 분기 제거**:
   - 9종 1회성 대사는 이제 `Chapel` 씬 인게임에서 모두 소진된 뒤 `Rebecca` 씬에 진입하므로, `Start()`는 본래 레베카 씬 플로우만 수행한다:
     - `isTransmissionActive == true`:
       - `IsRecorded(transmissionOpendDialogId)`이면 → `ShowTransmissionMenu();`
       - 미기록이면 → `RecordInteractionOnce(transmissionOpendDialogId);` + `StartCoroutine(WaitForDialog(waitDuration, transmissionOpendDialogId, ShowTransmissionMenu));`
     - `isTransmissionActive == false`:
       - `StartCoroutine(WaitForDialog(waitDuration, normalDialogId, LeaveToChapel));`
   - (참고: `EvaluatePendingFirstTimeDialogId(...)` 정적 메서드는 `RebeccaChapelVisual`에서 계속 사용하므로 유지한다.)

### 3.4 `Assets/Scenes/Chapel.unity` 확인 사항
- 레베카(`Sprite`) 오브젝트의 `InteractionManager` 컴포넌트에서 아래 설정을 반드시 확인한다:
  - **`loop = true`** (필수! `false`이면 1회성 대사 1번 재생 후 재인터렉션이 영구 차단됨)
  - `id = 0`, `instantType = false`, `disappear = false`, `pauseGame = true`
- `RebeccaChapelVisual`에 9개 Dialog ID(`2100`, `2200`~`2900`)가 유지되어 있는지 확인한다.

## 4. 검증 체크리스트

1. **1회성 대사 1개 트리거 시**: `Chapel`에서 말풍선 표시 → 인터렉션 시 `Rebecca` 씬으로 이동하지 않고 인게임에서 해당 대사 출력 → 종료 후 `Player` 조작 복귀 → 말풍선 사라지고 `pray` 상태 전환 확인.
2. **1회성 대사 2개 이상 동시 트리거 시**: 첫 번째 대사 종료 및 인게임 복귀 직후 **말풍선이 다시 표시**되고, 재인터렉션 시 두 번째 대사가 인게임에서 출력되는지 확인 (`InteractionManager` 쿨다운 후 정상 재입력 가능 여부 포함).
3. **모든 1회성 대사 소진 후 인터렉션**: 말풍선이 없는 `pray` 상태에서 인터렉션 시 기존 플로우대로 `Rebecca` 씬에 정상 진입하는지 확인.
4. **전송 미해금(`transmissionActive == false`) 상태**: 1회성 대사를 인게임에서 모두 소진한 뒤 말풍선 없는 상태에서 인터렉션하면 `Rebecca` 씬 진입 → `normalDialogId(2000)` 출력 → `Chapel` 복귀가 정상 동작하는지 확인.
5. **다른 상점 회귀 확인**: `Inn`, `Smith`, `Laboratory` 인터렉션 및 씬 이동에 영향이 없는지 확인.
