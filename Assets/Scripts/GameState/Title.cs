using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Asset.Scripts.Interface;
using Asset.Scripts.Manager;

namespace Asset.Scripts.Scene
{
    public class Title : IGameState
    {
        private GameStateManager manager;
        public Title(GameStateManager _manager)
        {
            manager = _manager;
        }
        public void StateUpdate()
        {
            if (manager.stageLoaded)
            {
                manager.SwitchController(new Stage(manager));
            }

        }
        public void ShowIt()
        {
            Debug.Log(this);
        }
        public void SwitchState()
        {
            if (manager.testmap)
            {
                LoadingSceneController.Instance.LoadScene("Test");
            }
            else
            {
                if (manager.NewGame)
                {
                    manager.ResetGame();
                    manager.ApplyNewGameDifficulty();
                    LoadingSceneController.Instance.LoadScene("Start", manager.NewGameSetting);
                }
                else
                {
                    // TitleMenu에서 슬롯 게임 데이터 로드가 성공한 경우에만 이 상태 전환에 도달한다.
                    LoadingSceneController.Instance.LoadGameplayScene("Chapel", manager.LoadStageSetting);
                }
            }
        }
    }
}

