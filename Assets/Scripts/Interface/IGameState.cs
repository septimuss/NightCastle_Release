using UnityEngine;

namespace Asset.Scripts.Interface
{
    public interface IGameState
    {
        void StateUpdate(); // 각 스테이트의 업데이트 메소드
        void ShowIt(); // 개발 테스트 용. 스테이트가 활성화 되었는지 콘솔에 표시
        void SwitchState(); // 스테이트 간의 변경
    }
}
