#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

namespace NightCastle.Editor.Localization
{
    public static class LocalizationCharacterExtractor
    {
        private const string MenuPath = "Tools/Localization/3. Extract Character Sets";

        private struct MandatoryStringSource
        {
            public readonly string Table;
            public readonly string KeyOrIndex;
            public readonly string Text;

            public MandatoryStringSource(string table, string keyOrIndex, string text)
            {
                Table = table;
                KeyOrIndex = keyOrIndex;
                Text = text;
            }
        }

        public sealed class CharSourceRecord
        {
            public string FirstLanguage;
            public string Table;
            public string KeyOrIndex;
        }

        public sealed class FontExtractionSummary
        {
            public string FontKey;
            public string OutputAssetPath;
            public int CharacterCount;
            public int SupplementaryPlaneCount;
            public readonly List<string> LanguageCodes = new List<string>();
        }

        public sealed class ExtractionResult
        {
            public bool Success;
            public int FilesWritten;
            public int AssetFilesWritten;
            public int FilesUnchanged;
            public string SourcesReportFullPath;
            public readonly List<FontExtractionSummary> FontSummaries = new List<FontExtractionSummary>();
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Errors = new List<string>();
        }

        private sealed class PendingFile
        {
            public string FullPath;
            public string Content;
            public bool NormalizeLineEndingsToLf;
            public bool IsUnderAssets;
        }

        // 기본 구두점·따옴표·말줄임표·대시 (각 언어 폰트 공통 필수)
        private const string CommonPunctuationCharacters =
            "\u00B7" + // · Middle Dot
            "\u2013" + // – En Dash
            "\u2014" + // — Em Dash
            "\u2015" + // ― Horizontal Bar (JP 대사 사용)
            "\u2018" + // ‘ Left Single Quotation Mark
            "\u2019" + // ’ Right Single Quotation Mark
            "\u201C" + // “ Left Double Quotation Mark
            "\u201D" + // ” Right Double Quotation Mark
            "\u2022" + // • Bullet
            "\u2026";  // … Horizontal Ellipsis

        // Docs/Localization/Phase0_CodeAudit.md 제3장(3.1~3.5)에서 식별된
        // 런타임 TMP UI 하드코딩 문자열 및 크레딧 문자 목록
        // (3.6 SteamDebugHUD.cs는 OnGUI 디버그 전용으로 TMP 런타임 UI 제외)
        private static readonly MandatoryStringSource[] Phase0AuditMandatorySources =
        {
            // 3.1 고정 UI 문자열 (항상 노출 — 16건)
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:Inventory.cs:211-226", "Cost: Level: ATK:  / DEF: "),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:LaboratoryManager.cs:215,225,384", "Lv:MAX Lv: - Souls: "),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:SmithManager.cs:214,364", "Lv: Souls: "),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:Menu.cs:333", "MENU"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:OptionManager.cs:212-312", "English(EN) Japanese(JP) Korean(KR)"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:ResolutionController.cs:42-58", "Windowed Fullscreen 1280 x 720 1600 x 900 1920 x 1080"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:DayDisplayManager.cs:47", "DAY "),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.1:PopupUI.cs:13", "Message"),

            // 3.2 날짜/시간 및 숫자 포맷 (5건)
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.2:DateTimeNumberFormats", "0123456789/:,. "),

            // 3.3 입력 키 이름 및 글리프 폴백 (6개 지점)
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.3:BindingButton.cs:29-152", "Unbound + "),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.3:InputGlyphManager.cs:190-235,471-1698",
                "Space Up Down Left Right - = LShift RShift LCtrl RCtrl LAlt RAlt Esc Backspace " +
                "A B X Y LB RB LT RT L3 R3 D-Pad LStick RStick Start Select [Unbound] [Arrows] ?"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.3:TutorialBindingFormatter.cs:56-160", "Menu Bible Cancel Confirm"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.3:MapUI.cs:187-246", "Navigation Zoom In / Zoom Out Close Confirm Cancel / "),

            // 3.4 로컬라이제이션 폴백 문자열 (6개 파일, 23건)
            // - LaboratoryManager.cs:259-260 한국어 폴백 (CHT/CHS 빈 셀 시 노출 위험)
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.4:LaboratoryManager.cs:259-260",
                "최대 레벨에 도달해 더 이상 레벨업할 수 없습니다."),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.4:InnManager_TitleMenu.cs",
                "Your game has been saved. Failed to save the game. Failed to load the game."),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.4:SaveSlotUI.cs:131-411",
                "Close Empty LEVEL {0} Overwrite slot {0}? Select New Game Slot Select Continue Slot Select Save Slot"),
            // - TutorialTextFormatter.cs:13-119 (화살표 ↑→↓← 포함)
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.4:TutorialTextFormatter.cs:13-119",
                "Holy Ray Up (↑) Right (→) Down (↓) Left (←)"),
            new MandatoryStringSource("HardcodedUI", "Phase0Audit_3.4:DemoEnd.cs:62", "(no stringId)"),

            // 3.5 크레딧 문자열 (TXT_ENDING_1~5 — 특히 TXT_ENDING_2의 한자 '刹那' 전 언어 폰트 보장)
            new MandatoryStringSource("Credits", "Phase0Audit_3.5:TXT_ENDING_1", "Planning & Scenario: Septimus"),
            new MandatoryStringSource("Credits", "Phase0Audit_3.5:TXT_ENDING_2", "Graphics: 刹那"),
            new MandatoryStringSource("Credits", "Phase0Audit_3.5:TXT_ENDING_3", "Programming: agla78"),
            new MandatoryStringSource("Credits", "Phase0Audit_3.5:TXT_ENDING_4", "Music: Septimus"),
            new MandatoryStringSource("Credits", "Phase0Audit_3.5:TXT_ENDING_5", "THANK YOU FOR PLAYING!")
        };

        [NCCommand("loc.charset", "Localization", "폰트용 문자 집합 추출", NCTab.Routine, NCAction.Generate,
            "언어별 CSV와 필수 문자를 바탕으로 폰트 제작에 쓸 문자 집합을 갱신합니다.", 30, Legacy = MenuPath)]
        public static void ExtractCharacterSetsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationCharacterExtractor] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
            ExtractionResult result = Extract(projectRoot);

            if (!result.Success)
            {
                StringBuilder errSb = new StringBuilder();
                errSb.AppendLine($"[LocalizationCharacterExtractor] 문자셋 추출 실패 (오류 {result.Errors.Count}건) — 기존 산출물은 수정되지 않았습니다.");
                for (int i = 0; i < result.Errors.Count; i++)
                {
                    errSb.AppendLine($"  - {result.Errors[i]}");
                }
                Debug.LogError(errSb.ToString());
                return;
            }

            if (result.AssetFilesWritten > 0)
            {
                AssetDatabase.Refresh();
            }

            StringBuilder logSb = new StringBuilder();
            logSb.AppendLine("[LocalizationCharacterExtractor] 폰트 키별 문자셋 추출 완료.");
            for (int i = 0; i < result.FontSummaries.Count; i++)
            {
                FontExtractionSummary s = result.FontSummaries[i];
                string langs = string.Join(", ", s.LanguageCodes);
                logSb.AppendLine($"  - {s.FontKey} [{langs}]: {s.CharacterCount}자 (서로게이트/보충평면: {s.SupplementaryPlaneCount}자) → {s.OutputAssetPath}");
            }
            logSb.AppendLine($"  - 출처 리포트: {result.SourcesReportFullPath}");
            logSb.AppendLine($"  - 갱신 파일: {result.FilesWritten}개, 변경 없음(동일): {result.FilesUnchanged}개, 경고: {result.Warnings.Count}건");

            if (result.Warnings.Count > 0)
            {
                for (int i = 0; i < result.Warnings.Count; i++)
                {
                    logSb.AppendLine($"  [Warning] {result.Warnings[i]}");
                }
                Debug.LogWarning(logSb.ToString());
            }
            else
            {
                Debug.Log(logSb.ToString());
            }
        }

        public static ExtractionResult Extract(string projectRoot)
        {
            ExtractionResult result = new ExtractionResult();

            // 1. LanguageConfig.csv 로드
            if (!LanguageConfigLoader.TryLoad(projectRoot, out List<LanguageConfigEntry> languages, result.Errors))
            {
                return result;
            }

            // 2. Font 키별 언어 그룹화 (LanguageConfig.csv 등장 순서 보존)
            List<string> orderedFontKeys = new List<string>();
            Dictionary<string, List<LanguageConfigEntry>> languagesByFont =
                new Dictionary<string, List<LanguageConfigEntry>>(StringComparer.Ordinal);

            for (int i = 0; i < languages.Count; i++)
            {
                LanguageConfigEntry lang = languages[i];
                if (!languagesByFont.TryGetValue(lang.Font, out List<LanguageConfigEntry> group))
                {
                    group = new List<LanguageConfigEntry>();
                    languagesByFont.Add(lang.Font, group);
                    orderedFontKeys.Add(lang.Font);
                }
                group.Add(lang);
            }

            // 3. 언어별 분리 CSV 로드 (1. Export 산출물 기준)
            Dictionary<string, PipeTable> stringTables = new Dictionary<string, PipeTable>(StringComparer.Ordinal);
            Dictionary<string, PipeTable> dialogTables = new Dictionary<string, PipeTable>(StringComparer.Ordinal);

            for (int i = 0; i < languages.Count; i++)
            {
                string code = languages[i].Code;

                string strAssetPath = LocalizationPipelinePaths.GetPerLanguageStringTextAssetPath(code);
                string strFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, strAssetPath);
                if (!File.Exists(strFullPath))
                {
                    result.Errors.Add($"[{strAssetPath}] 파일이 존재하지 않습니다. 먼저 'Tools/Night Castle/Tool Hub → 반복 작업 → Localization → 언어별 CSV 내보내기'를 실행하세요.");
                }
                else if (PipeTableParser.TryParseFile(strFullPath, strAssetPath, out PipeTable strTable, result.Errors))
                {
                    if (strTable.GetColumnIndex("Enum") < 0 || strTable.GetColumnIndex("Text") < 0)
                    {
                        result.Errors.Add($"[{strAssetPath}:L1] 필수 헤더('Enum', 'Text')가 누락되었습니다.");
                    }
                    else
                    {
                        stringTables[code] = strTable;
                    }
                }

                string dlgAssetPath = LocalizationPipelinePaths.GetPerLanguageDialogTextAssetPath(code);
                string dlgFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, dlgAssetPath);
                if (!File.Exists(dlgFullPath))
                {
                    result.Errors.Add($"[{dlgAssetPath}] 파일이 존재하지 않습니다. 먼저 'Tools/Night Castle/Tool Hub → 반복 작업 → Localization → 언어별 CSV 내보내기'를 실행하세요.");
                }
                else if (PipeTableParser.TryParseFile(dlgFullPath, dlgAssetPath, out PipeTable dlgTable, result.Errors))
                {
                    if (dlgTable.GetColumnIndex("Index") < 0 || dlgTable.GetColumnIndex("Text") < 0)
                    {
                        result.Errors.Add($"[{dlgAssetPath}:L1] 필수 헤더('Index', 'Text')가 누락되었습니다.");
                    }
                    else
                    {
                        dialogTables[code] = dlgTable;
                    }
                }
            }

            if (result.Errors.Count > 0)
            {
                return result;
            }

            // 4. Font 키별 문자셋 수집 (오름차순 정렬 보장: SortedDictionary<int, CharSourceRecord>)
            Dictionary<string, SortedDictionary<int, CharSourceRecord>> fontCharMaps =
                new Dictionary<string, SortedDictionary<int, CharSourceRecord>>(StringComparer.Ordinal);

            for (int f = 0; f < orderedFontKeys.Count; f++)
            {
                string fontKey = orderedFontKeys[f];
                List<LanguageConfigEntry> fontLanguages = languagesByFont[fontKey];
                SortedDictionary<int, CharSourceRecord> charMap = new SortedDictionary<int, CharSourceRecord>();

                // 4-1. 해당 Font 키 소속 언어들의 StringText + DialogText 본문 수집
                for (int l = 0; l < fontLanguages.Count; l++)
                {
                    string code = fontLanguages[l].Code;

                    PipeTable strTable = stringTables[code];
                    int strEnumCol = strTable.GetColumnIndex("Enum");
                    int strTextCol = strTable.GetColumnIndex("Text");
                    for (int r = 0; r < strTable.Rows.Count; r++)
                    {
                        PipeTableRow row = strTable.Rows[r];
                        string keyOrIndex = row.Cells[strEnumCol];
                        string rawText = row.Cells[strTextCol];
                        CollectTextIntoMap(
                            rawText,
                            stripTmpTags: true,
                            stripLiteralNewlines: true,
                            firstLanguage: code,
                            tableName: "StringText",
                            keyOrIndex: keyOrIndex,
                            contextLabel: $"{strTable.SourceLabel}:L{row.LineNumber}({keyOrIndex})",
                            charMap,
                            result.Warnings);
                    }

                    PipeTable dlgTable = dialogTables[code];
                    int dlgIndexCol = dlgTable.GetColumnIndex("Index");
                    int dlgTextCol = dlgTable.GetColumnIndex("Text");
                    for (int r = 0; r < dlgTable.Rows.Count; r++)
                    {
                        PipeTableRow row = dlgTable.Rows[r];
                        string keyOrIndex = row.Cells[dlgIndexCol];
                        string rawText = row.Cells[dlgTextCol];
                        CollectTextIntoMap(
                            rawText,
                            stripTmpTags: true,
                            stripLiteralNewlines: true,
                            firstLanguage: code,
                            tableName: "DialogText",
                            keyOrIndex: keyOrIndex,
                            contextLabel: $"{dlgTable.SourceLabel}:L{row.LineNumber}({keyOrIndex})",
                            charMap,
                            result.Warnings);
                    }
                }

                // 4-2. 각 언어 폰트 공통 필수 문자 추가
                AddCommonMandatoryCharacters(charMap, result.Warnings);

                fontCharMaps[fontKey] = charMap;
            }

            // 5. 드롭다운 전용 경량 폰트 Silver_LangNames 별도 생성 (LanguageConfig.csv DisplayName 고유 문자 합집합)
            string langNamesFontKey = LocalizationPipelinePaths.LangNamesFontKey;
            SortedDictionary<int, CharSourceRecord> langNamesCharMap = new SortedDictionary<int, CharSourceRecord>();
            List<string> allLanguageCodes = new List<string>(languages.Count);

            for (int i = 0; i < languages.Count; i++)
            {
                LanguageConfigEntry lang = languages[i];
                allLanguageCodes.Add(lang.Code);
                CollectTextIntoMap(
                    lang.DisplayName,
                    stripTmpTags: false,
                    stripLiteralNewlines: false,
                    firstLanguage: lang.Code,
                    tableName: "LanguageConfig",
                    keyOrIndex: "DisplayName:" + lang.Code,
                    contextLabel: $"{LocalizationPipelinePaths.LanguageConfigAssetPath}:L{lang.LineNumber}({lang.Code})",
                    langNamesCharMap,
                    result.Warnings);
            }

            List<string> allOutputFontKeys = new List<string>(orderedFontKeys);
            if (!fontCharMaps.ContainsKey(langNamesFontKey))
            {
                allOutputFontKeys.Add(langNamesFontKey);
            }
            fontCharMaps[langNamesFontKey] = langNamesCharMap;

            // 6. 모든 출력 버퍼 생성
            List<PendingFile> pendingFiles = new List<PendingFile>(allOutputFontKeys.Count + 1);

            for (int i = 0; i < allOutputFontKeys.Count; i++)
            {
                string fontKey = allOutputFontKeys[i];
                SortedDictionary<int, CharSourceRecord> charMap = fontCharMaps[fontKey];
                string assetPath = LocalizationPipelinePaths.GetCharactersFileAssetPath(fontKey);
                string fullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, assetPath);

                string characterFileContent = BuildCharacterListFileContent(charMap, out int supplementaryCount);
                pendingFiles.Add(new PendingFile
                {
                    FullPath = fullPath,
                    Content = characterFileContent,
                    // TMP Font Asset Creator의 Character File은 파일 내 줄바꿈(\n)도 문자로 취급하므로 개행 없이 출력
                    NormalizeLineEndingsToLf = false,
                    IsUnderAssets = true
                });

                FontExtractionSummary summary = new FontExtractionSummary
                {
                    FontKey = fontKey,
                    OutputAssetPath = assetPath,
                    CharacterCount = charMap.Count,
                    SupplementaryPlaneCount = supplementaryCount
                };

                if (string.Equals(fontKey, langNamesFontKey, StringComparison.Ordinal))
                {
                    summary.LanguageCodes.AddRange(allLanguageCodes);
                }
                else if (languagesByFont.TryGetValue(fontKey, out List<LanguageConfigEntry> group))
                {
                    for (int g = 0; g < group.Count; g++)
                    {
                        summary.LanguageCodes.Add(group[g].Code);
                    }
                }

                result.FontSummaries.Add(summary);
            }

            string reportRelPath = LocalizationPipelinePaths.GetCharacterSourcesReportRelativePath();
            string reportFullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, reportRelPath);
            result.SourcesReportFullPath = reportFullPath;

            string reportCsvContent = BuildCharacterSourcesReportCsv(allOutputFontKeys, fontCharMaps);
            pendingFiles.Add(new PendingFile
            {
                FullPath = reportFullPath,
                Content = reportCsvContent,
                NormalizeLineEndingsToLf = true,
                IsUnderAssets = false
            });

            // 7. 오류 0건 확인 후 파일 기록
            for (int i = 0; i < pendingFiles.Count; i++)
            {
                PendingFile pending = pendingFiles[i];
                bool changed = LocalizationFileIO.WriteUtf8NoBomIfChanged(
                    pending.FullPath,
                    pending.Content,
                    pending.NormalizeLineEndingsToLf);

                if (changed)
                {
                    result.FilesWritten++;
                    if (pending.IsUnderAssets)
                    {
                        result.AssetFilesWritten++;
                    }
                }
                else
                {
                    result.FilesUnchanged++;
                }
            }

            result.Success = true;
            return result;
        }

        /// <summary>
        /// 단일 본문 문자열을 정제(TMP 태그 제거 → 리터럴 \n 제거 → NFC 정규화)한 뒤
        /// UTF-32 Unicode 코드 포인트 단위로 추출한다.
        /// </summary>
        public static string CleanAndNormalizeText(
            string rawText,
            bool stripTmpTags,
            bool stripLiteralNewlines,
            string contextLabel,
            List<string> warnings)
        {
            if (string.IsNullOrEmpty(rawText))
            {
                return string.Empty;
            }

            string processed = stripTmpTags ? TmpRichTextUtility.StripValidTmpTags(rawText) : rawText;

            if (stripLiteralNewlines)
            {
                processed = RemoveLiteralNewlineEscapes(processed);
            }

            return NormalizeToNfcSafe(processed, contextLabel, warnings);
        }

        private static string RemoveLiteralNewlineEscapes(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            // 리터럴 "\r\n", "\n" 이스케이프 및 실제 개행 문자 제거
            return text
                .Replace("\\r\\n", string.Empty)
                .Replace("\\n", string.Empty)
                .Replace("\r\n", string.Empty)
                .Replace("\n", string.Empty)
                .Replace("\r", string.Empty);
        }

        private static string NormalizeToNfcSafe(string text, string contextLabel, List<string> warnings)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            // string.Normalize(FormC)는 단독(unpaired) 서로게이트가 포함되면 ArgumentException을 던지므로 사전 정화
            bool hasUnpairedSurrogate = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                    }
                    else
                    {
                        hasUnpairedSurrogate = true;
                        break;
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    hasUnpairedSurrogate = true;
                    break;
                }
            }

            if (!hasUnpairedSurrogate)
            {
                return text.Normalize(NormalizationForm.FormC);
            }

            StringBuilder sanitized = new StringBuilder(text.Length);
            int unpairedCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        sanitized.Append(c);
                        sanitized.Append(text[i + 1]);
                        i++;
                    }
                    else
                    {
                        unpairedCount++;
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    unpairedCount++;
                }
                else
                {
                    sanitized.Append(c);
                }
            }

            warnings?.Add($"[{contextLabel}] 단독(unpaired) UTF-16 서로게이트 {unpairedCount}개를 제외하고 NFC 정규화를 적용했습니다.");
            return sanitized.ToString().Normalize(NormalizationForm.FormC);
        }

        private static void CollectTextIntoMap(
            string rawText,
            bool stripTmpTags,
            bool stripLiteralNewlines,
            string firstLanguage,
            string tableName,
            string keyOrIndex,
            string contextLabel,
            SortedDictionary<int, CharSourceRecord> charMap,
            List<string> warnings)
        {
            string normalized = CleanAndNormalizeText(rawText, stripTmpTags, stripLiteralNewlines, contextLabel, warnings);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            for (int i = 0; i < normalized.Length; i++)
            {
                int codePoint;
                char c = normalized[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < normalized.Length && char.IsLowSurrogate(normalized[i + 1]))
                    {
                        codePoint = char.ConvertToUtf32(c, normalized[i + 1]);
                        i++;
                    }
                    else
                    {
                        continue;
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    continue;
                }
                else
                {
                    codePoint = c;
                }

                if (IsExcludedControlCodePoint(codePoint))
                {
                    continue;
                }

                if (!charMap.ContainsKey(codePoint))
                {
                    charMap.Add(codePoint, new CharSourceRecord
                    {
                        FirstLanguage = firstLanguage,
                        Table = tableName,
                        KeyOrIndex = keyOrIndex
                    });
                }
            }
        }

        private static void AddCommonMandatoryCharacters(
            SortedDictionary<int, CharSourceRecord> charMap,
            List<string> warnings)
        {
            // 1. 인쇄 가능한 ASCII (U+0020 ~ U+007E)
            for (int cp = 0x0020; cp <= 0x007E; cp++)
            {
                if (!charMap.ContainsKey(cp))
                {
                    charMap.Add(cp, new CharSourceRecord
                    {
                        FirstLanguage = "COMMON",
                        Table = "MandatoryASCII",
                        KeyOrIndex = "U+0020-U+007E"
                    });
                }
            }

            // 2. 기본 구두점·따옴표·말줄임표(…)·대시(—, –)
            CollectTextIntoMap(
                CommonPunctuationCharacters,
                stripTmpTags: false,
                stripLiteralNewlines: false,
                firstLanguage: "COMMON",
                tableName: "MandatoryPunctuation",
                keyOrIndex: "CommonPunctuation",
                contextLabel: "CommonPunctuation",
                charMap,
                warnings);

            // 3. Docs/Localization/Phase0_CodeAudit.md 제3장 하드코딩 UI 문자열 + 크레딧 문자(刹那 등)
            for (int i = 0; i < Phase0AuditMandatorySources.Length; i++)
            {
                MandatoryStringSource src = Phase0AuditMandatorySources[i];
                CollectTextIntoMap(
                    src.Text,
                    stripTmpTags: false,
                    stripLiteralNewlines: false,
                    firstLanguage: "COMMON",
                    tableName: src.Table,
                    keyOrIndex: src.KeyOrIndex,
                    contextLabel: src.KeyOrIndex,
                    charMap,
                    warnings);
            }
        }

        private static bool IsExcludedControlCodePoint(int codePoint)
        {
            // C0 제어 문자(U+0000~U+001F), DEL(U+007F), C1 제어 문자(U+0080~U+009F), BOM(U+FEFF) 제외
            if (codePoint < 0x0020)
            {
                return true;
            }
            if (codePoint == 0x007F || (codePoint >= 0x0080 && codePoint <= 0x009F))
            {
                return true;
            }
            if (codePoint == 0xFEFF)
            {
                return true;
            }
            return false;
        }

        private static string BuildCharacterListFileContent(
            SortedDictionary<int, CharSourceRecord> charMap,
            out int supplementaryPlaneCount)
        {
            supplementaryPlaneCount = 0;
            StringBuilder sb = new StringBuilder(charMap.Count * 2);

            foreach (KeyValuePair<int, CharSourceRecord> kvp in charMap)
            {
                int cp = kvp.Key;
                if (cp > 0xFFFF)
                {
                    supplementaryPlaneCount++;
                }
                sb.Append(char.ConvertFromUtf32(cp));
            }

            return sb.ToString();
        }

        private static string BuildCharacterSourcesReportCsv(
            List<string> orderedFontKeys,
            Dictionary<string, SortedDictionary<int, CharSourceRecord>> fontCharMaps)
        {
            StringBuilder sb = new StringBuilder(32768);
            sb.Append("FontKey,Char,CodePoint,FirstLanguage,Table,KeyOrIndex\n");

            for (int i = 0; i < orderedFontKeys.Count; i++)
            {
                string fontKey = orderedFontKeys[i];
                SortedDictionary<int, CharSourceRecord> charMap = fontCharMaps[fontKey];

                foreach (KeyValuePair<int, CharSourceRecord> kvp in charMap)
                {
                    int cp = kvp.Key;
                    CharSourceRecord source = kvp.Value;
                    string charStr = char.ConvertFromUtf32(cp);
                    string codePointStr = string.Format(CultureInfo.InvariantCulture, "U+{0:X4}", cp);

                    sb.Append(LocalizationFileIO.EscapeStandardCsvField(fontKey)).Append(',')
                      .Append(LocalizationFileIO.EscapeStandardCsvField(charStr)).Append(',')
                      .Append(codePointStr).Append(',')
                      .Append(LocalizationFileIO.EscapeStandardCsvField(source.FirstLanguage)).Append(',')
                      .Append(LocalizationFileIO.EscapeStandardCsvField(source.Table)).Append(',')
                      .Append(LocalizationFileIO.EscapeStandardCsvField(source.KeyOrIndex)).Append('\n');
                }
            }

            return sb.ToString();
        }
    }
}
#endif
