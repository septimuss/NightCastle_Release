# PHASE_01_Localization_Pipeline.md

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity)
- **작업 에이전트**: Antigravity (`agy`)
- **목표**: 기존 런타임을 전혀 변경하지 않은 상태에서 통합 CSV를 언어별 파일로 분리·검증하고, 폰트 키별 문자 목록(`Characters_{FontKey}.txt`)을 결정론적으로 추출하는 Unity Editor 파이프라인을 구축한다.
- **선행 조건**: `PHASE_00_Localization_Audit.md` 완료 및 `Docs/Localization/Phase0_CodeAudit.md` 확보

## 1. 절대 제약 (Guardrails)

1. 기존 런타임 스크립트(`Parser.cs`, `OptionManager.cs`, `DialogUI.cs` 등)와 기존 `Assets/Resources/StringText.csv`, `Assets/Resources/DialogText.csv`, `.unity`, `.prefab`, `.asset` 파일은 수정하지 않는다.
2. 기존 게임은 Phase 1 완료 후에도 이전과 100% 동일하게 컴파일·실행되어야 한다.
3. 모든 에디터 도구는 `Assets/Editor/Localization/` 아래에 작성한다.

## 2. 확정된 설계 정책

| 항목 | 확정 기준 |
|---|---|
| 1차 마일스톤 활성 언어 | `EN(0)`, `JP(1)`, `KR(2)`만 `Enabled=1`. `CHT(3)`, `CHS(4)`는 파일 분리·검증 대상에는 포함하되 `Enabled=0` 유지 |
| 드롭다운 언어명 | 자국어 표기(`English`, `日本語`, `한국어`, `繁體中文`, `简体中文`). 드롭다운 전용 경량 폰트 키는 `Silver_LangNames` 사용 |
| 빈 셀 처리 | 대사 `GroupID + 순번` 인덱싱 보호를 위해 빈 셀 행을 삭제하지 않음. 검증기에서 `Warning`으로 보고하며 런타임은 `EN` 폴백 예정 |
| 폰트 키 매핑 | `EN → Silver_Latin`, `JP → Silver_JP`, `KR → Silver_KR`, `CHT → Silver_CHT`, `CHS → Silver_CHS`, 드롭다운 전용 → `Silver_LangNames` |

## 3. 구현 항목

### 3.1 `Assets/Resources/Localization/LanguageConfig.csv`
UTF-8 without BOM, LF 줄바꿈으로 아래 초기 설정 파일을 생성한다.

```text
ID|Code|DisplayName|Font|Enabled
0|EN|English|Silver_Latin|1
1|JP|日本語|Silver_JP|1
2|KR|한국어|Silver_KR|1
3|CHT|繁體中文|Silver_CHT|0
4|CHS|简体中文|Silver_CHS|0
```

### 3.2 `Assets/Editor/Localization/LocalizationExporter.cs`
- **메뉴 경로**: `Tools/Localization/1. Export Per-Language CSVs`
- **입력 경로**: 현재 `Assets/Resources/StringText.csv`, `Assets/Resources/DialogText.csv` (추후 Phase 5에서 `Assets/Localization/Source/`로 쉽게 바꿀 수 있도록 경로 상수/설정으로 분리)
- **파싱 및 안전 규칙**:
  - 열 번호를 하드코딩하지 않고 헤더 코드(`EN`, `JP`, `KR`, `CHT`, `CHS`) 기준으로 열을 찾는다.
  - UTF-8 BOM을 안전하게 제거하고, CRLF/LF 혼재와 파일 끝 빈 줄을 처리한다.
  - 행의 파이프(`|`) 개수가 헤더 열 수와 불일치하거나 셀 내부에 비정상 줄바꿈이 발견되면 행 번호와 함께 에러를 로그로 출력하고 중단한다(오류 시 기존 정상 산출물을 덮어쓰지 않음).
  - 원본의 행 순서, `Index`, `Enum`, `GroupID`, `CharacterID`, `Emotion`, 리터럴 `\n`, 대사 `/`, `<color>`, `<sprite name="...">`, 서식 인자, 빈 셀 행을 원형 그대로 보존한다.
- **출력 경로**:
  - `Assets/Resources/Localization/{Code}/StringText.csv` (헤더: `Index|Enum|Text`)
  - `Assets/Resources/Localization/{Code}/DialogText.csv` (헤더: `Index|GroupID|CharacterID|Emotion|Text`)
  - UTF-8 without BOM, LF 통일. 동일 입력으로 재실행 시 `git diff`가 0줄이 되도록 결정론적으로 출력한다.

### 3.3 `Assets/Editor/Localization/LocalizationValidator.cs`
- **메뉴 경로**: `Tools/Localization/2. Validate Localization Data`
- **검증 항목**:
  - 통합 원본과 5개 언어 산출물 간 행 수, `Index`/`Enum` 집합, 메타데이터(`GroupID`, `CharacterID`, `Emotion`), 언어별 본문 1:1 일치 여부
  - 중복 `Index` 및 중복 `Enum`, `StringText.cs`의 `EStringType`에 대응하지 않는 UI 키 검출
  - 앞뒤 공백 제거 후 비어 있는 셀 목록을 `Warning`으로 집계
  - 본문에 등장하는 모든 `<sprite name="...">` 태그 이름이 프로젝트 내 `TMP_SpriteAsset`에 실제 존재하는지 검사
- **출력 파일**: `Docs/Localization/Validation_Report.md` (요약 표 + Error/Warning 상세 목록)

### 3.4 `Assets/Editor/Localization/LocalizationCharacterExtractor.cs`
- **메뉴 경로**: `Tools/Localization/3. Extract Character Sets`
- **추출 규칙**:
  - `LanguageConfig.csv`의 `Font` 키별로 해당 언어들의 `StringText` + `DialogText` 본문을 수집한다.
  - 유효한 TMP 리치 텍스트 태그(`<color=...>`, `</color>`, `<sprite ...>`, `<b>`, `<i>`, `<size=...>`, `<align=...>`, `<nobr>` 등)만 제거하고 본문의 일반 부등호(`<`, `>`)는 보존한다.
  - 리터럴 `\n` 이스케이프 제거 후 NFC 정규화를 적용하고, UTF-16 `char` 단위가 아닌 Unicode 코드 포인트(`char.ConvertToUtf32`) 단위로 처리해 서로게이트 페어가 깨지지 않게 한다.
  - 각 언어 폰트에 공통 필수 문자를 포함한다: 인쇄 가능한 ASCII(`U+0020`~`U+007E`), 기본 구두점·따옴표·말줄임표(`…`)·대시(`—`, `–`), `Docs/Localization/Phase0_CodeAudit.md`에서 식별된 하드코딩 UI 문자열, 크레딧 문자(`刹那` 등).
  - `Silver_LangNames`는 `LanguageConfig.csv`의 모든 `DisplayName`에 등장하는 고유 문자 합집합으로 별도 생성한다.
- **출력 파일**:
  - `Assets/Localization/Characters/Characters_{FontKey}.txt` (코드 포인트 오름차순 정렬, UTF-8 without BOM)
  - `Docs/Localization/Character_Sources_Report.csv` (헤더: `FontKey,Char,CodePoint,FirstLanguage,Table,KeyOrIndex`)

## 4. 완료 보고 형식 (agy 출력 기준)

작업 완료 시 아래 항목을 간결하게 보고한다.
1. 생성한 파일 경로 목록
2. 파싱·TMP 태그 제거·서로게이트 페어 처리에서 고려한 엣지 케이스
3. Unity Editor에서 실행할 검증 절차 3단계

## 5. 완료 게이트 (Human / Unity Editor 확인)

- [ ] Unity 컴파일 에러 0건 확인
- [ ] 메뉴 `1. Export → 2. Validate → 3. Extract Character Sets` 순차 실행 후 `Validation_Report.md` 구조 오류 0건 확인
- [ ] `1. Export` 재실행 시 `git diff` 0줄 확인 후 Phase 1 커밋 완료
