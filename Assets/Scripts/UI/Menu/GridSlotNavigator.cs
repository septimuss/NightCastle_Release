using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class GridSlotNavigator
{
    public static void ClearNavigation(IList<Selectable> slots)
    {
        if (slots == null)
        {
            return;
        }

        Navigation none = new Navigation { mode = Navigation.Mode.None };
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
            {
                slots[i].navigation = none;
            }
        }
    }

    public static void BuildNavigation(
        IList<Selectable> activeSlots,
        int columns,
        bool wrapHorizontal = true,
        bool wrapVertical = true)
    {
        if (activeSlots == null || activeSlots.Count == 0)
        {
            return;
        }

        int count = activeSlots.Count;
        int cols = Mathf.Max(1, columns);
        int rows = (count + cols - 1) / cols;

        for (int i = 0; i < count; i++)
        {
            Selectable current = activeSlots[i];
            if (current == null)
            {
                continue;
            }

            int row = i / cols;
            int col = i % cols;
            int rowStart = row * cols;
            int rowCount = Mathf.Min(cols, count - rowStart);

            Selectable left = null;
            Selectable right = null;
            if (rowCount > 1)
            {
                if (col > 0)
                {
                    left = activeSlots[rowStart + col - 1];
                }
                else if (wrapHorizontal)
                {
                    left = activeSlots[rowStart + rowCount - 1];
                }

                if (col < rowCount - 1)
                {
                    right = activeSlots[rowStart + col + 1];
                }
                else if (wrapHorizontal)
                {
                    right = activeSlots[rowStart];
                }
            }

            Selectable up = null;
            Selectable down = null;
            if (rows > 1)
            {
                int upRow = row - 1;
                if (upRow < 0)
                {
                    upRow = wrapVertical ? rows - 1 : -1;
                }
                if (upRow >= 0 && upRow != row)
                {
                    int upRowStart = upRow * cols;
                    int upRowCount = Mathf.Min(cols, count - upRowStart);
                    int targetCol = Mathf.Min(col, upRowCount - 1);
                    up = activeSlots[upRowStart + targetCol];
                }

                int downRow = row + 1;
                if (downRow >= rows)
                {
                    downRow = wrapVertical ? 0 : -1;
                }
                if (downRow >= 0 && downRow != row)
                {
                    int downRowStart = downRow * cols;
                    int downRowCount = Mathf.Min(cols, count - downRowStart);
                    int targetCol = Mathf.Min(col, downRowCount - 1);
                    down = activeSlots[downRowStart + targetCol];
                }
            }

            current.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnUp = up,
                selectOnDown = down
            };
        }
    }
}
