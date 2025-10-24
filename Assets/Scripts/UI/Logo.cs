using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

public class Logo : MonoBehaviour
{
    public CanvasGroup logo;
    public float fadeTime = 2f;
    private bool skipable = false;
    public AudioClip soundClip;
    private AudioSource audioSource;

    private InputAction anyPress;

    private void Awake()
    {
        TryGetComponent(out audioSource);

        anyPress = new InputAction(type: InputActionType.Button);
        anyPress.AddBinding("<Keyboard>/anyKey");
        anyPress.AddBinding("<Mouse>/leftButton");
        anyPress.AddBinding("<Mouse>/rightButton");
        anyPress.AddBinding("<Mouse>/middleButton");
        anyPress.AddBinding("<Gamepad>/*button");
        anyPress.AddBinding("<Gamepad>/leftStickPress");
        anyPress.AddBinding("<Gamepad>/rightStickPress");
        anyPress.AddBinding("<Gamepad>/dpad/*");
        anyPress.Enable();
    }

    private void OnDestroy()
    {
        anyPress?.Disable();
        anyPress?.Dispose();
    }

    private void Start()
    {
        SetResolution();
        audioSource.volume = 1f; // (참고) 2f는 클리핑 위험
        StartCoroutine(LogoFadeIn());
    }

    private void Update()
    {
        if (skipable && anyPress.triggered)
        {
            StopAllCoroutines();
            logo.alpha = 0f;
            SceneManager.LoadScene("Title");
        }
    }

    public void SetResolution()
    {
        int setWidth = 1920; // 화면 너비
        int setHeight = 1080; // 화면 높이

        //해상도를 설정값에 따라 변경
        //3번째 파라미터는 풀스크린 모드를 설정 > true : 풀스크린, false : 창모드
        Screen.SetResolution(setWidth, setHeight, true);
    }

    private IEnumerator LogoFadeIn()
    {
        float process = 0f;
        // Fade In
        while (process < 1.0f)
        {
            process += Time.deltaTime / fadeTime;
            logo.alpha = Mathf.Lerp(0.0f, 1.0f, process);  // Fade from 0 to 1
            yield return null;
        }
        audioSource.PlayOneShot(soundClip);
        yield return new WaitForSecondsRealtime(2f);
        skipable = true;
        StartCoroutine(LogoFadeOut());
    }
    private IEnumerator LogoFadeOut()
    {
        float process = 0f;
        // Fade In
        while (process < 1.0f)
        {
            process += Time.unscaledDeltaTime / fadeTime;
            logo.alpha = Mathf.Lerp(1.0f, 0.0f, process);  // Fade from 1 to 0
            yield return null;
        }
        SceneManager.LoadScene("Title");
    }
}
