using System.Collections;
using System.Runtime.CompilerServices;
using Cinemachine;
using UnityEngine;

public class DeviceCameraController : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] public GameObject animationObject;
    [SerializeField] public GameObject targetObject;
    [SerializeField] private Vector3 movePosition;
    [SerializeField] private float moveDuration = 1.0f;
    [Header("Camera")]
    [SerializeField] private bool enableCameraMovement = true; // 카메라 무브 활성화 여부
    [SerializeField] public GameObject carmeraNode;
    [SerializeField] private CinemachineVirtualCamera deviceCamera; // 인스펙터에서 연결 또는 인스턴스 생성
    [SerializeField] private CinemachineVirtualCamera currentCamera;
    [Header("Shake")]
    [SerializeField] private bool enableObjectShake = true;
    [SerializeField] private GameObject shakeNode;
    [SerializeField] private float objectShakeDuration = 1f;
    [SerializeField] private float objectShakeMagnitude = 0.2f;
    [Header("BlendStyle")]
    [SerializeField] private float newBlendTime = 3.0f;
    [SerializeField] private CinemachineBlendDefinition.Style newBlendStyle;
    [SerializeField] private float defaultBlendTime = 0f;
    [SerializeField] private CinemachineBlendDefinition.Style defaultBlendStyle;
    private CinemachineBrain cinemachineBrain;
    private InteractionManager interactionManager;
    private Coroutine movementCoroutine;
    private Vector3 targetPosition;

    private void Awake()
    {
        TryGetComponent(out interactionManager);
        targetPosition = targetObject.transform.position + movePosition;
        if (deviceCamera == null)
        {
            // 필요한 경우 인스턴스 생성
            GameObject camObj = new GameObject("DeviceCamera");
            deviceCamera = camObj.AddComponent<CinemachineVirtualCamera>();
            deviceCamera.Priority = 0;
            deviceCamera.gameObject.SetActive(false);
        }
    }
    private void Start()
    {
        foreach (var item in DataBase.Instance.interactions)
        {
            if (item.id == interactionManager.id)
            {
                if (targetObject != null)
                {
                    targetObject.SetActive(!targetObject.activeSelf);
                    if (animationObject != null)
                    animationObject.SetActive(false);
                }
            }
        }
    }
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
        if (targetObject != null)
        {
            ActiveTarget();
            if (animationObject != null)
                animationObject.SetActive(false);
        }
    }
    private void MoveTarget()
    {
        if (movementCoroutine != null) StopCoroutine(movementCoroutine);
        movementCoroutine = StartCoroutine(MoveCoroutine(targetObject.transform.position, targetPosition));
    }
    private IEnumerator MoveCoroutine(Vector3 from, Vector3 to)
    {
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            float delta = Time.unscaledDeltaTime; // timeScale 영향을 받지 않는 deltaTime 사용
            elapsed += delta;

            float t = Mathf.Clamp01(elapsed / moveDuration);
            targetObject.transform.position = Vector3.Lerp(from, to, t);
            yield return null;
        }
        targetObject.SetActive(!targetObject.activeSelf);
    }
    public void ActiveTarget()
    {
        if(DataBase.Instance != null && InGameUIManager.Instance != null)
        {
            DataBase.Instance.PauseGame(interactionManager.pauseGame);
            InGameUIManager.Instance.ToggleBox(true, false);
            StartCoroutine(TargetObjectActive());
        }
    }
    IEnumerator TargetObjectActive()
    {
        // 디바이스 카메라 활성화
        deviceCamera.gameObject.SetActive(true);
        deviceCamera.transform.position = currentCamera.transform.position;
        deviceCamera.Priority = 11;
        if (enableCameraMovement)
        {
            CameraBlendChange(true); // 블렌드 설정
            deviceCamera.Follow = carmeraNode.transform;
            deviceCamera.LookAt = carmeraNode.transform;

            yield return new WaitForSecondsRealtime(newBlendTime);
        }

        // 이펙트 및 사운드 처리
        SoundManager.Instance.PlaySound2D("deviceActivate", 0f, false, SoundType.SFX);


        if (enableObjectShake && shakeNode != null)
        {
            StartCoroutine(ShakeObject(shakeNode.transform, objectShakeDuration, objectShakeMagnitude));
        }

        MoveTarget(); // 이제 timeScale=0 상태에서도 정상 동작

        yield return new WaitForSecondsRealtime(moveDuration + 1f);

        if (enableCameraMovement)
        {
            deviceCamera.Priority = 0;
            currentCamera.Priority = 10;
            yield return new WaitForSecondsRealtime(newBlendTime);
            deviceCamera.gameObject.SetActive(false);
            CameraBlendChange(false);
        }

        InGameUIManager.Instance.ToggleBox(false, true);
        DataBase.Instance.PauseGame(false); // 전체 시퀀스 종료 시점에만 호출
    }
    private IEnumerator ShakeObject(Transform obj, float duration, float magnitude)
    {
        Vector3 originalPos = obj.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            obj.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        obj.localPosition = originalPos;
    }

    public void CameraBlendChange(bool _toggle)
    {
        if (Camera.main.TryGetComponent(out CinemachineBrain _brain))
        {
            cinemachineBrain = _brain;
        }
        if (cinemachineBrain != null)
        {
            if (_toggle)
            {
                CinemachineBlendDefinition defaultBlend = new CinemachineBlendDefinition
                {
                    m_Style = newBlendStyle,   // 전환용 블렌드 스타일 설정
                    m_Time = newBlendTime      // 전환용 블렌드 시간 설정
                };
                cinemachineBrain.m_DefaultBlend = defaultBlend;
            }
            else
            {
                CinemachineBlendDefinition defaultBlend = new CinemachineBlendDefinition
                {
                    m_Style = defaultBlendStyle,   // 기본 블렌드 스타일로 롤백 (cut)
                    m_Time = defaultBlendTime      // 기본 블랜드이 cut이지만 바뀔수 있음
                };
                cinemachineBrain.m_DefaultBlend = defaultBlend;
            }
        }
    }
}
