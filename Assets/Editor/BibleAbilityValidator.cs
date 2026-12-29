#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

namespace NightCastle.Editor
{
    public sealed class BibleAbilityValidationReport
    {
        public int LoadedAbilityCount;
        public int ReleaseTargetBibleCount;
        public readonly List<BibleAbilityDiagnostic> Errors = new List<BibleAbilityDiagnostic>();
        public readonly List<BibleAbilityDiagnostic> Warnings = new List<BibleAbilityDiagnostic>();

        public bool Passed => Errors.Count == 0;
    }

    public static class BibleAbilityValidator
    {
        private const string MenuPath = "Tools/Bible/Validate Bible Ability Data";

        /// <summary>
        /// 01 단계에서는 빈 표가 정상이며, 02부터 출시 대상 바이블마다 Lv.5/Lv.10 2행 존재를 강제한다.
        /// </summary>
        public const bool RequireCompleteReleasePairsForCurrentPhase = false;

        private const string ItemCsvAssetPath = "Assets/Resources/item.csv";
        private const string MagicCsvAssetPath = "Assets/Resources/Magic.csv";
        private const string BibleAbilityCsvAssetPath = "Assets/Resources/BibleAbility.csv";
        private const string LanguageConfigAssetPath = "Assets/Resources/Localization/LanguageConfig.csv";
        private const string LocalizationRootAssetPath = "Assets/Resources/Localization";

        [NCCommand("bible.abilities", "Bible", "바이블 능력 데이터 검사", NCTab.Routine, NCAction.Check,
            "아이템, 마법, 능력 데이터와 언어별 문자열을 기존 검증 기준으로 대조합니다.", 10, Legacy = MenuPath)]
        public static void ValidateBibleAbilityDataMenu()
        {
            BibleAbilityValidationReport report = ValidateProjectAssets(RequireCompleteReleasePairsForCurrentPhase);
            LogReport(report);
        }

        public static void ValidateProjectAssetsBatchMode()
        {
            BibleAbilityValidationReport report = ValidateProjectAssets(RequireCompleteReleasePairsForCurrentPhase);
            LogReport(report);
            if (!report.Passed)
            {
                throw new InvalidOperationException(
                    $"BibleAbility validation failed with {report.Errors.Count} error(s).");
            }
        }

        public static BibleAbilityValidationReport ValidateProjectAssets(
            bool requireCompleteReleasePairs = RequireCompleteReleasePairsForCurrentPhase,
            IReadOnlyCollection<BibleAbilityEffectKey> registeredHandlersOverride = null,
            ISet<int> reservedBibleIds = null)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            Dictionary<int, Item> itemDict = LoadProjectItems(projectRoot);
            Dictionary<(int, int), Magic> magicsDict = LoadProjectMagics(projectRoot);

            string abilityPath = ToFullPath(projectRoot, BibleAbilityCsvAssetPath);
            string csvText = File.Exists(abilityPath) ? File.ReadAllText(abilityPath, Encoding.UTF8) : null;

            var validEStringTypes = new HashSet<string>(Enum.GetNames(typeof(EStringType)), StringComparer.Ordinal);
            Dictionary<string, ISet<string>> nonEmptyKeysByLanguage = LoadProjectLocalizationKeys(projectRoot);

            IReadOnlyCollection<BibleAbilityEffectKey> handlers =
                registeredHandlersOverride ?? BibleAbilityHandlerRegistry.RegisteredHandlers;

            return Validate(
                csvText,
                BibleAbilityCsvAssetPath,
                itemDict,
                magicsDict,
                handlers,
                validEStringTypes,
                nonEmptyKeysByLanguage,
                requireCompleteReleasePairs,
                reservedBibleIds);
        }

        public static BibleAbilityValidationReport Validate(
            string csvText,
            string sourceName,
            IReadOnlyDictionary<int, Item> itemDict,
            IReadOnlyDictionary<(int, int), Magic> magicsDict,
            IReadOnlyCollection<BibleAbilityEffectKey> registeredHandlers,
            ISet<string> validEStringTypes,
            IReadOnlyDictionary<string, ISet<string>> nonEmptyKeysByLanguage,
            bool requireCompleteReleasePairs = false,
            ISet<int> reservedBibleIds = null,
            BibleAbilityRuleCatalog ruleCatalog = null)
        {
            string fileLabel = string.IsNullOrWhiteSpace(sourceName)
                ? BibleAbilityLoader.DefaultSourceName
                : sourceName;

            var report = new BibleAbilityValidationReport();
            BibleAbilityLoadResult loadResult = BibleAbilityLoader.Parse(
                csvText,
                fileLabel,
                itemDict,
                magicsDict,
                ruleCatalog);

            report.LoadedAbilityCount = loadResult.Abilities.Count;

            // 에디터 검증에서는 파싱 오류와 설명 누락/중복 경고를 모두 실패(Error)로 승격한다.
            for (int i = 0; i < loadResult.Diagnostics.Count; i++)
            {
                BibleAbilityDiagnostic diag = loadResult.Diagnostics[i];
                report.Errors.Add(new BibleAbilityDiagnostic(
                    BibleAbilityDiagnosticSeverity.Error,
                    diag.Code,
                    diag.FileName,
                    diag.LineNumber,
                    diag.MagicId,
                    diag.UnlockLevel,
                    diag.Reason));
            }

            if (loadResult.HasFileOrHeaderError)
            {
                return report;
            }

            var handlerSet = registeredHandlers != null
                ? new HashSet<BibleAbilityEffectKey>(registeredHandlers)
                : new HashSet<BibleAbilityEffectKey>();

            // 1. 미등록 처리기 및 누락 설명 검사
            foreach (BibleAbilityDefinition def in loadResult.Abilities.Values)
            {
                if (!handlerSet.Contains(def.EffectKey))
                {
                    report.Errors.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.UnregisteredHandler,
                        fileLabel,
                        def.SourceLineNumber,
                        def.MagicId,
                        def.UnlockLevel,
                        $"EffectKey '{def.EffectKey}'에 등록된 C# 처리기가 없습니다."));
                }

                if (string.IsNullOrWhiteSpace(def.DescriptionKey))
                {
                    // MissingDescriptionKey는 이미 loadResult.Diagnostics에서 Error로 승격됨
                    continue;
                }

                if (validEStringTypes != null && !validEStringTypes.Contains(def.DescriptionKey))
                {
                    report.Errors.Add(new BibleAbilityDiagnostic(
                        BibleAbilityDiagnosticSeverity.Error,
                        BibleAbilityDiagnosticCode.MissingLocalizedDescription,
                        fileLabel,
                        def.SourceLineNumber,
                        def.MagicId,
                        def.UnlockLevel,
                        $"DescriptionKey '{def.DescriptionKey}'가 EStringType에 정의되어 있지 않습니다."));
                }

                if (nonEmptyKeysByLanguage != null && nonEmptyKeysByLanguage.Count > 0)
                {
                    var missingLanguages = new List<string>();
                    foreach (KeyValuePair<string, ISet<string>> langEntry in nonEmptyKeysByLanguage)
                    {
                        if (langEntry.Value == null || !langEntry.Value.Contains(def.DescriptionKey))
                        {
                            missingLanguages.Add(langEntry.Key);
                        }
                    }

                    if (missingLanguages.Count > 0)
                    {
                        missingLanguages.Sort(StringComparer.Ordinal);
                        report.Errors.Add(new BibleAbilityDiagnostic(
                            BibleAbilityDiagnosticSeverity.Error,
                            BibleAbilityDiagnosticCode.MissingLocalizedDescription,
                            fileLabel,
                            def.SourceLineNumber,
                            def.MagicId,
                            def.UnlockLevel,
                            $"DescriptionKey '{def.DescriptionKey}'의 현지화 문자열이 누락되었습니다 (언어: {string.Join(", ", missingLanguages)})."));
                    }
                }
            }

            // 2. 출시 대상 바이블 식별 (item.csv의 bible 중 Magic.csv에 Lv.5와 Lv.10이 존재하며 예약 제외 대상이 아닌 ID)
            List<int> releaseBibleIds = FindReleaseTargetBibleIds(itemDict, magicsDict, reservedBibleIds);
            report.ReleaseTargetBibleCount = releaseBibleIds.Count;

            if (requireCompleteReleasePairs)
            {
                for (int i = 0; i < releaseBibleIds.Count; i++)
                {
                    int bibleId = releaseBibleIds[i];

                    if (!loadResult.Abilities.ContainsKey((bibleId, BibleAbilityLoader.UnlockLevelFirst)))
                    {
                        report.Errors.Add(new BibleAbilityDiagnostic(
                            BibleAbilityDiagnosticSeverity.Error,
                            BibleAbilityDiagnosticCode.MissingReleaseAbilityRow,
                            fileLabel,
                            0,
                            bibleId,
                            BibleAbilityLoader.UnlockLevelFirst,
                            $"출시 대상 바이블 ID {bibleId}의 Lv.{BibleAbilityLoader.UnlockLevelFirst} 능력 행이 누락되었습니다."));
                    }

                    if (!loadResult.Abilities.ContainsKey((bibleId, BibleAbilityLoader.UnlockLevelSecond)))
                    {
                        report.Errors.Add(new BibleAbilityDiagnostic(
                            BibleAbilityDiagnosticSeverity.Error,
                            BibleAbilityDiagnosticCode.MissingReleaseAbilityRow,
                            fileLabel,
                            0,
                            bibleId,
                            BibleAbilityLoader.UnlockLevelSecond,
                            $"출시 대상 바이블 ID {bibleId}의 Lv.{BibleAbilityLoader.UnlockLevelSecond} 능력 행이 누락되었습니다."));
                    }
                }
            }

            return report;
        }

        public static List<int> FindReleaseTargetBibleIds(
            IReadOnlyDictionary<int, Item> itemDict,
            IReadOnlyDictionary<(int, int), Magic> magicsDict,
            ISet<int> reservedBibleIds = null)
        {
            var ids = new List<int>();
            if (itemDict == null || magicsDict == null)
            {
                return ids;
            }

            foreach (Item item in itemDict.Values)
            {
                if (item == null || item.itemType != EItemType.bible)
                {
                    continue;
                }

                if (item.itemSubType == EItemSubType.grace || (reservedBibleIds != null && reservedBibleIds.Contains(item.itemId)))
                {
                    continue;
                }

                if (magicsDict.ContainsKey((item.itemId, BibleAbilityLoader.UnlockLevelFirst)) &&
                    magicsDict.ContainsKey((item.itemId, BibleAbilityLoader.UnlockLevelSecond)))
                {
                    ids.Add(item.itemId);
                }
            }

            ids.Sort();
            return ids;
        }

        public static Dictionary<int, Item> LoadProjectItems(string projectRoot)
        {
            var dict = new Dictionary<int, Item>();
            string fullPath = ToFullPath(projectRoot, ItemCsvAssetPath);
            if (!File.Exists(fullPath))
            {
                return dict;
            }

            string text = File.ReadAllText(fullPath, Encoding.UTF8);
            string[] lines = text.Split(new[] { '\n' });
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] row = line.Split(',');
                if (row.Length < 16 || string.IsNullOrWhiteSpace(row[0]))
                {
                    continue;
                }

                var item = new Item();
                int.TryParse(row[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemId);
                item.itemType = row[1].Trim().ToEnum<EItemType>();
                item.itemSubType = row[2].Trim().ToEnum<EItemSubType>();
                item.itemName = row[3].Trim().ToEnum<EStringType>();
                item.itemDesc = row[4].Trim().ToEnum<EStringType>();
                int.TryParse(row[5].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemAtk);
                int.TryParse(row[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemDef);
                int.TryParse(row[7].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemMp);
                int.TryParse(row[8].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemMaxHp);
                int.TryParse(row[9].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemMaxSp);
                int.TryParse(row[10].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.stamina);
                int.TryParse(row[11].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.hpRecovery);
                int.TryParse(row[12].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.spRecovery);
                int.TryParse(row[13].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.soul);
                item.itemSprite = row[14].Trim();
                int.TryParse(row[15].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out item.itemDefault);

                if (!dict.ContainsKey(item.itemId))
                {
                    dict.Add(item.itemId, item);
                }
            }

            return dict;
        }

        public static Dictionary<(int, int), Magic> LoadProjectMagics(string projectRoot)
        {
            var dict = new Dictionary<(int, int), Magic>();
            string fullPath = ToFullPath(projectRoot, MagicCsvAssetPath);
            if (!File.Exists(fullPath))
            {
                return dict;
            }

            string text = File.ReadAllText(fullPath, Encoding.UTF8);
            string[] lines = text.Split(new[] { '\n' });
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] row = line.Split(',');
                if (row.Length < 12 || string.IsNullOrWhiteSpace(row[0]))
                {
                    continue;
                }

                var magic = new Magic();
                int.TryParse(row[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out magic.magicId);
                magic.magicName = row[1].Trim();
                magic.magicType = row[2].Trim().ToEnum<EMagicType>();
                int.TryParse(row[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out magic.level);
                int.TryParse(row[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out magic.cost);
                float.TryParse(row[5].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out magic.damageRatio);
                float.TryParse(row[6].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out magic.atkRatio);
                float.TryParse(row[7].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out magic.defRatio);
                int.TryParse(row[8].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out magic.hpRecovery);
                int.TryParse(row[9].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out magic.spRecovery);
                float.TryParse(row[10].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out magic.duration);
                float.TryParse(row[11].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out magic.tick);

                var key = (magic.magicId, magic.level);
                if (!dict.ContainsKey(key))
                {
                    dict.Add(key, magic);
                }
            }

            return dict;
        }

        public static Dictionary<string, ISet<string>> LoadProjectLocalizationKeys(string projectRoot)
        {
            var keysByLang = new Dictionary<string, ISet<string>>(StringComparer.Ordinal);
            string configFullPath = ToFullPath(projectRoot, LanguageConfigAssetPath);
            if (!File.Exists(configFullPath))
            {
                return keysByLang;
            }

            string configText = File.ReadAllText(configFullPath, Encoding.UTF8);
            if (!LanguageDefinition.TryParseCsv(configText, out List<LanguageDefinition> languages, out _))
            {
                return keysByLang;
            }

            for (int i = 0; i < languages.Count; i++)
            {
                LanguageDefinition lang = languages[i];
                if (!lang.Enabled)
                {
                    continue;
                }

                string stringCsvPath = ToFullPath(
                    projectRoot,
                    LocalizationRootAssetPath + "/" + lang.Code + "/StringText.csv");
                var keySet = new HashSet<string>(StringComparer.Ordinal);
                if (File.Exists(stringCsvPath))
                {
                    string content = File.ReadAllText(stringCsvPath, Encoding.UTF8);
                    ParsePipeLocalizationKeys(content, keySet);
                }

                keysByLang[lang.Code] = keySet;
            }

            return keysByLang;
        }

        private static void ParsePipeLocalizationKeys(string content, ISet<string> keySet)
        {
            if (string.IsNullOrEmpty(content))
            {
                return;
            }

            if (content[0] == '\uFEFF')
            {
                content = content.Substring(1);
            }

            string[] rawLines = content.Split(new[] { '\n' });
            string headerLine = null;
            int dataStartIndex = 0;

            for (int i = 0; i < rawLines.Length; i++)
            {
                string trimmed = rawLines[i].TrimEnd('\r');
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    headerLine = trimmed;
                    dataStartIndex = i + 1;
                    break;
                }
            }

            if (headerLine == null)
            {
                return;
            }

            string[] headers = headerLine.Split('|');
            int enumCol = -1;
            int textCol = -1;
            for (int i = 0; i < headers.Length; i++)
            {
                string colName = headers[i].Trim();
                if (string.Equals(colName, "Enum", StringComparison.Ordinal))
                {
                    enumCol = i;
                }
                else if (string.Equals(colName, "Text", StringComparison.Ordinal))
                {
                    textCol = i;
                }
            }

            if (enumCol < 0 || textCol < 0)
            {
                return;
            }

            for (int rowIndex = dataStartIndex; rowIndex < rawLines.Length; rowIndex++)
            {
                string rowLine = rawLines[rowIndex].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(rowLine))
                {
                    continue;
                }

                string[] cells = rowLine.Split('|');
                if (cells.Length != headers.Length)
                {
                    continue;
                }

                string enumKey = cells[enumCol].Trim();
                string localizedText = cells[textCol];
                if (!string.IsNullOrEmpty(enumKey) && !string.IsNullOrWhiteSpace(localizedText))
                {
                    keySet.Add(enumKey);
                }
            }
        }

        private static string ToFullPath(string projectRoot, string assetRelativePath)
        {
            return Path.GetFullPath(Path.Combine(projectRoot, assetRelativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static void LogReport(BibleAbilityValidationReport report)
        {
            if (report.Passed)
            {
                Debug.Log(
                    $"[BibleAbilityValidator] 검증 통과: 로드된 능력 {report.LoadedAbilityCount}행, " +
                    $"출시 대상 바이블 {report.ReleaseTargetBibleCount}종, Error 0건, Warning {report.Warnings.Count}건.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine(
                $"[BibleAbilityValidator] 검증 실패: Error {report.Errors.Count}건, Warning {report.Warnings.Count}건 " +
                $"(로드된 능력 {report.LoadedAbilityCount}행, 출시 대상 바이블 {report.ReleaseTargetBibleCount}종)");
            for (int i = 0; i < report.Errors.Count; i++)
            {
                sb.Append("  - ").AppendLine(report.Errors[i].FormatMessage());
            }

            Debug.LogError(sb.ToString());
        }
    }
}
#endif
