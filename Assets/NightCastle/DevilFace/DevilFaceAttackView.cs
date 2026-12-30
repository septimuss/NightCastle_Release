using UnityEngine;

/// <summary>One set of jaw and weapon frames on each existing DevilFace sprite.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
public sealed class DevilFaceAttackView : MonoBehaviour
{
    public enum Blade { Crescent, Shears, Triskelion, Saw }
    [SerializeField] private Blade blade;
    [SerializeField] private Sprite[] poses;
    [SerializeField] private Sprite[] flight;

    private enum Stage { Idle, Charge, Recovery }
    private Stage stage;
    private SpriteRenderer face;
    private Sprite underPose, applied;
    private int pose;
    private float elapsed;
    private bool ready;

    private void Awake()
    {
        face = GetComponent<SpriteRenderer>();
        ready = Complete(poses, 8) && Complete(flight, DevilFaceBladeView.Angles * 3);
    }

    private static bool Complete(Sprite[] frames, int count)
    {
        if (frames == null || frames.Length != count) return false;
        foreach (Sprite frame in frames) if (!frame) return false;
        return true;
    }

    internal bool BeginCharge()
    {
        if (!ready || !face) return false;
        Restore();
        stage = Stage.Charge;
        underPose = face.sprite;
        pose = 2;
        return true;
    }

    internal void SetCharge(float t)
    {
        if (stage == Stage.Charge)
            pose = t < 0.20f ? 2 : t < 0.46f ? 3 : t < 0.76f ? 4 : 5;
    }

    internal void Release(ProjectileController shot, float direction)
    {
        stage = Stage.Recovery;
        elapsed = 0f;
        pose = 6;
        DevilFaceBladeView.Bind(shot, direction, blade, flight);
    }

    internal void CancelCharge()
    {
        if (stage == Stage.Charge) Restore();
    }

    private void LateUpdate()
    {
        if (stage == Stage.Idle) return;
        // Preserve the latest pose supplied by the original controller. Its alpha,
        // events, flash shader and transitions still run on this same renderer.
        if (face.sprite != applied) underPose = face.sprite;
        if (stage == Stage.Recovery)
        {
            if (elapsed >= 0.22f)
            {
                Restore();
                return;
            }
            pose = elapsed < 0.05f ? 6 : elapsed < 0.13f ? 0 : elapsed < 0.19f ? 7 : 1;
            elapsed += Time.deltaTime;
        }
        applied = poses[pose];
        face.sprite = applied;
    }

    private void OnDisable() => Restore();

    private void Restore()
    {
        if (face && applied && face.sprite == applied) face.sprite = underPose;
        applied = underPose = null;
        stage = Stage.Idle;
    }
}
