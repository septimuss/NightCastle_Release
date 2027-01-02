using UnityEngine;
using UI.Popups;

public class ReturnController : MonoBehaviour
{
    [SerializeField] private InteractionManager interaction;
    [SerializeField] private string chapelSceneName = "Chapel";

    private void OnEnable()
    {
        if (interaction != null)
            interaction.OnInteractionTriggered += HandleInteraction;
    }

    private void OnDisable()
    {
        if (interaction != null)
            interaction.OnInteractionTriggered -= HandleInteraction;
    }

    /// <summary>
    /// 1) interaction을 통한 시작
    /// </summary>
    private void HandleInteraction()
    {
        if (interaction != null && interaction.triggercollider != null)
            interaction.triggercollider.enabled = false;

        DataBase.Instance.PauseGame(true);
        PopupActive();
    }

    /// <summary>
    /// 2) TXT_RETURN_QUESTION으로 팝업 표시
    /// </summary>
    private void PopupActive()
    {
        string msg = Parser.Instance.FindStringByEnum("TXT_QUESTION_TELEPORT");
        PopupUI.Instance
            .PopupType(PopupType.select)
            .SetMessage(msg)
            .OnYes(OnSelectYes)
            .OnNo(OnSelectNo)
            .Show();
    }

    /// <summary>
    /// 3) Yes 선택 시 Chapel 로드
    /// </summary>
    private void OnSelectYes()
    {
        // 팝업 정리
        PopupUI.Instance.ResetPopup();

        // 로딩씬 컨트롤러를 사용해 "Chapel" 로드
        LoadingSceneController.Instance.LoadGameplayScene(chapelSceneName, () =>
        {
            // 로드 완료 후 게임 재개/입력 복구
            Vector2 playerPos = Parser.Instance.loadPos;
            DataBase.Instance.CreatePlayerCharacter(playerPos);
            InGameUIManager.Instance.ToggleBox(false, true);
            DataBase.Instance.PauseGame(false);
            InputManager.Instance.SwitchActionMap("Player");
        });
    }

    /// <summary>
    /// 4) No 선택 시 기존 동작 반영
    /// </summary>
    private void OnSelectNo()
    {
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
        if (interaction != null && interaction.triggercollider != null)
            interaction.triggercollider.enabled = true;
    }

    /// <summary>
    /// 4) Dialog Close 시 기존 동작 반영
    /// </summary>
    private void OnDialogClose()
    {
        InputManager.Instance.SwitchActionMap("Player");
        DataBase.Instance.PauseGame(false);
        PopupUI.Instance.ResetPopup();
    }
}
