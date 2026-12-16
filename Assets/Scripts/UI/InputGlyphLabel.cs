using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class InputGlyphLabel : MonoBehaviour
{
    [Serializable]
    public struct GlyphEntry
    {
        [Tooltip("Full action paths in 'Map/Action' format. Leave empty for localized text only.")]
        public string[] actionPaths;

        [Tooltip("Separator used when multiple actionPaths are rendered in the same entry (e.g. ' / ').")]
        public string actionSeparator;

        [Tooltip("EStringType key in StringText.csv. Leave empty for glyph only.")]
        public string localizationKey;

        [Tooltip("Fallback text used if Parser has not loaded the localizationKey.")]
        public string fallbackText;

        [Tooltip("Separator between glyph markup and localized label text when both are present.")]
        public string glyphLabelSeparator;

        [Tooltip("When true, renders localized label text before the glyph markup.")]
        public bool glyphAfterText;

        public static GlyphEntry ForAction(string actionPath, string localizationKey = null, string fallbackText = null, string glyphLabelSeparator = " ")
        {
            return new GlyphEntry
            {
                actionPaths = string.IsNullOrEmpty(actionPath) ? null : new[] { actionPath },
                actionSeparator = " / ",
                localizationKey = localizationKey,
                fallbackText = fallbackText,
                glyphLabelSeparator = glyphLabelSeparator ?? " ",
                glyphAfterText = false
            };
        }

        public static GlyphEntry ForActions(string[] actionPaths, string actionSeparator = " / ", string localizationKey = null, string fallbackText = null, string glyphLabelSeparator = " ")
        {
            return new GlyphEntry
            {
                actionPaths = actionPaths,
                actionSeparator = actionSeparator ?? " / ",
                localizationKey = localizationKey,
                fallbackText = fallbackText,
                glyphLabelSeparator = glyphLabelSeparator ?? " ",
                glyphAfterText = false
            };
        }

        public static GlyphEntry ForTextOnly(string localizationKey, string fallbackText = null)
        {
            return new GlyphEntry
            {
                actionPaths = null,
                actionSeparator = " / ",
                localizationKey = localizationKey,
                fallbackText = fallbackText,
                glyphLabelSeparator = " ",
                glyphAfterText = false
            };
        }
    }

    [SerializeField] private TMP_Text targetText;
    [SerializeField] private List<GlyphEntry> entries = new List<GlyphEntry>();
    [SerializeField] private string entrySeparator = "\n";
    [SerializeField] private List<GameObject> legacyStaticIcons = new List<GameObject>();

    private InputGlyphManager subscribedManager;
    private readonly StringBuilder builder = new StringBuilder(128);

    public TMP_Text TargetText => targetText;

    public static InputGlyphLabel AttachOrGet(TMP_Text target)
    {
        if (target == null)
        {
            return null;
        }

        InputGlyphLabel label = target.GetComponent<InputGlyphLabel>();
        if (label == null)
        {
            label = target.gameObject.AddComponent<InputGlyphLabel>();
        }

        label.targetText = target;
        return label;
    }

    private void Awake()
    {
        if (targetText == null)
        {
            TryGetComponent(out targetText);
        }
    }

    private void OnEnable()
    {
        if (targetText == null)
        {
            TryGetComponent(out targetText);
        }

        SubscribeEvents();
        DisableLegacyStaticIcons();
        Refresh();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    public void SetEntries(IReadOnlyList<GlyphEntry> newEntries, string newEntrySeparator = "\n", bool refreshNow = true)
    {
        entries.Clear();
        if (newEntries != null)
        {
            for (int i = 0; i < newEntries.Count; i++)
            {
                entries.Add(newEntries[i]);
            }
        }

        entrySeparator = newEntrySeparator ?? "\n";

        if (refreshNow)
        {
            DisableLegacyStaticIcons();
            Refresh();
        }
    }

    public void SetEntry(GlyphEntry singleEntry, bool refreshNow = true)
    {
        entries.Clear();
        entries.Add(singleEntry);
        entrySeparator = "\n";

        if (refreshNow)
        {
            DisableLegacyStaticIcons();
            Refresh();
        }
    }

    public void SetLegacyStaticIcons(params GameObject[] icons)
    {
        legacyStaticIcons.Clear();
        if (icons == null)
        {
            return;
        }

        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] != null)
            {
                legacyStaticIcons.Add(icons[i]);
            }
        }

        DisableLegacyStaticIcons();
    }

    public void Refresh()
    {
        if (this == null)
        {
            return;
        }

        if (targetText == null)
        {
            TryGetComponent(out targetText);
            if (targetText == null)
            {
                return;
            }
        }

        if (entries == null || entries.Count == 0)
        {
            return;
        }

        InputGlyphManager manager = EnsureSubscribedManager();
        if (targetText.spriteAsset == null && TMP_Settings.defaultSpriteAsset == null && manager != null)
        {
            TMP_SpriteAsset spriteAsset = manager.GetSpriteAsset();
            if (spriteAsset != null)
            {
                targetText.spriteAsset = spriteAsset;
            }
        }

        builder.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            if (i > 0)
            {
                builder.Append(entrySeparator);
            }

            AppendEntry(builder, entries[i], manager);
        }

        string rebuilt = builder.ToString();
        if (!string.Equals(targetText.text, rebuilt, StringComparison.Ordinal))
        {
            targetText.text = rebuilt;
        }
    }

    private void AppendEntry(StringBuilder sb, GlyphEntry entry, InputGlyphManager manager)
    {
        string glyphPart = BuildGlyphPart(entry, manager);
        string textPart = ResolveLocalizedText(entry.localizationKey, entry.fallbackText);

        bool hasGlyph = !string.IsNullOrEmpty(glyphPart);
        bool hasText = !string.IsNullOrEmpty(textPart);

        if (hasGlyph && hasText)
        {
            string sep = entry.glyphLabelSeparator ?? " ";
            if (entry.glyphAfterText)
            {
                sb.Append(textPart).Append(sep).Append(glyphPart);
            }
            else
            {
                sb.Append(glyphPart).Append(sep).Append(textPart);
            }
        }
        else if (hasGlyph)
        {
            sb.Append(glyphPart);
        }
        else if (hasText)
        {
            sb.Append(textPart);
        }
    }

    private static string BuildGlyphPart(GlyphEntry entry, InputGlyphManager manager)
    {
        if (entry.actionPaths == null || entry.actionPaths.Length == 0 || manager == null)
        {
            return string.Empty;
        }

        if (entry.actionPaths.Length == 1)
        {
            return manager.GetGlyphMarkup(entry.actionPaths[0]);
        }

        string actionSep = entry.actionSeparator ?? " / ";
        StringBuilder partBuilder = new StringBuilder(64);
        for (int i = 0; i < entry.actionPaths.Length; i++)
        {
            string path = entry.actionPaths[i];
            if (string.IsNullOrEmpty(path))
            {
                continue;
            }

            string glyph = manager.GetGlyphMarkup(path);
            if (string.IsNullOrEmpty(glyph))
            {
                continue;
            }

            if (partBuilder.Length > 0)
            {
                partBuilder.Append(actionSep);
            }

            partBuilder.Append(glyph);
        }

        return partBuilder.ToString();
    }

    private static string ResolveLocalizedText(string localizationKey, string fallbackText)
    {
        if (string.IsNullOrEmpty(localizationKey))
        {
            return fallbackText ?? string.Empty;
        }

        Parser parser = Parser.Instance;
        if (parser != null &&
            parser.strings != null &&
            parser.strings.Count > 0 &&
            Enum.TryParse(localizationKey, out EStringType enumValue))
        {
            StringText found = parser.strings.Find(x => x != null && x.stringType == enumValue);
            if (found != null && !string.IsNullOrEmpty(found.stringText))
            {
                return found.stringText.Trim();
            }
        }

        return fallbackText ?? string.Empty;
    }

    private void DisableLegacyStaticIcons()
    {
        if (legacyStaticIcons == null || legacyStaticIcons.Count == 0)
        {
            return;
        }

        for (int i = 0; i < legacyStaticIcons.Count; i++)
        {
            GameObject icon = legacyStaticIcons[i];
            if (icon != null && icon.activeSelf)
            {
                icon.SetActive(false);
            }
        }
    }

    private void SubscribeEvents()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
        Parser.OnLanguageChanged += HandleLanguageChanged;

        InputGlyphManager.OnManagerInitialized -= HandleManagerInitialized;
        InputGlyphManager.OnManagerInitialized += HandleManagerInitialized;

        EnsureSubscribedManager();
    }

    private void UnsubscribeEvents()
    {
        Parser.OnLanguageChanged -= HandleLanguageChanged;
        InputGlyphManager.OnManagerInitialized -= HandleManagerInitialized;

        if (subscribedManager != null)
        {
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager = null;
        }
    }

    private InputGlyphManager EnsureSubscribedManager()
    {
        if (subscribedManager != null)
        {
            return subscribedManager;
        }

        InputGlyphManager manager = InputGlyphManager.EnsureInstance();
        if (manager != null && isActiveAndEnabled)
        {
            subscribedManager = manager;
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        return manager;
    }

    private void HandleManagerInitialized(InputGlyphManager manager)
    {
        if (this == null || !isActiveAndEnabled || manager == null)
        {
            return;
        }

        if (subscribedManager != manager)
        {
            if (subscribedManager != null)
            {
                subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            }

            subscribedManager = manager;
            subscribedManager.OnGlyphsChanged -= HandleGlyphsChanged;
            subscribedManager.OnGlyphsChanged += HandleGlyphsChanged;
        }

        Refresh();
    }

    private void HandleGlyphsChanged()
    {
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        Refresh();
    }

    private void HandleLanguageChanged(int language)
    {
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        Refresh();
    }
}
