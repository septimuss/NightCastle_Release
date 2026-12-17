# PHASE_00_Localization_Audit.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: 런타임 코드·에셋·씬을 일절 수정하지 않고, 현재 다국어 구조와 `Silver.asset` 폰트/머티리얼 참조 현황을 전수 조사해 Phase 1~5의 기준선을 확보한다.
- **선행 조건**: 로컬 작업 브랜치(`feat/localization-split`) 분기 및 `git lfs pull` 완료

## 1. 절대 제약 (Guardrails)

1. 기존 런타임 C# 스크립트(`Parser.cs`, `OptionManager.cs`, `DialogUI.cs` 등), CSV, `.unity`, `.prefab`, `.asset`, `.mat` 파일은 단 하나도 수정하지 않는다.
2. 신규 생성 허용 파일은 아래 2개로 한정한다.
   - `Docs/Localization/Phase0_CodeAudit.md`
   - `Assets/Editor/Localization/LocalizationReferenceScanner.cs`
3. 추측으로 경로·심볼·줄 번호를 작성하지 않고, 반드시 실제 저장소 파일을 읽어 근거(파일 경로 및 라인 번호)를 명시한다.

## 2. 작업 1: 코드베이스 정적 감사 (`Docs/Localization/Phase0_CodeAudit.md`)

저장소 전체를 분석해 아래 4개 섹션을 포함한 Markdown 보고서를 작성한다.

### 2.1 기준 스냅샷
- `git rev-parse HEAD` 커밋 해시
- `ProjectSettings/ProjectVersion.txt`의 Unity 버전
- `Packages/manifest.json`의 `com.unity.ugui` 및 TextMeshPro 관련 패키지 버전

### 2.2 핵심 클래스 참조 지도
- `Parser.Instance`, `Parser.strings`, `Parser.dialogs`, `FindStringByEnum`, `EStringType`의 모든 외부 호출처(파일 경로 + 라인 번호)
- `DailogData.dialogTextEN`의 모든 읽기/쓰기 참조처 및 직렬화 여부
- `OptionManager`의 언어 변경·확인·취소·즉시 적용·포커스 복구 호출 흐름
- `DialogUI`의 `GroupID + 순번` 조회 로직과 `char` 단위 타이핑/건너뛰기 처리 구조

### 2.3 하드코딩 UI 문자열 스캔
- `Assets/Scripts/` 내에서 `StringText.csv`·`DialogText.csv`를 거치지 않고 `TMP_Text` 또는 `Text`에 직접 대입되는 고정 문자열, 날짜/시간 포맷, 입력 키 이름, 크레딧 문자열(`Graphics: 刹那` 등) 목록

### 2.4 빈 셀 15행 호출부 대조
아래 15개 항목이 실제 코드·씬·프리팹에서 호출되는지 여부를 표로 정리한다.
- **UI**: `TXT_TUTO_BIBLE` (`2020`), `TXT_LAB_MAX_LEVEL` (`2053`), `TXT_INN_QUESTION_ALERT` (`2054`)
- **Dialog**: `4011`, `4301`, `4302`, `4303`, `4311`, `5011`, `5301`, `5311`, `5312`, `5351`, `5352`, `5353`

## 3. 작업 2: 읽기 전용 참조 스캐너 (`Assets/Editor/Localization/LocalizationReferenceScanner.cs`)

Unity Editor에서 실행할 읽기 전용 전수 조사 도구를 작성한다.

- **메뉴 경로**: `Tools/Localization/Phase 0 - Scan Silver Font References`
- **조사 대상**:
  - `Silver.asset` (GUID `468fb1cb60ac98247808a58cf5b1ee0d`, `AssetDatabase.GUIDToAssetPath`로 경로 확인)
  - `Silver.asset`의 아틀라스 텍스처(`_MainTex`)를 참조하거나 이름에 `Silver`가 포함된 모든 `.mat` Material Preset
  - `Assets/TextMesh Pro/Resources/TMP Settings.asset`의 기본 폰트 및 전역 폴백 목록
- **스캔 동작**:
  - `Assets/` 아래 모든 `.prefab`과 `.unity` 씬(비활성 오브젝트 및 중첩 프리팹 포함)을 읽기 전용으로 순회하며 `TMP_Text`(`TextMeshProUGUI`, `TextMeshPro`)의 `font`와 `fontSharedMaterial`을 기록한다.
  - 어떤 씬이나 프리팹도 수정·저장하지 않으며, 씬 순회 후 원래 열려 있던 씬 구성을 복구한다.
- **출력 파일**:
  1. `Docs/Localization/Silver_References.csv`
     - 헤더: `AssetType,AssetPath,HierarchyPath,ComponentType,FontName,MaterialName,IsDefaultMaterial,IsInactive`
  2. `Docs/Localization/Silver_Materials_Summary.md`
     - 발견된 고유 Silver 머티리얼 목록, 사용 횟수, Shader 이름, Phase 3에서 사용할 `{StyleKey}` 접미사 제안(기본 머티리얼은 `""`, 커스텀 프리셋은 `"Outline"`, `"Shadow"` 등)

## 4. 완료 보고 형식 (agy 출력 기준)

작업 완료 시 아래 항목을 간결하게 보고한다.
1. 생성한 파일 경로 2건 및 컴파일 의존성 여부
2. `Phase0_CodeAudit.md`에서 발견된 핵심 특이사항(직접 필드 접근, 하드코딩 문자열 수, 빈 셀 15행 중 활성/미사용 건수)
3. Unity Editor에서 실행할 검증 절차 3단계

## 5. 완료 게이트 (Human / Unity Editor 확인)

- [ ] `git lfs pull` 후 `Silver.asset` Inspector 설정(Source Font File, Sampling Point Size, Padding, Render Mode, Atlas Resolution, Face Info, Shader) 기록 완료
- [ ] 기준 화면(타이틀, 옵션, 인벤토리, NPC 대화+아이콘, 크레딧 `刹那`) 스크린샷 저장 완료
- [ ] `Tools/Localization/Phase 0 - Scan Silver Font References` 실행 후 `Silver_Materials_Summary.md`의 `{StyleKey}` 목록 확정
