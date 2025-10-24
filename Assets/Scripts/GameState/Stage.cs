using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Asset.Scripts.Interface;
using Asset.Scripts.Manager;

namespace Asset.Scripts.Scene
{
    public class Stage : IGameState
    {
        private GameStateManager manager;
        public Stage(GameStateManager _manager)
        {
            manager = _manager;
        }
        public void StateUpdate()
        {
            if (manager.gameoverLoaded)
            {
                manager.SwitchController(new Gameover(manager));
            }
            if (manager.endingLoaded)
            {
                manager.SwitchController(new Ending(manager));
            }
            // 보강: 타이틀 로드 감지 시 상태 전환
            if (manager.titleLoaded)
            {
                manager.SwitchController(new Title(manager));
            }
        }
        public void ShowIt()
        {
            SwitchState();
        }
        public void SwitchState()
        {
            if (InGameUIManager.Instance.bossUI.gameObject.activeInHierarchy)
            {
                InGameUIManager.Instance.bossUI.ToggleHpBar(false);
            }
            InputManager.Instance.SwitchActionMap("UI");
            if (manager.activeGameover)
            {
                manager.activeGameover = false;
                LoadingSceneController.Instance.LoadScene("Gameover");
            }
            else if (manager.activeDemoEnd)
            {
                LoadingSceneController.Instance.LoadScene("DemoEnding");
            }
            else if (manager.activeLastDay || manager.activeEnding)
            {
                LoadingSceneController.Instance.LoadScene("Ending");
            }
            else
            {
                LoadingSceneController.Instance.LoadScene("Title");
            }
        }
    }

}

