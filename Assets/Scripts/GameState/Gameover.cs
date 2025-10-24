using UnityEngine;
using Asset.Scripts.Interface;
using Asset.Scripts.Manager;

namespace Asset.Scripts.Scene
{
    public class Gameover : IGameState
    {
        private GameStateManager manager;
        public Gameover(GameStateManager _manager)
        {
            manager = _manager;
        }
        public void StateUpdate()
        {
            if (manager.titleLoaded)
            {
                manager.SwitchController(new Title(manager));
            }
        }
        public void ShowIt()
        {
            Debug.Log(this);
        }
        public void SwitchState()
        {
            LoadingSceneController.Instance.LoadScene("Title");
        }
    }

}

