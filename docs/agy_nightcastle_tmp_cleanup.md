# AGY 작업 지시서 — Night Castle TMP 폰트 통일 및 중복 테두리 TMP 정리

## 작업 목표
저장소 내 Unity 프로젝트(씬, 프리팹, C# 스크립트)를 전수 확인한 뒤 아래 4가지 리팩토링을 수행한다.

1. `DOSGothic SDF`를 사용하는 모든 TMP 컴포넌트를 `silver` 폰트(크기 `80`)로 변경
2. `Title-TitleMenu-StartButton`처럼 복수의 TMP를 1px씩 겹쳐 테두리를 구현한 중복 오브젝트 및 관련 코드를 모두 삭제하고 **넘버링 없는 1개만 유지**
3. 2번 패턴이 적용된 `TITLE` 씬, `DifficultySelectionUI`, `SaveSlotUI` 및 저장소 내 동일 패턴 전수 정리
4. `DifficultySelectionUI`에서 `currentText` 변수 및 관련 연결(코드·인스펙터 직렬화 참조) 완전 삭제

---

## 0. 사전 조사 (수정 전 필수)
실제 파일 수정 전에 저장소에서 아래 정보를 먼저 확인하고 작업 목록을 확정한다.

- `DOSGothic SDF` TMP Font Asset(`.asset`, `.meta`)의 **GUID** 및 기본 Material `fileID` 확인
- `silver` TMP Font Asset(`.asset`, `.meta`)의 **GUID** 및 기본 Material `fileID` 확인
- 저장소 전체(`Assets/` 하위 `.unity`, `.prefab`, `.cs`, `.asset`)에서 아래 항목 전수 검색:
  - `DOSGothic SDF` GUID 및 문자열 참조
  - `Title` 씬(`Title-TitleMenu-StartButton` 포함), `DifficultySelectionUI`, `SaveSlotUI` 계층의 중복 TMP 구조
  - 그 외 씬/프리팹/스크립트에서 동일 텍스트를 1px 오프셋으로 복수 배치한 TMP 패턴
  - `DifficultySelectionUI`의 `currentText` 선언 및 모든 참조 위치

> **주의**: `DOSGothic SDF` 폰트 에셋 파일 자체는 임의로 삭제하지 말고 참조만 교체한다.

---

## 1. `DOSGothic SDF` → `silver` 폰트 일괄 변경 (크기 80)

### 1-1. 씬(`.unity`) 및 프리팹(`.prefab`) 수정
`m_fontAsset`이 `DOSGothic SDF` GUID를 가리키는 모든 `TextMeshProUGUI` / `TextMeshPro` 컴포넌트를 찾아 다음을 일괄 수정한다.

- `m_fontAsset`: `silver` TMP Font Asset의 `{fileID, guid, type}`로 교체
- `m_sharedMaterial`: 기존 값이 `DOSGothic SDF`의 Material을 가리키는 경우, 반드시 `silver` 폰트의 기본 Material(`fileID`, `guid`)로 함께 교체 *(아틀라스 불일치로 인한 글자 깨짐 방지)*
- 폰트 크기 설정:
  - `m_fontSize: 80`
  - `m_fontSizeBase: 80`
  - `m_enableAutoSizing: 1`인 컴포넌트가 있다면 `m_fontSizeMax`가 `80`보다 작아 강제 축소되지 않는지 확인하고 필요 시 조정 사항을 결과 보고에 명시

### 1-2. C# 스크립트(`.cs`) 확인
- 코드에서 `DOSGothic` 폰트를 동적 로드하거나 폰트 크기를 하드코딩해 덮어쓰는 로직이 있다면 `silver` 및 `80` 기준으로 맞춘다.

---

## 2. 1px 겹침 테두리용 복수 TMP 오브젝트 및 코드 삭제 (단일 TMP 유지)

### 2-1. 우선 확인 및 전수 대상
- `TITLE` 씬 (예: `Title-TitleMenu-StartButton` 및 동일 계층의 메뉴 버튼/텍스트 전체)
- `DifficultySelectionUI` (관련 씬, 프리팹, 스크립트)
- `SaveSlotUI` (관련 씬, 프리팹, 스크립트)
- 위 3곳 외에 저장소 전체에서 같은 방식(동일 부모 아래 1px 내외 오프셋으로 복제된 TMP)을 쓰는 UI가 있으면 함께 포함

### 2-2. 씬/프리팹 YAML 정리 규칙
- 테두리/그림자용으로 1px씩 겹쳐 둔 복수 TMP 자식 오브젝트 중 **넘버링이 붙은 중복 오브젝트**(예: `Text (1)`, `Text (2)`, `...1`, `...2` 등)를 모두 삭제한다.
- **넘버링이 없는 본체 TMP 1개만 남기고** 정상 표시(`m_IsActive: 1`) 상태를 유지한다.
- YAML 무결성 준수:
  - 삭제한 `GameObject`와 그 하위 `RectTransform`, `CanvasRenderer`, `TextMeshProUGUI` 등 모든 연관 블록 제거
  - 부모 `RectTransform`의 `m_Children` 배열에서 삭제된 자식의 `fileID` 제거 (고아 참조 방지)
  - `PrefabInstance`의 `m_Modifications`에 삭제된 오브젝트를 가리키는 오버라이드가 남아 있으면 함께 정리

### 2-3. C# 스크립트 정리 규칙
- 복수 TMP에 동일한 텍스트·색상·알파·활성 상태를 반복 적용하던 아래 코드를 모두 제거한다:
  - 복수 TMP 배열/리스트(`TMP_Text[]`, `TextMeshProUGUI[]`, `List<TMP_Text>`) 또는 개별 넘버링 필드
  - 모든 복사본 TMP를 순회하며 동기화하는 `for`/`foreach` 루프
  - 런타임에 TMP를 복제하거나 1px 오프셋으로 테두리를 생성하는 로직
- 남은 **넘버링 없는 단일 TMP 1개**만 참조·갱신하도록 코드를 단순화하고, 씬/프리팹의 인스펙터 직렬화 연결도 단일 TMP 1개로 정확히 매핑한다.

---

## 3. `DifficultySelectionUI`의 `currentText` 변수 및 연결 삭제

- `DifficultySelectionUI.cs`에서 `currentText` 필드/프로퍼티 선언을 삭제한다.
- `currentText`를 참조·대입·초기화·null 체크하는 모든 로직을 제거한다. (외부 스크립트 참조가 있다면 함께 정리)
- `DifficultySelectionUI` 컴포넌트가 부착된 모든 `.unity` / `.prefab` 파일의 YAML에서 `currentText:` 직렬화 항목을 제거하여 불필요한 직렬화 데이터나 Missing Reference가 남지 않게 한다.

---

## 4. 완료 후 검증 및 보고
수정 완료 후 아래 항목을 검증하고 결과를 간결하게 보고한다.

1. **참조 잔존 확인**: 저장소 전체에서 `DOSGothic SDF` GUID를 사용하는 TMP가 `0건`인지 확인
2. **중복 TMP 잔존 확인**: `TITLE` 씬, `DifficultySelectionUI`, `SaveSlotUI` 및 기타 UI에 1px 겹침용 넘버링 TMP 및 동기화 코드가 남지 않았는지 확인
3. **`currentText` 제거 확인**: `DifficultySelectionUI` 코드 및 씬/프리팹 YAML에서 `currentText` 참조 `0건` 확인
4. **YAML & 컴파일 무결성**: 깨진 `fileID`, 고아 `m_Children`, Missing Script/Reference, C# 컴파일 오류가 없는지 확인
5. **변경 요약 보고**: 수정된 파일 목록, 폰트 변경 건수, 삭제된 중복 TMP 오브젝트 목록, 추가 발견·정리한 위치(있다면)를 표로 정리
