안티그래비티 작업 지시서: 루핑 시범 영상 + 지연 확인 닫기 전환
대상 파일:

Assets/Scripts/Tutorial/TutorialVideoUI.cs

Assets/Scripts/Tutorial/TutorialTrigger.cs

1. TutorialVideoUI.cs 수정 사항
루핑 재생 전환:

videoPlayer.isLooping = true;로 변경한다.

videoPlayer.audioOutputMode = VideoAudioOutputMode.None; (영상 원본 오디오 음소거) 및 videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;는 그대로 유지한다.

기존 loopPointReached 구독 및 마지막 프레임 Pause() 처리 로직을 제거한다. (확인 입력 전까지 영상이 끊기지 않고 계속 반복 재생되어야 한다.)

지연 확인 타이머 추가:

Inspector 필드를 추가한다:

C#
[SerializeField, Min(0f)] private float defaultConfirmDelaySeconds = 3.5f;
Play 메서드에 선택적 매개변수를 추가한다:

C#
public void Play(string tutorialId, VideoClip clip, Action<bool> onClosed, float confirmDelayOverride = -1f)
(confirmDelayOverride >= 0f이면 해당 값을, < 0f이면 defaultConfirmDelaySeconds를 사용한다.)

영상 준비 완료(prepareCompleted) 후 videoPlayer.Play()를 호출한 시점에 비배속 시간(WaitForSecondsRealtime 또는 Time.unscaledDeltaTime) 기준의 확인 해제 대기 코루틴을 시작한다.

대기 중 (Playing):

확인 버튼/안내 UI(confirmPromptText 등)를 비활성화 상태로 유지한다.

TryHandleConfirmInput()으로 들어오는 입력은 모두 무시한다.

대기 완료 시 (WaitingConfirm):

영상은 멈추지 않고 계속 루핑 재생을 유지한다.

confirmReadyFrame = Time.frameCount;를 기록하고 확인 안내 UI(confirmPromptText / 닫기 버튼)를 활성화한다.

Time.frameCount > confirmReadyFrame 이후 새로 들어온 Confirm 입력만 수락하여 DataBase.Instance.MarkTutorialShown(currentTutorialId) 호출 후 기존 복구 루틴(CloseAndRestore(true))으로 닫는다.

중단/오류 안전 처리:

CloseAndRestore 및 HandleErrorOrAbort / OnDisable에서 실행 중인 확인 대기 코루틴을 반드시 StopCoroutine으로 정리한다.

준비 타임아웃·재생 오류·씬 전환 시에는 기존과 동일하게 시청 기록을 남기지 않고 입력/일시정지/화면을 원복한다.

2. TutorialTrigger.cs 수정 사항
트리거마다 영상 길이에 맞춰 대기 시간을 개별 조정할 수 있도록 필드를 추가한다:

C#
[SerializeField, Min(-1f)] private float confirmDelayOverride = -1f; // -1이면 TutorialVideoUI 기본값(3.5초) 사용
TutorialVideoUI.Play(...) 호출 시 confirmDelayOverride를 함께 전달한다.

3. 검증 항목
[ ] jump_loop.mp4(약 2.1초)와 dash_loop.mp4(약 1.1초)가 멈추지 않고 무음으로 자연스럽게 반복 재생된다.

[ ] 재생 시작 후 설정된 시간(기본 3.5초) 동안은 확인 안내가 보이지 않으며, 확인 키를 눌러도 닫히지 않는다.

[ ] 설정 시간 경과 후 확인 안내가 나타나고, 영상이 계속 루핑되는 상태에서 새로 누른 확인 키로 즉시 닫히며 조작이 복구된다.

[ ] 트리거별로 confirmDelayOverride를 다르게 지정(예: dash_loop 3초, jump_loop 4초)했을 때 각각 적용된다.