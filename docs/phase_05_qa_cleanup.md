# PHASE_05_QA_Cleanup.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`, `com.unity.ugui` `2.0.0`)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: 레거시 통합 CSV를 `Assets/Resources/` 밖(`Assets/Localization/Source/`)으로 이전해 빌드 불필요 리소스를 정리하고, **운영 가이드 작성·전체 회귀 QA·플레이어 빌드 및 Profiler 메모리 실측**으로 1차 마일스톤(`EN`, `KR`, `JP`)을 마감한다.
- **선행 조건**: `PHASE_04` 전 항목 PASS(`Silver.asset` 원시 GUID 참조 0건, 3개 활성 언어 + `Silver_LangNames` Missing 글리프 0건) 및 커밋 완료

## 1. 절대 제약 (Guardrails)

1. **직렬화 파일 직접 편집 금지**: `.unity`, `.prefab`, `.asset`, `.mat` 파일을 텍스트로 직접 수정하지 않는다.
2. **레거시 원본 CSV 이동 전 참조 0건 확인**: `Assets/Resources/StringText.csv`와 `Assets/Resources/DialogText.csv`를 이동하기 전에 `Assets/Scripts/` 전체에서 해당 경로를 `Resources.Load`로 읽는 코드가 **0건**임을 먼저 검증한다.
3. **`Assets/Localization/Archive/Silver.asset` 보존**: 실제 플레이어 빌드 QA와 Profiler 측정이 끝날 때까지 Archive의 `Silver.asset`은 임의로 삭제하지 않는다.
4. **`LanguageConfig.csv` 공개 상태 유지**: 1차 마일스톤은 `EN(0)`, `JP(1)`, `KR(2)`만 `Enabled=1`, `CHT(3)`, `CHS(4)`는 `Enabled=0` 상태를 유지한다.

## 2. 에이전트(`agy`) 구현 항목

### 2.1 레거시 통합 CSV 이동 및 파이프라인 경로 전환
1. `Assets/Scripts/` 전체에서 `"StringText"`, `"DialogText"`를 `Resources.Load`로 직접 읽는 잔여 코드가 없는지 전수 검색해 보고한다(분리 경로 `Localization/{Code}/...`만 존재해야 함).
2. 아래 2개 편집 원본 CSV(및 `.meta`)를 `Assets/Resources/`에서 `Assets/Localization/Source/`로 이동한다.
   - `Assets/Resources/StringText.csv` → `Assets/Localization/Source/StringText.csv`
   - `Assets/Resources/DialogText.csv` → `Assets/Localization/Source/DialogText.csv`
3. `Assets/Editor/Localization/LocalizationExporter.cs`, `LocalizationValidator.cs` 등 원본 경로를 참조하는 에디터 도구의 기본 입력 경로를 `Assets/Localization/Source/`로 전환한다.
4. 경로 전환 후 기존 분리 산출물(`Assets/Resources/Localization/{Code}/*.csv`)과 1:1 동일하며 재실행 시 `git diff`가 0줄임을 검증한다.

### 2.2 운영 가이드 작성 (`Docs/Localization/README_Localization.md`)
향후 2차 마일스톤(`CHT`, `CHS`, 유럽어 등)에서 코드 수정 없이 다국어를 확장할 수 있도록 아래 내용을 담은 간결한 운영 문서를 작성한다.
- **디렉터리 구조**: `Assets/Localization/Source/`, `Assets/Localization/Characters/`, `Assets/Resources/Localization/`, `Assets/Resources/Localization/Fonts/`, `Assets/Localization/Archive/`
- **Unity Editor 메뉴 1~7 실행 순서 및 역할 요약**
- **신규 언어 추가 절차 (예: `CHT`/`CHS` 활성화 또는 `FR` 추가)**:
  1. `Assets/Localization/Source/{StringText,DialogText}.csv`에 언어 열 추가/번역 입력
  2. `Assets/Resources/Localization/LanguageConfig.csv`에 영구 ID·코드·자국어 `DisplayName`·`FontKey` 등록(기존 0~4 ID 변경 금지)
  3. `1. Export → 2. Validate → 3. Extract Character Sets` 실행
  4. `Font Asset Creator`에서 해당 `FontKey`(및 `Silver_LangNames`)를 기존과 동일한 `TextMeshPro/Bitmap`·`Custom Size`·`Static` 설정으로 생성/갱신
  5. `7. Validate Font Glyph Coverage`로 Missing 0건 확인 후 `Enabled=1` 전환
- **Phase 0 감사에서 발견된 후속 정리 권장 항목 메모** (1차 범위 외):
  - `LevelUp.cs:13`의 미정의 키 `"TXT_LEVEL_UP_QUESTION"` 정리
  - 대사 `4311`, `5301`의 플레이스홀더 문구(`"weapon level 5 test"`, `"talk base"`) 검수
  - `LaboratoryManager.cs:259-260` 한국어 하드코딩 폴백 정리(현재는 EN 폴백으로 차단됨)

## 3. 테스트 및 정적 검증 (agy 자체 수행)

1. `Assets/Scripts/` 및 `Assets/Editor/Localization/` 전체 컴파일 에러·신규 경고 0건 검증.
2. `Assets/Resources/` 루트에 `StringText.csv`, `DialogText.csv`가 남아 있지 않고, 코드 내 구 경로 참조 0건 확인.
3. 단위/스모크 테스트 재실행으로 경로 이전 후 회귀 0건 확인.

## 4. 완료 보고 형식 (agy 출력 기준)

1. 이동·수정·신규 생성한 파일 목록 및 컴파일 결과
2. 레거시 CSV 참조 0건 확인 결과
3. 사람이 수행할 플레이어 빌드 QA 및 Profiler 비교 절차 요약

## 5. 완료 게이트 (Human / Unity Editor & Player Build QA)

### 5.1 에디터 파이프라인 최종 점검
- [ ] Unity 메뉴 `1. Export → 2. Validate → 3. Extract → 7. Validate Font Glyph Coverage` 실행 시 Error 0건, Missing 글리프 0건, 재실행 `git diff` 0줄 확인

### 5.2 Play Mode 및 플레이어 빌드(Windows x64) 회귀 체크리스트
- [ ] 설정 파일 없음(최초 실행), 기존 ID `0~2`, 비활성 ID(`3`, `4`), 잘못된 ID(`99`) 시작 동작 확인
- [ ] 타이틀 및 인게임 SystemMenu에서 `EN → KR → JP → EN` 순환 전환, 취소, 즉시 적용, 재시작 후 언어·볼륨·키 바인딩(`bindingsJson`) 유지 확인
- [ ] 시간·날짜(`WorldTimeDisplay`), 세이브 슬롯, 인벤토리, 대장간, 연구소, 여관, 지도, 팝업, 튜토리얼 동적 오버레이(`TutorialOverlayUI`/`TutorialVideoUI`), NPC 대화(타이핑·건너뛰기·입력 아이콘 `font_image`), 엔딩 및 **크레딧 `Graphics: 刹那`** 확인
- [ ] 비활성 메뉴 재오픈, 씬 전환, 동적 프리팹 생성 이후에도 언어와 폰트가 일치하는지 확인

### 5.3 Profiler 및 빌드 크기 실측 비교 (`main` vs `feat/localization-split`)
- [ ] Unity Profiler(Memory)에서 최초 진입 및 `EN → KR → JP → EN` 반복 전환 후 **구 `Silver Atlas`(8192×8192)가 메모리에 0건**이고 활성 언어 아틀라스 + `Silver_LangNames`만 상주하는지 확인
- [ ] 플레이어 빌드 크기 및 전환 체감 지연 비교 기록

### 5.4 최종 마감
- [ ] 플레이어 빌드 QA 통과 후 `Assets/Localization/Archive/Silver.asset` 유지 또는 삭제 결정(삭제해도 Git 이력에서 복구 가능)
- [ ] `feat/localization-split` 브랜치 최종 커밋 후 `main`으로 머지
