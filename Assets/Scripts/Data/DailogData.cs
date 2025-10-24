using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UI.Dialogs
{
    public class Dialog
    {
        public int Index { get; set; }
        public int GroupId { get; set; }
        public int CharacterId { get; set; }
        public EEmotionType Emotion { get; set; }
        public string Message { get; set; }
    }

    public class DailogData : MonoBehaviour
    {
        public Dialog SetDialogData(int index, int groupId, int characterId, EEmotionType emotion, string message)
        {
            Dialog _data = new Dialog
            {
                Index = index,
                GroupId = groupId,
                CharacterId = characterId,
                Emotion = emotion,
                Message = message
            };
            return _data;
        }
    }
}

