using UnityEngine;

namespace NightCastle.Bible4
{
    // Presentation only. The combat system owns hits, targets, pooling and lifetime.
    [DisallowMultipleComponent]
    public sealed class BibleEffectView : MonoBehaviour
    {
        public enum Effect { Sanctuary, Spirit, Star, Judgment, Field }

        public Effect effect;
        public SpriteRenderer main;
        public SpriteRenderer accent;
        public Sprite[] frames;
        public Sprite[] extra;
        public AudioClip cue;
        public AudioClip secondary;
        public Transform leftMuzzle;
        public Transform rightMuzzle;
        [Range(1, 10)] public int previewLevel = 1;
        [Range(0, 1)] public float volume = 0.85f;
        public bool playOnEnable = false;
        [Tooltip("Disable to synchronize judgment using SetJudgmentTime from the gameplay clock.")]
        public bool autoCountdown = false;

        public float Radius { get; private set; }
        public bool Finished { get; private set; }
        private AudioSource source;
        private float elapsed, shotAge, guardAge;
        private int stage;
        public SpriteRenderer flash;
        private Vector3 guardPoint;
        private bool playing;

        private void Awake()
        {
            if (BibleRuntime.Current || (cue == null && secondary == null)) return;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            if (playOnEnable) Play(previewLevel);
            else Hide();
        }

        private void OnDisable()
        {
            if (source != null) source.Stop();
            Hide();
        }

        private void Hide()
        {
            playing = false;
            Finished = true;
            if (flash != null) flash.enabled = false;
            main.enabled = false;
            if (accent != null) accent.enabled = false;
        }

        private void Sound(AudioClip clip)
        {
            if (!clip || volume <= 0) return;
            if (BibleRuntime.Current) BibleRuntime.Current.Cue(clip, volume);
            else if (source) source.PlayOneShot(clip, volume);
        }

        public void Play(int level = 1)
        {
            if (!isActiveAndEnabled) return;
            elapsed = 0;
            shotAge = guardAge = 1;
            if (flash != null) flash.enabled = false;
            stage = -1;
            playing = true;
            Finished = false;
            main.enabled = true;
            main.sprite = frames[0];
            if (accent != null) accent.enabled = false;
            switch (effect)
            {
                case Effect.Sanctuary:
                    int tier = level >= 10 ? 2 : level >= 5 ? 1 : 0;
                    main.sprite = frames[tier];
                    Radius = 2f + tier * .5f;
                    if (TryGetComponent<CircleCollider2D>(out var sensor)) sensor.radius = Radius;
                    accent.sprite = extra[0];
                    accent.transform.localPosition = new Vector3(0, -10f/16, 0);
                    accent.enabled = true;
                    Sound(cue);
                    break;
                case Effect.Judgment:
                    SetJudgmentTime(0);
                    break;
            }
        }

        // Pass the exact impact position or the position above a protected character.
        public void Guard(Vector3 worldPoint)
        {
            if (!playing || effect != Effect.Sanctuary) return;
            if (guardAge >= .09f) Sound(secondary);
            guardAge = 0;
            guardPoint = worldPoint;
            flash.transform.position = guardPoint;
            flash.sprite = extra[1];
            flash.enabled = true;
        }

        // Call once per volley, even for two projectiles.
        public void Fire()
        {
            if (!playing || effect != Effect.Spirit) return;
            shotAge = 0;
            main.sprite = frames[4];
            Sound(cue);
        }

        // The first three main frames are seals. The next eight are the burst.
        public void SetJudgmentTime(float seconds)
        {
            if (!playing || effect != Effect.Judgment) return;
            elapsed = Mathf.Max(0, seconds);
            if (elapsed >= 3.5f) { Hide(); return; }
            int next = Mathf.Min(3, Mathf.FloorToInt(elapsed));
            if (next != stage)
            {
                Sound(next == 3 ? secondary : cue);
                stage = next;
            }
            accent.enabled = stage < 3;
            if (stage < 3)
            {
                main.sprite = frames[stage];
                accent.sprite = extra[stage];
            }
            else main.sprite = frames[3 + Mathf.Min(7, (int)((elapsed - 3f) * 16))];
        }

        private void Update()
        {
            if (!playing) return;
            float dt = Time.deltaTime;
            if (effect == Effect.Judgment)
            {
                if (autoCountdown) SetJudgmentTime(elapsed + dt);
                return;
            }
            elapsed += dt;
            switch (effect)
            {
                case Effect.Sanctuary:
                    guardAge += dt;
                    if (!flash.enabled) break;
                    int index = (int)(guardAge * 16);
                    if (index >= 4) { flash.enabled = false; }
                    else { flash.transform.position = guardPoint; flash.sprite = extra[index + 1]; }
                    break;
                case Effect.Spirit:
                    shotAge += dt;
                    main.sprite = frames[shotAge < .125f ? 4 + (int)(shotAge * 16) : (int)(elapsed * 8) % 4];
                    break;
                case Effect.Star:
                    main.sprite = frames[(int)(elapsed * 12) % 3];
                    break;
                case Effect.Field:
                    main.sprite = frames[(int)(elapsed * 8) % 4];
                    break;
            }
        }
    }
}
