using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class NarrationController : MonoBehaviour
{
    public TMP_Text narrationText;
    public int firstStringId;
    public int maxValue;
    public float fadeTime;
    public float endDelay;
    public float lightColor = 0.5f;
    public float lightChangeSpeed;
    public string moveSceneName;

    [SerializeField] private GameObject rainBack;
    [SerializeField] private GameObject rainGround;
    [SerializeField] private GameObject rainFront;
    [SerializeField] private WorldTime.WorldLight introLight;

    private string[] narrations;
    private CanvasGroup canvas;
    private int count = 0;

    private void Awake()
    {
        if(TryGetComponent(out CanvasGroup _canvas))
        {
            canvas = _canvas;
            canvas.alpha = 0f;
        }
    }

    private void Start()
    {
        //LoadingSceneController.Instance.LoadScene(moveSceneName);        // 테스트 단축용
        narrations = new string[maxValue];
        GenerateNarrationID();
        StartNarration();
        StartCoroutine(CoLightColorChange());
    }

    private void GenerateNarrationID()
    {
        // 0부터 max까지 포함해서 돌아야함 
        for (int i = 0; i < maxValue; i++)
        {
            GetNarrationText(i);
        }
    }

    private void GetNarrationText(int _add)
    {
        foreach (var n in Parser.Instance.strings)
        {
            if (n.stringId == firstStringId + _add)
            {
                narrations[_add] = n.stringText;
            }
        }
    }
    private void StartNarration()
    {
        narrationText.text = narrations[count];
        StartCoroutine(CoFadeIn(fadeTime));
    }

    IEnumerator CoFadeIn(float fadeOutTime)
    {
        while (canvas.alpha < 1f)
        {
            canvas.alpha += Time.deltaTime / fadeOutTime;
            if (canvas.alpha >= 1f) canvas.alpha = 1f;
            yield return null;
        }
        StartCoroutine(CoFadeOut(fadeOutTime));
    }
    IEnumerator CoFadeOut(float fadeOutTime)
    {
        while (canvas.alpha > 0f)
        {
            canvas.alpha -= Time.deltaTime / fadeOutTime;
            if (canvas.alpha <= 0f) canvas.alpha = 0f;
            yield return null;
        }
        count++;
        if(count == 2)
        {
            rainBack.SetActive(true);
        }
        if(count == 3)
        {
            rainGround.SetActive(true);
        }
        if(count == 4)
        {
            rainFront.SetActive(true);
        }
        if (count < maxValue)
        {
            narrationText.text = narrations[count];
            StartCoroutine(CoFadeIn(fadeOutTime));
        }
        else
        {
            yield return new WaitForSeconds(endDelay);
            LoadingSceneController.Instance.LoadScene(moveSceneName);
        }
    }
    IEnumerator CoLightColorChange()
    {
        while(lightColor > 0)
        {
            lightColor -= Time.deltaTime / lightChangeSpeed;
            introLight.LightColorChange(lightColor);
            yield return null;
        }
    }
}
