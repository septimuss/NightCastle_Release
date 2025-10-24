using UnityEngine;

[DisallowMultipleComponent]
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T instance1;
    private static bool isApplicationQuit = false;

    public static T Instance
    {
        get
        {
            if (isApplicationQuit == true)
                return null;

            if (instance1 == null)
            {
                T[] _finds = FindObjectsByType<T>(FindObjectsSortMode.None);
                if (_finds.Length > 0)
                {
                    instance1 = _finds[0];
                    DontDestroyOnLoad(instance1.gameObject);
                }

                if (_finds.Length > 1)
                {
                    for (int i = 1; i < _finds.Length; i++)
                        Destroy(_finds[i].gameObject);
                }

                if (instance1 == null)
                {
                    GameObject _createGameObject = new GameObject(typeof(T).Name);
                    DontDestroyOnLoad(_createGameObject);
                    instance1 = _createGameObject.AddComponent<T>();
                }
            }
            return instance1;
        }
    }

    private void OnApplicationQuit()
    {
        isApplicationQuit = true;
    }
}