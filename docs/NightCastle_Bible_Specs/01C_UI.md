# Night Castle · 01C 바이블 메뉴 A안과 연구소 상세 정보

기준은 [a69e89b](https://github.com/septimuss/NightCastle_Release/tree/a69e89b9af9ba37f06b6cd476a7fce5fe38b4fbc)이다. 기존 01C의 우측 스탯 영역 두 줄 추가 지시를 폐기한다. 01A·B의 데이터와 발동 규칙을 유지한다. 이번 범위는 메뉴와 연구소 표시다. 02의 전투 능력 구현은 포함하지 않는다.

## 적용과 확인 순서

1. ZIP의 Assets와 docs를 같은 기준의 프로젝트 루트에 병합한다. 기존 .meta는 보존한다. 이후 수정한 브랜치에서는 동일 파일 변경을 먼저 대조하고 로컬 수정을 보존한다. 새 스크립트의 .meta는 Unity가 생성한 뒤 함께 관리한다.
2. Unity에서 컴파일 후 Tools → Bible → Validate Bible Ability Data를 실행한다. 실제 BibleAbility.csv는 헤더만 둔다. 메뉴 오른쪽 설명과 기본 능력치가 이전과 같은지 확인한다.
3. 테스트 저장본으로 Play Mode에 진입하고 바이블 메뉴 또는 LAB 강화 목록을 연다. Tools → Bible → UI Preview → Show sample effects를 선택한다. 소지한 기존 6종에 대해 실제 보유 레벨로 표시한다. 미리보기는 표시용 사전만 바꾸며, 전투·인벤토리·CSV·소울을 바꾸지 않는다. LAB에서 실제 강화 버튼을 확정하면 기존과 같이 소울이 소비된다.
4. Tools → Bible → UI Preview → Restore actual effects로 복귀한다. Play Mode 재시작 시에도 초기화된다. 정식 데이터가 비어 있으면 예전 장착 안내가 표시되고 신규 상세 문구는 사라진다.
5. 01D 항목을 실행하고 화면이 잘리는 언어와 실제 프리팹 조정값을 기록한다. 이번 패키지는 C#과 문자열, 지시서만 제공하며 씬과 프리팹 파일은 변경하지 않는다.

## 공통 표시 규격

| 대상 | 적용 방식 |
|---|---|
| Menu와 LAB의 TMP | Font Size 57, Auto Size 끔. 크기 태그와 Transform 축소로 우회하지 않음 |
| Image | Pixels Per Unit Multiplier 0.1666667. 원본 Sprite Import의 Pixels Per Unit은 유지 |
| 상태 | 잠김은 회색, Lv.5 적용은 연녹색, Lv.10 적용은 금색, 상위 대체는 청회색. 텍스트로도 병기 |
| 언어 | KR, EN, JP, CHS, CHT. 새 키 17개를 원본과 런타임 표에 추가. EStringType 기존 순서 유지 |

런타임에서 UI가 열리고 목록이 생성될 때 규격을 적용한다. 프로젝트 전체 프리팹을 일괄 수정하지 않는다. LAB에서 사용하는 공용 팝업 인스턴스도 이 값을 유지하므로 다른 화면에서 다시 사용할 때 확인한다. 레이아웃이 좁으면 표시 영역과 번역 길이를 먼저 조정한다.

## 메뉴 A안

| 상태 | 중앙 하단 BibleEquipPanel.helpText |
|---|---|
| 소지 목록의 바이블에 포커스 | Lv.5, Lv.10 순서로 각 한 줄 |
| 장착 방향 선택 또는 튜토리얼 진행 | 기존 TXT_MENU_BIBLE_HELP |
| 장착 완료·해제·취소 | 포커스가 돌아온 바이블의 강화 효과 |
| 효과 미등록 또는 선택 없음 | 기본 안내. 이전 선택의 효과를 지움 |

기존 MenuDetailPanel.nameText, descText, statBlockRoot, statLinesText에는 효과를 추가하지 않는다. MenuUnifiedContentPanel의 포커스와 장착 대기 상태를 BibleEquipPanel.Preview에 전달한다. 단축키와 방향 버튼 콜백은 그대로 유지한다.

**레이아웃** 기존 helpText 참조를 유지한다. 하단을 고정하고 두 줄에 필요한 높이만 위쪽으로 확보한다. 기존 방향 배열 순서는 상·우·하·좌다. 부족한 높이만큼 아래 버튼을 위로, 좌우는 그 절반만큼 위로 이동한다. 안내 한 줄로 전환하면 원상 복구한다. 실제 프리팹에서 움직임이나 글자 겹침이 보이면 helpText 자체를 두 줄 높이로 미리 확보하고 네 버튼을 고정 배치한다. 이때 스크립트의 추가 이동량은 0이다. 양쪽 여백은 테두리 안쪽까지 넓혀 줄바꿈을 피한다.

## LAB 상세 정보

LAB은 강화 목록에 붙는 읽기 전용 상세 영역이다. 별도의 진입 버튼을 추가하지 않는다. 첫 항목 선택과 ISelectHandler, 포인터 진입은 미리보기만 실행한다. 기존 클릭 또는 결정 입력만 확인창을 연다. 팝업 중에는 대상이 바뀌지 않는다.

| 표시 행 | 치유의 기도 Lv.10 예시 |
|---|---|
| 이름 · 현재 레벨 · 다음 강화 비용 | 치유의 기도  Lv.10  MAX |
| 5단계 | Lv.5 [대체됨] HP 10% 즉시 회복 |
| 10단계 | Lv.10 [적용] HP 15% 즉시 회복 |

자동 배치는 목록 ScrollRect 또는 bibleContainer의 하단을 비우고 같은 부모 아래에 BibleAbilityDetail을 생성한다. 최대 레벨도 포커스만으로 열람 가능하다. 4→5, 9→10의 기존 확인창에만 해금 예정 효과를 한 줄 추가한다. 강화 성공 직후 비용·레벨·상태를 다시 계산한다. 취소·소울 부족·레벨 제한 시 현재 표시를 유지한다.

**고정 배치가 필요한 경우** 목록이 LayoutGroup으로 제어되거나 공간이 부족하면 자동 배치가 중지되고 경고가 나온다. Unity에서 다음과 같이 연결한다.

1. enhanceUI 내부에서 스크롤 콘텐츠 바깥에 고정 영역을 만든다. 리스트와 같은 폭으로 아래에 배치하고 목록의 Viewport가 가려지지 않게 높이를 줄인다.
2. LocalizedFont 설정을 가진 기존 TMP와 같은 폰트 및 소재를 쓰는 TextMeshProUGUI를 배치한다. 57 고정, Rich Text 켬, Auto Size·Raycast Target 끔. 최소 세 줄과 상하 여백을 확보한다. 긴 번역에서는 preferredHeight를 확인한다.
3. 해당 TMP를 LaboratoryManager → Ability Detail Text에 연결한다. 이 필드를 사용하면 자동 생성과 자동 높이 변경을 건너뛴다. 비어 있는 표에서는 전용 텍스트가 빈 문자열이 된다. 배경은 선택적으로 구성한다.

## 데이터 연결

BibleAbilityResolver.GetMilestones(id, level) → DescriptionKey → MenuDetailPanel.GetLocalized → BibleAbilityTextFormatter.ValueText → 상태별 색상 및 문구 순으로 조합한다. 동일 키는 상위 단계가 대체하고 서로 다른 키는 두 줄 모두 활성화된다. 형식 오류나 설명 누락은 해당 줄만 숨긴다. 02에서 실제 행을 넣을 때 BIBLE_25_L5부터 BIBLE_30_L10까지 이미 등록된 키를 사용한다. 이후 신규 바이블의 설명 키와 번역은 각 구현 단계에서 추가한다.
