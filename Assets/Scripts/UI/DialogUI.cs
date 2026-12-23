using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Dialogs;

public class DialogUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup enochBox;
    [SerializeField] private CanvasGroup otherBox;
    [SerializeField] private CanvasGroup nextButtonCanvas;
    [SerializeField] private TMP_Text enochText;
    [SerializeField] private TMP_Text otherText;
    [SerializeField] private TMP_Text enochName;
    [SerializeField] private TMP_Text othersName;
    [SerializeField] private Image enochFace;
    [SerializeField] private Image otherFace;
    [SerializeField] private Button nextButton;
    [SerializeField] private DailogData dialogData;
    [SerializeField] private float typingSpeed = 0.05f; // 글자가 나타나는 속도
    private Coroutine typingRoutine;
    private bool isTyping;
    private bool isEndingDialog;
    [HideInInspector] public int currentDialogId = -1;
    private TMP_Text currentText;
    private string currentFullSentence;

    private List<Dialog> dialogList = new List<Dialog>();

    private int talkGroupIndex;
    private int add;

    #region Singleton
    private static DialogUI instance;

    public static bool HasInstance => instance != null;

    public static DialogUI Instance
    {
        get
        {
            if (instance == null)
            {
                DialogUI dialog = FindFirstObjectByType<DialogUI>();
                if (dialog != null)
                {
                    instance = dialog;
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

    private static DialogUI Create()
    {
        return Instantiate(Resources.Load<DialogUI>("Prefabs/UI/DialogUI"));
    }

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }
#nullable enable
    Action? mDialogEndAction;
    //Dialog GroupID를 받아서 dialogData를 List형태로 생성한다.
    //다이얼로그id, 캐릭터id, 이모션enum, 텍스트로 구성됨.
    public void DialogDataGenerete(int _groupId, bool _value, Action? action = null)
    {
        DataBase.Instance.PauseGame(_value);
        dialogList.Clear();
        enochBox.alpha = 0f;
        otherBox.alpha = 0f;
        nextButtonCanvas.alpha = 0f;
        gameObject.SetActive(true);
        mDialogEndAction = action;
        isEndingDialog = false;
        currentDialogId = -1;
        currentText = null;
        currentFullSentence = string.Empty;
        int length = Parser.Instance.dialogs.Count;
        add = 1;
        talkGroupIndex = _groupId;

        for (int i = 0; length >= i; i++)
        {
            DialogText _data = Parser.Instance.dialogs.Find(x => x.dialogId == _groupId + i);
            if (_data != null && _data.dialogGroupId == _groupId)
            {
                dialogList.Add(dialogData.SetDialogData(_data.dialogId, _data.dialogGroupId, _data.characterId, _data.emotion, _data.dialogTextEN));
            }
        }

        //foreach (Dialog _data in dialogList)
        //{
        //    Debug.Log($"id: {_data.Index}, emotion:{_data.Emotion}, text:{_data.Message}");
        //}
    }
    public void StartDialog(string _dialog, TMP_Text _text)
    {
        // 진행 중이면 정지
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        isTyping = true;
        currentText = _text;
        currentFullSentence = _dialog ?? string.Empty;

        nextButtonCanvas.alpha = 0f;
        nextButtonCanvas.interactable = true;
        nextButton.Select();

        if (_text == null)
        {
            isTyping = false;
            return;
        }

        _text.richText = true;
        string raw = currentFullSentence;
        bool hasGlyphToken = raw.IndexOf("{GLYPH:", StringComparison.Ordinal) >= 0;

        if (hasGlyphToken)
        {
            string lineBrokenTemplate = ReplaceDialogLineBreaksOutsideGlyphTokens(raw);
            InputGlyphText glyphText = InputGlyphText.AttachOrGet(_text);
            glyphText.SetTemplate(lineBrokenTemplate);
            _text.ForceMeshUpdate();
            int totalVisibleChars = _text.textInfo.characterCount;
            _text.maxVisibleCharacters = 0;
            typingRoutine = StartCoroutine(TypeGlyphSentence(_text, totalVisibleChars));
        }
        else
        {
            if (_text.TryGetComponent(out InputGlyphText existingGlyphText))
            {
                existingGlyphText.Clear();
            }
            _text.maxVisibleCharacters = int.MaxValue;
            _text.text = "";
            typingRoutine = StartCoroutine(TypeSentence(raw, _text));
        }
    }

    private IEnumerator TypeSentence(string sentence, TMP_Text _text)
    {
        foreach (char letter in sentence)
        {
            _text.text += (letter == '/') ? "\n" : letter;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        typingRoutine = null;

        nextButtonCanvas.alpha = 1f;
        nextButtonCanvas.interactable = true;
        nextButton.Select();
    }

    private IEnumerator TypeGlyphSentence(TMP_Text _text, int totalVisibleChars)
    {
        for (int i = 1; i <= totalVisibleChars; i++)
        {
            _text.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        _text.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        typingRoutine = null;

        nextButtonCanvas.alpha = 1f;
        nextButtonCanvas.interactable = true;
        nextButton.Select();
    }

    private static string ReplaceDialogLineBreaksOutsideGlyphTokens(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var sb = new System.Text.StringBuilder(raw.Length);
        const string TokenPrefix = "{GLYPH:";
        int i = 0;
        while (i < raw.Length)
        {
            if (i + TokenPrefix.Length <= raw.Length &&
                string.CompareOrdinal(raw, i, TokenPrefix, 0, TokenPrefix.Length) == 0)
            {
                int closeIdx = raw.IndexOf('}', i + TokenPrefix.Length);
                if (closeIdx >= 0)
                {
                    sb.Append(raw, i, closeIdx - i + 1);
                    i = closeIdx + 1;
                    continue;
                }
            }

            char c = raw[i];
            sb.Append(c == '/' ? '\n' : c);
            i++;
        }

        return sb.ToString();
    }

    public void ShowDialog()
    {
        currentDialogId = talkGroupIndex + add;
        SetName(currentDialogId);
        SetFace(currentDialogId);
        SetTalk(currentDialogId);
    }
    public void DialogNext()
    {
        if (isEndingDialog)
        {
            return;
        }

        if (isTyping)
        {
            SkipByDialogId(currentDialogId, false);
            return; // 원-탭 스킵을 허용하지 않으려면 유지, 
                    // 즉시 완성 스킵을 원하면 SkipByDialogId로 처리
        }


        nextButtonCanvas.alpha = 0f;
        nextButtonCanvas.interactable = false;
        enochBox.alpha = 0f;
        otherBox.alpha = 0f;

        if (dialogList.Count == add)
        {
            BeginDialogEnd();
        }
        else
        {
            add++;
            ShowDialog();
        }
    }

    private void BeginDialogEnd()
    {
        if (isEndingDialog)
        {
            return;
        }

        isEndingDialog = true;
        StartCoroutine(DialogEnd());
    }

    private IEnumerator DialogEnd()
    {
        yield return new WaitForEndOfFrame();
        // 예약된 함수 실행
        mDialogEndAction?.Invoke();
        gameObject.SetActive(false);
        currentDialogId = -1;
        isEndingDialog = false;
    }
    // 진행 중인 문장이 주어진 dialogId와 같다면 즉시 종료(다음으로 진행)
    public void SkipByDialogId(int dialogId, bool advanceToNext = true)
    {
        // 다른 대사거나 이미 타이핑이 끝났으면 무시
        if (dialogId != currentDialogId) return;

        // 타이핑 중이면 즉시 완성하고 코루틴 종료
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        if (currentText != null)
        {
            // 남은 글자 즉시 완성
            if (currentFullSentence != null && currentFullSentence.IndexOf("{GLYPH:", StringComparison.Ordinal) >= 0)
            {
                string lineBrokenTemplate = ReplaceDialogLineBreaksOutsideGlyphTokens(currentFullSentence);
                InputGlyphText.AttachOrGet(currentText).SetTemplate(lineBrokenTemplate);
                currentText.maxVisibleCharacters = int.MaxValue;
            }
            else
            {
                currentText.maxVisibleCharacters = int.MaxValue;
                currentText.text = currentFullSentence.Replace("/", "\n");
            }
        }
        isTyping = false;

        // 바로 다음 아이디로 넘기고 싶다면
        if (advanceToNext)
        {
            DialogNext();
        }
        else
        {
            // “한 번 더 입력 시 다음” UX가 필요하면 버튼만 살려두기
            nextButtonCanvas.alpha = 1f;
            nextButtonCanvas.interactable = true;
            nextButton.Select();
        }
    }

    // 현재 진행 중인 dialog group id를 통째로 스킵하고 종료 콜백을 실행한다.
    public void SkipCurrentDialogId()
    {
        if (!gameObject.activeSelf || isEndingDialog)
        {
            return;
        }

        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        isTyping = false;
        currentDialogId = -1;
        nextButtonCanvas.alpha = 0f;
        nextButtonCanvas.interactable = false;
        enochBox.alpha = 0f;
        otherBox.alpha = 0f;

        BeginDialogEnd();
    }

    public void SetName(int id)
    {
        foreach (Dialog _data in dialogList)
        {
            if(id == _data.Index)
            {
                CharacterInfo _info = Parser.Instance.characterInfos.Find(x => x.id == _data.CharacterId);
                if (_data.CharacterId == 101)
                {
                    enochName.text = Parser.Instance.FindStringByEnum(_info.characterName);
                }
                else
                {
                    othersName.text = Parser.Instance.FindStringByEnum(_info.characterName);
                }
            }
        }
    }
    public void SetTalk(int id)
    {
        DialogText _dialog = new DialogText();
        TMP_Text _text = enochText;
        foreach (Dialog _data in dialogList)
        {
            if(id == _data.Index)
            {
                _dialog = Parser.Instance.dialogs.Find(x => x.dialogId == _data.Index);
                if(_data.CharacterId == 101)
                {
                    _text = enochText;
                    enochBox.alpha = 1f;
                }
                else
                {
                    _text = otherText;
                    otherBox.alpha = 1f;
                }
                break;
            }
        }
        StartDialog(_dialog.dialogTextEN, _text);
    }
    public void SetFace(int id)
    {
        foreach(Dialog _data in dialogList)
        {
            if(id == _data.Index)
            {
                CharacterInfo _info = Parser.Instance.characterInfos.Find(x => x.id == _data.CharacterId);
                if(_data.CharacterId == 101)
                {
                    //if (_data.Emotion.Equals(EEmotionType.anger))
                    enochFace.sprite = Parser.Instance.GetSprite(_info.normalSprite, Parser.Instance.faceSprites);
                }
                else
                {
                    otherFace.sprite = Parser.Instance.GetSprite(_info.normalSprite, Parser.Instance.faceSprites);
                }
                return;
            }
        }
    }
}