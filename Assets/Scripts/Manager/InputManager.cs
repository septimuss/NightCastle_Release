using System;
using UI.Popups;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[RequireComponent(typeof(PlayerInput))]
public class InputManager : MonoBehaviour
{
    [HideInInspector] public PlayerController pc;
    [HideInInspector] public Animator animator;
    [HideInInspector] public PlayerInput playerInput;
    [HideInInspector] public RebindUI rebindUI;
    [HideInInspector] public InputGlyphManager glyphManager;
    private InputActionMap savedActionMap;
    private InputActionMap activeActionMap;
    private ChapelSelectionUI chapelSelectionUI;
    [HideInInspector] public bool upPressed = false;
    [HideInInspector] public bool downPressed = false;
    public float readyCount = 0.1f; // 씬 로드 후 조작 입력을 받을때까지 대기할 시간
    [SerializeField, Range(0f, 1f)]
    private float moveDeadzone = 0.35f; // 스틱 미세 흔들림 무시
    [SerializeField] float mapToggleDebounce = 0.15f; // unscaled
    float _lastMapToggleTime = -999f;
    [Header("Map Hold Controls")]
    [SerializeField] private float mapPanSpeed = 800f;   // px/sec (Unscaled)
    [SerializeField] private float mapZoomSpeed = 1.5f;  // scale units/sec (Unscaled)
    private Vector2 mapPanInput = Vector2.zero;          // -1..1 (기본 WASD/스틱)
    private float mapZoomInput = 0f;                     // -1 = ZoomIn, +1 = ZoomOut

    public TutorialDeviceKind LastUsedDevice { get; private set; } = TutorialDeviceKind.Keyboard;
    public event Action<TutorialDeviceKind> OnDeviceChanged;

    #region Singleton
    private static InputManager instance;

    public static bool HasInstance => instance != null;

    public static InputManager Instance
    {
        get
        {
            if (instance == null)
            {
                InputManager inputManager = FindFirstObjectByType<InputManager>();
                if (inputManager != null)
                {
                    instance = inputManager;
                }
                else
                {
                    instance = Create();
                }
            }
            return instance;
        }
    }

    #endregion
    
    private static InputManager Create()
    {
        return Instantiate(Resources.Load<InputManager>("Prefabs/System/InputManager"));
    }
    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        TryGetComponent(out playerInput);
        TryGetComponent(out rebindUI);
        glyphManager = GetComponent<InputGlyphManager>() ?? gameObject.AddComponent<InputGlyphManager>();
        // 저장된 키 설정 복원
        LoadKeyConfig(playerInput.actions);

        var defaultMapName = playerInput.defaultActionMap;
        if (string.IsNullOrEmpty(defaultMapName))
        {
            Debug.LogWarning("[Input] Default Action Map이 비어 있습니다.");
            glyphManager.Initialize(this);
            return;
        }
        // 1) 전체 끄기 (맵/액션 전부)
        playerInput.actions.Disable();

        // 2) 기본 맵만 켜기 (내장 스위치 사용)
        //    내부적으로 현재 맵을 비활성/활성 처리하고 콜백까지 안전하게 다룹니다.
        playerInput.SwitchCurrentActionMap(defaultMapName);
        activeActionMap = playerInput.currentActionMap;

        HandleControlsChanged(playerInput);
        SubscribeDeviceTracking();
        glyphManager.Initialize(this);

        // 필요하면 현재 맵 참조
        // var activeMap = playerInput.currentActionMap;
    }

    private void OnEnable()
    {
        if (instance == this)
        {
            SubscribeDeviceTracking();
        }
    }

    private void OnDisable()
    {
        UnsubscribeDeviceTracking();
    }

    private void OnDestroy()
    {
        UnsubscribeDeviceTracking();
    }

    private void SubscribeDeviceTracking()
    {
        InputSystem.onActionChange -= HandleActionChange;
        InputSystem.onActionChange += HandleActionChange;

        if (playerInput != null)
        {
            playerInput.onControlsChanged -= HandleControlsChanged;
            playerInput.onControlsChanged += HandleControlsChanged;
        }
    }

    private void UnsubscribeDeviceTracking()
    {
        InputSystem.onActionChange -= HandleActionChange;

        if (playerInput != null)
        {
            playerInput.onControlsChanged -= HandleControlsChanged;
        }
    }

    private void HandleActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed) return;

        if (obj is InputAction action && action.activeControl != null)
        {
            TrackControlDevice(action.activeControl);
        }
    }

    private void HandleControlsChanged(PlayerInput input)
    {
        if (input == null) return;

        string scheme = input.currentControlScheme;
        if (!string.IsNullOrEmpty(scheme))
        {
            if (scheme.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                SetLastUsedDevice(TutorialDeviceKind.Gamepad);
                return;
            }

            if (scheme.IndexOf("keyboard", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                SetLastUsedDevice(TutorialDeviceKind.Keyboard);
                return;
            }
        }

        var devices = input.devices;
        for (int i = 0; i < devices.Count; i++)
        {
            if (devices[i] is Gamepad)
            {
                SetLastUsedDevice(TutorialDeviceKind.Gamepad);
                return;
            }

            if (devices[i] is Keyboard || devices[i] is Mouse)
            {
                SetLastUsedDevice(TutorialDeviceKind.Keyboard);
                return;
            }
        }
    }

    private void TrackInputDevice(InputAction.CallbackContext context)
    {
        if (!context.started && !context.performed) return;
        TrackControlDevice(context.control);
    }

    private void TrackControlDevice(InputControl control)
    {
        if (control == null) return;

        InputDevice device = control.device;
        if (device == null) return;

        if (device is Mouse && !(control is ButtonControl))
        {
            return;
        }

        float magnitude = control.EvaluateMagnitude();
        if (magnitude >= 0f && magnitude < moveDeadzone)
        {
            return;
        }

        if (device is Gamepad)
        {
            SetLastUsedDevice(TutorialDeviceKind.Gamepad);
        }
        else if (device is Keyboard || device is Mouse)
        {
            SetLastUsedDevice(TutorialDeviceKind.Keyboard);
        }
    }

    private void SetLastUsedDevice(TutorialDeviceKind deviceKind)
    {
        if (LastUsedDevice == deviceKind) return;

        LastUsedDevice = deviceKind;
        OnDeviceChanged?.Invoke(LastUsedDevice);
    }

    private static TutorialInputGate GetTutorialInputGate()
    {
        return TutorialManager.ActiveInputGate;
    }

    private static bool IsTutorialGateActive()
    {
        TutorialInputGate gate = TutorialManager.ActiveInputGate;
        return gate != null && gate.IsActive;
    }

    private void Update()
    {
        if (MapUI.Instance != null && MapUI.Instance.isMapVisible)
        {
            // 연속 패닝
            if (mapPanInput.sqrMagnitude > 0.0001f)
            {
                // 입력(-1..1)을 픽셀/초로 환산
                Vector2 deltaPx = mapPanInput * mapPanSpeed * Time.unscaledDeltaTime;
                MapUI.Instance.PanMap(deltaPx);
            }

            // 연속 줌
            if (Mathf.Abs(mapZoomInput) > 0.0001f)
            {
                float deltaScale = mapZoomInput * mapZoomSpeed * Time.unscaledDeltaTime;
                MapUI.Instance.ZoomMap(deltaScale);
            }
        }
    }

    private void InitializeActionMaps()
    {
        activeActionMap = playerInput.actions.FindActionMap(playerInput.defaultActionMap);
        foreach (var playerInputAction in playerInput.actions)
        {
            if (playerInputAction.actionMap.name != playerInput.defaultActionMap)
            {
                //Debug.Log(playerInputAction.actionMap.name);
                playerInput.actions.FindActionMap(playerInputAction.actionMap.name).Disable();
            }
        }
        SwitchActionMap(activeActionMap.name);
    }
    public void SaveKeyConfig(InputActionAsset actions)
    {
        var option = Serializer.Load<Option>("option");
        if (option == null)
        {
            option = new Option(); // 기본값
        }
        // 현재 Asset의 모든 바인딩 오버라이드를 JSON으로 직렬화
        option.bindingsJson = actions != null
            ? InputActionRebindingExtensions.SaveBindingOverridesAsJson(actions)
            : null;

        Serializer.Save<Option>("option", option);
    }
    public Option LoadKeyConfig(InputActionAsset actions)
    {
        var option = Serializer.Load<Option>("option");
        if (option == null)
        {
            option = new Option(); // 기본값
        }

        // 바인딩 JSON 복원
        if (actions != null && !string.IsNullOrEmpty(option.bindingsJson))
        {
            // 기존 오버라이드 제거 후 JSON 적용(기본값: removeExisting=true)
            InputActionRebindingExtensions.LoadBindingOverridesFromJson(actions, option.bindingsJson, true);
        }

        if (glyphManager != null)
        {
            glyphManager.NotifyBindingsChanged();
        }
        else if (InputGlyphManager.HasInstance)
        {
            InputGlyphManager.Instance.NotifyBindingsChanged();
        }

        return option;
    }
    // Scene loading owns a short lock, independent of the dialog/shop return map.
    private bool sceneLocked;
    private bool enableAfterLoad;

    internal void BeginSceneLock()
    {
        enableAfterLoad = activeActionMap != null && activeActionMap.enabled;
        sceneLocked = true;
        playerInput.actions.Disable();
    }

    internal void EndSceneLock()
    {
        if (!sceneLocked) return;
        sceneLocked = false;
        if (enableAfterLoad && activeActionMap != null)
        {
            if (playerInput.currentActionMap != activeActionMap)
                playerInput.SwitchCurrentActionMap(activeActionMap.name);
            if (!activeActionMap.enabled) activeActionMap.Enable();
        }
    }

    public void ToggleCurrentActionMap(bool _toggle)
    {
        if (sceneLocked) { enableAfterLoad = _toggle; return; }
        if (_toggle)
        {
            playerInput.actions.Enable();
        }
        else
        {
            playerInput.actions.Disable();
        }
    }
    public void SaveCurrentActionMap()
    {
        if (activeActionMap != null)
        {
            savedActionMap = activeActionMap;
            Debug.Log(savedActionMap.ToString());
        }
    }
    public void LoadCurrentActionMap()
    {
        if (savedActionMap != null)
        {
            activeActionMap.Disable();
            activeActionMap = savedActionMap;
            savedActionMap = null;
            if (sceneLocked) { enableAfterLoad = true; return; }
            activeActionMap.Enable();
        }
    }
    public void SwitchActionMap(string mapName)
    {
        activeActionMap.Disable();
        activeActionMap = playerInput.actions.FindActionMap(mapName);
        if (sceneLocked) enableAfterLoad = true;
        else
        {
            activeActionMap.Enable();
            playerInput.SwitchCurrentActionMap(mapName);
        }
        if (mapName == "ChapelSelection")
        {
            chapelSelectionUI = FindFirstObjectByType<ChapelSelectionUI>();
        }
    }
    // ChapelSelection 액션맵용 입력 처리
    public void OnChapelNavigate(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (!chapelSelectionUI.IsChapelSelectionActive) return;

        if (context.performed)
        {
            Vector2 input = context.ReadValue<Vector2>();

            if (input.y > 0.5f) chapelSelectionUI.NavigateUp();
            else if (input.y < -0.5f) chapelSelectionUI.NavigateDown();
            else if (input.x < -0.5f) chapelSelectionUI.NavigateLeft();
            else if (input.x > 0.5f) chapelSelectionUI.NavigateRight();
        }
    }

    public void OnChapelConfirm(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (context.performed && chapelSelectionUI.IsChapelSelectionActive)
        {
            chapelSelectionUI.ConfirmSelection();
        }
    }

    public void OnChapelCancel(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (context.performed && chapelSelectionUI != null && chapelSelectionUI.IsChapelSelectionActive)
        {
            chapelSelectionUI.HideChapelSelection();
        }
    }
    public void OnMove(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;

        if (context.canceled)
        {
            if (pc != null) pc.inputmove = 0f;
            return;
        }

        if (IsTutorialGateActive())
        {
            if (pc != null) pc.inputmove = 0f;
            return;
        }

        if (context.started || context.performed)
        {
            // 수평만 취급, 수직은 완전히 무시
            Vector2 input = context.ReadValue<Vector2>();
            float x = input.x;

            // 데드존 + 스냅 (-1, 0, 1)
            if (Mathf.Abs(x) < moveDeadzone)
                pc.inputmove = 0f;
            else
                pc.inputmove = Mathf.Sign(x); // -1 또는 +1
        }
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            if (IsTutorialGateActive()) return;

            if (pc != null && pc.TryDropThroughPlatform())
            {
                animator.SetBool("jumpPress", false);
                return;
            }
            else if (pc != null && pc.CheckJumpable())
            {
                pc.JumpStart();
                animator.SetBool("jumpPress", true);
            }
        }
        else
        {
            animator.SetBool("jumpPress", false);
        }
    }
    public void OnUp(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive)
            {
                if (gate.IsAllowed(TutorialAllowedInput.BibleDirectionUp) && pc != null && pc.castFinished && pc.IsDirectionReady(0))
                {
                    upPressed = true;
                    animator.SetTrigger(DataBase.Instance.currentMagic[0].magicName);
                }
                return;
            }

            upPressed = true;

            if (pc.castFinished && pc.IsDirectionReady(0))
            {
                animator.SetTrigger(DataBase.Instance.currentMagic[0].magicName);
            }
            else if (DataBase.Instance.interactionInputable)
            {
                DataBase.Instance.inputInteraction = true;
            }
        }
        else if (context.canceled && animator != null)
        {
            upPressed = false;
            DataBase.Instance.inputInteraction = false;
        }
    }
    public void OnDown(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive)
            {
                if (gate.IsAllowed(TutorialAllowedInput.BibleDirectionDown) && pc != null && pc.castFinished && pc.IsDirectionReady(2))
                {
                    downPressed = true;
                    animator.SetTrigger(DataBase.Instance.currentMagic[2].magicName);
                }
                return;
            }

            downPressed = true;

            if (pc != null && pc.castFinished && pc.IsDirectionReady(2))
            {
                animator.SetTrigger(DataBase.Instance.currentMagic[2].magicName);
            }
            else if (pc != null && pc.GetGrounded())
            {
                animator.SetBool("sitdown", true);
            }
        }
        else if (context.canceled)
        {
            downPressed = false;
            animator.SetBool("sitdown", false);
        }
    }
    public void OnRight(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.BibleDirectionRight))
            {
                return;
            }

            if (pc.castFinished && pc.IsDirectionReady(1))
            {
                animator.SetTrigger(DataBase.Instance.currentMagic[1].magicName);
            }
        }
    }
    public void OnLeft(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.BibleDirectionLeft))
            {
                return;
            }

            if (pc.castFinished && pc.IsDirectionReady(3))
            {
                animator.SetTrigger(DataBase.Instance.currentMagic[3].magicName);
            }
        }
    }
    public void OnAttack(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            if (IsTutorialGateActive()) return;

            if (!pc.dashing)
            {
                if (pc.isBowMode)
                {
                    pc.StartBowAiming();
                }
                else
                {
                    animator.SetTrigger("attack");
                }
            }
        }
        else if (context.canceled)
        {
            if (pc.isBowMode && pc.isAiming)
            {
                pc.FireBow();
            }
            else
            {
                animator.ResetTrigger("attack");
            }
        }
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            if (IsTutorialGateActive()) return;

            if (pc.EnoughDashCost() && pc.CheckDashable())
            {
                animator.SetTrigger("dash");
            }
        }
        else
        {
            animator.ResetTrigger("dash");
        }
    }
    public void OnMagicUse(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (animator == null) return;
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.BibleCastHold))
            {
                return;
            }

            animator.SetBool("cast", true);
        }
        else
        {
            animator.SetBool("cast", false);
        }
    }

    public bool CanSwapWeaponNow()
    {
        DataBase db = DataBase.Instance;
        if (db == null || !db.HasSubWeapon) return false;

        if (IsTutorialGateActive()) return false;
        if (MenuService.HasActiveMenu) return false;
        if (PopupUI.HasInstance && PopupUI.Instance.IsAnyPopupActive) return false;
        if (DialogUI.HasInstance && DialogUI.Instance.gameObject.activeInHierarchy) return false;
        if (MapUI.HasInstance && MapUI.Instance.isMapVisible) return false;
        if (SmithManager.IsAnyEnhanceUIActive || LaboratoryManager.IsAnyEnhanceUIActive) return false;

        if (db.isPlayerDead || db.isInputBlocked) return false;
        if (pc == null || animator == null) return false;

        if (pc.dead || pc.damaged || pc.inputattack || pc.isAiming || pc.dashing ||
            animator.GetBool("cast") || pc.castFinished)
        {
            return false;
        }

        if (pc.inAir || pc.airDashing || pc.doubleJumping || !pc.GetGrounded() || !animator.GetBool("grounded"))
        {
            return false;
        }

        return true;
    }

    public void OnWeaponSwap(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (!context.performed || !CanSwapWeaponNow()) return;

        if (DataBase.Instance.SwapEquippedWeapon())
        {
            SoundManager.Instance?.PlaySound2D("confirm", 0f, false, SoundType.SFX);
        }
    }
    public void OnOpenMenu(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.OpenMenu))
            {
                return;
            }

            IMenuController menuCtrl = MenuService.Current;
            if (menuCtrl != null)
            {
                menuCtrl.OpenMenu();
            }
        }
    }
    public void OnNavigateMap(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive())
        {
            mapPanInput = Vector2.zero;
            return;
        }
        if (!MapUI.Instance.isMapVisible) return;

        if (context.started || context.performed)
            mapPanInput = context.ReadValue<Vector2>();   // -1..1
        else if (context.canceled)
            mapPanInput = Vector2.zero;
    }
    public void OnToggleMap(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (!context.performed) return;
        if (Time.unscaledTime - _lastMapToggleTime < mapToggleDebounce) return;
        _lastMapToggleTime = Time.unscaledTime;

        MapUI.Instance.ToggleMap();
        if (MapUI.Instance.isMapVisible)
        {
            mapPanInput = Vector2.zero;
            mapZoomInput = 0f;
            MapUI.Instance.ResetZoomToDefault(centerOnPlayer: true);
        }
        MapUI.Instance.ShowMapControl();
    }
    public void OnMapZoomIn(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive())
        {
            mapZoomInput = 0f;
            return;
        }
        if (!MapUI.Instance.isMapVisible) return;

        if (context.started || context.performed)
            mapZoomInput = -1f;       // Zoom In 방향
        else if (context.canceled)
            mapZoomInput = 0f;
    }

    public void OnMapZoomOut(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive())
        {
            mapZoomInput = 0f;
            return;
        }
        if (!MapUI.Instance.isMapVisible) return;

        if (context.started || context.performed)
            mapZoomInput = +1f;       // Zoom Out 방향
        else if (context.canceled)
            mapZoomInput = 0f;
    }
    public void OnMapCenter(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (MapUI.Instance.isMapVisible && context.performed)
        {
            MapUI.Instance.CenterOnPlayer();
        }
    }


    public void OnNavigate(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (context.performed)
        {

        }
    }
    public void OnConfirm(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (context.performed && InGameUIManager.HasInstance && InGameUIManager.Instance.IsTutorialVideoActive)
        {
            InGameUIManager.Instance.TryConfirmTutorialVideo();
            return;
        }
        if (context.performed)
        {
            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive && !gate.IsAllowed(TutorialAllowedInput.UiConfirm))
            {
                return;
            }
        }
        if (context.performed && DialogUI.Instance != null)
        {
            if (DialogUI.Instance.gameObject.activeSelf)
            {
                DialogUI.Instance.SkipByDialogId(DialogUI.Instance.currentDialogId, false);
            }
        }
    }

    public void OnCancle(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (context.performed)
        {
            if (LanguageSelectPopup.IsAnyPopupOpen)
            {
                return;
            }

            TutorialInputGate gate = GetTutorialInputGate();
            if (gate != null && gate.IsActive)
            {
                if (!gate.IsAllowed(TutorialAllowedInput.UiCancel))
                {
                    return;
                }

                IMenuController menuCtrl = MenuService.Current;
                if (menuCtrl != null)
                {
                    if (menuCtrl.IsInSubMenu)
                    {
                        if (gate.CanOutSubMenu())
                        {
                            menuCtrl.ExitSubMenu();
                        }
                    }
                    else if (menuCtrl.IsMenuOpen)
                    {
                        if (gate.CanCloseMenu())
                        {
                            menuCtrl.CloseMenu();
                        }
                    }
                }
                return;
            }

            // LaboratoryManager가 활성화되어 있고 enhanceUI가 열려있는 경우
            LaboratoryManager labManager = FindFirstObjectByType<LaboratoryManager>();
            if (labManager != null && labManager.IsEnhanceUIActive() && !labManager.IsPopupActive())
            {
                labManager.CloseEnhanceUI();
                return;
            }
            // SmithManager가 활성화되어 있고 enhanceUI가 열려있는 경우
            SmithManager smithManager = FindFirstObjectByType<SmithManager>();
            if (smithManager != null && smithManager.IsEnhanceUIActive() && !smithManager.IsPopupActive())
            {
                smithManager.CloseEnhanceUI();
                return;
            }
            // 기존 메뉴 cancel 로직
            IMenuController activeMenu = MenuService.Current;
            if (activeMenu != null)
            {
                if (activeMenu.IsInSubMenu)
                {
                    activeMenu.ExitSubMenu();
                }
                else if (activeMenu.IsMenuOpen)
                {
                    activeMenu.CloseMenu();
                }
            }
        }
    }
    public void OnSkip(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (context.performed && DialogUI.Instance != null)
        {
            if (DialogUI.Instance.gameObject.activeSelf)
            {
                DialogUI.Instance.SkipByDialogId(DialogUI.Instance.currentDialogId, false);
            }
        }
    }

    public void OnSkipDialogId(InputAction.CallbackContext context)
    {
        TrackInputDevice(context);
        if (IsTutorialGateActive()) return;
        if (context.performed && DialogUI.Instance != null)
        {
            if (DialogUI.Instance.gameObject.activeSelf)
            {
                DialogUI.Instance.SkipCurrentDialogId();
            }
        }
    }
}
