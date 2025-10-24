using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Dropdown_UI : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    public void OnDropdownEvent(int index)		//int형 매개변수 선언
    {
        text.text = $"Dropdown Value : {index}";
    }
}
