using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : MonoBehaviour
{
    private void Awake()
    {
        if (DataBase.Instance.introClear)
        {
            gameObject.SetActive(false);
        }
    }
}
