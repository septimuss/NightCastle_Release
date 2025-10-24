using UnityEngine;

public class RebeccaDialog : MonoBehaviour
{
    [Header("인터렉션")]
    [SerializeField] private InteractionManager interactionManager;
    [Header("Random Dialog Data")]
    [SerializeField] private int groupid;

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
        DialogUI.Instance.DialogDataGenerete(groupid, interactionManager.pauseGame);
        DialogUI.Instance.ShowDialog();
        InputManager.Instance.SwitchActionMap("UI");
    }
    public void OpenChapelSelection()
    {
        if (MapUI.Instance != null)
        {
            MapUI.Instance.ShowChapelSelectionMode();
        }
    }
}
