using UnityEngine;

public class SoundController : MonoBehaviour
{
    [SerializeField] public string audioSource;
    [SerializeField] public float delay = 0f;
    [SerializeField] public bool loop = false;
    [SerializeField] private SoundType type;
    [SerializeField] public bool autoStart;

    public void Start()
    {
        if (autoStart && audioSource != null)
        {
            if (type == SoundType.BGM)
            {
                PlayBGM(audioSource);
            }
        }
    }

    public void PlayBGM(string audioSource)
    {
        if(audioSource != null)
        {
            SoundManager.Instance.TransitionBGM(audioSource, 1f);
        }
        else
        {
            Debug.Log("audio source가 저징되지 않았습니다");
        }
    }
    public void PlaySFX(string audioSource)
    {
        if (audioSource != null)
        {
            SoundManager.Instance.PlaySound2D(audioSource, 0f, false, SoundType.SFX);
        }
        else
        {
            Debug.Log("audio source가 저징되지 않았습니다");
        }
    }
}
