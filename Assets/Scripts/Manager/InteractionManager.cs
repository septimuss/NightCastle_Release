using UnityEngine;
using System.Collections; 

public class InteractionManager : MonoBehaviour
{
    [SerializeField] private GameObject interactionActiveImage;

    [Header("Variables")]
    public int id;
    public bool instantType;
    public bool loop;
    public bool disappear;
    public bool pauseGame;

    [HideInInspector] public Interaction interactionInfo;
    [HideInInspector] public Collider2D triggercollider;

    // 상태 관리 변수들 추가
    private bool isPlayerInside = false;
    private bool hasTriggered = false;
    private bool isProcessing = false;
    private Coroutine cooldownCoroutine;
    private const float INTERACTION_COOLDOWN = 0.5f;

    public event System.Action OnInteractionTriggered;

    private void Awake()
    {
        TryGetComponent(out triggercollider);
    }
    private void Start()
    {
        interactionInfo = DataBase.Instance.interactions.Find(x => x.id == id);
        if (interactionInfo != null)
        {
            if (disappear)
            {
                gameObject.SetActive(false);
                return;
            }
            if (!interactionInfo.loop)
            {
                triggercollider.enabled = false;
            }
            else
            {
                return;
            }
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("PlayerBody") || isProcessing) return;

        isPlayerInside = true;

        if (instantType)
        {
            TryTriggerInteraction();
        }
        else if (DataBase.Instance != null)
        {
            SetInteractionUI(true);
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!collision.CompareTag("PlayerBody") || !isPlayerInside || isProcessing) return;

        if (!instantType && DataBase.Instance != null &&
            DataBase.Instance.interactionInputable && DataBase.Instance.inputInteraction)
        {
            TryTriggerInteraction();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("PlayerBody")) return;

        isPlayerInside = false;

        if (!instantType && DataBase.Instance != null)
        {
            SetInteractionUI(false);
        }
    }

    private void TryTriggerInteraction()
    {
        // 중복 실행 방지
        if (isProcessing || (hasTriggered && !loop)) return;

        isProcessing = true;
        hasTriggered = true;

        // 입력 상태 즉시 리셋
        if (DataBase.Instance != null)
        {
            DataBase.Instance.interactionInputable = false;
            DataBase.Instance.inputInteraction = false;
        }

        SetInteractionUI(false);
        TriggerInteraction();

        // 쿨다운 시작
        if (cooldownCoroutine != null) StopCoroutine(cooldownCoroutine);
        cooldownCoroutine = StartCoroutine(InteractionCooldown());
    }

    private void SetInteractionUI(bool active)
    {
        if (DataBase.Instance != null)
        {
            DataBase.Instance.interactionInputable = active;
        }

        if (interactionActiveImage != null)
        {
            interactionActiveImage.SetActive(active);
        }
    }

    private IEnumerator InteractionCooldown()
    {
        yield return new WaitForSeconds(INTERACTION_COOLDOWN);

        isProcessing = false;

        // loop인 경우 다시 활성화
        if (loop && isPlayerInside)
        {
            hasTriggered = false;
            if (!instantType)
            {
                SetInteractionUI(true);
            }
        }
    }
    public void InteractionInfoSetting(bool _active)
    {
        if (id != 0)
        {
            interactionInfo = new Interaction();
            interactionInfo.id = id;
            interactionInfo.active = _active;
            interactionInfo.loop = loop;
            if (DataBase.Instance.interactions.Find(x => x.id == id) == null)
            {
                DataBase.Instance.interactions.Add(interactionInfo);
            }
        }
        else
        {
            return;
        }

    }
    private void TriggerInteraction()
    {
        if (!loop)
        {
            // 루프가 아닐때만 인터렉션에 저장
            InteractionInfoSetting(true);
        }
        OnInteractionTriggered?.Invoke();
    }
}