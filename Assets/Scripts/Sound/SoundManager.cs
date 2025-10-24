using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public enum SoundType
{
    BGM,
    SFX,
}

public class SoundManager : Singleton<SoundManager>
{
    [SerializeField] private Transform mLoopRoot;

    [Header("Mixer")]
    [SerializeField] private AudioMixer mAudioMixer;

    [Header("Clips (Inspector에서 미리 넣기)")]
    [SerializeField] private AudioClip[] mPreloadClips;

    // 이름 → 클립 캐시(대소문자 무시: 예기치 못한 이름 대소문자 오류 예방)
    private Dictionary<string, AudioClip> mClipsDictionary;

    [Header("Dedup (중복 억제)")]
    [Tooltip("같은 SFX가 이 시간(초) 이내에 다시 들어오면 무시")]
    [SerializeField] private float sfxDedupInterval = 0.05f;

    // 최근 SFX 재생 시각 기록(clipName 기준)
    private readonly Dictionary<string, float> _lastPlayedAt = new();

    // === 루프 관리/풀링 ===
    // 현재 활성 루프(동일 clipName은 1개만 유지)
    private readonly Dictionary<string, TemporarySoundPlayer> _activeLoops = new();

    // clipName별 풀(Stop 시 파괴 대신 여기로 반환)
    private readonly Dictionary<string, Stack<TemporarySoundPlayer>> _loopPool = new();

    private Coroutine _bgmTransitionCo;

    private void Awake()
    {
        if (mLoopRoot == null)
        {
            var go = new GameObject("SoundLoopPool");
            go.transform.SetParent(transform);
            mLoopRoot = go.transform;
        }
    }

    private void Start()
    {
        // 사전 초기화(대소문자 무시)
        mClipsDictionary = new Dictionary<string, AudioClip>(System.StringComparer.OrdinalIgnoreCase);

        if (mPreloadClips != null)
        {
            foreach (var clip in mPreloadClips)
            {
                if (clip == null)
                {
                    Debug.LogWarning("[Sound] mPreloadClips에 null 항목이 있습니다. 무시합니다.");
                    continue;
                }
                if (!mClipsDictionary.TryAdd(clip.name, clip))
                {
                    Debug.LogWarning($"[Sound] 중복된 이름 감지: '{clip.name}'. 첫 번째 항목만 사용합니다.");
                }
            }
        }
    }

    /// <summary>
    /// 현재 재생 중인 BGM을 페이드아웃한 뒤, 새로운 BGM을 페이드인하여 전환한다.
    /// - fadeSeconds: 페이드아웃/페이드인 각각의 소요 시간
    /// - nextClipName: 전환할 대상 BGM 이름 (mPreloadClips에 등록되어 있어야 함)
    /// </summary>
    public void TransitionBGM(string nextClipName, float fadeSeconds = 1.0f)
    {
        if (_bgmTransitionCo != null) StopCoroutine(_bgmTransitionCo);

        fadeSeconds = Mathf.Max(0f, fadeSeconds);

        if (string.IsNullOrEmpty(nextClipName))
        {
            // 새 곡 전환 없이, 현재 곡을 단순 Fade-In (0 -> 1) 시킨다
            var current = FindActiveBgmPlayer(); // 이미 존재하는 헬퍼
            if (current != null)
            {
                _bgmTransitionCo = StartCoroutine(Co_FadeCurrentBgmTo(current, 1f, fadeSeconds));
            }
            else
            {
                Debug.LogWarning("[Sound] TransitionBGM: no active BGM to fade.");
            }
            return;
        }

        _bgmTransitionCo = StartCoroutine(Co_TransitionBGM(nextClipName, fadeSeconds));
    }

    // 현재 활성 BGM 플레이어 찾기 (PlaySound2D로 생성된 루프 대상)
    private TemporarySoundPlayer FindActiveBgmPlayer()
    {
        var bgmGroup = GetMixerGroup(SoundType.BGM);
        foreach (var kv in _activeLoops)
        {
            var p = kv.Value;
            var src = p?.GetSource();
            if (src != null && src.loop && src.isPlaying && src.outputAudioMixerGroup == bgmGroup)
                return p;
        }
        return null;
    }
    private IEnumerator Co_FadeCurrentBgmTo(TemporarySoundPlayer player, float targetVolume, float fadeSeconds)
    {
        var src = player?.GetSource();
        if (src == null) yield break;

        float start = Mathf.Clamp01(src.volume);
        float t = 0f;

        // 페이드 시간 0 처리
        if (fadeSeconds <= 0f)
        {
            src.volume = targetVolume;
            _bgmTransitionCo = null;
            yield break;
        }

        while (t < fadeSeconds && src != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeSeconds);
            src.volume = Mathf.Lerp(start, targetVolume, k);
            yield return null;
        }
        if (src != null) src.volume = targetVolume;

        // 볼륨 0까지 내린 경우, 정지/풀반환 여부는 정책에 따라 선택.
        if (Mathf.Approximately(targetVolume, 0f))
        {
            StopLoopSound(player.ClipName);
        }
        _bgmTransitionCo = null;
    }
    private IEnumerator Co_TransitionBGM(string nextClipName, float fadeSeconds)
    {
        // 1) 현재 BGM(A) 페이드 아웃
        var current = FindActiveBgmPlayer();
        if (current != null)
        {
            var srcA = current.GetSource();
            if (srcA != null)
            {
                float startVol = srcA.volume;
                float t = 0f;
                while (t < fadeSeconds && srcA != null)
                {
                    t += Time.unscaledDeltaTime;
                    float k = 1f - Mathf.Clamp01(t / fadeSeconds);
                    srcA.volume = startVol * k;
                    yield return null;
                }
                if (srcA != null) srcA.volume = 0f;
            }

            // 완전히 0이 된 시점에 A 정지/풀 반환
            StopLoopSound(current.ClipName);
        }
        // 스택/딕셔너리에 남아있을 수 있는 죽은 레퍼런스 정리
        if (_activeLoops.TryGetValue(nextClipName, out var existingB))
        {
            if (existingB == null || existingB.gameObject == null)
                _activeLoops.Remove(nextClipName);
        }
        // 2) 다음 BGM(B) 0 볼륨으로 시작 후 페이드 인
        // (PlaySound2D를 재사용하되, 시작 볼륨을 0으로 설정)
        // 이미 같은 이름의 루프가 살아있다면(이례적) 그걸 활용
        TemporarySoundPlayer pB = null;
        // 1) 활성 루프 재사용 가능하면 재사용
        if (_activeLoops.TryGetValue(nextClipName, out var aliveB) && aliveB != null && aliveB.gameObject != null)
        {
            pB = aliveB;
        }
        else
        {
            // 2) 풀에서 꺼내되, GetOrCreateLoopPlayer가 '죽은 객체'는 건너뛰도록 이미 보강됨
            var clipB = GetClip(nextClipName);
            if (clipB == null) yield break;

            pB = GetOrCreateLoopPlayer(nextClipName);
            if (pB == null || pB.gameObject == null) yield break; // 안전장치

            pB.ReactivateFromPool();
            pB.transform.localPosition = Vector3.zero;
            pB.InitSound2D(clipB);

            var srcB0 = pB.GetSource();
            if (srcB0 != null) srcB0.volume = 0f;

            pB.Play(GetMixerGroup(SoundType.BGM), 0f, true);
            _activeLoops[nextClipName] = pB;
        }

        // 볼륨 0 → 1로 페이드 인 (Mixer의 사용자 설정이 곱해져 적용됨)
        var srcB = pB?.GetSource();
        if (srcB != null)
        {
            srcB.volume = 0f;
            float t = 0f;
            while (t < fadeSeconds && srcB != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeSeconds);
                srcB.volume = k; // 최종 1.0f(=Mixer 기준선)까지
                yield return null;
            }
            if (srcB != null) srcB.volume = 1f;
        }

        _bgmTransitionCo = null;
    }

    // ====== 퍼블릭 API ======

    // 2D 재생
    public void PlaySound2D(
        string clipName,
        float delay = 0f,
        bool isLoop = false,
        SoundType type = SoundType.SFX)
    {
        if (BlockByDedup(clipName, type, isLoop)) return;

        AudioClip clip = GetClip(clipName);
        if (clip == null) return; // 안전 종료
        PruneStaleLoop(clipName);
        if (_activeLoops.ContainsKey(clipName)) return; // 여전히 살아있으면 중복 금지
        if (isLoop)
        {
            if (_activeLoops.ContainsKey(clipName)) return; // 중복 루프 금지

            var p = GetOrCreateLoopPlayer(clipName);
            p.ReactivateFromPool();
            p.transform.localPosition = Vector3.zero;
            p.InitSound2D(clip);
            p.Play(GetMixerGroup(type), delay, true);
            _activeLoops[clipName] = p;
        }
        else
        {
            // 단발 SFX: 임시 GO 생성 후 자동 파괴
            var go = new GameObject($"TemporarySoundPlayer 2D:{clipName}");
            var p = go.AddComponent<TemporarySoundPlayer>();
            p.InitSound2D(clip);
            p.Play(GetMixerGroup(type), delay, false);
        }
    }

    // 3D 재생
    public void PlaySound3D(
        string clipName,
        Transform audioTarget,
        float delay = 0f,
        bool isLoop = false,
        SoundType type = SoundType.SFX,
        bool attachToTarget = true,
        float minDistance = 0.0f,
        float maxDistance = 50.0f)
    {
        if (BlockByDedup(clipName, type, isLoop)) return;

        AudioClip clip = GetClip(clipName);
        if (clip == null) return; // 안전 종료
        PruneStaleLoop(clipName);
        if (_activeLoops.ContainsKey(clipName)) return;
        if (isLoop)
        {
            if (_activeLoops.ContainsKey(clipName)) return; // 중복 루프 금지

            var p = GetOrCreateLoopPlayer(clipName);
            p.ReactivateFromPool();
            if (audioTarget != null)
            {
                p.transform.position = audioTarget.position;
                p.transform.SetParent(attachToTarget ? audioTarget : null);
            }
            p.InitSound3D(clip, minDistance, maxDistance);
            p.Play(GetMixerGroup(type), delay, true);
            _activeLoops[clipName] = p;
        }
        else
        {
            // 단발 SFX: 임시 GO 생성 후 자동 파괴
            var go = new GameObject($"TemporarySoundPlayer 3D:{clipName}");
            if (audioTarget != null)
            {
                go.transform.position = audioTarget.position;
                if (attachToTarget) go.transform.SetParent(audioTarget);
            }
            var p = go.AddComponent<TemporarySoundPlayer>();
            p.InitSound3D(clip, minDistance, maxDistance);
            p.Play(GetMixerGroup(type), delay, false);
        }
    }
    // 새 퍼블릭 API: 현재 BGM을 원하는 볼륨까지 페이드
    public void FadeCurrentBGM(float toVolume, float seconds = 1f)
    {
        if (_bgmTransitionCo != null) StopCoroutine(_bgmTransitionCo);

        var current = FindActiveBgmPlayer();
        if (current == null)
        {
            Debug.LogWarning("[Sound] FadeCurrentBGM: no active BGM to fade.");
            return;
        }

        _bgmTransitionCo = StartCoroutine(Co_FadeCurrentBgmTo(current, Mathf.Clamp01(toVolume), Mathf.Max(0f, seconds)));
    }
    // 편의 래퍼
    public void FadeCurrentBGMIn(float seconds = 1f) => FadeCurrentBGM(1f, seconds);
    public void FadeCurrentBGMOut(float seconds = 1f) => FadeCurrentBGM(0f, seconds);
    public void StopLoopSound(string clipName)
    {
        if (!_activeLoops.TryGetValue(clipName, out var p) || p == null)
            return;

        // 파괴 대신 풀로 반환
        p.StopImmediate();
        ReleaseLoopPlayer(clipName, p);
        _activeLoops.Remove(clipName);
    }
    //씬이 로드될 때 옵션 매니저에의해 모든 사운드 불륨을 저장된 옵션의 크기로 초기화시키는 함수.
    public void InitVolumes(float bgm, float effect)
    {
        SetVolume(SoundType.BGM, bgm);
        SetVolume(SoundType.SFX, effect);
    }

    //옵션을 변경할 때 소리의 불륨을 조절하는 함수
    public void SetVolume(SoundType type, float value)
    {
        mAudioMixer.SetFloat(type.ToString(), Mathf.Log10(value) * 20);
    }
    // ====== 내부 유틸 ======

    private bool BlockByDedup(string clipName, SoundType type, bool isLoop)
    {
        if (type != SoundType.SFX) return false; // BGM 제외

        // 루프는 "동시 중복 금지"만 적용(짧은 쿨다운까지 원하면 여기에 추가)
        if (isLoop) return false;

        float now = Time.unscaledTime;
        if (_lastPlayedAt.TryGetValue(clipName, out var last) && (now - last) < sfxDedupInterval)
            return true;

        _lastPlayedAt[clipName] = now;
        return false;
    }

    private TemporarySoundPlayer GetOrCreateLoopPlayer(string clipName)
    {
        if (_loopPool.TryGetValue(clipName, out var stack) && stack.Count > 0)
        {
            // 파괴된 객체(= Unity null)를 스택에서 제거하며 건너뜀
            while (stack.Count > 0)
            {
                var cand = stack.Pop();
                if (cand != null && cand.gameObject != null)
                    return cand;
            }
        }

        var go = new GameObject($"LoopSound:{clipName}");
        go.transform.SetParent(mLoopRoot);           // ★ DDOL 루트 아래에 둔다
        var pNew = go.AddComponent<TemporarySoundPlayer>();
        return pNew;
    }

    private void ReleaseLoopPlayer(string clipName, TemporarySoundPlayer p)
    {
        if (p == null) return;

        p.ResetForPool();                            // 내부에서 부모를 null로 바꿨더라도...
        if (mLoopRoot != null)                      // ★ 다시 DDOL 루트로 편입
            p.transform.SetParent(mLoopRoot);

        if (!_loopPool.TryGetValue(clipName, out var stack))
        {
            stack = new Stack<TemporarySoundPlayer>();
            _loopPool[clipName] = stack;
        }
        stack.Push(p);
    }

    private AudioMixerGroup GetMixerGroup(SoundType type)
    {
        var groups = mAudioMixer != null ? mAudioMixer.FindMatchingGroups(type.ToString()) : null;
        if (groups != null && groups.Length > 0) return groups[0];
        return null;
    }

    // 현재 프로젝트 방식: 인스펙터(mPreloadClips) → 사전 캐시에서 조회
    private AudioClip GetClip(string clipName)
    {
        if (string.IsNullOrEmpty(clipName))
        {
            Debug.LogError("[Sound] 빈 clipName으로 GetClip이 호출되었습니다.");
            return null;
        }

        if (mClipsDictionary == null || mClipsDictionary.Count == 0)
        {
            Debug.LogError("[Sound] mClipsDictionary가 비어 있습니다. Start()에서 초기화되었는지 확인하세요.");
            return null;
        }

        if (!mClipsDictionary.TryGetValue(clipName, out var clip) || clip == null)
        {
            Debug.LogError($"[Sound] '{clipName}' 클립을 찾을 수 없거나 null입니다.");
            return null;
        }

        return clip;
    }
    // SoundManager 내부 유틸 추가
    private void PruneStaleLoop(string clipName)
    {
        if (_activeLoops.TryGetValue(clipName, out var p))
        {
            // GO가 scene unload로 파괴된 경우: 딕셔너리에서 제거
            if (p == null || p.gameObject == null)
                _activeLoops.Remove(clipName);
        }
    }

}
