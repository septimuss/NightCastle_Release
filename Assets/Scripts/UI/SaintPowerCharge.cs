using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UI.Popups;

public class SaintPowerCharge : MonoBehaviour
{
    public InteractionManager manager;
    private string popupString;
    public void PopupActive()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_SAINT_CHARGE_QUESTION");
        PopupUI.Instance.PopupType(PopupType.select).SetMessage(popupString).OnYes(OnSelectYes).OnNo(OnSelectNo).Show();
    }
    void OnSelectYes()
    {
        SaintPowerManager.Instance.SaintPowerCalcutate(DataBase.Instance.currentSoul, false);
        DataBase.Instance.currentSoul = 0;
        popupString = Parser.Instance.FindStringByEnum("TXT_SAINT_CARGED");
        PopupUI.Instance.PopupType(PopupType.message).SetMessage(popupString).OnClose(OnDialogClose).Show();
    }
    void OnSelectNo()
    {
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
    void OnDialogClose()
    {
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
}
