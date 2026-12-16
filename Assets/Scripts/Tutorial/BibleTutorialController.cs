using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BibleTutorialController : MonoBehaviour
{
    public const int TargetBibleId = 25;
    private const int BibleSubMenuIndex = 2;

    [Header("Debug / Options")]
    [SerializeField] private bool allowSkipForDebug = false;
    [SerializeField] private float castExecuteTimeoutSeconds = 3.0f;
    [SerializeField, Min(0f)] private float completionDelay = 4f;

    [Header("Overlay Highlight Settings")]
    [SerializeField] private Vector2 uiHighlightPadding = new Vector2(10f, 10f);
    [SerializeField] private Vector2 worldHighlightSize = new Vector2(220f, 260f);
    [SerializeField] private Vector2 worldHighlightOffset = new Vector2(0f, 30f);

    public BibleTutorialStep CurrentStep { get; private set; } = BibleTutorialStep.None;
    public int EquippedSlotIndex { get; private set; } = -1;
    public bool IsRunning => isRunning;

    private readonly List<RectTransform> equipSlotRectBuffer = new List<RectTransform>(4);

    private bool isRunning;
    private bool isEnding;
    private bool isCompleting;
    private bool isApplicationQuitting;
    private bool isExecutingBibleCast;
    private float bibleCastExecuteElapsed;
    private bool wasWorldTimeRunning;
    private int savedSp;
    private Coroutine completionDelayCoroutine;

    private Menu menu;
    private PlayerController playerController;
    private DataBase cachedDataBase;
    private InputManager cachedInputManager;
    private TutorialManager cachedTutorialManager;
    private WorldTime.WorldTime cachedWorldTime;
    private TutorialOverlayUI cachedOverlayUI;

    private Menu subscribedMenu;
    private PlayerController subscribedPlayerController;
    private TutorialManager subscribedTutorialManager;
    private InputManager subscribedInputManager;
    private readonly List<RebindUI> subscribedRebindUIs = new List<RebindUI>();
    private Action onCompleted;

    public bool Begin(Menu targetMenu, PlayerController targetPlayer, Action onCompleteCallback)
    {
        if (isRunning)
        {
            return false;
        }

        DataBase db = DataBase.Instance;
        InputManager input = InputManager.Instance;
        Inventory inventory = Inventory.Instance;
        TutorialManager tutorialManager = TutorialManager.Instance;

        if (targetMenu == null ||
            targetPlayer == null ||
            db == null ||
            input == null ||
            inventory == null ||
            tutorialManager == null)
        {
            return false;
        }

        if (!tutorialManager.TryBeginSession(TutorialSessionType.BiblePractice))
        {
            return false;
        }

        StopCompletionDelayCoroutine();

        menu = targetMenu;
        playerController = targetPlayer;
        cachedDataBase = db;
        cachedInputManager = input;
        cachedTutorialManager = tutorialManager;
        cachedOverlayUI = null;
        onCompleted = onCompleteCallback;

        isRunning = true;
        isEnding = false;
        isCompleting = false;
        isExecutingBibleCast = false;
        bibleCastExecuteElapsed = 0f;
        EquippedSlotIndex = -1;

        // Snapshot WorldTime and SP before practice starts (non-spawning lookup)
        cachedWorldTime = FindFirstObjectByType<WorldTime.WorldTime>(FindObjectsInactive.Include);
        wasWorldTimeRunning = cachedWorldTime != null && cachedWorldTime.TimeCheck();
        if (wasWorldTimeRunning)
        {
            cachedWorldTime.TimeStop();
        }

        if (cachedDataBase.statsManager != null)
        {
            cachedDataBase.ForwardFromStats();
        }
        savedSp = cachedDataBase.playerStats.currentSp;

        // Clear any residual inputs before transitioning from DialogUI pause/UI state into Player map
        ResetResidualPlayerInputState();

        cachedDataBase.PauseGame(false);
        cachedInputManager.SwitchActionMap("Player");

        SubscribeEvents();
        EnterStep(BibleTutorialStep.OpenMenu);
        return true;
    }

    public void Abort()
    {
        if (!isRunning || isEnding)
        {
            return;
        }

        CleanupState(endSession: true);
        CurrentStep = BibleTutorialStep.None;
    }

    public void SkipBibleTutorial()
    {
        if (!allowSkipForDebug || !isRunning || isEnding || isCompleting)
        {
            return;
        }

        EnsureTargetBibleEquippedForSkip();

        TutorialManager activeTutorialManager = cachedTutorialManager != null
            ? cachedTutorialManager
            : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
        if (activeTutorialManager != null)
        {
            activeTutorialManager.InputGate.ClearGate();
        }

        if (menu != null)
        {
            if (menu.inSubMenu)
            {
                menu.OutSubMenu();
            }
            if (menu.inMenu)
            {
                menu.CloseMenu();
            }
        }

        CompleteTutorial();
    }

    private void Update()
    {
        if (!isRunning || isEnding || isCompleting)
        {
            return;
        }

        switch (CurrentStep)
        {
            case BibleTutorialStep.OpenBibleSubMenu:
                EnsureMenuButtonFocus();
                break;

            case BibleTutorialStep.SelectHolyRay:
                EnsureTargetBibleSlotFocus();
                break;

            case BibleTutorialStep.EquipDirection:
                EnsureEquipSlotFocus();
                break;

            case BibleTutorialStep.HoldCast:
                if (playerController != null && playerController.castFinished)
                {
                    EnterStep(BibleTutorialStep.CastDirection);
                }
                break;

            case BibleTutorialStep.CastDirection:
                if (isExecutingBibleCast)
                {
                    bibleCastExecuteElapsed += Time.unscaledDeltaTime;
                    if (bibleCastExecuteElapsed >= castExecuteTimeoutSeconds)
                    {
                        isExecutingBibleCast = false;
                        bibleCastExecuteElapsed = 0f;
                        EnterStep(BibleTutorialStep.HoldCast);
                    }
                }
                else if (playerController == null || !playerController.castFinished)
                {
                    // Player released cast hold before firing -> return to Step 7
                    EnterStep(BibleTutorialStep.HoldCast);
                }
                break;
        }
    }

    private void OnApplicationQuit()
    {
        isApplicationQuitting = true;
    }

    private void OnDisable()
    {
        StopCompletionDelayCoroutine();

        if (isRunning && !isEnding)
        {
            Abort();
        }
        else
        {
            UnsubscribeEvents();
        }
    }

    private void OnDestroy()
    {
        StopCompletionDelayCoroutine();

        if (isRunning && !isEnding)
        {
            Abort();
        }
        else
        {
            UnsubscribeEvents();
        }
    }

    private void EnterStep(BibleTutorialStep step)
    {
        if (!isRunning || isEnding || isCompleting)
        {
            return;
        }

        TutorialManager activeTutorialManager = cachedTutorialManager != null
            ? cachedTutorialManager
            : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
        if (activeTutorialManager == null)
        {
            Abort();
            return;
        }

        CurrentStep = step;
        TutorialInputGate gate = activeTutorialManager.InputGate;
        TutorialOverlayUI overlay = activeTutorialManager.OverlayUI;
        cachedOverlayUI = overlay;
        string message = BuildStepMessage(step);

        switch (step)
        {
            case BibleTutorialStep.OpenMenu:
                gate.SetGate(TutorialAllowedInput.OpenMenu);
                overlay.ShowMessageOnly(message);
                break;

            case BibleTutorialStep.OpenBibleSubMenu:
                gate.SetGate(
                    TutorialAllowedInput.UiNavigate | TutorialAllowedInput.UiConfirm,
                    allowedSubMenuIndex: BibleSubMenuIndex);
                RectTransform bibleMenuRect = menu != null ? menu.GetMenuButtonRect(BibleSubMenuIndex) : null;
                if (bibleMenuRect != null)
                {
                    overlay.ShowForRectTarget(bibleMenuRect, message, uiHighlightPadding, TutorialArrowDirection.Left);
                }
                else
                {
                    overlay.ShowMessageOnly(message);
                }
                break;

            case BibleTutorialStep.SelectHolyRay:
                gate.SetGate(
                    TutorialAllowedInput.UiNavigate | TutorialAllowedInput.UiConfirm,
                    allowedBibleItemId: TargetBibleId,
                    blockBibleUnequip: true);
                RectTransform targetSlotRect = FindBibleSlotRect(TargetBibleId);
                if (targetSlotRect != null)
                {
                    overlay.ShowForRectTarget(targetSlotRect, message, uiHighlightPadding, TutorialArrowDirection.Down);
                }
                else
                {
                    overlay.ShowMessageOnly(message);
                }
                break;

            case BibleTutorialStep.EquipDirection:
                gate.SetGate(
                    TutorialAllowedInput.UiNavigate | TutorialAllowedInput.UiConfirm,
                    blockBibleUnequip: true,
                    allowBibleEquipSlotClick: true);
                CollectBibleEquipSlotRects(equipSlotRectBuffer);
                if (equipSlotRectBuffer.Count > 0)
                {
                    overlay.ShowForRectTargets(equipSlotRectBuffer, message, uiHighlightPadding, TutorialArrowDirection.Down);
                }
                else
                {
                    overlay.ShowMessageOnly(message);
                }
                break;

            case BibleTutorialStep.ExitSubMenu:
                gate.SetGate(
                    TutorialAllowedInput.UiCancel,
                    blockBibleUnequip: true,
                    allowOutSubMenu: true,
                    allowCloseMenu: false);
                overlay.ShowMessageOnly(message);
                break;

            case BibleTutorialStep.CloseMenu:
                gate.SetGate(
                    TutorialAllowedInput.UiCancel,
                    allowOutSubMenu: false,
                    allowCloseMenu: true);
                overlay.ShowMessageOnly(message);
                break;

            case BibleTutorialStep.HoldCast:
                if (playerController != null)
                {
                    playerController.tutorialIgnoreSpCost = true;
                }
                isExecutingBibleCast = false;
                bibleCastExecuteElapsed = 0f;
                gate.SetGate(TutorialAllowedInput.BibleCastHold);
                ShowCastTargetHighlight(overlay, message);
                break;

            case BibleTutorialStep.CastDirection:
                if (playerController != null)
                {
                    playerController.tutorialIgnoreSpCost = true;
                }
                isExecutingBibleCast = false;
                bibleCastExecuteElapsed = 0f;
                TutorialAllowedInput dirInput = GetDirectionAllowedInput(EquippedSlotIndex);
                gate.SetGate(TutorialAllowedInput.BibleCastHold | dirInput);
                ShowCastTargetHighlight(overlay, message);
                break;
        }
    }

    private void ShowCastTargetHighlight(TutorialOverlayUI overlay, string message)
    {
        Transform worldTarget = playerController != null ? playerController.transform : null;
        if (worldTarget != null)
        {
            overlay.ShowForWorldTarget(
                worldTarget,
                worldHighlightSize,
                worldHighlightOffset,
                message,
                TutorialArrowDirection.Down);
        }
        else
        {
            overlay.ShowMessageOnly(message);
        }
    }

    private void HandleMenuOpened()
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.OpenMenu)
        {
            return;
        }

        if (menu != null && menu.inMenu)
        {
            EnterStep(BibleTutorialStep.OpenBibleSubMenu);
        }
    }

    private void HandleSubMenuEntered(int menuIndex)
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.OpenBibleSubMenu)
        {
            return;
        }

        if (menuIndex == BibleSubMenuIndex)
        {
            EnterStep(BibleTutorialStep.SelectHolyRay);
        }
    }

    private void HandleBibleSlotSelectedForEquip(int itemId)
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.SelectHolyRay)
        {
            return;
        }

        if (itemId != TargetBibleId)
        {
            return;
        }

        if (Inventory.Instance != null &&
            Inventory.Instance.selectedBibleSlot != null &&
            Inventory.Instance.selectedBibleSlot.bibleSlotIndex == TargetBibleId)
        {
            EnterStep(BibleTutorialStep.EquipDirection);
        }
    }

    private void HandleBibleEquipped(int slotIndex, int equippedItemId)
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.EquipDirection)
        {
            return;
        }

        if (equippedItemId != TargetBibleId)
        {
            return;
        }

        if (DataBase.Instance == null ||
            DataBase.Instance.equippedBible == null ||
            DataBase.Instance.currentMagic == null ||
            slotIndex < 0 ||
            slotIndex >= DataBase.Instance.equippedBible.Length ||
            slotIndex >= DataBase.Instance.currentMagic.Length)
        {
            return;
        }

        Item equippedItem = DataBase.Instance.equippedBible[slotIndex];
        Magic equippedMagic = DataBase.Instance.currentMagic[slotIndex];
        if (equippedItem == null || equippedItem.itemId != TargetBibleId ||
            equippedMagic == null || equippedMagic.magicId != TargetBibleId)
        {
            return;
        }

        EquippedSlotIndex = slotIndex;
        EnterStep(BibleTutorialStep.ExitSubMenu);
    }

    private void HandleSubMenuExited()
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.ExitSubMenu)
        {
            return;
        }

        if (menu != null && !menu.inSubMenu && menu.inMenu)
        {
            EnterStep(BibleTutorialStep.CloseMenu);
        }
    }

    private void HandleMenuClosed()
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.CloseMenu)
        {
            return;
        }

        if (menu != null && !menu.inMenu)
        {
            InputManager activeInput = cachedInputManager != null
                ? cachedInputManager
                : (InputManager.HasInstance ? InputManager.Instance : null);
            if (activeInput != null &&
                activeInput.playerInput != null &&
                (activeInput.playerInput.currentActionMap == null ||
                 activeInput.playerInput.currentActionMap.name != "Player"))
            {
                activeInput.SwitchActionMap("Player");
            }

            EnterStep(BibleTutorialStep.HoldCast);
        }
    }

    private void HandleBibleAnimationEntered(int magicId)
    {
        if (!isRunning || isCompleting || CurrentStep != BibleTutorialStep.CastDirection)
        {
            return;
        }

        if (magicId == TargetBibleId)
        {
            isExecutingBibleCast = true;
            bibleCastExecuteElapsed = 0f;
        }
    }

    private void HandleMagicCastSucceeded(int magicId)
    {
        if (!isRunning || isEnding || isCompleting || CurrentStep != BibleTutorialStep.CastDirection)
        {
            return;
        }

        if (magicId == TargetBibleId)
        {
            BeginCompletionSequence();
        }
    }

    private void BeginCompletionSequence()
    {
        if (!isRunning || isEnding || isCompleting)
        {
            return;
        }

        isCompleting = true;
        isExecutingBibleCast = false;
        bibleCastExecuteElapsed = 0f;

        HideExistingOverlayIfPresent();

        TutorialManager activeTutorialManager = cachedTutorialManager != null
            ? cachedTutorialManager
            : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
        if (activeTutorialManager != null)
        {
            activeTutorialManager.InputGate.SetGate(TutorialAllowedInput.None);
        }

        ResetResidualPlayerInputState();

        if (completionDelay > 0f)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            StopCompletionDelayCoroutine();
            completionDelayCoroutine = StartCoroutine(CompleteAfterDelayRoutine(completionDelay));
        }
        else
        {
            CompleteTutorial();
        }
    }

    private IEnumerator CompleteAfterDelayRoutine(float delaySeconds)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        completionDelayCoroutine = null;

        if (!isRunning || isEnding || !isCompleting)
        {
            yield break;
        }

        CompleteTutorial();
    }

    private void StopCompletionDelayCoroutine()
    {
        if (completionDelayCoroutine != null)
        {
            StopCoroutine(completionDelayCoroutine);
            completionDelayCoroutine = null;
        }
    }

    private void HandleSessionAborted(TutorialSessionType sessionType)
    {
        if (sessionType != TutorialSessionType.BiblePractice)
        {
            return;
        }

        if (!isRunning || isEnding)
        {
            return;
        }

        CleanupState(endSession: false);
        CurrentStep = BibleTutorialStep.None;
    }

    private void HandleDeviceChanged(TutorialDeviceKind device)
    {
        RefreshCurrentStepMessage();
    }

    private void HandleBindingChanged(string changedActionPath)
    {
        RefreshCurrentStepMessage();
    }

    private void HandleLanguageChanged(int language)
    {
        RefreshCurrentStepMessage();
    }

    private void RefreshCurrentStepMessage()
    {
        if (!isRunning || isEnding || isCompleting || CurrentStep == BibleTutorialStep.None || CurrentStep == BibleTutorialStep.Completed)
        {
            return;
        }

        TutorialOverlayUI overlay = cachedOverlayUI;
        if (overlay == null)
        {
            TutorialManager activeTutorialManager = cachedTutorialManager != null
                ? cachedTutorialManager
                : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
            if (activeTutorialManager != null)
            {
                overlay = activeTutorialManager.OverlayUI;
                cachedOverlayUI = overlay;
            }
        }

        if (overlay != null)
        {
            overlay.UpdateMessage(BuildStepMessage(CurrentStep));
        }
    }

    private void CompleteTutorial()
    {
        if (isEnding)
        {
            return;
        }

        CurrentStep = BibleTutorialStep.Completed;
        Action callback = onCompleted;
        CleanupState(endSession: true);
        callback?.Invoke();
    }

    private void CleanupState(bool endSession)
    {
        if (isEnding)
        {
            return;
        }

        isEnding = true;
        isRunning = false;
        isCompleting = false;
        isExecutingBibleCast = false;
        bibleCastExecuteElapsed = 0f;
        onCompleted = null;

        StopCompletionDelayCoroutine();
        UnsubscribeEvents();

        if (playerController != null)
        {
            playerController.tutorialIgnoreSpCost = false;
        }

        ResetResidualPlayerInputState();

        if (cachedDataBase != null)
        {
            cachedDataBase.playerStats.currentSp = savedSp;
            if (cachedDataBase.statsManager != null)
            {
                cachedDataBase.statsManager.stats.currentSp = savedSp;
            }
        }

        if (!isApplicationQuitting &&
            wasWorldTimeRunning &&
            cachedWorldTime != null &&
            cachedWorldTime.isActiveAndEnabled)
        {
            cachedWorldTime.StartWorldTime();
        }
        wasWorldTimeRunning = false;

        if (cachedTutorialManager != null)
        {
            cachedTutorialManager.InputGate.ClearGate();
            if (!isApplicationQuitting)
            {
                if (endSession)
                {
                    cachedTutorialManager.EndSession(TutorialSessionType.BiblePractice);
                }
                else
                {
                    HideExistingOverlayIfPresent();
                }
            }
        }
        else if (!isApplicationQuitting)
        {
            HideExistingOverlayIfPresent();
        }

        menu = null;
        playerController = null;
        cachedDataBase = null;
        cachedInputManager = null;
        cachedTutorialManager = null;
        cachedWorldTime = null;
        cachedOverlayUI = null;
        isEnding = false;
    }

    private void HideExistingOverlayIfPresent()
    {
        if (cachedOverlayUI != null)
        {
            cachedOverlayUI.Hide();
        }

        if (InGameUIManager.HasInstance)
        {
            InGameUIManager uiManager = InGameUIManager.Instance;
            if (uiManager != null && uiManager.TutorialOverlayUI != null && uiManager.TutorialOverlayUI != cachedOverlayUI)
            {
                uiManager.TutorialOverlayUI.Hide();
            }
        }
    }

    private void SubscribeEvents()
    {
        UnsubscribeEvents();

        if (menu != null)
        {
            menu.OnMenuOpened += HandleMenuOpened;
            menu.OnSubMenuEntered += HandleSubMenuEntered;
            menu.OnSubMenuExited += HandleSubMenuExited;
            menu.OnMenuClosed += HandleMenuClosed;
            subscribedMenu = menu;
        }

        BibleSlot.OnBibleSlotSelectedForEquip += HandleBibleSlotSelectedForEquip;
        BibleEquipSlot.OnBibleEquipped += HandleBibleEquipped;

        if (playerController != null)
        {
            playerController.OnBibleAnimationEntered += HandleBibleAnimationEntered;
            playerController.OnMagicCastSucceeded += HandleMagicCastSucceeded;
            subscribedPlayerController = playerController;
        }

        TutorialManager targetTutorialManager = cachedTutorialManager != null
            ? cachedTutorialManager
            : (TutorialManager.HasInstance ? TutorialManager.Instance : null);
        if (targetTutorialManager != null)
        {
            targetTutorialManager.OnSessionAborted += HandleSessionAborted;
            subscribedTutorialManager = targetTutorialManager;
        }

        InputManager targetInputManager = cachedInputManager != null
            ? cachedInputManager
            : (InputManager.HasInstance ? InputManager.Instance : null);
        if (targetInputManager != null)
        {
            targetInputManager.OnDeviceChanged += HandleDeviceChanged;
            subscribedInputManager = targetInputManager;
            if (targetInputManager.rebindUI != null)
            {
                SubscribeRebindUI(targetInputManager.rebindUI);
            }
        }

        RebindUI[] sceneRebindUIs = FindObjectsByType<RebindUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sceneRebindUIs.Length; i++)
        {
            SubscribeRebindUI(sceneRebindUIs[i]);
        }

        Parser.OnLanguageChanged -= HandleLanguageChanged;
        Parser.OnLanguageChanged += HandleLanguageChanged;
    }

    private void SubscribeRebindUI(RebindUI rebindUI)
    {
        if (rebindUI == null || subscribedRebindUIs.Contains(rebindUI))
        {
            return;
        }

        rebindUI.OnBindingChanged += HandleBindingChanged;
        subscribedRebindUIs.Add(rebindUI);
    }

    private void UnsubscribeEvents()
    {
        if (subscribedMenu != null)
        {
            subscribedMenu.OnMenuOpened -= HandleMenuOpened;
            subscribedMenu.OnSubMenuEntered -= HandleSubMenuEntered;
            subscribedMenu.OnSubMenuExited -= HandleSubMenuExited;
            subscribedMenu.OnMenuClosed -= HandleMenuClosed;
        }
        subscribedMenu = null;

        BibleSlot.OnBibleSlotSelectedForEquip -= HandleBibleSlotSelectedForEquip;
        BibleEquipSlot.OnBibleEquipped -= HandleBibleEquipped;

        if (subscribedPlayerController != null)
        {
            subscribedPlayerController.OnBibleAnimationEntered -= HandleBibleAnimationEntered;
            subscribedPlayerController.OnMagicCastSucceeded -= HandleMagicCastSucceeded;
        }
        subscribedPlayerController = null;

        if (subscribedTutorialManager != null)
        {
            subscribedTutorialManager.OnSessionAborted -= HandleSessionAborted;
        }
        subscribedTutorialManager = null;

        if (subscribedInputManager != null)
        {
            subscribedInputManager.OnDeviceChanged -= HandleDeviceChanged;
        }
        subscribedInputManager = null;

        for (int i = 0; i < subscribedRebindUIs.Count; i++)
        {
            RebindUI rebindUI = subscribedRebindUIs[i];
            if (rebindUI != null)
            {
                rebindUI.OnBindingChanged -= HandleBindingChanged;
            }
        }
        subscribedRebindUIs.Clear();
        Parser.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void ResetResidualPlayerInputState()
    {
        if (playerController != null)
        {
            playerController.inputmove = 0f;
        }

        if (cachedInputManager != null)
        {
            cachedInputManager.upPressed = false;
            cachedInputManager.downPressed = false;
            if (cachedInputManager.animator != null && cachedInputManager.animator.isActiveAndEnabled)
            {
                cachedInputManager.animator.SetBool("sitdown", false);
                cachedInputManager.animator.SetBool("cast", false);
            }
        }

        if (cachedDataBase != null)
        {
            cachedDataBase.inputInteraction = false;
        }
    }

    private void EnsureTargetBibleEquippedForSkip()
    {
        if (DataBase.Instance == null || DataBase.Instance.equippedBible == null)
        {
            return;
        }

        // Keep existing slot if ID 25 is already equipped
        for (int i = 0; i < DataBase.Instance.equippedBible.Length; i++)
        {
            Item existing = DataBase.Instance.equippedBible[i];
            if (existing != null && existing.itemType == EItemType.bible && existing.itemId == TargetBibleId)
            {
                EquippedSlotIndex = i;
                return;
            }
        }

        // Find first empty slot in 0->1->2->3 order; fallback to slot 0 if all occupied
        int targetSlot = 0;
        for (int i = 0; i < DataBase.Instance.equippedBible.Length; i++)
        {
            Item slotItem = DataBase.Instance.equippedBible[i];
            if (slotItem == null || slotItem.itemType != EItemType.bible || slotItem.itemId == 0)
            {
                targetSlot = i;
                break;
            }
        }

        Item targetBible = null;
        if (DataBase.Instance.inventoryItems != null)
        {
            DataBase.Instance.inventoryItems.TryGetValue(TargetBibleId, out targetBible);
        }
        if (targetBible == null && Parser.Instance != null && Parser.Instance.itemDict != null)
        {
            Parser.Instance.itemDict.TryGetValue(TargetBibleId, out targetBible);
        }

        if (targetBible != null)
        {
            DataBase.Instance.EquipBible(targetBible, targetSlot);
            EquippedSlotIndex = targetSlot;
            if (Inventory.Instance != null && menu != null && menu.inSubMenu)
            {
                Inventory.Instance.ShowBibleEquipSlotItem();
            }
        }
    }

    private void EnsureMenuButtonFocus()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null)
        {
            return;
        }

        if (menu != null && menu.inMenu && !menu.inSubMenu)
        {
            GameObject btn = menu.GetMenuButton(BibleSubMenuIndex) ?? menu.GetMenuButton(0);
            if (btn != null && btn.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(btn);
            }
        }
    }

    private void EnsureTargetBibleSlotFocus()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null)
        {
            return;
        }

        if (menu != null && menu.inSubMenu)
        {
            BibleSlot slot = FindBibleSlot(TargetBibleId);
            if (slot != null && slot.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(slot.gameObject);
            }
        }
    }

    private void EnsureEquipSlotFocus()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null)
        {
            return;
        }

        if (menu != null && menu.inSubMenu &&
            Inventory.Instance != null &&
            Inventory.Instance.bibleEquipDefaultSlotObj != null &&
            Inventory.Instance.bibleEquipDefaultSlotObj.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(Inventory.Instance.bibleEquipDefaultSlotObj);
        }
    }

    private static BibleSlot FindBibleSlot(int bibleItemId)
    {
        if (Inventory.Instance == null || Inventory.Instance.bibleSlots == null)
        {
            return null;
        }

        BibleSlot[] slots = Inventory.Instance.bibleSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].bibleSlotIndex == bibleItemId)
            {
                return slots[i];
            }
        }

        return null;
    }

    private static RectTransform FindBibleSlotRect(int bibleItemId)
    {
        BibleSlot slot = FindBibleSlot(bibleItemId);
        return slot != null ? slot.GetComponent<RectTransform>() : null;
    }

    private static void CollectBibleEquipSlotRects(List<RectTransform> buffer)
    {
        buffer.Clear();
        if (Inventory.Instance == null || Inventory.Instance.bibleEquipSlots == null)
        {
            return;
        }

        BibleEquipSlot[] slots = Inventory.Instance.bibleEquipSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            RectTransform rt = slots[i].GetComponent<RectTransform>();
            if (rt != null)
            {
                buffer.Add(rt);
            }
        }
    }

    private static TutorialAllowedInput GetDirectionAllowedInput(int slotIndex)
    {
        switch (slotIndex)
        {
            case 0: return TutorialAllowedInput.BibleDirectionUp;
            case 1: return TutorialAllowedInput.BibleDirectionRight;
            case 2: return TutorialAllowedInput.BibleDirectionDown;
            case 3: return TutorialAllowedInput.BibleDirectionLeft;
            default: return TutorialAllowedInput.AllBibleDirections;
        }
    }

    private string BuildStepMessage(BibleTutorialStep step)
    {
        // Return the {GLYPH:...} template so TutorialOverlayUI's InputGlyphText resolves glyphs via InputGlyphManager
        // and stays synchronized with live device switching and key rebinding.
        return TutorialTextFormatter.GetBibleStepTemplate(step, EquippedSlotIndex);
    }
}
