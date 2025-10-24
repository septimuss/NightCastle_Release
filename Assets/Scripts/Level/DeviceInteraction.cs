using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class DeviceInteraction : MonoBehaviour
{
    private InteractionManager interactionManager;
    [Header("Target")]
    [SerializeField] public GameObject targetObject;
    [Header("Camera Setting")]
    [SerializeField] public CinemachineVirtualCamera targetCamera;
    [SerializeField] public CinemachineVirtualCamera currentCamera;
    [Header("BlendStyle")]
    [SerializeField] public float newBlendTime = 2.0f;
    [SerializeField] public CinemachineBlendDefinition.Style newBlendStyle;
    [SerializeField] public float defaultBlendTime = 0f;
    [SerializeField] public CinemachineBlendDefinition.Style defaultBlendStyle;

    private CinemachineBrain cinemachineBrain;

    // 디바이스는 반드시 인터렉션 매니져가 필요하다.
    private void Awake()
    {
        TryGetComponent(out interactionManager);
    }

    // 한번 조작한 인터렉션은 target 상태를 유지해줘야한다.
    private void Start()
    {
        foreach (var item in DataBase.Instance.interactions)
        {
            if (item.id == interactionManager.id)
            {
                if(targetObject != null)
                {
                    targetObject.SetActive(!targetObject.activeSelf);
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
        }
    }

    public void ActiveTarget()
    {
        DataBase.Instance.PauseGame(interactionManager.pauseGame);
        InGameUIManager.Instance.ToggleBox(true, false);
        StartCoroutine(TargetObjectActive());
    }


    IEnumerator TargetObjectActive()
    {
        targetCamera.gameObject.SetActive(true);
        CameraBlendChange(true);
        yield return new WaitForSecondsRealtime(1f);
        targetCamera.Priority = 10;
        targetCamera.Follow = targetObject.transform;
        yield return new WaitForSecondsRealtime(newBlendTime);
        InGameUIManager.Instance.ToggleBox(false, false);
        yield return new WaitForSecondsRealtime(1f);
        SoundManager.Instance.PlaySound2D("deviceActivate", 0f, false, SoundType.SFX);
        targetObject.SetActive(!targetObject.activeSelf);
        yield return new WaitForSecondsRealtime(2f);
        InGameUIManager.Instance.ToggleBox(true, false);
        targetCamera.Follow = null;
        targetCamera.Priority = 0;
        currentCamera.Priority = 10;
        yield return new WaitForSecondsRealtime(newBlendTime);
        CameraBlendChange(false);
        InGameUIManager.Instance.ToggleBox(false, true);
        DataBase.Instance.PauseGame(false);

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
