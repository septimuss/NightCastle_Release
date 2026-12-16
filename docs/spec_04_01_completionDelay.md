대상 파일: Assets/Scripts/Tutorial/BibleTutorialController.cs (필요 시 TutorialManager.cs 참조 확인)

1. UnsubscribeEvents() NullReferenceException 수정
원인: 튜토리얼 진행 중 Play 모드 종료 또는 씬 이탈 시 OnDisable() -> Abort() -> CleanupState() -> UnsubscribeEvents()가 호출되면서, 이미 파괴된 오브젝트/싱글톤(InputManager.Instance, TutorialManager.Instance 등)에 접근하거나 Instance getter가 종료 시점에 재생성을 시도해 NRE가 발생한다.

수정 요구사항:

이벤트 구독 시점에 실제 구독한 대상 참조(subscribedInputManager, subscribedRebindUI, subscribedPlayerController, subscribedMenu, subscribedTutorialManager 등)를 필드에 캐싱해 두고, UnsubscribeEvents()에서는 싱글톤 Instance getter를 호출하지 않고 캐싱된 참조가 != null(Unity 파괴 체크 포함)일 때만 -= 해제한 뒤 null로 비운다.

정적 이벤트(BibleSlot.OnBibleSlotSelectedForEquip, BibleEquipSlot.OnBibleEquipped) 해제도 항상 안전하게 수행되도록 하고, UnsubscribeEvents()가 어떤 종료 순서에서도 예외를 던지지 않도록 보장한다.

CleanupState()에서도 파괴된 싱글톤의 Instance를 새로 Instantiate하지 않도록 기존 인스턴스 존재 여부를 확인하는 안전한 경로를 사용한다.

2. 바이블 발동 성공 후 튜토리얼 종료(저장 팝업) 딜레이 추가
요구사항:

BibleTutorialController에 Inspector 조절 가능한 필드를 추가한다:

C#
[SerializeField, Min(0f)] private float completionDelay = 1.2f;
Step 8에서 OnMagicCastSucceeded(25)를 수신하면 즉시 SaveIntro로 넘어가지 않고 다음 순서로 처리한다:

중복 진입 방지 플래그(isCompleting = true) 설정.

신성한 광선 이펙트가 가려지지 않도록 TutorialOverlayUI.Hide()를 즉시 호출한다.

딜레이 동안 플레이어가 이동하거나 메뉴를 열지 못하도록 TutorialInputGate.SetGate(TutorialAllowedInput.None)으로 입력을 잠근다.

completionDelay > 0f이면 WaitForSecondsRealtime(completionDelay)(비배속 시간 기준) 코루틴으로 대기한 뒤, 기존 완료 처리(SP·월드 시계 원복, 게이트 해제, onCompleted 콜백 호출 → 저장 팝업 표시)를 실행한다.

딜레이 대기 중 Abort() 또는 OnDisable()이 호출되면 대기 코루틴을 즉시 중단(StopCoroutine)하고 onCompleted 콜백을 호출하지 않는다.

검증 항목
[ ] 바이블 실습 도중 Unity Play 모드를 강제 종료해도 Console에 NullReferenceException이 발생하지 않는다.

[ ] 신성한 광선 발동 후 이펙트가 재생되는 동안 completionDelay(기본 1.2초)만큼 기다린 뒤 저장 팝업이 자연스럽게 표시된다.

[ ] Inspector에서 completionDelay 값을 변경(예: 0, 1.5, 2.0)하면 그대로 반영된다.
