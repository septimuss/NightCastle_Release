#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

namespace NightCastle.Editor.Localization
{
    public static class LocalizationExporter
    {
        private const string MenuPath = "Tools/Localization/1. Export Per-Language CSVs";

        public sealed class ExportResult
        {
            public bool Success;
            public int LanguageCount;
            public int StringRowCount;
            public int DialogRowCount;
            public int FilesWritten;
            public int FilesUnchanged;
            public readonly List<string> OutputAssetPaths = new List<string>();
            public readonly List<string> Errors = new List<string>();
        }

        private sealed class PendingOutputFile
        {
            public string AssetPath;
            public string FullPath;
            public string Content;
        }

        [NCCommand("loc.export", "Localization", "언어별 CSV 내보내기", NCTab.Routine, NCAction.Generate,
            "통합 StringText와 DialogText에서 언어별 파일을 생성합니다. 기존 분리본은 갱신됩니다.", 10, Legacy = MenuPath)]
        public static void ExportPerLanguageCsvsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LocalizationExporter] Play Mode에서는 실행할 수 없습니다. Edit Mode에서 다시 실행하세요.");
                return;
            }

            string projectRoot = LocalizationPipelinePaths.GetProjectRoot();
            ExportResult result = Export(projectRoot);

            if (!result.Success)
            {
                StringBuilder errSb = new StringBuilder();
                errSb.AppendLine($"[LocalizationExporter] 분리 실패 (오류 {result.Errors.Count}건) — 기존 산출물은 수정되지 않았습니다.");
                for (int i = 0; i < result.Errors.Count; i++)
                {
                    errSb.AppendLine($"  - {result.Errors[i]}");
                }
                Debug.LogError(errSb.ToString());
                return;
            }

            if (result.FilesWritten > 0)
            {
                AssetDatabase.Refresh();
            }

            Debug.Log(
                $"[LocalizationExporter] 언어별 CSV 분리 완료.\n" +
                $"- 언어 수: {result.LanguageCount}개, StringText: {result.StringRowCount}행, DialogText: {result.DialogRowCount}행\n" +
                $"- 갱신 파일: {result.FilesWritten}개, 변경 없음(동일): {result.FilesUnchanged}개\n" +
                $"- 출력 경로: {LocalizationPipelinePaths.OutputLocalizationRootAssetPath}/{{Code}}/");
        }

        public static ExportResult Export(string projectRoot)
        {
            ExportResult result = new ExportResult();

            // 1. LanguageConfig.csv 로드
            if (!LanguageConfigLoader.TryLoad(projectRoot, out List<LanguageConfigEntry> languages, result.Errors))
            {
                return result;
            }

            // 2. 통합 원본 StringText.csv / DialogText.csv 파싱 (오류 시 즉시 중단, 쓰기 전 전수 검증)
            string stringSourceFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.SourceStringTextAssetPath);
            string dialogSourceFullPath = LocalizationPipelinePaths.ToFullPath(
                projectRoot,
                LocalizationPipelinePaths.SourceDialogTextAssetPath);

            bool stringParsed = PipeTableParser.TryParseFile(
                stringSourceFullPath,
                LocalizationPipelinePaths.SourceStringTextAssetPath,
                out PipeTable stringTable,
                result.Errors);

            bool dialogParsed = PipeTableParser.TryParseFile(
                dialogSourceFullPath,
                LocalizationPipelinePaths.SourceDialogTextAssetPath,
                out PipeTable dialogTable,
                result.Errors);

            if (!stringParsed || !dialogParsed)
            {
                return result;
            }

            // 3. 헤더 이름 기반 열 매핑 (열 번호 하드코딩 금지)
            int strIndexCol = RequireColumn(stringTable, "Index", result.Errors);
            int strEnumCol = RequireColumn(stringTable, "Enum", result.Errors);

            int dlgIndexCol = RequireColumn(dialogTable, "Index", result.Errors);
            int dlgGroupCol = RequireColumn(dialogTable, "GroupID", result.Errors);
            int dlgCharCol = RequireColumn(dialogTable, "CharacterID", result.Errors);
            int dlgEmotionCol = RequireColumn(dialogTable, "Emotion", result.Errors);

            Dictionary<string, int> stringLangCols = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> dialogLangCols = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < languages.Count; i++)
            {
                string code = languages[i].Code;
                stringLangCols[code] = RequireColumn(stringTable, code, result.Errors);
                dialogLangCols[code] = RequireColumn(dialogTable, code, result.Errors);
            }

            if (result.Errors.Count > 0)
            {
                return result;
            }

            // 4. 모든 산출물 버퍼를 메모리에서 먼저 생성·검증 (오류 시 기존 산출물 보호)
            List<PendingOutputFile> pendingFiles = new List<PendingOutputFile>(languages.Count * 2);

            for (int i = 0; i < languages.Count; i++)
            {
                string code = languages[i].Code;

                string stringOutputContent = BuildStringTextOutput(
                    stringTable,
                    strIndexCol,
                    strEnumCol,
                    stringLangCols[code],
                    code,
                    result.Errors);

                string dialogOutputContent = BuildDialogTextOutput(
                    dialogTable,
                    dlgIndexCol,
                    dlgGroupCol,
                    dlgCharCol,
                    dlgEmotionCol,
                    dialogLangCols[code],
                    code,
                    result.Errors);

                string stringAssetPath = LocalizationPipelinePaths.GetPerLanguageStringTextAssetPath(code);
                pendingFiles.Add(new PendingOutputFile
                {
                    AssetPath = stringAssetPath,
                    FullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, stringAssetPath),
                    Content = stringOutputContent
                });

                string dialogAssetPath = LocalizationPipelinePaths.GetPerLanguageDialogTextAssetPath(code);
                pendingFiles.Add(new PendingOutputFile
                {
                    AssetPath = dialogAssetPath,
                    FullPath = LocalizationPipelinePaths.ToFullPath(projectRoot, dialogAssetPath),
                    Content = dialogOutputContent
                });
            }

            if (result.Errors.Count > 0)
            {
                return result;
            }

            // 5. 오류가 0건일 때만 UTF-8 without BOM + LF로 결정론적 출력
            for (int i = 0; i < pendingFiles.Count; i++)
            {
                PendingOutputFile pending = pendingFiles[i];
                bool changed = LocalizationFileIO.WriteUtf8NoBomIfChanged(
                    pending.FullPath,
                    pending.Content,
                    normalizeLineEndingsToLf: true);

                result.OutputAssetPaths.Add(pending.AssetPath);
                if (changed)
                {
                    result.FilesWritten++;
                }
                else
                {
                    result.FilesUnchanged++;
                }
            }

            result.Success = true;
            result.LanguageCount = languages.Count;
            result.StringRowCount = stringTable.Rows.Count;
            result.DialogRowCount = dialogTable.Rows.Count;
            return result;
        }

        private static int RequireColumn(PipeTable table, string headerName, List<string> errors)
        {
            int col = table.GetColumnIndex(headerName);
            if (col < 0)
            {
                errors.Add($"[{table.SourceLabel}:L1] 필수 헤더 열 '{headerName}'을(를) 찾을 수 없습니다.");
            }
            return col;
        }

        private static string BuildStringTextOutput(
            PipeTable source,
            int indexCol,
            int enumCol,
            int langCol,
            string languageCode,
            List<string> errors)
        {
            StringBuilder sb = new StringBuilder(Math.Max(1024, source.Rows.Count * 64));
            sb.Append("Index|Enum|Text\n");

            for (int i = 0; i < source.Rows.Count; i++)
            {
                PipeTableRow row = source.Rows[i];
                string indexVal = row.Cells[indexCol];
                string enumVal = row.Cells[enumCol];
                string textVal = row.Cells[langCol];

                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "Index", indexVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "Enum", enumVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, languageCode, textVal, errors);

                sb.Append(indexVal).Append('|')
                  .Append(enumVal).Append('|')
                  .Append(textVal).Append('\n');
            }

            return sb.ToString();
        }

        private static string BuildDialogTextOutput(
            PipeTable source,
            int indexCol,
            int groupCol,
            int charCol,
            int emotionCol,
            int langCol,
            string languageCode,
            List<string> errors)
        {
            StringBuilder sb = new StringBuilder(Math.Max(2048, source.Rows.Count * 96));
            sb.Append("Index|GroupID|CharacterID|Emotion|Text\n");

            for (int i = 0; i < source.Rows.Count; i++)
            {
                PipeTableRow row = source.Rows[i];
                string indexVal = row.Cells[indexCol];
                string groupVal = row.Cells[groupCol];
                string charVal = row.Cells[charCol];
                string emotionVal = row.Cells[emotionCol];
                string textVal = row.Cells[langCol];

                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "Index", indexVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "GroupID", groupVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "CharacterID", charVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, "Emotion", emotionVal, errors);
                ValidateSafeOutputCell(source.SourceLabel, row.LineNumber, languageCode, textVal, errors);

                sb.Append(indexVal).Append('|')
                  .Append(groupVal).Append('|')
                  .Append(charVal).Append('|')
                  .Append(emotionVal).Append('|')
                  .Append(textVal).Append('\n');
            }

            return sb.ToString();
        }

        private static void ValidateSafeOutputCell(
            string sourceLabel,
            int lineNumber,
            string columnName,
            string value,
            List<string> errors)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0)
            {
                errors.Add($"[{sourceLabel}:L{lineNumber}][{columnName}] 셀 내부에 허용되지 않는 개행 문자가 포함되어 있습니다.");
            }

            if (value.IndexOf('|') >= 0)
            {
                errors.Add($"[{sourceLabel}:L{lineNumber}][{columnName}] 셀 내부에 파이프('|') 문자가 포함되어 있습니다.");
            }
        }
    }
}
#endif
