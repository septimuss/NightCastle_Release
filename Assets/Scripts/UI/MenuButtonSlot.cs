using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class MenuButtonSlot : MonoBehaviour, ISelectHandler
{
    [Header("º≥∏Ì√¢")]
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
        itemName.text = nameText;
        itemDesc.text = descText;
    }
}
