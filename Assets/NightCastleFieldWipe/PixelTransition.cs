using UnityEngine;
using UnityEngine.UI;

namespace NightCastle.Transitions
{
    public enum FieldWipeDirection { Auto = 0, Right = 1, Left = 2, Up = 3, Down = 4 }

    // Rendering only. The existing persistent scene loader owns timing, input and activation.
    [DisallowMultipleComponent]
    public sealed class PixelTransition : MonoBehaviour
    {
        [SerializeField] private bool usePixelWipe = true;
        [SerializeField] private RawImage overlay;
        [SerializeField] private Material template;
        [SerializeField, Min(0f)] private float closeDuration = 0.20f;
        [SerializeField, Min(0f)] private float minimumHoldTime = 0.05f;
        [SerializeField, Min(0f)] private float openDuration = 0.20f;
        [SerializeField, Range(2, 12)] private int stepSize = 4;
        [SerializeField, Range(0, 6)] private int edgeVariation = 2;
        [SerializeField, ColorUsage(false)] private Color transitionColor = new Color32(5, 5, 16, 255);

        private static readonly int Travel = Shader.PropertyToID("_Travel");
        private static readonly int Opening = Shader.PropertyToID("_Opening");
        private static readonly int Direction = Shader.PropertyToID("_Direction");
        private static readonly int Step = Shader.PropertyToID("_StepPixels");
        private static readonly int Variation = Shader.PropertyToID("_Variation");
        private static readonly int Ink = Shader.PropertyToID("_Ink");
        private static readonly int Data = Shader.PropertyToID("_EdgeData");
        private Material live;
        public bool Running { get; private set; }
        public bool HasLiveOverlay => Running && overlay && overlay.isActiveAndEnabled &&
            live && overlay.material == live;
        public bool UsePixelWipe => usePixelWipe;
        public float CloseDuration => Mathf.Max(0f, closeDuration);
        public float MinimumHoldTime => Mathf.Max(0f, minimumHoldTime);
        public float OpenDuration => Mathf.Max(0f, openDuration);

        public bool TryBegin(FieldWipeDirection direction)
        {
            if (Running || !usePixelWipe || !isActiveAndEnabled ||
                (int)direction < 1 || (int)direction > 4) return false;

            if (!overlay || !overlay.gameObject.activeInHierarchy || !template ||
                !template.shader || !template.shader.isSupported ||
                template.shader.name != "NightCastle/UI/FieldWipe" || !template.HasProperty(Data))
            {
                Debug.LogWarning("Field wipe unavailable. Check overlay and shader.", this);
                return false;
            }
            Texture data = template.GetTexture(Data);
            if (!data || data.width != 320 || data.height != 1 || data.filterMode != FilterMode.Point)
            {
                Debug.LogWarning("Field wipe requires the 320 x 1 point-filtered edge data.", this);
                return false;
            }
            if (!live)
            {
                live = new Material(template) { hideFlags = HideFlags.HideAndDontSave };
            }
            live.SetTexture(Data, data);
            live.SetColor(Ink, transitionColor);
            live.SetFloat(Step, stepSize);
            live.SetFloat(Variation, edgeVariation);
            live.SetFloat(Direction, (int)direction);
            live.SetFloat(Travel, 0f);
            live.SetFloat(Opening, 0f);
            overlay.maskable = false;
            overlay.raycastTarget = false;
            overlay.uvRect = new Rect(0f, 0f, 1f, 1f);
            overlay.color = Color.white;
            overlay.material = live;
            overlay.enabled = true;
            Running = true;
            return true;
        }

        // Both halves advance from 0 to 1. Closing(1) and Opening(0) are fully covered.
        public void SetProgress(bool opening, float progress)
        {
            if (!Running || !live) return;
            live.SetFloat(Opening, opening ? 1f : 0f);
            live.SetFloat(Travel, Mathf.Clamp01(progress));
        }

        public void EndTransition()
        {
            if (overlay)
            {
                overlay.enabled = false;
                if (live && overlay.material == live) overlay.material = null;
            }
            Running = false;
        }

        private void OnDisable() => EndTransition();
        private void OnDestroy()
        {
            EndTransition();
            if (live) Destroy(live);
        }

        // Candidate only. Call after confirming the two endpoints share a coordinate system.
        public static FieldWipeDirection FromPair(Vector2 departure, Vector2 arrival)
        {
            Vector2 delta = arrival - departure;
            float x = Mathf.Abs(delta.x);
            float y = Mathf.Abs(delta.y);
            if (Mathf.Max(x, y) < 0.01f) return FieldWipeDirection.Auto;
            if (x >= 1.5f * y) return delta.x > 0f ? FieldWipeDirection.Right : FieldWipeDirection.Left;
            if (y >= 1.5f * x) return delta.y > 0f ? FieldWipeDirection.Up : FieldWipeDirection.Down;
            return FieldWipeDirection.Auto;
        }
    }
}
