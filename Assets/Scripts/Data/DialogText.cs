using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class DialogText
{
    public int dialogId;
    public int dialogGroupId;
    public int characterId;
    public EEmotionType emotion;
    public string dialogTextEN;
    public string dialogTextJP;
    public string dialogTextKR;
}
public enum EEmotionType
{
    normal,
    pleasure,
    anger,
    sad,
    suprise,
}
