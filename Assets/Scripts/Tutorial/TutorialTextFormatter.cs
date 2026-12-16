using System;

public static class TutorialTextFormatter
{
    public static string GetBibleStepText(
        BibleTutorialStep step,
        int equippedSlotIndex,
        TutorialDeviceKind device)
    {
        switch (step)
        {
            case BibleTutorialStep.OpenMenu:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_1", "Press [{key}] to open the menu.");
                string key = TutorialBindingFormatter.GetMenuKey(device);
                return template.Replace("{key}", key);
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
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_5", "Press [{key}] to return to the previous screen.");
                string key = TutorialBindingFormatter.GetCancelKey(device);
                return template.Replace("{key}", key);
            }

            case BibleTutorialStep.CloseMenu:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_6", "Press [{key}] to close the menu.");
                string key = TutorialBindingFormatter.GetCancelKey(device);
                return template.Replace("{key}", key);
            }

            case BibleTutorialStep.HoldCast:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_7", "Hold [{key}] to begin casting.");
                string key = TutorialBindingFormatter.GetBibleCastKey(device);
                return template.Replace("{key}", key);
            }

            case BibleTutorialStep.CastDirection:
            {
                string template = FindLocalizedString("TXT_TUTO_BIBLE_STEP_8", "While holding [{key}], press {dir} to cast.");
                string key = TutorialBindingFormatter.GetBibleCastKey(device);
                string dir = GetDirectionText(equippedSlotIndex, device);
                return template.Replace("{key}", key).Replace("{dir}", dir);
            }

            default:
                return string.Empty;
        }
    }

    public static string GetDirectionText(int equippedSlotIndex, TutorialDeviceKind device)
    {
        string baseDir;
        switch (equippedSlotIndex)
        {
            case 0:
                baseDir = FindLocalizedString("TXT_TUTO_DIR_UP", "Up (↑)");
                break;
            case 1:
                baseDir = FindLocalizedString("TXT_TUTO_DIR_RIGHT", "Right (→)");
                break;
            case 2:
                baseDir = FindLocalizedString("TXT_TUTO_DIR_DOWN", "Down (↓)");
                break;
            case 3:
                baseDir = FindLocalizedString("TXT_TUTO_DIR_LEFT", "Left (←)");
                break;
            default:
                baseDir = FindLocalizedString("TXT_TUTO_DIR_UP", "Up (↑)");
                break;
        }

        string dirKey = TutorialBindingFormatter.GetDirectionKey(equippedSlotIndex, device, string.Empty);
        if (!string.IsNullOrEmpty(dirKey))
        {
            return $"{baseDir} [{dirKey}]";
        }

        return baseDir;
    }

    public static string GetVideoConfirmText(TutorialDeviceKind device)
    {
        string template = FindLocalizedString("TXT_TUTO_VIDEO_CONFIRM", "Press [{key}] to continue.");
        string key = TutorialBindingFormatter.GetConfirmKey(device);
        return template.Replace("{key}", key);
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
