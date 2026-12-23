using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameWeaponHUD : MonoBehaviour
{
    private const float DisabledGlyphAlpha = 0.45f;

    [SerializeField] private Image mainWeaponIcon;
    [SerializeField] private Image subWeaponIcon;
    [SerializeField] private GameObject subWeaponSlotRoot;
    [SerializeField] private TMP_Text swapKeyGlyphText;

    [Header("Swap Availability Visual")]
    [SerializeField] private Image mainSlotFrame;
    [SerializeField] private Image subSlotFrame;
    [SerializeField] private Color enabledColor = Color.white;
    [SerializeField] private Color disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.85f);
    [SerializeField] private bool dimMainSlotWhenSwapDisabled = false;

    private DataBase subscribedDb;
    private InputGlyphLabel swapGlyphLabel;
    private bool glyphInitialized;
    private bool hasAppliedSwapVisual;
    private bool lastCanSwapState;

    private void OnEnable()
    {
        hasAppliedSwapVisual = false;
        EnsureGlyphLabel();
        SubscribeToDatabase();
        RefreshFromDatabase();
    }

    private void Start()
    {
        EnsureGlyphLabel();
        SubscribeToDatabase();
        RefreshFromDatabase();
    }

    private void LateUpdate()
    {
        bool canSwap = QueryCanSwapWeapon();
        if (!hasAppliedSwapVisual || canSwap != lastCanSwapState)
        {
            ApplySwapAvailabilityVisual(canSwap);
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromDatabase();
    }

    private void OnDestroy()
    {
        UnsubscribeFromDatabase();
    }

    public void Refresh(Item mainWeapon, Item subWeapon)
    {
        Parser parser = Parser.Instance;

        bool hasMain = mainWeapon != null && mainWeapon.itemId != 0;
        if (mainWeaponIcon != null)
        {
            Sprite mainSpr = hasMain && parser != null && parser.itemSprites != null
                ? parser.GetSprite(mainWeapon.itemSprite, parser.itemSprites)
                : null;
            mainWeaponIcon.sprite = mainSpr;
            mainWeaponIcon.gameObject.SetActive(hasMain && mainSpr != null);
        }

        bool hasSub = subWeapon != null && subWeapon.itemId != 0;
        if (subWeaponSlotRoot != null)
        {
            subWeaponSlotRoot.SetActive(true);
        }

        if (subWeaponIcon != null)
        {
            Sprite subSpr = hasSub && parser != null && parser.itemSprites != null
                ? parser.GetSprite(subWeapon.itemSprite, parser.itemSprites)
                : null;
            subWeaponIcon.sprite = subSpr;
            subWeaponIcon.gameObject.SetActive(hasSub && subSpr != null);
        }

        if (swapGlyphLabel != null)
        {
            swapGlyphLabel.Refresh();
        }

        ApplySwapAvailabilityVisual(QueryCanSwapWeapon());
    }

    private void ApplySwapAvailabilityVisual(bool canSwap)
    {
        lastCanSwapState = canSwap;
        hasAppliedSwapVisual = true;

        Color mainColor = (canSwap || !dimMainSlotWhenSwapDisabled) ? enabledColor : disabledColor;
        Color subColor = canSwap ? enabledColor : disabledColor;

        if (mainWeaponIcon != null)
        {
            mainWeaponIcon.color = mainColor;
        }

        if (mainSlotFrame != null)
        {
            mainSlotFrame.color = mainColor;
        }

        if (subWeaponIcon != null)
        {
            subWeaponIcon.color = subColor;
        }

        if (subSlotFrame != null)
        {
            subSlotFrame.color = subColor;
        }

        if (swapKeyGlyphText != null)
        {
            swapKeyGlyphText.color = canSwap
                ? new Color(enabledColor.r, enabledColor.g, enabledColor.b, 1f)
                : new Color(disabledColor.r, disabledColor.g, disabledColor.b, DisabledGlyphAlpha);
        }
    }

    private static bool QueryCanSwapWeapon()
    {
        return InputManager.HasInstance && InputManager.Instance.CanSwapWeaponNow();
    }

    private void HandleWeaponChanged(Item mainWeapon, Item subWeapon)
    {
        Refresh(mainWeapon, subWeapon);
    }

    private void EnsureGlyphLabel()
    {
        if (glyphInitialized || swapKeyGlyphText == null)
        {
            return;
        }

        swapGlyphLabel = InputGlyphLabel.AttachOrGet(swapKeyGlyphText);
        swapGlyphLabel.SetEntry(
            InputGlyphLabel.GlyphEntry.ForAction("Player/WeaponSwap", null, null, string.Empty),
            refreshNow: true);
        glyphInitialized = true;
    }

    private void SubscribeToDatabase()
    {
        DataBase db = DataBase.Instance;
        if (db == null || subscribedDb == db)
        {
            return;
        }

        UnsubscribeFromDatabase();
        subscribedDb = db;
        subscribedDb.OnWeaponChanged += HandleWeaponChanged;
    }

    private void UnsubscribeFromDatabase()
    {
        if (subscribedDb != null)
        {
            subscribedDb.OnWeaponChanged -= HandleWeaponChanged;
            subscribedDb = null;
        }
    }

    private void RefreshFromDatabase()
    {
        DataBase db = subscribedDb != null ? subscribedDb : DataBase.Instance;
        if (db != null)
        {
            Refresh(db.equippedWeapon, db.subEquippedWeapon);
        }
        else
        {
            Refresh(null, null);
        }
    }
}
