# AGY 작업 지시서 — Night Castle 메뉴 무기 상세·교체 변동 정보에서 방어력(DEF) 표시 삭제

- **대상 프로젝트**: `septimuss/NightCastle_Release` (Unity `6000.3.2f1`)
- **작업 에이전트**: Antigravity (`agy`)
- **배경**: 무기 정책 변경으로 무기의 방어력 증가 스펙이 완전히 삭제됨에 따라, 메뉴 UI의 무기 상세 정보(`MenuDetailPanel`)와 하단 무기 장착/교체 변동 요약(`WeaponLoadoutStrip`)에서 방어력(`DEF`) 표기를 제거하고 공격력(`ATK`)만 표시한다.

## 1. 수정 대상 파일 (총 2개, 순수 C#)

| 파일 경로 | 수정 위치 | 변경 요약 |
| :--- | :--- | :--- |
| `Assets/Scripts/UI/Menu/MenuDetailPanel.cs` | `RenderWeaponStats()` (L155~L249), `FormatSignedDelta()` (L385~L399) | 무기 상세 스탯에서 `wDef`, `curWDef`, `wDeltaDef`, `curTotalDef`, `newTotalDef`, `totalDeltaDef`, `lblDef` 및 방어력 출력 2곳 제거 |
| `Assets/Scripts/UI/Menu/WeaponLoadoutStrip.cs` | `Refresh()` (L136~L161) | 하단 무기 교체 스탯 변동 요약(`statSummaryText`)에서 방어력(`lblDef`, `curDef`, `defColor`, `newDef`) 출력 제거 |

## 2. 절대 제약 (Guardrails)

1. **바이블 방어력 표기 보호**: `MenuDetailPanel.RenderBibleStats()` (L251~L335)의 `LABEL_DEF` 및 `magic.defRatio` 출력은 바이블 스킬 버프/디버프 표기이므로 **절대 수정하지 않는다.**
2. **캐릭터 상태창 방어력 보호**: `MenuUIController.cs` (L99~L100, L478, L506)의 캐릭터 기본 방어력(`defText`, `defValueText`, `db.playerStats.def`)은 **절대 수정하지 않는다.**
3. **데이터/프리팹 무변경**: `DataBase.PreviewWeaponEquipStats()` 반환 튜플 시그니처(`newDef`, `deltaDef`), `Weapon.defValue`, CSV, `Menu.prefab`, `SmithManager.cs` 등 메뉴 외 파일은 이번 작업에서 건드리지 않는다. (호출부에서 `newAtk`/`deltaAtk`만 사용)
4. **로컬라이제이션 키 유지**: `LABEL_DEF` 키는 바이블·캐릭터 상태창에서 계속 사용하므로 String Table에서 삭제하지 않는다.

## 3. 상세 수정 지시

### 3.1 `Assets/Scripts/UI/Menu/MenuDetailPanel.cs`

`RenderWeaponStats(Item weapon, bool previewAsMain)`에서 방어력 관련 변수 조회·계산·문자열 조합을 모두 제거한다.

1. **제거할 변수 및 계산**:
   - `wDef`, `curWDef`, `wDeltaDef`
   - `curTotalDef`, `newTotalDef`, `totalDeltaDef`
   - `string lblDef = GetLocalized("LABEL_DEF", "DEF");`
2. **출력 포맷 변경** (기존 3줄 구조 유지, 각 줄의 방어력 항목만 삭제):
   - **변경 전**:
     ```text
     레벨: 7
     공격력: 109% (+29%)   방어력: 0 (0)
     공격력 122 → 167   방어력 125 → 125
     ```
   - **변경 후**:
     ```text
     레벨: 7
     공격력: 109% (+29%)
     공격력 122 → 167
     ```
3. **수정 코드 기준 (`RenderWeaponStats` 내부 문자열 조합부)**:
   ```csharp
   sb.Append('\n')
     .Append(lblAtk).Append(": ").Append(wAtk).Append("% ")
     .Append(FormatSignedPercentDelta(wDeltaAtk));

   sb.Append('\n')
     .Append(lblAtk).Append(' ').Append(curTotalAtk).Append(" → ")
     .Append("<color=").Append(GetDeltaColor(totalDeltaAtk)).Append('>').Append(newTotalAtk).Append("</color>");
   ```
4. **미사용 헬퍼 정리**:
   - `FormatSignedDelta(int delta)` (L385~L399)가 파일 내 다른 곳에서 참조되지 않는지 확인한 뒤, 미사용이면 제거해 컴파일 경고를 방지한다.

### 3.2 `Assets/Scripts/UI/Menu/WeaponLoadoutStrip.cs`

`Refresh(Item previewMainWeapon)`의 `statSummaryText` 출력부(L136~L161)에서 방어력 항목을 제거하고 공격력 변동만 표시한다.

1. **제거할 변수**: `lblDef`, `curDef`, `defColor`
2. **수정 코드 기준**:
   ```csharp
   if (statSummaryText != null && db != null)
   {
       string lblAtk = MenuDetailPanel.GetLocalized("LABEL_ATK", "ATK");

       if (previewMainWeapon != null && previewMainWeapon.itemId != 0)
       {
           var preview = db.PreviewWeaponEquipStats(previewMainWeapon);
           int curAtk = preview.newAtk - preview.deltaAtk;
           string atkColor = preview.deltaAtk > 0 ? ColorUp : (preview.deltaAtk < 0 ? ColorDown : ColorNeutral);

           statSummaryText.text =
               $"{lblAtk}  {curAtk} → <color={atkColor}>{preview.newAtk}</color>";
       }
       else
       {
           int curAtk = db.playerStats.atk;
           statSummaryText.text =
               $"{lblAtk}  {curAtk} → <color={ColorNeutral}>{curAtk}</color>";
       }
   }
   ```
3. **출력 포맷 확인**:
   - **변경 전**: `공격력  122 → 167     방어력  125 → 125`
   - **변경 후**: `공격력  122 → 167` (기존 `statSummaryText`가 중앙 정렬이므로 별도 프리팹 수정 없이 중앙에 깔끔하게 배치됨)

## 4. 검증 체크리스트

작업 완료 후 Unity 컴파일 및 Play Mode에서 아래 항목을 확인한다.

- [ ] 컴파일 에러 및 미사용 변수/메서드 경고 0건
- [ ] **장비 탭 — 무기 목록 호버**: 우측 `StatBlock`에 `레벨`, `공격력: XX% (+YY%)`, `공격력 A → B`만 표시되고 방어력 문구 없음
- [ ] **장비 탭 — 하단 주무기/보조무기 슬롯 선택 모드**: 하단 `StatSummaryText`에 `공격력 A → B`만 표시되고 방어력 문구 없음
- [ ] **장비 탭 — 보조무기(Sub) 미리보기**: `previewAsMain: false` 시 변동 `0` 및 현재 공격력 유지 정상 표시
- [ ] **바이블 탭**: `enhance` 등 방어력 변동이 있는 바이블 스킬의 `방어력` 표기는 기존대로 유지
- [ ] **캐릭터 상태창(StatsBox)**: 플레이어 기본 `방어력` 수치 기존대로 유지
- [ ] **다국어 전환(KR / EN / JP)**: `LABEL_ATK` 표기 정상 동작 및 줄바꿈 깨짐 없음
