using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class MapData
{
    public int roomId;  // sceneName 대신 roomId 사용
    public List<SavedGridData> gridDataList = new List<SavedGridData>();
}

[Serializable]
public class SavedGridData
{
    public Vector2Int position;
    public CellType cellType;
    public SideType northSide;
    public SideType southSide;
    public SideType eastSide;
    public SideType westSide;

    public SavedGridData(GridData grid)
    {
        position = grid.gridPosition;
        cellType = grid.cellType;
        northSide = grid.northSide;
        southSide = grid.southSide;
        eastSide = grid.eastSide;
        westSide = grid.westSide;
    }
}