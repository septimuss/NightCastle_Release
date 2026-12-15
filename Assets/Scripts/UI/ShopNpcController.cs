using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 4개 상점 공용 NPC 컨트롤러 (320x180 픽셀 퍼펙트 Single PNG 오버레이 방식):
/// - BackGround / Character / EyeOverlay / MouthOverlay 모두 320x180 캔버스 기준 Stretch-All로 배치하면
///   1920x1080에서 배경과 캐릭터가 정확히 6:1 정수 픽셀 퍼펙트로 일치합니다.
/// - useUnscaledTime = true로 두면 Time.timeScale = 0(일시정지) 상태에서도 정상 작동합니다.
/// </summary>
public class ShopNpcController : MonoBehaviour
{
    [Header("Overlay UI Images (Character의 자식으로 Stretch-All 배치)")]
    [SerializeField] private Image eyeOverlayImage;
    [SerializeField] private Image mouthOverlayImage;

    [Header("Eye Blink Sprites (320x180 Single PNG)")]
    [SerializeField] private Sprite eyeHalfSprite;
    [SerializeField] private Sprite eyeClosedSprite;

    [Header("Mouth Sprites (320x180 Single PNG)")]
    [SerializeField] private Sprite mouthTalkMidSprite;
    [SerializeField] private Sprite mouthTalkOpenSprite;
    [SerializeField] private Sprite mouthSmileSprite;

    [Header("Playback")]
    [SerializeField] private bool useUnscaledTime = true;

    [Header("Blink Timing")]
    [SerializeField] private float minBlinkInterval = 2.5f;
    [SerializeField] private float maxBlinkInterval = 5.0f;
    [SerializeField] private float halfBlinkDuration = 0.06f;
    [SerializeField] private float closedBlinkDuration = 0.09f;

    [Header("Talk Timing")]
    [SerializeField] private float talkFrameInterval = 0.10f;

    private Image _baseImage;
    private Coroutine _blinkRoutine;
    private Coroutine _talkRoutine;
    private bool _isTalking;
    private bool _isSmiling;

    private void Reset() => SyncOverlaySettings();
    private void OnValidate() => SyncOverlaySettings();
    private void Awake() => SyncOverlaySettings();

    private void OnEnable()
    {
        SyncOverlaySettings();
        SetOverlay(eyeOverlayImage, null);
        ApplyRestingMouth();
        _blinkRoutine = StartCoroutine(BlinkLoop());
    }

    private void OnDisable()
    {
        if (_blinkRoutine != null) StopCoroutine(_blinkRoutine);
        if (_talkRoutine != null) StopCoroutine(_talkRoutine);
        _blinkRoutine = null;
        _talkRoutine = null;
    }

    private void SyncOverlaySettings()
    {
        if (_baseImage == null) _baseImage = GetComponent<Image>();
        bool keepAspect = _baseImage != null && _baseImage.preserveAspect;
        SetupOverlayImage(eyeOverlayImage, keepAspect);
        SetupOverlayImage(mouthOverlayImage, keepAspect);
    }

    private static void SetupOverlayImage(Image img, bool keepAspect)
    {
        if (img == null) return;
        img.preserveAspect = keepAspect;
        img.raycastTarget = false;
        img.type = Image.Type.Simple;
        img.useSpriteMesh = false;
        if (!Application.isPlaying && img.sprite == null) img.enabled = false;
    }

    public void SetTalking(bool talking)
    {
        if (_isTalking == talking) return;
        _isTalking = talking;
        if (_talkRoutine != null) { StopCoroutine(_talkRoutine); _talkRoutine = null; }
        if (_isTalking) _talkRoutine = StartCoroutine(TalkLoop());
        else ApplyRestingMouth();
    }

    public void SetSmiling(bool smiling)
    {
        _isSmiling = smiling;
        if (!_isTalking) ApplyRestingMouth();
    }

    public void ResetExpression()
    {
        _isSmiling = false;
        SetTalking(false);
        ApplyRestingMouth();
    }
    public void PlayTalkCount(int cycles = 2)
    {
        if (cycles <= 0) return;

        if (_talkRoutine != null)
        {
            StopCoroutine(_talkRoutine);
            _talkRoutine = null;
        }

        _isTalking = true;
        _talkRoutine = StartCoroutine(TalkCountRoutine(cycles));
    }

    private IEnumerator TalkCountRoutine(int cycles)
    {
        Sprite[] seq = { mouthTalkMidSprite, mouthTalkOpenSprite, mouthTalkMidSprite, null };

        for (int c = 0; c < cycles; c++)
        {
            for (int i = 0; i < seq.Length; i++)
            {
                SetOverlay(mouthOverlayImage, seq[i]);
                yield return Wait(talkFrameInterval);
            }
        }

        _isTalking = false;
        _talkRoutine = null;
        ApplyRestingMouth();
    }
    private void ApplyRestingMouth()
    {
        SetOverlay(mouthOverlayImage, _isSmiling ? mouthSmileSprite : null);
    }

    private object Wait(float seconds)
    {
        return useUnscaledTime ? (object)new WaitForSecondsRealtime(seconds) : new WaitForSeconds(seconds);
    }

    private IEnumerator BlinkLoop()
    {
        while (true)
        {
            yield return Wait(Random.Range(minBlinkInterval, maxBlinkInterval));

            SetOverlay(eyeOverlayImage, eyeHalfSprite);
            yield return Wait(halfBlinkDuration);

            SetOverlay(eyeOverlayImage, eyeClosedSprite);
            yield return Wait(closedBlinkDuration);

            SetOverlay(eyeOverlayImage, eyeHalfSprite);
            yield return Wait(halfBlinkDuration);

            SetOverlay(eyeOverlayImage, null);
        }
    }

    private IEnumerator TalkLoop()
    {
        Sprite[] seq = { mouthTalkMidSprite, mouthTalkOpenSprite, mouthTalkMidSprite, null };
        int i = 0;
        while (_isTalking)
        {
            SetOverlay(mouthOverlayImage, seq[i]);
            i = (i + 1) % seq.Length;
            yield return Wait(talkFrameInterval);
        }
    }

    private static void SetOverlay(Image img, Sprite sprite)
    {
        if (img == null) return;
        img.sprite = sprite;
        img.enabled = sprite != null;
    }

    [ContextMenu("Test: Start Talking")]
    private void TestStartTalk() => SetTalking(true);

    [ContextMenu("Test: Stop Talking")]
    private void TestStopTalk() => SetTalking(false);

    [ContextMenu("Test: Toggle Smile")]
    private void TestToggleSmile() => SetSmiling(!_isSmiling);
}
