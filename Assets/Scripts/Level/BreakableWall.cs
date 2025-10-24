using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BreakableWall : MonoBehaviour
{
    [Header("벽 설정")]
    public bool eligosWall = false;
    public int wallId; // 고유 벽 ID

    [Header("파괴 효과")]
    public string destroyEffectName = "Fx_DeadEnemy"; // 파괴 이펙트 프리팹 이름
    public string destroySound = "enemyDead"; // 파괴 사운드

    [Header("디버그")]
    public bool isDestroyed = false;

    private void Start()
    {
        // 이미 파괴된 벽이면 비활성화
        if (IsWallDestroyed())
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 벽을 파괴합니다
    /// </summary>
    /// <param name="playEffect">파괴 이펙트를 재생할지 여부</param>
    public void DestroyWall(bool playEffect = true)
    {
        if (isDestroyed) return;

        isDestroyed = true;

        // DataBase에 파괴 상태 저장
        if (DataBase.Instance.destroyedWalls == null)
        {
            DataBase.Instance.destroyedWalls = new Dictionary<int, bool>();
        }
        DataBase.Instance.destroyedWalls[wallId] = true;

        if (playEffect)
        {
            // 파괴 이펙트 재생
            if (!string.IsNullOrEmpty(destroyEffectName))
            {
                ObjectPoolManager.instance.GetGo(destroyEffectName, transform.position);
            }

            // 파괴 사운드 재생
            if (!string.IsNullOrEmpty(destroySound))
            {
                SoundManager.Instance.PlaySound2D(destroySound, 0f, false, SoundType.SFX);
            }

            // 화면 흔들기
            if (Camera.main.TryGetComponent(out CameraShake shake))
            {
                shake.ShakeCamera(0.05f, 0.3f);
            }
        }

        // 벽 오브젝트 비활성화
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 벽이 파괴 가능한지 확인
    /// </summary>
    public bool CanBeDestroyed()
    {
        if (eligosWall)
        {
            return false;
        }
        return DataBase.Instance.activateBreakWall && !isDestroyed;
    }

    /// <summary>
    /// 벽이 파괴되었는지 확인
    /// </summary>
    private bool IsWallDestroyed()
    {
        if (DataBase.Instance.destroyedWalls == null)
        {
            DataBase.Instance.destroyedWalls = new Dictionary<int, bool>();
            return false;
        }

        return DataBase.Instance.destroyedWalls.ContainsKey(wallId) && DataBase.Instance.destroyedWalls[wallId];
    }
}