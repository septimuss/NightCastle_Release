# Phase 3/4: Silver Font Migration Dry-Run Report

## 1. 요약 (Summary)

| 항목 | 결과 |
|---|---|
| **대상 폰트 (`Silver.asset`)** | `Assets/TextMesh Pro/Resources/Fonts & Materials/Silver.asset` (GUID `468fb1cb60ac98247808a58cf5b1ee0d`) |
| **스캔 범위** | Prefab `391`개, Scene `42`개, 전체 `TMP_Text` `289`개 |
| **Silver 대상 `TMP_Text` 총계** | **`232`건** (Prefab `151`건 / Scene `81`건: Native `59`건 + PrefabInstance `22`건) |
| **`useLanguageNamesFont = true` 자동 판정** | **`7`건** |
| **제외된 비-Silver `TMP_Text` 총계** | **`57`건** |
| **부착 예정 / 갱신 예정 / 이미 설정 / Prefab 위임** | `232` / `0` / `0` / `0` |

## 2. 파일럿 폰트 에셋 배치 점검 (`Assets/Resources/Localization/Fonts/`)

| FontKey | `Assets/Resources/Localization/Fonts/` | `Assets/Localization/Fonts/` | 상태 |
|---|---|---|---|
| `Silver_Latin` | Yes | No | OK (Resources 로드 가능) |
| `Silver_KR` | Yes | No | OK (Resources 로드 가능) |
| `Silver_LangNames` | Yes | No | OK (Resources 로드 가능) |

## 3. `useLanguageNamesFont = true` 자동 판정 목록 (7건)

| # | AssetType | AssetPath | HierarchyPath | Ownership | 판정 근거 | 예정 동작 |
|---:|---|---|---|---|---|---|
| 1 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/LanguageDropdown/ValueText` | `Native` | `OptionManager.languageDropdown.captionText` | `WouldAdd` |
| 2 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `Native` | `OptionManager.languageDropdown.itemText` | `WouldAdd` |
| 3 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/LanguageDropdown/ValueText` | `Native` | `OptionManager.languageDropdown.captionText` | `WouldAdd` |
| 4 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `Native` | `OptionManager.languageDropdown.itemText` | `WouldAdd` |
| 5 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/LanguageDropdown/ValueText` | `PrefabInstance` | `OptionManager.languageDropdown.captionText` | `WouldAdd` |
| 6 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `PrefabInstance` | `OptionManager.languageDropdown.itemText` | `WouldAdd` |
| 7 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/currentLan` | `Native` | `OptionManager.currentLan` | `WouldAdd` |

## 4. 제외된 비-Silver 폰트 분포 (마이그레이션 미적용)

| Font Name | `TMP_Text` Count |
|---|---:|
| `DOSGothic SDF` | 57 |

## 5. 파일럿 대상 에셋 요약 (`5. Apply Silver Font Migration (Pilot Only)`)

| 에셋 경로 | Silver `TMP_Text` 수 | Native 부착/갱신 | PrefabInstance (상속/위임) | `useLanguageNamesFont` |
|---|---:|---:|---:|---:|
| `Assets/Resources/Prefabs/UI/Option.prefab` | 12 | 12 | 0 | 2 |
| `Assets/Resources/Prefabs/UI/Menu.prefab` | 82 | 82 | 0 | 2 |
| `Assets/Resources/Prefabs/UI/DialogUI.prefab` | 4 | 4 | 0 | 0 |
| `Assets/Scenes/Title.unity` | 55 | 33 | 22 | 3 |

## 6. 전체 Silver `TMP_Text` 마이그레이션 예정 상세 (232건)

| # | AssetType | AssetPath | HierarchyPath | Component | Ownership | LangNames | Inactive | Planned Action |
|---:|---|---|---|---|---|---|---|---|
| 1 | `Prefab` | `Assets/Resources/Prefabs/UI/BibleEnhanceButton.prefab` | `BibleEnhanceButton/Name` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 2 | `Prefab` | `Assets/Resources/Prefabs/UI/BibleEnhanceButton.prefab` | `BibleEnhanceButton/Level` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 3 | `Prefab` | `Assets/Resources/Prefabs/UI/BibleEnhanceButton.prefab` | `BibleEnhanceButton/Cost` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 4 | `Prefab` | `Assets/Resources/Prefabs/UI/Blocked.prefab` | `Blocked` | `TextMeshPro` | Native | false | false | `WouldAdd` |
| 5 | `Prefab` | `Assets/Resources/Prefabs/UI/DamageNumber.prefab` | `DamageNumber` | `TextMeshPro` | Native | false | false | `WouldAdd` |
| 6 | `Prefab` | `Assets/Resources/Prefabs/UI/DialogUI.prefab` | `DialogUI/EnochBox/EnochName/EnochNameText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 7 | `Prefab` | `Assets/Resources/Prefabs/UI/DialogUI.prefab` | `DialogUI/EnochBox/EnochDialogText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 8 | `Prefab` | `Assets/Resources/Prefabs/UI/DialogUI.prefab` | `DialogUI/OthersBox/OthersName/OthersNameText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 9 | `Prefab` | `Assets/Resources/Prefabs/UI/DialogUI.prefab` | `DialogUI/OthersBox/OthersDialogText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 10 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/Easy/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 11 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/Normal/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 12 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/Hard/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 13 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/Cancel/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 14 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/CurrentDifficulty` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 15 | `Prefab` | `Assets/Resources/Prefabs/UI/DifficultySelectionUI.prefab` | `DifficultySelectionUI/Panel/SaveNotice` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 16 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/BossHpBar/Name` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 17 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/ClockBar/TimeDisplay/Times` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 18 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/ClockBar/TimeDisplay/Days` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 19 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/ItemGetDisplay/ItemName` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 20 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/ItemGetDisplay/ItemDescription` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 21 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/TutorialText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 22 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/DayDisplay/DayText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 23 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/TutorialOverlayUI/OverlayRoot/MessageBox/MessageText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 24 | `Prefab` | `Assets/Resources/Prefabs/UI/InGameUI.prefab` | `InGameUI/TutorialVideoUI/RootPanel/ConfirmPromptText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 25 | `Prefab` | `Assets/Resources/Prefabs/UI/Inn.prefab` | `Inn/BackGround/TopBar/TopText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 26 | `Prefab` | `Assets/Resources/Prefabs/UI/Inn.prefab` | `Inn/MenuBox/Grid/Rest/RestText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 27 | `Prefab` | `Assets/Resources/Prefabs/UI/Inn.prefab` | `Inn/MenuBox/Grid/Stay/StayText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 28 | `Prefab` | `Assets/Resources/Prefabs/UI/Inn.prefab` | `Inn/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 29 | `Prefab` | `Assets/Resources/Prefabs/UI/Loading.prefab` | `Loading/LoadingText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 30 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/Chapel/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 31 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/EmptyChapel/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 32 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/BossRoom/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 33 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/Device/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 34 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/HealingRoom/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 35 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/DeviceDoor/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 36 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/Breakable/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 37 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/SunGate/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 38 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/CellIcon/MoonGate/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 39 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/Navigate/Icon` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 40 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/Navigate/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 41 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/ZoomIn/Icon` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 42 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/ZoomIn/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 43 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/CloseMap/Icon` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 44 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/MapControl/CloseMap/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 45 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/ChapelControl/Navigate/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 46 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/ChapelControl/CloseMenu/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 47 | `Prefab` | `Assets/Resources/Prefabs/UI/MapUI.prefab` | `MapUI/MapUIPanel/TopBar/TitleText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 48 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/TopBar/TitleText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 49 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/EquipBox/Sword/WeaponBox/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 50 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/EquipBox/Twohands/WeaponBox/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 51 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/EquipBox/Dagger/WeaponBox/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 52 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/EquipBox/Bow/WeaponBox/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 53 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/EquipBox/Spear/WeaponBox/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 54 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/Bible/BibleEqupBox/help` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 55 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/GameConfig/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 56 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/KeyboardSetting/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 57 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/GamepadSetting/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 58 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Return Title/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 59 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/Title` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 60 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/AttackButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 61 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/AttackButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 62 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/JumpButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 63 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/JumpButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 64 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/BibleButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 65 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/BibleButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 66 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/MenuButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 67 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/MenuButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 68 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/DashButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 69 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/DashButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 70 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/MapButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 71 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/MapButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 72 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 73 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/KeyList/Reset/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 74 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Keyboard/WaitingOverray/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 75 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/Title` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 76 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/AttackButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 77 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/AttackButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 78 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/JumpButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 79 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/JumpButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 80 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/BibleButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 81 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/BibleButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 82 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/MenuButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 83 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/MenuButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 84 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/DashButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 85 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/DashButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 86 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/MapButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 87 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/MapButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 88 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 89 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/KeyList/Reset/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 90 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Gamepad/WaitingOverray/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 91 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/Title` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 92 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/ResolutionDropdown/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 93 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/ResolutionDropdown/ValueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 94 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/ResolutionDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 95 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/FullscreenDropdown/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 96 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/FullscreenDropdown/ValueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 97 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/FullscreenDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 98 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/LanguageDropdown/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 99 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/LanguageDropdown/ValueText` | `TextMeshProUGUI` | Native | **true** | true | `WouldAdd` |
| 100 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | **true** | true | `WouldAdd` |
| 101 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/BgmSlider/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 102 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/SfxSlider/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 103 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/System/OptionCanvas/Config/ConfigBox/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 104 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/Name/NameText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 105 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/Level/LevelText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 106 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/Level/valueLevel` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 107 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/Soul/SoulText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 108 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/Soul/Slider/valueSoul` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 109 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/HP/HPText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 110 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/HPvalue/HPvalueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 111 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/SP/SPText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 112 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/SPvalue/SPvalueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 113 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/ATK/ATKText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 114 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/ATKvalue/ATKvalueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 115 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/DEF/DEFText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 116 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/StatsBox/Info/Labels/DEFvalue/DEFvalueText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 117 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Name` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 118 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Description` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 119 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Description/BibleCost` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 120 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Description/BibleLevel` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 121 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Description/WeaponStats` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 122 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/Description/WeaponLevel` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 123 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/MenuKeyIcon` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 124 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/UI/Main/TextBox/MenuKey` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 125 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/PopupBox/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 126 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/PopupBox/CloseButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 127 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/SelectPopupBox/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 128 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/SelectPopupBox/YesButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 129 | `Prefab` | `Assets/Resources/Prefabs/UI/Menu.prefab` | `Menu/SelectPopupBox/NoButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 130 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/ResolutionDropdown/Label` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 131 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/ResolutionDropdown/ValueText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 132 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/ResolutionDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 133 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/FullscreenDropdown/Label` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 134 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/FullscreenDropdown/ValueText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 135 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/FullscreenDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 136 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/LanguageDropdown/Label` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 137 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/LanguageDropdown/ValueText` | `TextMeshProUGUI` | Native | **true** | false | `WouldAdd` |
| 138 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | Native | **true** | true | `WouldAdd` |
| 139 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 140 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/BgmSlider/Label` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 141 | `Prefab` | `Assets/Resources/Prefabs/UI/Option.prefab` | `Option/OptionMenu/SfxSlider/Label` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 142 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot1/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 143 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot1/Day` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 144 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot1/Time` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 145 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot2/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 146 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot2/Day` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 147 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot2/Time` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 148 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot3/Level` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 149 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot3/Day` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 150 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Slot3/Time` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 151 | `Prefab` | `Assets/Resources/Prefabs/UI/SaveSlotUI.prefab` | `SaveSlotUI/Panel/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 152 | `Scene` | `Assets/Scenes/Chapel.unity` | `Canvas/MenuBox/Grid/Transmission/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 153 | `Scene` | `Assets/Scenes/Chapel.unity` | `Canvas/MenuBox/Grid/Talk/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 154 | `Scene` | `Assets/Scenes/Chapel.unity` | `Canvas/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 155 | `Scene` | `Assets/Scenes/Chapel.unity` | `Canvas/MenuBox/Grid/Difficulty/LeaveText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 156 | `Scene` | `Assets/Scenes/DemoEnding.unity` | `TitleCanvas/Title/endText/text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 157 | `Scene` | `Assets/Scenes/Ending.unity` | `Canvas/LastdatText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 158 | `Scene` | `Assets/Scenes/Ending.unity` | `Canvas/EndingText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 159 | `Scene` | `Assets/Scenes/EndingChapel.unity` | `Canvas/MenuBox/Grid/Transmission/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 160 | `Scene` | `Assets/Scenes/EndingChapel.unity` | `Canvas/MenuBox/Grid/Talk/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 161 | `Scene` | `Assets/Scenes/EndingChapel.unity` | `Canvas/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 162 | `Scene` | `Assets/Scenes/Inn.unity` | `Inn/TopBar/TopText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 163 | `Scene` | `Assets/Scenes/Inn.unity` | `Inn/MenuBox/Grid/Rest/RestText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 164 | `Scene` | `Assets/Scenes/Inn.unity` | `Inn/MenuBox/Grid/Stay/StayText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 165 | `Scene` | `Assets/Scenes/Inn.unity` | `Inn/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 166 | `Scene` | `Assets/Scenes/Intro.unity` | `Canvas/Narration` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 167 | `Scene` | `Assets/Scenes/Laboratory.unity` | `Labs/TopBar/TopText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 168 | `Scene` | `Assets/Scenes/Laboratory.unity` | `Labs/MenuBox/Grid/Enhance/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 169 | `Scene` | `Assets/Scenes/Laboratory.unity` | `Labs/MenuBox/Grid/Talk/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 170 | `Scene` | `Assets/Scenes/Laboratory.unity` | `Labs/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 171 | `Scene` | `Assets/Scenes/Laboratory.unity` | `Labs/currentSoul` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 172 | `Scene` | `Assets/Scenes/Smith.unity` | `Smith/TopBar/TopText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 173 | `Scene` | `Assets/Scenes/Smith.unity` | `Smith/MenuBox/Grid/Enhance/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 174 | `Scene` | `Assets/Scenes/Smith.unity` | `Smith/MenuBox/Grid/Talk/Text` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 175 | `Scene` | `Assets/Scenes/Smith.unity` | `Smith/MenuBox/Grid/Leave/LeaveText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 176 | `Scene` | `Assets/Scenes/Smith.unity` | `Smith/currentSoul` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 177 | `Scene` | `Assets/Scenes/Timeover.unity` | `Canvas/EndText` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 178 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/PressZ/keyZ` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 179 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/ResolutionDropdown/Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 180 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/ResolutionDropdown/ValueText` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 181 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/ResolutionDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 182 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/FullscreenDropdown/Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 183 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/FullscreenDropdown/ValueText` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 184 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/FullscreenDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 185 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/LanguageDropdown/Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 186 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/LanguageDropdown/ValueText` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | **true** | true | `WouldAdd` |
| 187 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/LanguageDropdown/Template/Viewport/Content/EN/Item Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | **true** | true | `WouldAdd` |
| 188 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/Close/Text (TMP)` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 189 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/BgmSlider/Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 190 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Config/OptionMenu/SfxSlider/Label` | `TextMeshProUGUI` | PrefabInstance (`Option.prefab`) | false | true | `WouldAdd` |
| 191 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/AttackButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 192 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/AttackButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 193 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/JumpButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 194 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/JumpButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 195 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/BibleButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 196 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/BibleButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 197 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/MenuButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 198 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/MenuButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 199 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/DashButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 200 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/DashButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 201 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/MapButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 202 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/MapButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 203 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 204 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/KeyList/Reset/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 205 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Keyboard/WaitingOverray/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 206 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/AttackButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 207 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/AttackButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 208 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/JumpButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 209 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/JumpButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 210 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/BibleButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 211 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/BibleButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 212 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/MenuButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 213 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/MenuButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 214 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/DashButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 215 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/DashButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 216 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/MapButton/Label` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 217 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/MapButton/Text` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 218 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/Close/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 219 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/KeyList/Reset/Text (TMP)` | `TextMeshProUGUI` | Native | false | true | `WouldAdd` |
| 220 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/OptionCanvas/Gamepad/WaitingOverray/Text (TMP)` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 221 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/currentLan` | `TextMeshProUGUI` | Native | **true** | false | `WouldAdd` |
| 222 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/Title/ver` | `TextMeshProUGUI` | Native | false | false | `WouldAdd` |
| 223 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot1/Level` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 224 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot1/Day` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 225 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot1/Time` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 226 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot2/Level` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 227 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot2/Day` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 228 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot2/Time` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 229 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot3/Level` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 230 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot3/Day` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 231 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Slot3/Time` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
| 232 | `Scene` | `Assets/Scenes/Title.unity` | `TitleCanvas/SaveSlotUI/Panel/Close/Text (TMP)` | `TextMeshProUGUI` | PrefabInstance (`SaveSlotUI.prefab`) | false | true | `WouldAdd` |
