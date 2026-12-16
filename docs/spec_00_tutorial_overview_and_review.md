# Night Castle 튜토리얼 코딩 작업 마스터 가이드 & 계획안 검토

- **대상 저장소**: `septimuss/NightCastle_Release` (`main` 브랜치, Unity `6000.3.2f1`)
- **작성 기준일**: 2026-12-16
- **작업 범위**: 리소스(9-Slice UI 스프라이트, 화살표 스프라이트, 점프 시범 MP4 영상) 제작을 제외한 **전체 C# 코딩 및 Inspector 노출 작업**

---

## 1. 기존 계획안(`NightCastle_Tutorial.md`) 코드베이스 검토 결과

실제 저장소(`Assets/Scripts/`, `Assets/Resources/`)와 대조해 아래 **8가지 구현 보완 사항**을 스펙에 반영했다.

| 번호 | 항목 | 실제 코드 확인 결과 | 스펙 반영 내용 |
|---|---|---|---|
| 1 | `InputActions` 이름 차이 & 오타 | 저장소에 `ActionMaps.inputactions`(`Bible`, `Menu`), `ControlSetting.inputactions`(`UseMagic`, `OpenMenu`)가 혼재하고, `InputManager.cs`의 취소 메서드는 `OnCancle`(오타)이다. | 입력 차단은 `InputManager.cs` 콜백 메서드 레벨에서 수행하고, 키 표시 문자열 조회는 런타임 `playerInput.actions`에서 다중 후보명으로 안전 조회한다. |
| 2 | `Menu.cs` private 필드 접근 | `menuButtons`, `subMenuWindows`, `uiObject`가 모두 `private`다. | `Menu.cs`에 읽기 전용 접근자(`GetMenuButtonRect`, `GetSubMenuWindow`)를 추가해 `TutorialOverlayUI`가 안전하게 추적한다. |
| 3 | Step 4 중 취소(`OutSubMenu`) 꼬임 | `InputManager.OnCancle`은 `menu.inSubMenu == true`이면 즉시 `menu.OutSubMenu()`를 호출한다. 방향 슬롯 선택(Step 4) 중 취소를 누르면 바이블 창 전체가 닫히고 `BibleSlot` 색상이 회색으로 남는다. | Step 3~4에서는 `OutSubMenu`를 차단하고(또는 Step 4에서 취소 시 `BibleSlot` 선택 상태로만 복귀), Step 5에서만 `OutSubMenu`를 허용한다. |
| 4 | 영창→발동 전이 시 `castFinished` 해제 | `BehaviourEnochCasting.OnStateExit`과 `BehaviourEnochBible.OnStateEnter`가 `castFinished = false`를 설정하고, 실제 `MagicCast(25)`는 `BehaviourEnochBible.OnStateExit`에서 호출된다. | 발동 트리거가 걸린 뒤 `MagicCast(25)`가 끝날 때까지 `isExecutingBibleCast` 상태를 유지해 Step 8→Step 7 오탐 롤백을 막는다. |
| 5 | `CastingBarSwitch`의 엄격 부등호(`<`) | `PlayerController.cs:807`이 `cost < statsManager.stats.currentSp`로 비교한다. 신성한 광선 비용이 `30`이므로 `currentSp == 30`이면 발동 불가다. 또한 `CalculateCurrentSp`는 `maxSp`로 클램핑한다. | 튜토리얼 중에만 `CastingBarSwitch`의 SP 판정을 우회하거나(추천) `currentSp >= 31`을 임시 보장하고, 종료 시 `playerStats.currentSp`와 `statsManager.stats.currentSp`를 모두 원복한다. |
| 6 | `FirstChapelVisit` 진입 시 정지/입력 상태 | `DialogUI.DialogDataGenerete(groupidB, true, ...)`가 `PauseGame(true)`와 `"UI"` 맵 상태로 종료 콜백을 호출한다. `DialogEnd` 코루틴은 콜백 실행 직후 `DialogUI`를 비활성화한다. | `StartBibleTutorial`에서 `PauseGame(false)` + `"Player"` 맵으로 전환(이동 등은 게이트로 차단)하고, 실습 종료 시 `PauseGame(true)` + `"UI"` 맵으로 복구한 뒤 `SaveIntro()`를 호출한다. |
| 7 | `StringText.csv` 5개 언어 & Enum 강제 | `StringText.csv`는 `|` 구분자로 `EN\|JP\|KR\|CHT\|CHS` 5개 언어를 가지며, `Parser.cs:406`이 `row[1].ToEnum<EStringType>()`으로 파싱한다. | 신규 키는 반드시 `StringText.cs`의 `EStringType` enum과 `StringText.csv` 5개 언어 컬럼을 동시에 추가한다. |
| 8 | 영상 확인 입력(`OnConfirm`) 연결 | `InputManager.OnConfirm`은 현재 `DialogUI.Instance`만 처리한다. | `InputManager.OnConfirm` 최상단에 `TutorialVideoUI` 확인 입력 위임을 추가하고, 영상 종료(`loopPointReached`) 이후 새로 들어온 입력만 수락한다. |

---

## 2. 안티그래비티 작업 분리 및 실행 순서

아래 **4개 스펙을 순서대로 1개씩** 안티그래비티에 전달해 구현·검증한다.

| 순서 | 스펙 파일 | 핵심 구현 범위 | 선행 의존 |
|---|---|---|---|
| 1 | `SPEC_01_TUTORIAL_CORE_AND_INPUT_GATE.md` | 공통 타입, 입력 게이트(`InputManager` 연동), 4분할 딤드/추적 오버레이 UI, `TutorialManager`, 바인딩 표시 포맷터 | 없음 |
| 2 | `SPEC_02_BIBLE_TUTORIAL_FLOW.md` | 8단계 바이블 실습 상태 머신, `FirstChapelVisit`/`Menu`/`BibleSlot`/`BibleEquipSlot`/`PlayerController`/`BehaviourEnoch*` 연동 | SPEC 01 |
| 3 | `SPEC_03_TUTORIAL_LOCALIZATION.md` | `StringText.cs`/`StringText.csv` 5개 언어 텍스트 추가, `{key}`/`{dir}`/`{item}` 치환, 키 리바인딩 및 키보드/게임패드 자동 갱신 | SPEC 01, 02 |
| 4 | `SPEC_04_JUMP_VIDEO_TUTORIAL_AND_SAVE.md` | `TutorialTrigger`, `TutorialVideoUI`, `InGameUIManager`/`InputManager` 연동, `SaveData`/`DataBase` 시청 기록 저장·구버전 호환 | SPEC 01 |

---

## 3. 공통 코딩 원칙 (모든 스펙 공통)

- **신규 스크립트 위치**: 모든 신규 스크립트는 `Assets/Scripts/Tutorial/` 아래에 배치한다.
- **리소스 제외 / 플레이스홀더 원칙**:
  - 최종 스프라이트(`tutorial_frame`, `tutorial_arrow`, 안내창 배경)와 점프 영상(`VideoClip`)은 사용자가 추후 교체한다.
  - 코딩 단계에서는 Inspector에서 `Sprite` / `VideoClip`을 교체할 수 있도록 `[SerializeField]`로 노출하고, 스프라이트가 `null`일 때도 Unity 기본 단색 `Image`와 `TMP_Text`로 즉시 동작·검증 가능하게 구성한다.
- **기존 기능 불변 원칙**:
  - 플레이어 이동/점프 물리, `TutorialTextManager`(날짜별 안내), 전역 마법 비용 공식(`CastingBarSwitch`의 비튜토리얼 경로), 기존 저장 슬롯 구조는 변경하지 않는다.
- **수정 금지 / 씬 작업 주의**:
  - `EmptyChapel1001.unity` 등 Git LFS 씬 파일은 코드 에이전트가 텍스트로 임의 패치하지 않는다. 씬/프리팹 연결이 필요한 항목은 각 스펙 말미의 **Inspector 연결 가이드**에 맞춰 보고하고 Unity 에디터에서 최종 확인한다.
- **비배속 시간 기준**:
  - 메뉴 정지(`Time.timeScale == 0`) 중에도 오버레이 애니메이션과 시범 영상이 정상 동작하도록 `Time.unscaledDeltaTime`과 `VideoTimeUpdateMode.UnscaledGameTime`을 사용한다.

---

## 4. 최종 통합 검수 체크리스트

- [ ] 첫 대화 정상 진행 및 스킵(`OnSkipDialogId`) 모두 아이템 지급과 바이블 실습 시작이 정확히 1회만 발생한다.
- [ ] 키보드, 게임패드, 리바인딩된 키 설정으로 바이블 실습 8단계를 모두 완료할 수 있다.
- [ ] 4개 방향 슬롯(0 ↑, 1 →, 2 ↓, 3 ←) 모두 8단계 안내 방향과 실제 발동 방향이 일치한다.
- [ ] 영창 도중 버튼 해제 시 7단계로 복귀하며, 정상 발동 애니메이션 중에는 7단계로 롤백되지 않는다.
- [ ] 바이블 실습으로 월드 시간과 SP가 소모되지 않는다. 저장 수락/거절 모두 정상적으로 모험을 시작한다.
- [ ] 최초 세이브 로드 시 바이블 장착이 유지되며, 바이블 실습과 기존 `TXT_TUTO_MENU`가 반복되지 않는다.
- [ ] 점프 영상 트리거 진입 시 게임이 일시정지되고 무음 영상이 1회 재생되며, 종료 후 새 확인 입력으로 즉시 복귀한다.
- [ ] 시청 기록이 재진입 및 저장 후 로드에서 유지되며, 새 게임/다른 슬롯은 독립적이다. 구버전 세이브 로드 시 오류가 없다.
- [ ] 영상 클립 누락/오류 또는 씬 이탈 시 암전, 입력 잠금, 일시정지가 잔류하지 않는다.
- [ ] 기존 점프 성능과 `TutorialTextManager` 날짜별 안내에 변화가 없다.
