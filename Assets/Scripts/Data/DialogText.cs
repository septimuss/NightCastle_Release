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
    // 주의: 필드명은 레거시 호환(DialogUI.cs 등)을 위해 유지하며,
    // 런타임에서는 "현재 선택 언어의 대사 본문"(빈 셀 시 EN 폴백 적용)을 저장한다.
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
