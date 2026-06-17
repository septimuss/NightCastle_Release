using UnityEngine;

public class DialogManager : MonoBehaviour
{
    [Header("인터렉션")]
    [SerializeField] private InteractionManager interactionManager;

    [Header("Dialog Data")]
    public int groupid;

    [Header("Dynamic Dialog")]
    [SerializeField] private bool useDynamicDialog = true;
    [SerializeField] private string dialogContextKey;

    private void OnEnable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered += HandleInteraction;
        }
    }

    private void OnDisable()
    {
        if (interactionManager != null)
        {
            interactionManager.OnInteractionTriggered -= HandleInteraction;
        }
    }

    private void HandleInteraction()
    {
        interactionManager.triggercollider.enabled = false;
        if (groupid > 0)
        {
            DialogGenerate();
        }
    }

    private void DialogGenerate()
    {
        InputManager.Instance.SaveCurrentActionMap();

        int resolvedGroupId = ResolveDialogGroupId();

        DialogUI.Instance.DialogDataGenerete(resolvedGroupId, interactionManager.pauseGame, DialogEnd);
        DialogUI.Instance.ShowDialog();
    }

    private int ResolveDialogGroupId()
    {
        if (!useDynamicDialog)
        {
            return groupid;
        }

        NPCDialogManager npcDialogManager = FindFirstObjectByType<NPCDialogManager>();
        if (npcDialogManager == null)
        {
            return groupid;
        }

        return npcDialogManager.EvaluateFirstTimeDialog(groupid, dialogContextKey);
    }

    private void DialogEnd()
    {
        DataBase.Instance.PauseGame(false);
        InputManager.Instance.LoadCurrentActionMap();
    }

    public void OpenChapelSelection()
    {
        if (MapUI.Instance != null)
        {
            MapUI.Instance.ShowChapelSelectionMode();
        }
    }
}
