# 적 사망 연출

2026-12-23 기준 main bed304fc, Unity 6000.3.2f1, URP 17.3.0, URP2Dasset. 명세의 023c2bac 대신 실제 작업 트리에서 작업했다. 씬 43개, 프리팹 392개, 애니메이션 680개, 컨트롤러 192개와 오버라이드 61개, PNG 1,664개 및 PSD 6개를 포함해 조사한 원본 중 LFS 포인터만 남은 파일은 없었다.

## 실행 경로

- 이전에는 FixedUpdate에서 Damaged를 먼저 호출했다. Dead에서 OnDeadEvent를 보낸 다음 deathPrefabName으로 고정 외형을 대여하고 CleanUp에서 Animator.Rebind와 effect.Init 후 원본을 정리했다.
- 이제 EnemyController가 대여 시 외형 캐시를 초기화하고 게임 카메라 렌더 직전에 표시 중인 부위를 기록한다. 치명타에서 isDead를 먼저 설정하고 대여별 완료 상태를 만든다. 캐시가 비었으면 현재 자세를 가져온다. DeathEffect를 원본과 독립적으로 대여하고 피격 처리와 OnDeadEvent, 드롭, 업적, 소환수·레이저·UI 정리 및 원본 반환을 진행한다. 기존 FXManager.Clear와 FXController.lifeTime은 새 효과를 반환하지 않는다.
- BossEventController는 보스 처치 기록과 기존 슬로모션을 즉시 시작한다. 기존 보상 대기 후 문과 엔딩 진행 직전에 완료 상태를 확인한다. 보스룸 5개 모두 bossDeadSlow 3초에 timeScale 0.5를 쓴다. 기본 Boss 연출은 실제 시간 2.75초이며 메뉴 정지 시 함께 멈춘다. NightBoss는 별도 소환과 플래그 경로를 유지한다. 연출 누락의 기존 원인은 미확정이다. 등록 누락이나 페이드 경합을 입증한 결과는 없다.
- BehaviourEnemyClear의 Dead(false,false), Combat.SelfBomb, SelfBomb의 개별 플래그, EnemySpawnManager와 소환수의 직접 CleanUp은 기존 의도를 유지한다. EnemySummoner는 사망 구독을 제거하고 수명 코루틴에서 대여 세대를 대조한다. EventBattle 및 WaveSummon은 즉시 통지를 유지한다. 직렬화된 직접 Dead 호출, 보스 플래그·사망 이름 오버라이드, BehaviourEnemyClear를 쓰는 Animator 상태는 검색에서 발견되지 않았다.
- 활성 외형 루트와 Sprite_ 계열 눈, Weapon, Body를 수집한다. Fx_Line, Aura 계열, MeleeFX, EffectSprite, fireReady, FireFX는 제외한다. 새 부위 이름이나 동적 스프라이트 교체가 추가되면 DeathVisualSnapshot.Body와 DeathPixelBaker.Collect를 함께 검토한다. 현재 Enemy 코드에서 별도의 동적 Sprite 대입은 찾지 못했다.
- AllIn1의 FADE_ON은 텍스처 UV를 사용한다. 전용 DeathSilhouette은 원본 정점과 UV를 별도 보존하며 피벗·PPU로 복원한 픽셀과 R8 노이즈를 CPU와 공유한다. 바닥과 상단은 월드 변환된 불투명 표본 기준이다. 타이트 메시의 실제 삼각형 밖 픽셀이나 다른 부위에 가린 픽셀은 별도 가시성 검사를 하지 않는다.
- DB는 GUID와 local file ID로 증분 갱신한다. 런타임에는 스프라이트 이름과 원본 rect를 사용하고 키 충돌 시 베이크를 실패시킨다. 등록된 스프라이트에 대한 강한 참조를 저장하지 않는다. 원본 텍스처 읽기 설정은 바꾸지 않는다.

## 재생성 및 시험

신규 적 등록 후 Tools → Night Castle → Death FX → Bake Changed, Validate를 순서대로 실행한다. 최초 생성은 Build or Update를 사용한다. Audit은 수집, Rebuild All은 전수 재계산, Trace는 에디터 로그 전환이다. 공용 프리팹은 Assets/Resources/Prefabs/DeathFX/DeathEffect.prefab, 프로파일·픽셀 DB·노이즈·머티리얼은 Assets/Resources/DeathFX, 전용 셰이더와 런타임은 Assets/Scripts/DeathFX, 도구와 격리 시험은 Assets/Editor에 있다. 공용 프리팹은 System/ObjectPool.prefab과 Start.unity 양쪽 objectInfos의 perfab에 각각 한 번씩 등록했다.

아래 PowerShell 명령은 실행한 Unity 인수를 재현한다. 그래픽 장치를 사용하고 같은 프로젝트의 에디터를 닫아 둔다. Run은 Play Mode 종료를 직접 처리하므로 -quit을 붙이지 않는다. 다른 배치 진입점은 DeathFxSetup.Audit, BakeChanged, RebuildAll, Validate다.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.2f1\Editor\Unity.exe'
$project = 'E:\Unity\NightCastle_2026'
$work = 'C:\Users\septimus\Documents\ChatGPT\NightCastle'
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -executeMethod DeathFxSetup.Build -logFile $work\Build.log"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -projectPath $project -executeMethod DeathFxPlayback.Run -logFile $work\Run.log"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -buildWindows64Player $work\DeathFX-Win64\NightCastle.exe -logFile $work\Player.log"
```

## 확인 결과

- FirstBuild.log와 Build.log에서 유효 441개, 빈 프레임 0개, 실패 0개, 표본 116,820개를 확인했다. 알파 128 미만 및 중복 표본은 0개다. 두 번째 실행에서 변경 0개이며 생성 폴더와 두 풀 파일의 SHA-256이 동일했다. Pixels.asset은 디스크에서 523,372바이트다.
- Player.log에서 Windows x64 빌드 성공과 전용 셰이더, DB 및 프리팹 포함을 확인했다. 플레이어는 실행하지 않았다.
- Run.log는 빈 씬에서 실행한 커스텀 Play Mode 검사다. Steam 및 저장 서비스의 시작 코드를 실행하지 않는다. 실제 적 프리팹에서 꺼낸 컨트롤러에 애니메이션 키프레임과 별도 렌더러를 연결해 FixedUpdate 치명타, 재호출, 드롭 차단, 알림 1회, 일반 풀 반환, 보스 UI 숨김과 NightBoss 플래그를 검사한다. 게임 AI와 씬 진행은 실행하지 않는다.
- 캡처는 프로젝트 Logs/DeathFX 아래의 이름별 0-source, 1-pose, 2-white, 3-mid, 4-end PNG다. 같은 카메라에서 기본 SpriteRenderer와 첫 자세를 비교했다. 7종 모두 동일했다. 일반 재생 시험은 시간에 따라 자동 진행하고 캡처는 시간을 단계별로 전진시킨다.
- Slime, Saber, Angel, Assassin, Eligos, NightBoss, Lilith는 각각 치명타 10회 중 10회 통과했다. 각 처치에서 중복 Dead를 호출해 이벤트 1회만 확인했다. 캡처용 7건과 합쳐 카메라 렌더 통지 77건, 정상 종료 77건이다. 메뉴 정지와 0.5배속 복귀, 무연출 퇴장, 풀 미등록, 누락 DB, 강제 반환, 별도 씬 언로드도 통과했다. 로그의 missing 경고 1건은 빈 DB 주입이다.
- 일반 30개체의 대여와 Play 호출 합계는 1차 1.997ms, 재사용 1.105ms다. 메인 스레드 GC.Alloc 표본은 각각 5,200B와 2,500B다. 각 1,440개 입자, 두 번에 걸쳐 고유 인스턴스 30개였다. 앞선 단독 시험으로 풀 일부를 사용한 뒤 측정했다. 전체 프레임 시간과 GPU 비용은 포함하지 않는다. CPU 표본 배열의 정수 데이터는 467,280바이트이며 전체 상주 메모리 측정은 하지 않았다.
- 실제 보스룸·야간 전투의 변경 전후 재현 및 엔딩 전환은 각 0회다. 실전에서의 소울·업적, 소환수·자폭·날짜별 외형, 예배당 방어전 성능, 실제 아틀라스 재패킹과 전 포즈 1px 오차 측정은 미검증이다. 기존 전용 풀은 전체 인수 검사 전까지 보존한다.

## 이관 전 매핑

기존 EnemyDead 30종은 모두 enemyDead를 SoundManager로 요청했다. Eligos의 ObjectMoverSwitch는 ObjectMover.MoveToOriginal 호출로 보존했다. 아래 Dead_ 프리팹은 미사용 후보이며 원본을 삭제하지 않았다. 풀 열은 System/ObjectPool과 Start의 기존 등록 횟수다. 직렬화되지 않은 playDeathFX는 코드 기본값을 적용했다.

| 적 | 기존 프리팹 | 연출 | 풀 | 기존 구성 | 효과음 | 특수 동작 |
|---|---|---|---|---|---|---|
| Boss/Angel | Dead_Angel | on | 1/0 | EnemyDead | enemyDead | - |
| Boss/Angel_Cross_black | - | off | - | - | - | - |
| Boss/Angel_Cross_white | - | off | - | - | - | - |
| Boss/Assassin | Dead_Assassin | on | 1/0 | EnemyDead | enemyDead | - |
| Boss/Assassin_dummy | - | off | - | - | - | - |
| Boss/Eligos | Dead_Eligos | on | 1/0 | EnemyDead,ObjectMoverSwitch | enemyDead | ObjectMover 원위치 |
| Boss/Lilith | Dead_Lilith | on | 1/0 | EnemyDead | enemyDead | - |
| Boss/NightBoss | Dead_NightBoss | on | 1/0 | EnemyDead | enemyDead | - |
| Boss/NightBoss_immotal | - | off | - | - | - | - |
| Boss/Saber | Dead_Saber | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Baby | Dead_Baby | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Baby_immotal | Dead_Baby | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Beholder | Dead_Beholder | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/CentaurusKnight | Dead_CentaurusKnight | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/DeathHand_down | Dead_DeathHand | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/DeathHand_top | Dead_DeathHand | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/DemonBard | Dead_DemonBard | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/DevilFace | Dead_DevilFace | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/DragonFace | Dead_DragonFace | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/ElfArcher | Dead_ElfArcher | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Ghost | Dead_Ghost | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Golem | Dead_Golem | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/HellHound | Dead_HellHound | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Minion | Dead_Minion | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/MinionBeamDown | - | off | - | - | - | - |
| Enemy/MinionBeamUp | - | off | - | - | - | - |
| Enemy/Minion_Saber | Dead_WallCrawler | off | 1/0 | EnemyDead | enemyDead | - |
| Enemy/PigWarrior | Dead_PigWarrior | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Plent | Dead_Plent | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/SkeletonJavelin | Dead_SkeletonJavelin | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/SkeletonLancer | Dead_SkeletonLancer | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/SkeletonSoldier | Dead_SkeletonSoldier | on | 1/1 | EnemyDead | enemyDead | - |
| Enemy/Slime | Dead_Slime | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/SuccubusFace | Dead_SuccubusFace | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/SwordBat | Dead_SwordBat | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/WallCrawler | Dead_WallCrawler | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/WingSkull | Dead_WingSkull | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Wizard | Dead_Wizard | on | 1/0 | EnemyDead | enemyDead | - |
| Enemy/Zombie | Dead_Zombie | off | 0/0 | EnemyDead | enemyDead | - |
| Enemy/test | - | on | - | - | - | - |
| Enemy/test2 | - | on | - | - | - | - |
| Trap/InvisibleEnemy_LS | - | on | - | - | - | - |
| Trap/InvisibleEnemy_TH | - | on | - | - | - | - |
| WaveEnemy/1002_HellHound | Dead_HellHound | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1002_Plent | Dead_Plent | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1002_SkeletonJavelin | Dead_SkeletonJavelin | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1002_SkeletonLancer | Dead_SkeletonLancer | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1002_Slime | Dead_Slime | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1003_DemonBard | Dead_DemonBard | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1003_SwordBat | Dead_SwordBat | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_CentaurusKnight_a | Dead_CentaurusKnight | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_CentaurusKnight_b | Dead_CentaurusKnight | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_CentaurusKnight_c | Dead_CentaurusKnight | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_CentaurusKnight_d | Dead_CentaurusKnight | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_Ghost_a | Dead_Ghost | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_Ghost_b | Dead_Ghost | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_Ghost_c | Dead_Ghost | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1004_WingSkull | Dead_WingSkull | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1005_ElfArcher | Dead_ElfArcher | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1005_SuccubusFace | Dead_SuccubusFace | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1005_Wizard | Dead_Wizard | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1006_Beholder | Dead_Beholder | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1006_Golem | Dead_Golem | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/1006_PigWarrior | Dead_PigWarrior | on | 1/0 | EnemyDead | enemyDead | - |
| WaveEnemy/intro_SkeletonSoldier | Dead_SkeletonSoldier | on | 1/1 | EnemyDead | enemyDead | - |
