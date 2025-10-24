using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(AudioSource))]
public class TemporarySoundPlayer : MonoBehaviour
{
    private AudioSource mAudioSource;

    public string ClipName => mAudioSource != null && mAudioSource.clip != null ? mAudioSource.clip.name : string.Empty;

    private void Awake()
    {
        mAudioSource = GetComponent<AudioSource>();
        // 기본값 안전망
        mAudioSource.playOnAwake = false;
        mAudioSource.loop = false;
    }

    // === 초기화 ===
    public void InitSound2D(AudioClip clip)
    {
        mAudioSource.clip = clip;
        mAudioSource.spatialBlend = 0f;            // 2D
    }

    public void InitSound3D(AudioClip clip, float minDistance, float maxDistance)
    {
        mAudioSource.clip = clip;
        mAudioSource.spatialBlend = 1f;            // 3D
        mAudioSource.rolloffMode = AudioRolloffMode.Linear;
        mAudioSource.minDistance = minDistance;
        mAudioSource.maxDistance = maxDistance;
    }

    public void Play(AudioMixerGroup group, float delay, bool isLoop)
    {
        mAudioSource.outputAudioMixerGroup = group;
        mAudioSource.loop = isLoop;

        if (delay > 0f) mAudioSource.PlayDelayed(delay);
        else mAudioSource.Play();

        if (!isLoop) StartCoroutine(Co_DestroyWhenFinished());
    }

    private IEnumerator Co_DestroyWhenFinished()
    {
        // pitch 변경/Stop 등 반영 위해 isPlaying 감시
        while (mAudioSource != null && (mAudioSource.isPlaying || mAudioSource.time > 0f))
            yield return null;

        Destroy(gameObject);
    }

    // === 풀링 지원 ===
    public void StopImmediate()
    {
        if (mAudioSource == null) return;
        mAudioSource.Stop();
        mAudioSource.time = 0f;
    }

    public void ResetForPool()
    {
        // 재사용 안전 상태로 초기화
        StopImmediate();
        transform.SetParent(null);
        gameObject.SetActive(false);
    }

    public void ReactivateFromPool()
    {
        gameObject.SetActive(true);
    }

    public AudioSource GetSource() => mAudioSource;
}
