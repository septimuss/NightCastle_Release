using System.Collections;
using UnityEngine;

public class CoroutineUtil : MonoBehaviour
{
    private static CoroutineUtil _instance;
    public static CoroutineUtil Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("CoroutineUtil");
                _instance = go.AddComponent<CoroutineUtil>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 특정 메서드를 일정 시간 간격으로 지정 횟수만큼 실행
    /// </summary>
    public static Coroutine ExecuteMethodRepeatedly(System.Action method, float interval, int count, float startDelay = 0f)
    {
        return Instance.StartCoroutine(ExecuteMethodRepeatedlyCoroutine(method, interval, count, startDelay));
    }

    /// <summary>
    /// 매개변수가 있는 메서드를 반복 실행
    /// </summary>
    public static Coroutine ExecuteMethodRepeatedly<T>(System.Action<T> method, T parameter, float interval, int count, float startDelay = 0f)
    {
        return Instance.StartCoroutine(ExecuteMethodRepeatedlyCoroutine(method, parameter, interval, count, startDelay));
    }

    /// <summary>
    /// 두 개의 매개변수가 있는 메서드를 반복 실행
    /// </summary>
    public static Coroutine ExecuteMethodRepeatedly<T1, T2>(System.Action<T1, T2> method, T1 param1, T2 param2, float interval, int count, float startDelay = 0f)
    {
        return Instance.StartCoroutine(ExecuteMethodRepeatedlyCoroutine(method, param1, param2, interval, count, startDelay));
    }

    private static IEnumerator ExecuteMethodRepeatedlyCoroutine(System.Action method, float interval, int count, float startDelay)
    {
        if (method == null)
        {
            Debug.LogWarning("실행할 메서드가 null입니다.");
            yield break;
        }

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        for (int i = 0; i < count; i++)
        {
            method.Invoke();

            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);
            }
        }
    }

    private static IEnumerator ExecuteMethodRepeatedlyCoroutine<T>(System.Action<T> method, T parameter, float interval, int count, float startDelay)
    {
        if (method == null)
        {
            Debug.LogWarning("실행할 메서드가 null입니다.");
            yield break;
        }

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        for (int i = 0; i < count; i++)
        {
            method.Invoke(parameter);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);
            }
        }
    }

    private static IEnumerator ExecuteMethodRepeatedlyCoroutine<T1, T2>(System.Action<T1, T2> method, T1 param1, T2 param2, float interval, int count, float startDelay)
    {
        if (method == null)
        {
            Debug.LogWarning("실행할 메서드가 null입니다.");
            yield break;
        }

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        for (int i = 0; i < count; i++)
        {
            method.Invoke(param1, param2);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);
            }
        }
    }
}