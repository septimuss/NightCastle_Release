using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 4개 상점 공용: 배경 UI Image에 스프라이트 시트 프레임을 일정 FPS로 심리스 루프 재생합니다.
/// </summary>
[RequireComponent(typeof(Image))]
public class UISpriteLoop : MonoBehaviour
{
    [Header("Sprites (Grid 슬라이스된 프레임 순서대로)")]
    [SerializeField] private Sprite[] frames;

    [Header("Playback")]
    [SerializeField] private float fps = 9f;
    [SerializeField] private bool useUnscaledTime = false;

    private Image _image;
    private int _index;
    private float _timer;

    private void Awake()
    {
        _image = GetComponent<Image>();
    }

    private void OnEnable()
    {
        _index = 0;
        _timer = 0f;
        if (frames != null && frames.Length > 0 && _image != null)
        {
            _image.sprite = frames[0];
        }
    }

    private void Update()
    {
        if (frames == null || frames.Length <= 1 || fps <= 0f) return;

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _timer += dt;
        float interval = 1f / fps;

        if (_timer >= interval)
        {
            _timer -= interval;
            _index = (_index + 1) % frames.Length;
            _image.sprite = frames[_index];
        }
    }
}
