using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UI.Popups;

public class LevelUp : MonoBehaviour
{
    public InteractionManager manager;
    private string popupString;

    public void PopupActive()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_LEVEL_UP_QUESTION");
        PopupUI.Instance.PopupType(PopupType.select)
            .SetMessage(popupString)
            .OnYes(OnSelectYes)
            .OnNo(OnSelectNo)
            .Show();
    }
    void OnSelectYes()
    {
        popupString = Parser.Instance.FindStringByEnum("TXT_LEVEL_UP_RESULT");
        PopupUI.Instance.PopupType(PopupType.message)
            .SetMessage(popupString)
            .OnClose(OnDialogClose)
            .Show();
    }
    void OnSelectNo()
    {
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
    void OnDialogClose()
    {
        DataBase.Instance.LevelUp();
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
}
