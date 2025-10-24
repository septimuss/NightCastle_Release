using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;

public class RoomManager : Singleton<RoomManager>
{
    public event EventHandler<RoomArgs> RoomChanged;
    public class RoomArgs : EventArgs
    {
        public int RoomId { get; set; }
    }
    public int currentRoom;
    private List<CameraBoundaryManager> activeBoundaries = new List<CameraBoundaryManager>();

    public void RoomChange(int _newRoom)
    {
        if(currentRoom != _newRoom)
        {
            currentRoom = _newRoom;
            OnRoomChanged(_newRoom);
        }
    }
    protected virtual void OnRoomChanged(int newRoom)
    {
        RoomChanged?.Invoke(this, new RoomArgs { RoomId = newRoom });
    }

    private void Start()
    {
        StartCoroutine(RoomCheckLoop());
    }

    private IEnumerator RoomCheckLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(0.2f);
        while (true)
        {
            CheckClosestRoomBoundary();
            yield return wait;
        }
    }

    public void RegisterBoundary(CameraBoundaryManager boundary)
    {
        if (!activeBoundaries.Contains(boundary))
            activeBoundaries.Add(boundary);
    }

    public void UnregisterBoundary(CameraBoundaryManager boundary)
    {
        activeBoundaries.Remove(boundary);
    }

    public void CheckClosestRoomBoundary()
    {
        activeBoundaries.RemoveAll(b => b == null); // 파괴된 것 제거

        if (activeBoundaries.Count == 0) return;

        CameraBoundaryManager closest = null;
        float closestDistance = float.MaxValue;

        foreach (var boundary in activeBoundaries)
        {
            float dist = boundary.DistanceToPlayer();
            if (dist < closestDistance)
            {
                closest = boundary;
                closestDistance = dist;
            }
        }

        if (closest != null && currentRoom != closest.roomId)
        {
            RoomChange(closest.roomId);
        }
    }
}

