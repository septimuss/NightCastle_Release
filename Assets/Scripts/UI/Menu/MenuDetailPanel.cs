using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

public class MenuDetailPanel : MonoBehaviour
{
    private const string ColorUp = "#6BFF7B";
    private const string ColorDown = "#FF6B6B";
    private const string ColorNeutral = "#B0B8C8";
    private const string ColorMain = "#FFD866";
    private const string ColorSub = "#7AD7FF";

    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private GameObject statBlockRoot;
    [SerializeField] private TMP_Text statLinesText;
    [SerializeField] private TMP_Text keyGuideConfirmText;
    [SerializeField] private TMP_Text keyGuideCancelText;

    private readonly StringBuilder sb = new StringBuilder(256);
    private InputGlyphLabel confirmGlyphLabel;
    private InputGlyphLabel cancelGlyphLabel;
    private bool keyGuidesInitialized;

    private Item currentItem;
    private string currentTabNameKey;
    private string currentTabDescKey;

    private void Awake()
    {
        EnsureKeyGuides();
    }

    public void EnsureKeyGuides()
    {
        if (keyGuidesInitialized)
        {
            return;
        }

        if (keyGuideConfirmText != null)
        {
            confirmGlyphLabel = InputGlyphLabel.AttachOrGet(keyGuideConfirmText);
            confirmGlyphLabel.SetEntries(new[]
            {
                InputGlyphLabel.GlyphEntry.ForAction("UI/Confirm", "KEY_CONFIRM", "Confirm", "  ")
            }, "\n", refreshNow: false);
        }

        if (keyGuideCancelText != null)
        {
            cancelGlyphLabel = InputGlyphLabel.AttachOrGet(keyGuideCancelText);
            cancelGlyphLabel.SetEntries(new[]
            {
                InputGlyphLabel.GlyphEntry.ForAction("UI/Cancle", "KEY_CANCEL", "Cancel", "  ")
            }, "\n", refreshNow: false);
        }

        keyGuidesInitialized = true;
    }

    public void RefreshKeyGuides()
    {
        EnsureKeyGuides();
        confirmGlyphLabel?.Refresh();
        cancelGlyphLabel?.Refresh();
    }

    public void RefreshLocalization()
    {
        RefreshKeyGuides();

        if (currentItem != null)
        {
            ShowItem(currentItem);
        }
        else if (!string.IsNullOrEmpty(currentTabNameKey) || !string.IsNullOrEmpty(currentTabDescKey))
        {
            ShowTabPreview(currentTabNameKey, currentTabDescKey);
        }
    }

    public void ShowTabPreview(string nameEnumKey, string descEnumKey)
    {
        currentItem = null;
        currentTabNameKey = nameEnumKey;
        currentTabDescKey = descEnumKey;

        SetLocalizedGlyphText(nameText, nameEnumKey);
        SetLocalizedGlyphText(descText, descEnumKey);
        HideStatBlock();
    }

    public void ShowItem(Item item)
    {
        currentTabNameKey = null;
        currentTabDescKey = null;
        currentItem = item;

        if (item == null || item.itemId == 0)
        {
            Clear();
            return;
        }

        SetLocalizedGlyphText(nameText, item.itemName.ToString());
        SetLocalizedGlyphText(descText, item.itemDesc.ToString());

        switch (item.itemType)
        {
            case EItemType.weapon:
                RenderWeaponStats(item, previewAsMain: true);
                break;

            case EItemType.bible:
                RenderBibleStats(item);
                break;

            default:
                HideStatBlock();
                break;
        }
    }

    public void ShowWeaponPreview(Item weapon, bool previewAsMain)
    {
        currentTabNameKey = null;
        currentTabDescKey = null;
        currentItem = weapon;

        if (weapon == null || weapon.itemId == 0)
        {
            Clear();
            return;
        }

        SetLocalizedGlyphText(nameText, weapon.itemName.ToString());
        SetLocalizedGlyphText(descText, weapon.itemDesc.ToString());
        RenderWeaponStats(weapon, previewAsMain);
    }

    public void Clear()
    {
        currentItem = null;
        currentTabNameKey = null;
        currentTabDescKey = null;

        ClearGlyphOrText(nameText);
        ClearGlyphOrText(descText);
        HideStatBlock();
    }

    private void RenderWeaponStats(Item weapon, bool previewAsMain)
    {
        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;
        if (db == null || parser == null)
        {
            HideStatBlock();
            return;
        }

        int level = db.GetWeaponLevel(weapon.itemId);
        int wAtk = 0;
        int wDef = 0;
        if (parser.weaponDict != null && parser.weaponDict.TryGetValue((weapon.itemId, level), out Weapon weaponData))
        {
            wAtk = weaponData.atkValue;
            wDef = weaponData.defValue;
        }

        int curWAtk = 0;
        int curWDef = 0;
        bool isMain = db.equippedWeapon != null && db.equippedWeapon.itemId == weapon.itemId;
        bool isSub = db.subEquippedWeapon != null && db.subEquippedWeapon.itemId == weapon.itemId;

        if (db.equippedWeapon != null &&
            db.equippedWeapon.itemId != 0 &&
            parser.weaponDict != null &&
            parser.weaponDict.TryGetValue((db.equippedWeapon.itemId, db.GetWeaponLevel(db.equippedWeapon.itemId)), out Weapon curWeaponData))
        {
            curWAtk = curWeaponData.atkValue;
            curWDef = curWeaponData.defValue;
        }

        int wDeltaAtk = previewAsMain ? (wAtk - curWAtk) : 0;
        int wDeltaDef = previewAsMain ? (wDef - curWDef) : 0;

        int curTotalAtk;
        int curTotalDef;
        int newTotalAtk;
        int newTotalDef;
        int totalDeltaAtk;
        int totalDeltaDef;

        if (previewAsMain)
        {
            var preview = db.PreviewWeaponEquipStats(weapon);
            curTotalAtk = preview.newAtk - preview.deltaAtk;
            curTotalDef = preview.newDef - preview.deltaDef;
            newTotalAtk = preview.newAtk;
            newTotalDef = preview.newDef;
            totalDeltaAtk = preview.deltaAtk;
            totalDeltaDef = preview.deltaDef;
        }
        else
        {
            curTotalAtk = db.playerStats.atk;
            curTotalDef = db.playerStats.def;
            newTotalAtk = curTotalAtk;
            newTotalDef = curTotalDef;
            totalDeltaAtk = 0;
            totalDeltaDef = 0;
        }

        string lblLevel = GetLocalized("LABEL_LEVEL", "Level");
        string lblAtk = GetLocalized("LABEL_ATK", "ATK");
        string lblDef = GetLocalized("LABEL_DEF", "DEF");

        sb.Clear();
        sb.Append(lblLevel).Append(": ").Append(level);
        if (isMain)
        {
            sb.Append("  <color=").Append(ColorMain).Append(">[")
              .Append(GetLocalized("LABEL_MAIN_WEAPON", "MAIN")).Append("]</color>");
        }
        else if (isSub)
        {
            sb.Append("  <color=").Append(ColorSub).Append(">[")
              .Append(GetLocalized("LABEL_SUB_WEAPON", "SUB")).Append("]</color>");
        }

        sb.Append('\n')
          .Append(lblAtk).Append(": ").Append(wAtk).Append("% ")
          .Append(FormatSignedPercentDelta(wDeltaAtk))
          .Append("   ")
          .Append(lblDef).Append(": ").Append(wDef).Append(' ').Append(FormatSignedDelta(wDeltaDef));

        sb.Append('\n')
          .Append(lblAtk).Append(' ').Append(curTotalAtk).Append(" → ")
          .Append("<color=").Append(GetDeltaColor(totalDeltaAtk)).Append('>').Append(newTotalAtk).Append("</color>")
          .Append("   ")
          .Append(lblDef).Append(' ').Append(curTotalDef).Append(" → ")
          .Append("<color=").Append(GetDeltaColor(totalDeltaDef)).Append('>').Append(newTotalDef).Append("</color>");

        ShowStatBlock(sb.ToString());
    }

    private void RenderBibleStats(Item bible)
    {
        DataBase db = DataBase.Instance;
        Parser parser = Parser.Instance;
        if (db == null || parser == null || parser.magicsDict == null)
        {
            HideStatBlock();
            return;
        }

        int level = db.GetBibleLevel(bible.itemId);
        if (!parser.magicsDict.TryGetValue((bible.itemId, level), out Magic magic))
        {
            if (!parser.magicsDict.TryGetValue((bible.itemId, 1), out magic))
            {
                HideStatBlock();
                return;
            }
        }

        string lblLevel = GetLocalized("LABEL_LEVEL", "Level");
        string lblCost = GetLocalized("LABEL_COST", "SP Cost");
        string lblDamage = GetLocalized("LABEL_DAMAGE_RATIO", "Damage");
        string lblAtk = GetLocalized("LABEL_ATK", "ATK");
        string lblDef = GetLocalized("LABEL_DEF", "DEF");
        string lblHpRec = GetLocalized("LABEL_HP_RECOVERY", "HP Heal");
        string lblSpRec = GetLocalized("LABEL_SP_RECOVERY", "SP Heal");
        string lblDuration = GetLocalized("LABEL_DURATION", "Duration");
        string lblTick = GetLocalized("LABEL_TICK", "Interval");

        sb.Clear();
        sb.Append(lblLevel).Append(": ").Append(level)
          .Append("   ")
          .Append(lblCost).Append(": ").Append(magic.cost);

        if (magic.damageRatio > 0f)
        {
            sb.Append('\n').Append(lblDamage).Append(": ")
              .Append(FormatPercent(magic.damageRatio));
        }

        if (!Mathf.Approximately(magic.atkRatio, 0f))
        {
            string sign = magic.atkRatio > 0f ? "+" : "-";
            string color = magic.atkRatio > 0f ? ColorUp : ColorDown;
            sb.Append('\n').Append(lblAtk).Append(": <color=").Append(color).Append('>')
              .Append(sign).Append(FormatPercent(Mathf.Abs(magic.atkRatio))).Append("</color>");
        }

        if (!Mathf.Approximately(magic.defRatio, 0f))
        {
            // PlayerController.MagicCast(EMagicType.enhance)는 EnhanceCacurate(atk, -def)로 DEF를 감소시킨다.
            bool isPenalty = magic.magicType == EMagicType.enhance || magic.defRatio < 0f;
            string sign = isPenalty ? "-" : "+";
            string color = isPenalty ? ColorDown : ColorUp;
            sb.Append('\n').Append(lblDef).Append(": <color=").Append(color).Append('>')
              .Append(sign).Append(FormatPercent(Mathf.Abs(magic.defRatio))).Append("</color>");
        }

        if (magic.hpRecovery > 0)
        {
            // DataBase.HpRegene는 hpRecovery 값을 최대 HP 대비 총 회복 %(10틱 분할)로 적용한다.
            sb.Append('\n').Append(lblHpRec).Append(": <color=").Append(ColorUp).Append(">+")
              .Append(magic.hpRecovery).Append("%</color>");
        }

        if (magic.spRecovery > 0)
        {
            sb.Append('\n').Append(lblSpRec).Append(": <color=").Append(ColorUp).Append(">+")
              .Append(magic.spRecovery).Append("</color>");
        }

        if (magic.duration > 0f)
        {
            sb.Append('\n').Append(lblDuration).Append(": ")
              .Append(magic.duration.ToString("0.#", CultureInfo.InvariantCulture)).Append('s');
        }

        if (magic.tick > 0f)
        {
            sb.Append('\n').Append(lblTick).Append(": ")
              .Append(magic.tick.ToString("0.#", CultureInfo.InvariantCulture)).Append('s');
        }

        ShowStatBlock(sb.ToString());
    }

    private void ShowStatBlock(string content)
    {
        if (statBlockRoot != null)
        {
            statBlockRoot.SetActive(true);
        }

        if (statLinesText != null)
        {
            statLinesText.text = content ?? string.Empty;
        }
    }

    private void HideStatBlock()
    {
        if (statLinesText != null)
        {
            statLinesText.text = string.Empty;
        }

        if (statBlockRoot != null)
        {
            statBlockRoot.SetActive(false);
        }
    }

    private static string FormatPercent(float ratio)
    {
        return (ratio * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }

    private static string FormatSignedPercentDelta(int delta)
    {
        if (delta == 0)
        {
            return string.Empty;
        }

        string color = GetDeltaColor(delta);
        if (delta > 0)
        {
            return $"<color={color}>(+{delta}%)</color>";
        }

        return $"<color={color}>({delta}%)</color>";
    }

    private static string FormatSignedDelta(int delta)
    {
        string color = GetDeltaColor(delta);
        if (delta > 0)
        {
            return $"<color={color}>(+{delta})</color>";
        }

        if (delta < 0)
        {
            return $"<color={color}>({delta})</color>";
        }

        return $"<color={color}>(0)</color>";
    }

    private static string GetDeltaColor(int delta)
    {
        if (delta > 0) return ColorUp;
        if (delta < 0) return ColorDown;
        return ColorNeutral;
    }

    public static string GetLocalized(string enumKey, string fallback)
    {
        if (Parser.Instance == null || string.IsNullOrEmpty(enumKey))
        {
            return fallback;
        }

        if (Enum.TryParse(enumKey, false, out EStringType parsed) &&
            Enum.IsDefined(typeof(EStringType), parsed))
        {
            string resolved = Parser.Instance.FindStringByEnum(parsed);
            if (!string.IsNullOrWhiteSpace(resolved) && !string.Equals(resolved, enumKey, StringComparison.Ordinal))
            {
                return resolved;
            }
        }

        return fallback;
    }

    private static void SetLocalizedGlyphText(TMP_Text target, string locKey)
    {
        if (target == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(locKey))
        {
            ClearGlyphOrText(target);
            return;
        }

        InputGlyphText.AttachOrGet(target).SetLocalizationKey(locKey);
    }

    private static void ClearGlyphOrText(TMP_Text target)
    {
        if (target == null)
        {
            return;
        }

        if (target.TryGetComponent(out InputGlyphText glyphText))
        {
            glyphText.Clear();
        }
        else
        {
            target.text = string.Empty;
        }
    }
}
