using UI.Popups;
using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(BoxCollider2D))]
public class TutorialTrigger : MonoBehaviour
{
    [Header("Tutorial Video Trigger")]
    [SerializeField] private string tutorialId = "jump_demo_01";
    [SerializeField] private VideoClip videoClip = null;
    [SerializeField] private string playerTag = "Player";
    [SerializeField, Min(-1f)] private float confirmDelayOverride = -1f; // -1이면 TutorialVideoUI 기본값(3.5초) 사용

    private BoxCollider2D triggerCollider;
    private bool hasAttemptedThisOverlap;
    private bool isPlayingFromThisTrigger;

    private void Reset()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.isTrigger = true;
        }
    }

    private void Awake()
    {
        TryGetComponent(out triggerCollider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag))
        {
            return;
        }

        if (hasAttemptedThisOverlap || isPlayingFromThisTrigger)
        {
            return;
        }

        if (string.IsNullOrEmpty(tutorialId) ||
            DataBase.Instance == null ||
            DataBase.Instance.HasShownTutorial(tutorialId))
        {
            return;
        }

        if (IsBlockedByOtherStateOrUI())
        {
            return;
        }

        if (InGameUIManager.Instance == null)
        {
            return;
        }

        hasAttemptedThisOverlap = true;
        isPlayingFromThisTrigger = true;

        TutorialVideoUI videoUI = InGameUIManager.Instance.GetOrCreateTutorialVideoUI();
        if (videoUI == null)
        {
            isPlayingFromThisTrigger = false;
            return;
        }

        videoUI.Play(tutorialId, videoClip, OnVideoClosed, confirmDelayOverride);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other != null && other.CompareTag(playerTag))
        {
            hasAttemptedThisOverlap = false;
        }
    }

    private void OnVideoClosed(bool success)
    {
        isPlayingFromThisTrigger = false;

        if (success)
        {
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }
            enabled = false;
        }
    }

    private static bool IsBlockedByOtherStateOrUI()
    {
        if (DataBase.Instance != null && DataBase.Instance.isPlayerDead)
        {
            return true;
        }

        if (TutorialManager.HasInstance && TutorialManager.Instance.IsAnyTutorialActive)
        {
            return true;
        }

        // Use non-spawning scene lookups so inactive/absent UI singletons are never instantiated here.
        DialogUI activeDialog = FindFirstObjectByType<DialogUI>();
        if (activeDialog != null && activeDialog.gameObject.activeSelf)
        {
            return true;
        }

        PopupUI activePopup = FindFirstObjectByType<PopupUI>();
        if (activePopup != null &&
            ((activePopup.messagePopup != null && activePopup.messagePopup.activeInHierarchy) ||
             (activePopup.selectPopup != null && activePopup.selectPopup.activeInHierarchy)))
        {
            return true;
        }

        Inventory activeInventory = FindFirstObjectByType<Inventory>();
        if (activeInventory != null &&
            activeInventory.menu != null &&
            (activeInventory.menu.inMenu || activeInventory.menu.inSubMenu))
        {
            return true;
        }

        return false;
    }
}
