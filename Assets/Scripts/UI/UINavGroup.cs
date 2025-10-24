using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// 부모 오브젝트(패널) 하위의 Selectable을 스캔해 Navigation을 Explicit로 재배선
[DefaultExecutionOrder(1000)]
public class UINavGroup : MonoBehaviour
{
    public enum LayoutMode { VerticalList, HorizontalList, Grid }
    [Header("Layout")]
    public LayoutMode layout = LayoutMode.VerticalList;
    [Min(1)] public int gridColumns = 3;           // Grid일 때 열 수(또는 자동 계산)
    public bool wrapVertical = false;
    public bool wrapHorizontal = false;

    [Header("Selection")]
    public Selectable firstSelectedOverride;        // 없으면 첫 유효 Selectable 사용
    public bool setFirstOnShow = true;              // Show 시 최초 포커스 지정

    [Header("Rebuild Triggers")]
    public bool rebuildOnEnableDisable = true;      // 자식 버튼 활성/비활성 시 Rebuild
    public bool rebuildEveryFrameIfDirty = true;    // 변동 플래그가 서면 LateUpdate에서 반영

    bool _dirty;

    void OnEnable()
    {
        MarkDirty();
        if (setFirstOnShow) SetFirstSelected();
    }

    void OnTransformChildrenChanged() => MarkDirty();

    void LateUpdate()
    {
        if (_dirty && rebuildEveryFrameIfDirty)
        {
            _dirty = false;
            Rebuild();
        }
    }

    public void MarkDirty() => _dirty = true;

    public void Rebuild()
    {
        var items = Collect();
        if (items.Count == 0) return;

        // Explicit로 초기화
        foreach (var s in items)
        {
            var nav = new Navigation { mode = Navigation.Mode.Explicit };
            s.navigation = nav;
        }

        switch (layout)
        {
            case LayoutMode.VerticalList: WireVertical(items); break;
            case LayoutMode.HorizontalList: WireHorizontal(items); break;
            case LayoutMode.Grid: WireGrid(items); break;
        }
    }

    List<Selectable> Collect()
    {
        var result = new List<Selectable>();
        var all = GetComponentsInChildren<Selectable>(includeInactive: true);
        foreach (var s in all)
        {
            if (!s.gameObject.activeInHierarchy) continue;
            if (!s.IsInteractable()) continue;

            // CanvasGroup에 의해 차단된 항목 스킵
            if (IsBlockedByCanvasGroup(s.gameObject)) continue;

            result.Add(s);
        }
        // 레이아웃 순서대로(형제 인덱스) 정렬
        result.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return result;
    }

    bool IsBlockedByCanvasGroup(GameObject go)
    {
        var groups = go.GetComponentsInParent<CanvasGroup>(true);
        foreach (var g in groups)
            if (g.ignoreParentGroups == false && (!g.interactable || !g.blocksRaycasts || g.alpha <= 0f))
                return true;
        return false;
    }

    void WireVertical(List<Selectable> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var up = (i - 1 >= 0) ? list[i - 1] : (wrapVertical ? list[^1] : null);
            var down = (i + 1 < list.Count) ? list[i + 1] : (wrapVertical ? list[0] : null);

            var nav = list[i].navigation;
            nav.selectOnUp = up;
            nav.selectOnDown = down;
            nav.selectOnLeft = null;
            nav.selectOnRight = null;
            list[i].navigation = nav;
        }
    }

    void WireHorizontal(List<Selectable> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var left = (i - 1 >= 0) ? list[i - 1] : (wrapHorizontal ? list[^1] : null);
            var right = (i + 1 < list.Count) ? list[i + 1] : (wrapHorizontal ? list[0] : null);

            var nav = list[i].navigation;
            nav.selectOnLeft = left;
            nav.selectOnRight = right;
            nav.selectOnUp = null;
            nav.selectOnDown = null;
            list[i].navigation = nav;
        }
    }

    void WireGrid(List<Selectable> list)
    {
        // 열 수 자동 추정 (GridLayoutGroup 있으면 col = ceil(width/ cell) 등을 써도 됨)
        int cols = Mathf.Max(1, gridColumns);
        int rows = Mathf.CeilToInt(list.Count / (float)cols);

        for (int i = 0; i < list.Count; i++)
        {
            int r = i / cols;
            int c = i % cols;

            int upIdx = (r - 1) * cols + c;
            int downIdx = (r + 1) * cols + c;
            int leftIdx = r * cols + (c - 1);
            int rightIdx = r * cols + (c + 1);

            var nav = list[i].navigation;

            nav.selectOnUp = (r > 0) ? Safe(list, upIdx)
                             : (wrapVertical ? SafeWrap(list, rows - 1, c, cols) : null);

            nav.selectOnDown = (r < rows - 1) ? Safe(list, downIdx)
                             : (wrapVertical ? SafeWrap(list, 0, c, cols) : null);

            nav.selectOnLeft = (c > 0) ? Safe(list, leftIdx)
                             : (wrapHorizontal ? SafeWrap(list, r, cols - 1, cols) : null);

            nav.selectOnRight = (c < cols - 1) ? Safe(list, rightIdx)
                             : (wrapHorizontal ? SafeWrap(list, r, 0, cols) : null);

            list[i].navigation = nav;
        }
    }

    Selectable Safe(List<Selectable> list, int idx)
        => (idx >= 0 && idx < list.Count) ? list[idx] : null;

    Selectable SafeWrap(List<Selectable> list, int row, int col, int cols)
    {
        int idx = row * cols + col;
        return Safe(list, idx);
    }

    public void SetFirstSelected()
    {
        var target = firstSelectedOverride;
        if (target == null)
        {
            var items = Collect();
            if (items.Count == 0) return;
            target = items[0];
        }
        EventSystem.current?.SetSelectedGameObject(target.gameObject);
    }
}
