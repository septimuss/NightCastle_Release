using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class MenuButtonSlot : MonoBehaviour, ISelectHandler
{
    [Header("설명창")]
    public TextMeshProUGUI itemName;
    public TextMeshProUGUI itemDesc;
    public string nameEnum;
    public string descEnum;

    public string nameText;
    public string descText;


    private void Start()
    {
        nameText = Parser.Instance.FindStringByEnum(nameEnum);
        descText = Parser.Instance.FindStringByEnum(descEnum);
    }

    void ISelectHandler.OnSelect(BaseEventData eventData)
    {
        if (itemName != null)
        {
            InputGlyphText nameGlyph = InputGlyphText.AttachOrGet(itemName);
            if (!string.IsNullOrEmpty(nameEnum))
            {
                nameGlyph.SetLocalizationKey(nameEnum, nameText);
            }
            else
            {
                nameGlyph.SetTemplate(nameText);
            }
        }

        if (itemDesc != null)
        {
            InputGlyphText descGlyph = InputGlyphText.AttachOrGet(itemDesc);
            if (!string.IsNullOrEmpty(descEnum))
            {
                descGlyph.SetLocalizationKey(descEnum, descText);
            }
            else
            {
                descGlyph.SetTemplate(descText);
            }
        }
    }
}
