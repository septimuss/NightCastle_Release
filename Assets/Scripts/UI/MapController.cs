using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MapController : MonoBehaviour
{
    #region Singleton
    private static MapController instance;

    public static MapController Instance
    {
        get
        {
            if (instance == null)
            {
                MapController mapController = FindFirstObjectByType<MapController>();
                if (mapController != null)
                {
                    instance = mapController;
                }
                else
                {
                    instance = Create();
                }
            }
            return instance;
        }
    }

    #endregion
    private static MapController Create()
    {
        return Instantiate(Resources.Load<MapController>("Prefabs/Map/MapGrid"));
    }
    private void Awake()
    {
        if (Instance != this)
        {
            Debug.Log("test");
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }

    public void MapToggle()
    {
        if (instance.gameObject.activeInHierarchy)
        {
            instance.gameObject.SetActive(false);
        }
        else
        {
            instance.gameObject.SetActive(true);
        }
    }
}
