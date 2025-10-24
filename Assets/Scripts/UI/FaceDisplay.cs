using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FaceDisplay : MonoBehaviour
{
    // 현재 사용중인 캐릭터에 맞는 페이스를 표시한다.
    int characterId;
    CharacterInfo characterInfo;
    string faceSpriteName;
    Sprite faceSprite;
    Image faceImage;
    void Start()
    {
        faceImage = GetComponent<Image>();
        characterId = DataBase.Instance.playerStats.id;
        characterInfo = Parser.Instance.characterInfos.Find(x => x.id == characterId);
        faceSpriteName = characterInfo.normalSprite;
        faceSprite = Parser.Instance.GetSprite(faceSpriteName, Parser.Instance.faceSprites);
        faceImage.sprite = faceSprite;
    }

}
