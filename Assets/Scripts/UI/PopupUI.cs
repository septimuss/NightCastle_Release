using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace UI.Popups
{
    public class Popup
    {
        public string Message = "Message";
        public UnityAction Onclose;
        public UnityAction Onagree;
        public UnityAction Onnegate;
        public PopupType popupType;
    }
    public enum PopupType
    {
        message,
        select,
        talk,
    }
    public class PopupUI : MonoBehaviour
    {
        private const string PopupPrefabResourcePath = "Prefabs/UI/PopupUI";

        private static PopupUI instance;
        private static bool isApplicationQuit = false;

        public static bool HasInstance => instance != null;

        public static PopupUI Instance
        {
            get
            {
                if (isApplicationQuit)
                {
                    return null;
                }

                if (instance == null)
                {
                    PopupUI existing = FindFirstObjectByType<PopupUI>();
                    if (existing != null)
                    {
                        instance = existing;
                    }
                    else
                    {
                        instance = Create();
                    }
                }

                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            isApplicationQuit = false;
        }

        private static PopupUI Create()
        {
            PopupUI prefab = Resources.Load<PopupUI>(PopupPrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[PopupUI] Failed to load prefab at Resources/{PopupPrefabResourcePath}.");
                return null;
            }

            return Instantiate(prefab);
        }

        [SerializeField] public GameObject messagePopup;
        [SerializeField] public GameObject selectPopup;
        [SerializeField] TextMeshProUGUI messageUIText;
        [SerializeField] TextMeshProUGUI selectUIText;
        [SerializeField] GameObject closeButton;
        [SerializeField] GameObject yesButton;
        [SerializeField] GameObject noButton;

        public bool IsAnyPopupActive =>
            (messagePopup != null && messagePopup.activeInHierarchy) ||
            (selectPopup != null && selectPopup.activeInHierarchy);

        private Popup popup = new Popup();
        private Button closeBT;
        private Button yesBT;
        private Button noBT;
        // PopupUI.cs에 마지막으로 선택된 객체를 추적하는 변수 추가
        private GameObject lastSelectedObject;
        // 팝업을 열기 전에 활성화되었던 캔버스
        private CanvasGroup lastActiveCanvas;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            closeBT = closeButton.GetComponent<Button>();
            yesBT = yesButton.GetComponent<Button>();
            noBT = noButton.GetComponent<Button>();
            closeBT.onClick.RemoveAllListeners();
            yesBT.onClick.RemoveAllListeners();
            noBT.onClick.RemoveAllListeners();
            closeBT.onClick.AddListener(CloseResult);
            yesBT.onClick.AddListener(YesResult);
            noBT.onClick.AddListener(NoResult);
        }

        private void OnApplicationQuit()
        {
            isApplicationQuit = true;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
        public PopupUI SetCanvas(CanvasGroup canvas)
        {
            lastActiveCanvas = canvas;
            return Instance;
        }
        public PopupUI PopupType(PopupType type)
        {
            switch (type)
            {
                case Popups.PopupType.message:
                    popup.popupType = Popups.PopupType.message;
                    break;
                case Popups.PopupType.select:
                    popup.popupType = Popups.PopupType.select;
                    break;
                case Popups.PopupType.talk:
                    popup.popupType = Popups.PopupType.talk;
                    break;
            }
            return Instance;
        }

        public PopupUI SetMessage(string message)
        {
            popup.Message = message;
            return Instance;
        }
        public PopupUI OnYes(UnityAction action)
        {
            popup.Onagree = action;
            return Instance;
        }
        public PopupUI OnNo(UnityAction action)
        {
            popup.Onnegate = action;
            return Instance;
        }
        public PopupUI OnClose(UnityAction action)
        {
            popup.Onclose = action;
            return Instance;
        }
        //show dialog
        public void Show()
        {
            InputManager.Instance.SwitchActionMap("UI");
            // 현재 선택된 UI 요소 저장
            lastSelectedObject = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(null);
            switch (popup.popupType)
            {
                case Popups.PopupType.message:
                    InputGlyphText.AttachOrGet(messageUIText).SetTemplate(popup.Message);
                    messagePopup.SetActive(true);
                    closeBT.Select();
                    break;
                case Popups.PopupType.select:
                    InputGlyphText.AttachOrGet(selectUIText).SetTemplate(popup.Message);
                    selectPopup.SetActive(true);
                    yesBT.Select();
                    break;
            }
        }
        public void CloseResult()
        {
            SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
            messagePopup.SetActive(false);
            //invoke OnClose Event
            if (popup.Onclose != null)
            {
                popup.Onclose.Invoke();
                ResetPopup();
            }
            // UI 상태 복원
            RestoreUIState();
        }

        public void YesResult()
        {
            SoundManager.Instance.PlaySound2D("confirm", 0f, false, SoundType.SFX);
            selectPopup.SetActive(false);
            //invoke OnClose Event
            if (popup.Onagree != null)
            {
                popup.Onagree.Invoke();
            }
            // UI 상태 복원 (콜백에서 처리하지 않은 경우)
            if (!IsPopupActive())
            {
                RestoreUIState();
            }
        }
        public void NoResult()
        {
            SoundManager.Instance.PlaySound2D("cancel", 0f, false, SoundType.SFX);
            selectPopup.SetActive(false);
            //invoke OnClose Event
            if (popup.Onnegate != null)
            {
                popup.Onnegate.Invoke();
            }
            // UI 상태 복원
            RestoreUIState();
        }
        private void RestoreUIState()
        {
            // 마지막 캔버스가 있다면 활성화
            if (lastActiveCanvas != null)
            {
                lastActiveCanvas.interactable = true;
            }

            // 마지막으로 선택된 UI 요소가 있고 활성 상태라면 선택
            if (lastSelectedObject != null && lastSelectedObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(lastSelectedObject);
            }
        }

        private bool IsPopupActive()
        {
            return IsAnyPopupActive;
        }
        public void ResetPopup()
        {
            popup = new Popup();
            // 팝업 체인이 있는 경우를 위해 여기서는 상태를 초기화하지 않음
            if (!IsPopupActive())
            {
                lastSelectedObject = null;
                lastActiveCanvas = null;
            }
        }
    }
}
