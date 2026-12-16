using System;

public static class TutorialTextFormatter
{
    public static string GetBibleStepTemplate(
        BibleTutorialStep step,
        int equippedSlotIndex)
    {
        switch (step)
        {
            case BibleTutorialStep.OpenMenu:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_1", "Press {GLYPH:Player/Menu} to open the menu.");
                return ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetMenuGlyphToken());
            }

            case BibleTutorialStep.OpenBibleSubMenu:
                return FindLocalizedString("TXT_TUTO_BIBLE_STEP_2", "Open the Bible menu.");

            case BibleTutorialStep.SelectHolyRay:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_3", "Select {item}.");
                string itemName = FindLocalizedString("ITEM_NAME_25", "Holy Ray");
                return template.Replace("{item}", itemName);
            }

            case BibleTutorialStep.EquipDirection:
                return FindLocalizedString("TXT_TUTO_BIBLE_STEP_4", "Equip it to any direction slot.");

            case BibleTutorialStep.ExitSubMenu:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_5", "Press {GLYPH:UI/Cancle} to return to the previous screen.");
                return ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetCancelGlyphToken());
            }

            case BibleTutorialStep.CloseMenu:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_6", "Press {GLYPH:UI/Cancle} to close the menu.");
                return ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetCancelGlyphToken());
            }

            case BibleTutorialStep.HoldCast:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_7", "Hold {GLYPH:Player/Bible} to begin casting.");
                return ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetBibleCastGlyphToken());
            }

            case BibleTutorialStep.CastDirection:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_8", "While holding {GLYPH:Player/Bible}, press {dir} to cast.");
                template = ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetBibleCastGlyphToken());
                string dir = GetDirectionTemplate(equippedSlotIndex);
                return template.Replace("{dir}", dir);
            }

            default:
                return string.Empty;
        }
    }

    public static string GetBibleStepText(
        BibleTutorialStep step,
        int equippedSlotIndex,
        TutorialDeviceKind device)
    {
        string template = GetBibleStepTemplate(step, equippedSlotIndex);
        return FormatWithGlyphs(template, device);
    }

    public static string GetDirectionTemplate(int equippedSlotIndex)
    {
        string baseDir = GetBaseDirectionLabel(equippedSlotIndex);
        string dirToken = TutorialBindingFormatter.GetDirectionGlyphToken(equippedSlotIndex);
        if (!string.IsNullOrEmpty(dirToken))
        {
            return $"{baseDir} {dirToken}";
        }

        return baseDir;
    }

    public static string GetDirectionText(int equippedSlotIndex, TutorialDeviceKind device)
    {
        string baseDir = GetBaseDirectionLabel(equippedSlotIndex);
        string dirGlyph = TutorialBindingFormatter.GetDirectionGlyph(equippedSlotIndex, device, string.Empty);
        if (!string.IsNullOrEmpty(dirGlyph))
        {
            return $"{baseDir} {dirGlyph}";
        }

        return baseDir;
    }

    public static string GetVideoConfirmTemplate()
    {
        string template = FindLocalizedString("TXT_TUTO_VIDEO_CONFIRM", "Press {GLYPH:UI/Confirm} to continue.");
        return ReplaceLegacyKeyPlaceholder(template, TutorialBindingFormatter.GetConfirmGlyphToken());
    }

    public static string GetVideoConfirmText(TutorialDeviceKind device)
    {
        string template = GetVideoConfirmTemplate();
        return FormatWithGlyphs(template, device);
    }

    private static string GetBaseDirectionLabel(int equippedSlotIndex)
    {
        switch (equippedSlotIndex)
        {
            case 0:
                return FindLocalizedString("TXT_TUTO_DIR_UP", "Up (↑)");
            case 1:
                return FindLocalizedString("TXT_TUTO_DIR_RIGHT", "Right (→)");
            case 2:
                return FindLocalizedString("TXT_TUTO_DIR_DOWN", "Down (↓)");
            case 3:
                return FindLocalizedString("TXT_TUTO_DIR_LEFT", "Left (←)");
            default:
                return FindLocalizedString("TXT_TUTO_DIR_UP", "Up (↑)");
        }
    }

    private static string ReplaceLegacyKeyPlaceholder(string template, string replacement)
    {
        if (string.IsNullOrEmpty(template) || string.IsNullOrEmpty(replacement))
        {
            return template ?? string.Empty;
        }

        // Handle legacy "[{key}]" first so sprites are never wrapped in stray square brackets.
        if (template.IndexOf("[{key}]", StringComparison.Ordinal) >= 0)
        {
            template = template.Replace("[{key}]", replacement);
        }

        if (template.IndexOf("{key}", StringComparison.Ordinal) >= 0)
        {
            template = template.Replace("{key}", replacement);
        }

        return template;
    }

    private static string FormatWithGlyphs(string template, TutorialDeviceKind device)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        InputGlyphManager glyphManager = InputGlyphManager.EnsureInstance();
        if (glyphManager != null)
        {
            return glyphManager.FormatTextWithGlyphs(template, TutorialBindingFormatter.ToGlyphDeviceType(device));
        }

        return template;
    }

    private static string FindLocalizedString(string enumName, string fallback)
    {
        if (string.IsNullOrEmpty(enumName))
        {
            return fallback;
        }

        Parser parser = Parser.Instance;
        if (parser != null &&
            parser.strings != null &&
            parser.strings.Count > 0 &&
            Enum.TryParse(enumName, out EStringType enumValue) &&
            parser.strings.Exists(x => x != null && x.stringType == enumValue))
        {
            string value = parser.FindStringByEnum(enumName);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return fallback;
    }
}
