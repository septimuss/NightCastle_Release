# Night Castle 바이블 확장 작업 지시서

**기준** [main · 04bdb83](https://github.com/septimuss/NightCastle_Release/tree/04bdb83a6ca50768913de5eea3dc96549a4721e9) · 2026-12-23 · Unity 6

## 00. 작업 순서와 공통 원칙

첫 작업은 **01A만** 수행한다. 이후에는 요청받은 SPEC 단위로 진행한다. 각 단계에서 컴파일과 해당 검증을 끝내고 변경 파일, 검증 결과, 실제로 실행하지 못한 항목, 다음 단계의 전제조건을 기록한다. 분할본을 사용한다면 항상 00과 해당 SPEC을 함께 읽는다.

| 순서 | 작업 | 완료 기준 |
|---|---|---|
| 01A | 추가 능력 CSV와 검증 | 빈 표로 기존 6종 정상 동작, 잘못된 행 진단 |
| 01B | 해금 판정과 발동 연결 | 테스트용 능력이 실제 시전에서 5·10레벨에 적용됨 |
| 01C | 메뉴와 연구소 | 현재 효과와 다음 해금을 실제 데이터에서 표시 |
| 01D | 회귀 검증 | 강화·장착·로드·튜토리얼·풀 재사용 통과 |
| 02 | 기존 6종 | 개별 처리 코드와 12개 능력 행을 함께 검증 |
| 03 | 침묵의 성역 | 고정 영역에서 파괴 가능한 적탄 차단 |
| 04 | 헌신의 서약 | 체력을 봉헌하고 무기 적중으로 회복 |
| 05 | 순교자의 사슬 | 연결된 적에게 무기 피해를 한 번만 전파 |

**확정 범위**는 순서, Lv.5와 Lv.10 두 단계, 기존 6종과 신규 3종이다. 능력 수치, 신규 ID, 성기사풍 명칭 ‘헌신의 서약’은 구현 초안이다. 테스트 전후에 비교할 수 있도록 수치를 데이터에 둔다. 획득 장소와 최종 아트는 미지정이다. 개발용 지급으로 검증하고 임의로 필드 배치나 시작 인벤토리를 변경하지 않는다.

### 기준 커밋에서 확인한 연결 지점

아래 경로는 저장소 루트 기준이다. 코드 경로는 별도 표시가 없으면 `Assets/Scripts/` 아래다.

| 대상 | 확인한 동작과 유지 조건 |
|---|---|
| `Assets/Resources/Magic.csv`, `Data/Magic.cs`, `Manager/Parser.cs` | 12열, ID 25~30 × Lv.1~10. `magicsDict[(magicId, level)]`로 기본 수치 조회 |
| `Manager/DataBase.cs` | `GetBibleLevel` 기본값 1. `UpgradeBibleLevel` 후 `RefreshEquippedBibles`. 로드 후 `RefreshCurrentMagicFromMasterAfterLoad`로 재구성 |
| `Player/Behaviour/BehaviourEnochCasting.cs` | 초당 충전량 × Time.deltaTime 적용 완료. 영창 속도 및 성석 보정 유지 |
| `Manager/InputManager.cs`, `Player/Behaviour/BehaviourEnochBible.cs` | 4방향 입력으로 magicName 트리거 선택. 상태 종료 시 `MagicCast(magicId)` 호출 후 종료 통지 |
| `Player/PlayerController.cs` | `CastingBarSwitch`의 사용 가능 표시와 `MagicCast`의 실제 효과·비용·성공 이벤트를 함께 검증 |
| `UI/Menu/MenuDetailPanel.cs`, `UI/Menu/MenuUnifiedContentPanel.cs` | 새 메뉴의 `RenderBibleStats`와 소지 목록을 사용. 표시 목록과 장착 방향 4개를 구분 |
| `UI/LaboratoryManager.cs` | 강화 상한 10, 플레이어 레벨 제한과 소울 비용 유지 |
| `Combat/ProjectileController.cs`, `Combat/OrbitProjectile.cs`, `Effect/EffectManager.cs` | 투사체 재사용, 회전 방패, 지속 효과의 생명주기 담당 |

**기존 수정 보호.** 이전 우선순위 1번을 다시 전면 개편하지 않는다. 기준 커밋의 치유·희생 분기에는 효과 유지 중 break 이후 공통 비용 차감과 성공 통지에 도달하는 경로가 있다. 작업 브랜치에서 먼저 재현하고, 이미 방어되어 있다면 테스트만 남긴다. 재현되면 01B에서 실패 처리만 보완한다. 현재 SP는 비용보다 커야 하며 최솟값은 1이다. 이번 작업에서 0 허용으로 바꾸지 않는다.

**공통 제약.** 원래 직렬화된 enum 값과 Animator 트리거, 4방향 슬롯, 업적 및 튜토리얼 이벤트 순서를 유지한다. 새 enum 값은 마지막에 추가한다. 기존 코드와 다른 부분은 작업 브랜치에서 다시 확인한다. 이동 속도는 Rigidbody2D.linearVelocity를 사용한다. Unity에서 LFS 원본을 확보한 후 프리팹과 Animator를 열고 실제 충돌 레이어 및 참조를 확인한다. 포인터 파일을 Unity YAML로 덮어쓰지 않는다.

