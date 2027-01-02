using UnityEngine;
using System;
using System.Collections.Generic;

public class RoomManager : Singleton<RoomManager>
{
    public event EventHandler<RoomArgs> RoomChanged;
    public class RoomArgs : EventArgs
    {
        public int RoomId { get; set; }
    }
    public int currentRoom;
    private int publishedScene;
    private List<CameraBoundaryManager> activeBoundaries = new List<CameraBoundaryManager>();

    public void RoomChange(int _newRoom)
    {
        // A new scene has new enemy spawners, even when re-entering the same room ID.
        int scene = player ? player.gameObject.scene.handle : 0;
        if (currentRoom != _newRoom || publishedScene != scene)
        {
            publishedScene = scene;
            currentRoom = _newRoom;
            OnRoomChanged(_newRoom);
        }
    }
    protected virtual void OnRoomChanged(int newRoom)
    {
        RoomChanged?.Invoke(this, new RoomArgs { RoomId = newRoom });
    }

    private PlayerController player;
    private Transform follow;
    private CameraBoundaryManager selected;
    private bool dirty, snap;
    internal CameraBoundaryManager Selected => selected;
    internal Transform Follow => follow;
    internal bool HasRoomCameras { get; private set; }

    private void SetPlayer(PlayerController pc)
    {
        if (player == pc && follow) return;
        if (selected) selected.Lower();
        selected = null;
        activeBoundaries.Clear();
        player = pc;
        follow = pc.transform;
        // Most prefabs tag the root. A nested body is also supported.
        if (!follow.CompareTag("PlayerBody"))
            foreach (var child in pc.GetComponentsInChildren<Transform>(true))
                if (child.CompareTag("PlayerBody")) { follow = child; break; }
        HasRoomCameras = false;
        snap = true;
        dirty = true;
    }

    // One local scan at spawn. Runtime movement uses only overlapping boundaries.
    internal void Prepare(PlayerController pc)
    {
        SetPlayer(pc);
        // Some stages keep a shared DeviceCamera enabled even without a device controller.
        // Only demote its unbound, idle instance. Device sequences own priority 11.
        var core = Cinemachine.CinemachineCore.Instance;
        for (int i = core.VirtualCameraCount - 1; i >= 0; i--)
        {
            var camera = core.GetVirtualCamera(i);
            if (camera && camera.gameObject.scene == pc.gameObject.scene && camera.Priority == 10 &&
                !camera.Follow && !camera.LookAt && camera.name == "DeviceCamera")
                camera.Priority = 0;
        }
        var probes = pc.GetComponentsInChildren<Collider2D>(false);
        foreach (var b in CameraBoundaryManager.EnabledRooms)
        {
            if (!b || !b.isActiveAndEnabled || b.gameObject.scene != pc.gameObject.scene) continue;
            if (b.View) HasRoomCameras = true;
            b.Seed(pc, probes, this);
        }
        CheckClosestRoomBoundary();
    }

    internal void Track(CameraBoundaryManager boundary, PlayerController pc)
    {
        SetPlayer(pc);
        if (boundary.View) HasRoomCameras = true;
        RegisterBoundary(boundary);
    }

    public void RegisterBoundary(CameraBoundaryManager boundary)
    {
        if (!boundary || activeBoundaries.Contains(boundary)) return;
        activeBoundaries.Add(boundary);
        dirty = true;
    }

    public void UnregisterBoundary(CameraBoundaryManager boundary)
    {
        if (activeBoundaries.Remove(boundary)) dirty = true;
    }

    private void LateUpdate()
    {
        if (dirty || activeBoundaries.Count > 1 || (selected && !selected.HasContact(player)))
            CheckClosestRoomBoundary();
    }

    // Higher specificity first. roomId breaks ties independently of trigger order.
    public static bool Prefer(bool inside, float distanceSq, int id,
                              bool bestInside, float bestSq, int bestId)
    {
        if (inside != bestInside) return inside;
        return distanceSq < bestSq || (distanceSq == bestSq && id < bestId);
    }

    public void CheckClosestRoomBoundary()
    {
        dirty = false;
        activeBoundaries.RemoveAll(b => !b || !b.HasContact(player));
        CameraBoundaryManager best = null;
        bool inside = false;
        float distance = float.PositiveInfinity;
        if (player && follow)
        {
            Vector2 position = follow.position;
            foreach (var candidate in activeBoundaries)
            {
                if (candidate.gameObject.scene != player.gameObject.scene) continue;
                bool hit = candidate.Contains(position);
                float d = (candidate.Center - position).sqrMagnitude;
                if (best && !Prefer(hit, d, candidate.roomId, inside, distance, best.roomId)) continue;
                best = candidate;
                inside = hit;
                distance = d;
            }
        }
        if (selected == best) return;
        if (selected && (!best || selected.View != best.View)) selected.Lower();
        selected = best;
        if (!best) return;
        best.Bind(follow, snap);
        if (best.View) snap = false;
        // Camera-only rooms never change persistent map exploration.
        if (!best.autoGenerateMap) return;
        RoomChange(best.roomId);
        var map = MapManager.Instance;
        if (map && best.grid != null) map.UpdateMapData(best);
    }
}
