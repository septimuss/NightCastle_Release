using Asset.Scripts.Manager;
using UnityEngine;


public class EndingController : MonoBehaviour
{
    [Header("ending")]
    [SerializeField] private EndingSceneManager ending;
    [SerializeField] private string[] endingStringIDs;
    [Header("lastday")]
    [SerializeField] private LastDaySceneManager lastday;
    [SerializeField] private string[] lastdayStringIDs;


    private void Start()
    {
        if (GameStateManager.Instance.activeEnding)
        {
            SoundManager.Instance.StopLoopSound("startmap");
            ending.StartEndingSequence(endingStringIDs);
        }
        else
        {
            lastday.StartEndingSequence(lastdayStringIDs);
        }
    }

}
