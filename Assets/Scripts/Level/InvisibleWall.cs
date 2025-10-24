using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InvisibleWall : MonoBehaviour
{
    bool check;
    private void Awake()
    {
        check = false;
    }
    private void Update()
    {
        if (!check)
        {
            if (DataBase.Instance.chapelSceneName != null)
            {
                if(DataBase.Instance.chapelSceneName != "EmptyChapel1001")
                {
                    gameObject.SetActive(false);
                }
                else
                {
                    gameObject.SetActive(true);
                }
                check = true;
            }
        }
    }
}
