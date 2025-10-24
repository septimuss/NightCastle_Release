using UnityEngine;

public class UIMover : MonoBehaviour
{
    public RectTransform targetUI;  // 이동시킬 UI 오브젝트
    public Vector3 targetPosition;  // 목표 좌표 (월드 또는 로컬 좌표)
    public float moveSpeed = 200f;  // 이동 속도 (픽셀/초)

    public static class UIUtil
    {
        // anchoredPosition을 화면 픽셀 그리드에 스냅
        public static Vector2 PixelSnap(RectTransform rt, Vector2 anchored)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return anchored;

            // 화면 픽셀 기준으로 조정
            var world = rt.TransformPoint(anchored);
            var adj = RectTransformUtility.PixelAdjustPoint(world, rt, canvas);
            return (Vector2)rt.InverseTransformPoint(adj);
        }
    }
    private void Update()
    {
        if (targetUI != null)
        {
            var next = Vector3.MoveTowards(
                targetUI.anchoredPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );
            targetUI.anchoredPosition = UIUtil.PixelSnap(targetUI, next);

        }
    }

    // 외부에서 목표 좌표를 갱신하고 싶을 때 호출
    public void SetTarget(Vector3 newTarget)
    {
        targetPosition = newTarget;
    }
}
