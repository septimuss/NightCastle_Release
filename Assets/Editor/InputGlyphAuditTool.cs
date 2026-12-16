#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public static class InputGlyphAuditTool
{
    private const string ActionMapsAssetPath = "Assets/Resources/InputActions/ActionMaps.inputactions";
    private const string FontImageAssetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset";

    private static readonly HashSet<string> NavigationTargetActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "UI/Confirm",
        "UI/Cancle",
        "UI/Navigate",
        "Map/Navigate",
        "Map/ZoomIn",
        "Map/ZoomOut",
        "Map/Cancle",
        "ChapelSelection/Navigate",
        "ChapelSelection/Confirm",
        "ChapelSelection/Cancle",
    };

    private static readonly HashSet<string> SkippedAliasAuditKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "keyboard/digit0",
        "keyboard/digit1",
        "keyboard/digit2",
        "keyboard/digit3",
        "keyboard/digit4",
        "keyboard/digit5",
        "keyboard/digit6",
        "keyboard/digit7",
        "keyboard/digit8",
        "keyboard/digit9",
        "keyboard/numpadenter",
    };

    private sealed class AuditRecord
    {
        public string NormalizedPath;
        public string[] ExpectedCandidates;
        public string MatchedSpriteName;
        public bool IsInActionMaps;
        public bool IsInNavigationTargets;
        public readonly SortedSet<string> SourceActions = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    [MenuItem("Tools/Night Castle/Audit Input Glyphs")]
    public static void RunAudit()
    {
        InputActionAsset actionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionMapsAssetPath);
        if (actionAsset == null)
        {
            Debug.LogError($"[InputGlyphAudit] ActionMaps asset not found at '{ActionMapsAssetPath}'.");
            return;
        }

        TMP_SpriteAsset spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(FontImageAssetPath);
        if (spriteAsset == null)
        {
            spriteAsset = TMP_Settings.defaultSpriteAsset;
        }

        if (spriteAsset == null)
        {
            Debug.LogError($"[InputGlyphAudit] TMP_SpriteAsset not found at '{FontImageAssetPath}' and TMP_Settings.defaultSpriteAsset is null.");
            return;
        }

        HashSet<string> registeredSprites = CollectRegisteredSprites(spriteAsset, out List<string> registeredOrdered);
        Dictionary<string, AuditRecord> records = new Dictionary<string, AuditRecord>(StringComparer.OrdinalIgnoreCase);

        // 1. Collect all bindings from ActionMaps.inputactions
        CollectActionMapBindings(actionAsset, records);

        // 2. Collect all supported rebindable keys from InputGlyphManager's mapping table
        foreach (var kvp in InputGlyphManager.SpriteMappingTable)
        {
            if (SkippedAliasAuditKeys.Contains(kvp.Key))
            {
                continue;
            }

            AuditRecord rec = GetOrCreateRecord(records, kvp.Key);
            if (rec.ExpectedCandidates == null)
            {
                rec.ExpectedCandidates = kvp.Value;
            }
        }

        // 3. Classify into 3 categories
        List<AuditRecord> matched = new List<AuditRecord>();
        List<AuditRecord> missing = new List<AuditRecord>();
        List<AuditRecord> unmapped = new List<AuditRecord>();

        foreach (AuditRecord rec in records.Values.OrderBy(r => r.NormalizedPath, StringComparer.OrdinalIgnoreCase))
        {
            if (rec.ExpectedCandidates == null || rec.ExpectedCandidates.Length == 0)
            {
                unmapped.Add(rec);
                continue;
            }

            string foundSprite = null;
            for (int i = 0; i < rec.ExpectedCandidates.Length; i++)
            {
                if (registeredSprites.Contains(rec.ExpectedCandidates[i]))
                {
                    foundSprite = rec.ExpectedCandidates[i];
                    break;
                }
            }

            if (foundSprite != null)
            {
                rec.MatchedSpriteName = foundSprite;
                matched.Add(rec);
            }
            else
            {
                missing.Add(rec);
            }
        }

        List<AuditRecord> missingNav = missing.Where(r => r.IsInNavigationTargets).ToList();
        List<AuditRecord> missingOtherActionMaps = missing.Where(r => r.IsInActionMaps && !r.IsInNavigationTargets).ToList();
        List<AuditRecord> missingRebindOnly = missing.Where(r => !r.IsInActionMaps).ToList();

        // 4. Build readable report
        StringBuilder sb = new StringBuilder(4096);
        sb.AppendLine("============================================================");
        sb.AppendLine("[Night Castle] Input Glyph Audit Report");
        sb.AppendLine($"ActionMaps : {ActionMapsAssetPath}");
        sb.AppendLine($"SpriteAsset: {AssetDatabase.GetAssetPath(spriteAsset)} (Registered: {registeredOrdered.Count})");
        sb.AppendLine($"Summary    : Matched={matched.Count} | Missing={missing.Count} (Nav={missingNav.Count}, OtherActions={missingOtherActionMaps.Count}, Rebindable={missingRebindOnly.Count}) | Unmapped={unmapped.Count}");
        sb.AppendLine("============================================================");

        // Category 1: Matched
        sb.AppendLine();
        sb.AppendLine($"[1. 정상 매칭] ({matched.Count}건)");
        for (int i = 0; i < matched.Count; i++)
        {
            AuditRecord rec = matched[i];
            string note = BuildAliasNote(rec);
            string sources = rec.SourceActions.Count > 0 ? $"  <-- [{string.Join(", ", rec.SourceActions)}]" : "  (Rebindable)";
            sb.AppendLine($"  - {rec.NormalizedPath} -> {rec.MatchedSpriteName}{note}{sources}");
        }

        // Category 2: Missing Sprites (Action Needed)
        sb.AppendLine();
        sb.AppendLine($"[2. 누락된 스프라이트 (작업 필요)] ({missing.Count}건)");

        sb.AppendLine($"  -- (2-A) 네비게이션 대상 액션 기본 바인딩 누락 ({missingNav.Count}건) --");
        if (missingNav.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingNav.Count; i++)
            {
                AuditRecord rec = missingNav[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath}, actions: {string.Join(", ", rec.SourceActions)})");
            }
        }

        sb.AppendLine($"  -- (2-B) 기타 ActionMaps 기본 바인딩 누락 ({missingOtherActionMaps.Count}건) --");
        if (missingOtherActionMaps.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingOtherActionMaps.Count; i++)
            {
                AuditRecord rec = missingOtherActionMaps[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath}, actions: {string.Join(", ", rec.SourceActions)})");
            }
        }

        sb.AppendLine($"  -- (2-C) 리바인딩 허용 키 누락 ({missingRebindOnly.Count}건) --");
        if (missingRebindOnly.Count == 0)
        {
            sb.AppendLine("    (없음)");
        }
        else
        {
            for (int i = 0; i < missingRebindOnly.Count; i++)
            {
                AuditRecord rec = missingRebindOnly[i];
                sb.AppendLine($"    * {rec.ExpectedCandidates[0]}  (path: {rec.NormalizedPath})");
            }
        }

        if (missing.Count > 0)
        {
            List<string> uniqueMissingNames = missing
                .Select(r => r.ExpectedCandidates[0])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            sb.AppendLine($"  -- font_image.asset 추가 필요 이름 요약 ({uniqueMissingNames.Count}개) --");
            sb.AppendLine("    " + string.Join(", ", uniqueMissingNames));
        }

        // Category 3: Unmapped Paths
        sb.AppendLine();
        sb.AppendLine($"[3. 매핑 테이블 미등록 경로] ({unmapped.Count}건)");
        if (unmapped.Count == 0)
        {
            sb.AppendLine("  (없음)");
        }
        else
        {
            for (int i = 0; i < unmapped.Count; i++)
            {
                AuditRecord rec = unmapped[i];
                sb.AppendLine($"  - {rec.NormalizedPath}  (actions: {string.Join(", ", rec.SourceActions)})");
            }
        }

        // Registered sprite table reference
        sb.AppendLine();
        sb.AppendLine($"[참고: font_image.asset spriteCharacterTable 등록 목록] ({registeredOrdered.Count}개)");
        sb.AppendLine("  " + string.Join(", ", registeredOrdered));

        if (missing.Count == 0 && unmapped.Count == 0)
        {
            Debug.Log(sb.ToString());
        }
        else
        {
            Debug.LogWarning(sb.ToString());
        }
    }

    private static HashSet<string> CollectRegisteredSprites(TMP_SpriteAsset spriteAsset, out List<string> orderedNames)
    {
        HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
        orderedNames = new List<string>();

        if (spriteAsset.spriteCharacterTable == null)
        {
            return set;
        }

        for (int i = 0; i < spriteAsset.spriteCharacterTable.Count; i++)
        {
            TMP_SpriteCharacter ch = spriteAsset.spriteCharacterTable[i];
            if (ch == null || string.IsNullOrEmpty(ch.name))
            {
                continue;
            }

            if (set.Add(ch.name))
            {
                orderedNames.Add(ch.name);
            }
        }

        return set;
    }

    private static void CollectActionMapBindings(InputActionAsset asset, Dictionary<string, AuditRecord> records)
    {
        foreach (InputActionMap map in asset.actionMaps)
        {
            foreach (InputAction action in map.actions)
            {
                string fullActionPath = map.name + "/" + action.name;
                bool isNavTarget = NavigationTargetActions.Contains(fullActionPath);
                var bindings = action.bindings;

                for (int i = 0; i < bindings.Count; i++)
                {
                    InputBinding binding = bindings[i];

                    if (binding.isComposite)
                    {
                        int partEnd = i;
                        string upNorm = null;
                        string downNorm = null;
                        string leftNorm = null;
                        string rightNorm = null;
                        List<string> partNorms = new List<string>(4);

                        for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                        {
                            partEnd = j;
                            InputBinding part = bindings[j];
                            if (string.IsNullOrEmpty(part.effectivePath))
                            {
                                continue;
                            }

                            string norm = InputGlyphManager.NormalizeBindingPath(part.effectivePath);
                            partNorms.Add(norm);

                            if (string.Equals(part.name, "up", StringComparison.OrdinalIgnoreCase)) upNorm = norm;
                            else if (string.Equals(part.name, "down", StringComparison.OrdinalIgnoreCase)) downNorm = norm;
                            else if (string.Equals(part.name, "left", StringComparison.OrdinalIgnoreCase)) leftNorm = norm;
                            else if (string.Equals(part.name, "right", StringComparison.OrdinalIgnoreCase)) rightNorm = norm;
                        }

                        i = partEnd;

                        bool isStandardArrows =
                            string.Equals(upNorm, "keyboard/uparrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(downNorm, "keyboard/downarrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(leftNorm, "keyboard/leftarrow", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(rightNorm, "keyboard/rightarrow", StringComparison.OrdinalIgnoreCase);

                        if (isStandardArrows)
                        {
                            AuditRecord compRec = GetOrCreateRecord(records, InputGlyphManager.StandardArrowCompositeAuditKey);
                            compRec.ExpectedCandidates = new[] { InputGlyphManager.StandardArrowCompositeSpriteName };
                            compRec.IsInActionMaps = true;
                            if (isNavTarget) compRec.IsInNavigationTargets = true;
                            compRec.SourceActions.Add(fullActionPath);
                        }
                        else
                        {
                            // Non-standard or partial directional composite (e.g. Player/Move left/right): audit individual keys
                            for (int p = 0; p < partNorms.Count; p++)
                            {
                                RegisterBindingRecord(records, partNorms[p], fullActionPath, isNavTarget);
                            }
                        }

                        continue;
                    }

                    if (binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath))
                    {
                        continue;
                    }

                    string normalized = InputGlyphManager.NormalizeBindingPath(binding.effectivePath);
                    RegisterBindingRecord(records, normalized, fullActionPath, isNavTarget);
                }
            }
        }
    }

    private static void RegisterBindingRecord(
        Dictionary<string, AuditRecord> records,
        string normalizedPath,
        string fullActionPath,
        bool isNavTarget)
    {
        if (string.IsNullOrEmpty(normalizedPath))
        {
            return;
        }

        AuditRecord rec = GetOrCreateRecord(records, normalizedPath);
        rec.IsInActionMaps = true;
        if (isNavTarget)
        {
            rec.IsInNavigationTargets = true;
        }

        rec.SourceActions.Add(fullActionPath);
        if (rec.ExpectedCandidates == null &&
            InputGlyphManager.TryGetExpectedSpriteCandidates(normalizedPath, out string[] candidates))
        {
            rec.ExpectedCandidates = candidates;
        }
    }

    private static AuditRecord GetOrCreateRecord(Dictionary<string, AuditRecord> records, string normalizedPath)
    {
        if (!records.TryGetValue(normalizedPath, out AuditRecord rec))
        {
            rec = new AuditRecord { NormalizedPath = normalizedPath };
            records[normalizedPath] = rec;
        }
        return rec;
    }

    private static string BuildAliasNote(AuditRecord rec)
    {
        if (rec.ExpectedCandidates == null || rec.ExpectedCandidates.Length <= 1)
        {
            return string.Empty;
        }

        if (!string.Equals(rec.MatchedSpriteName, rec.ExpectedCandidates[0], StringComparison.Ordinal))
        {
            if (string.Equals(rec.NormalizedPath, "keyboard/equals", StringComparison.OrdinalIgnoreCase))
            {
                return $" [기존 에셋 별칭 매칭 / 표준명: {rec.ExpectedCandidates[0]} - key_+ 그림이 '=' 키 표기와 일치하는지 확인 필요]";
            }

            return $" [기존 에셋 별칭 매칭 / 표준명: {rec.ExpectedCandidates[0]}]";
        }

        return string.Empty;
    }
}
#endif
