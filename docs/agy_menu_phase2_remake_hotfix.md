# AGY 핫픽스 지시서 — Menu.prefab GridLayoutGroup Missing Script 및 슬롯 배치 수정

## 1. `GridContainer`의 `GridLayoutGroup` Missing Script 복구
1. 기존 커밋(`git show ee44365:Assets/Resources/Prefabs/UI/Menu.prefab`의 `InventoryBox`) 또는 프로젝트 내 정상 동작하는 프리팹에서 Unity `GridLayoutGroup`의 정확한 `m_Script: {fileID, guid, type}` 블록을 확인한다.
2. `Assets/Resources/Prefabs/UI/Menu.prefab`의 `UnifiedContentPanel/GridContainer`에 있는 Missing Script(`MonoBehaviour`)의 `m_Script`를 위에서 확인한 `GridLayoutGroup`의 정확한 `{fileID, guid, type}`으로 교체하고, `GridLayoutGroup` 직렬화 필드(`m_Padding`, `m_CellSize`, `m_Spacing`, `m_StartCorner`, `m_StartAxis`, `m_ChildAlignment`, `m_Constraint`, `m_ConstraintCount`)가 Unity 6000.3.2f1 포맷과 일치하는지 검증한다.
3. `UnifiedContentPanel`(`MenuUnifiedContentPanel`)의 직렬화 필드 `gridLayout`이 해당 `GridLayoutGroup` 컴포넌트의 `fileID`를 정확히 가리키는지 확인한다.
4. `Menu.prefab` 전체의 모든 `MonoBehaviour.m_Script`를 전수 검사하여 프로젝트 내 `.meta` 또는 Unity 패키지(`com.unity.ugui`, `com.unity.textmeshpro`, `com.unity.inputsystem`)에 존재하지 않는 GUID가 **0건**임을 확인한다.

## 2. `GridContainer` 여백 및 탭별 높이 보정
1. `GridContainer`의 `RectTransform`을 `UnifiedContentPanel` 금색 테두리 안쪽으로 들어오도록 좌/우/상 여백을 확보한다 (`Left: 24, Right: 24, Top: 24` 또는 `GridLayoutGroup.m_Padding` 상하좌우 `24`, `m_ChildAlignment: MiddleCenter(4)` 또는 `UpperCenter(1)`).
2. `MenuUnifiedContentPanel.OpenTab(int tabIndex)`에서 탭별로 `GridContainer`의 높이와 `GridLayoutGroup` 설정을 명시적으로 맞춘다:
   - **무기 탭 (1행×5열)**: 상단 영역(`height ≈ 320~340`), `constraint = FixedColumnCount`, `constraintCount = 5`, `cellSize`/`spacing`이 중앙 박스 폭(`~952px`) 안에 5칸이 여유 있게 중앙 정렬되도록 설정.
   - **바이블 탭 (2행×5열, 최대 10개)**: 상단 영역(`height ≈ 340~360`), `constraint = FixedColumnCount`, `constraintCount = 5`, 2행×5열이 `BibleEquipPanel`과 겹치지 않고 상단 박스 안에 정확히 들어가도록 `cellSize`/`spacing` 조정.
   - **성석 탭 (3행×4열, 12개)**: 하단 패널이 숨겨지므로 `GridContainer` 높이를 중앙 패널 전체(`height ≈ 880~900`)로 확장하고 `constraintCount = 4`, 3행×4열이 중앙에 균형 있게 배치되도록 설정.

## 3. 우측 `StatBlock` 텍스트 내부 여백 보정
- `Menu.prefab`의 `TextBox/StatBlock` 내부 `StatLinesText`의 `RectTransform`에 상/하/좌/우 `20px` 안쪽 여백을 적용해 텍스트가 금색 테두리에 붙지 않도록 수정한다.

## 4. 검증 및 로그 업데이트
- `dotnet build Assembly-CSharp.csproj --no-restore` 오류 0건 확인.
- `Menu.prefab` 전수 스크립트 GUID 검증 결과를 `docs/logs/menu_phase2_remake_log.md` 하단에 `## 6. Phase 2.1 핫픽스 결과`로 추가 기록한다.