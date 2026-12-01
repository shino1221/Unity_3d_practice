using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MinePrototype
{
    /// <summary>Plays a short impact cue and a fading red edge vignette after a hit.</summary>
    [DisallowMultipleComponent]
    public sealed class DamageFeedback : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float vignetteStrength = 0.78f;
        [SerializeField, Min(0.1f)] private float vignetteDuration = 0.9f;
        [SerializeField, Range(0f, 1f)] private float impactVolume = 0.75f;

        private Image vignette;
        private GameObject vignetteRoot;
        private AudioSource audioSource;
        private AudioClip impactClip;
        private Coroutine fadeRoutine;

        private void Awake()
        {
            CreateVignette();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = impactVolume;
            audioSource.priority = 32;
            impactClip = CreateImpactClip();
        }

        public void PlayRockfallHit()
        {
            if (vignette != null)
            {
                if (fadeRoutine != null) StopCoroutine(fadeRoutine);
                vignette.color = new Color(1f, 1f, 1f, vignetteStrength);
                fadeRoutine = StartCoroutine(FadeVignette());
            }

            if (audioSource != null && impactClip != null)
            {
                audioSource.volume = impactVolume;
                audioSource.PlayOneShot(impactClip);
            }
        }

        private void CreateVignette()
        {
            var overlay = new GameObject("Damage Vignette", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            vignetteRoot = overlay;
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            vignette = overlay.GetComponent<Image>();
            vignette.sprite = CreateVignetteSprite();
            vignette.raycastTarget = false;
            vignette.color = new Color(1f, 1f, 1f, 0f);
        }

        private static Sprite CreateVignetteSprite()
        {
            const int resolution = 128;
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "Procedural Damage Vignette",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                float u = (x + 0.5f) / resolution;
                float v = (y + 0.5f) / resolution;
                float edge = Mathf.Max(Mathf.Abs(u - 0.5f) * 2f, Mathf.Abs(v - 0.5f) * 2f);
                float t = Mathf.Clamp01((edge - 0.58f) / (1f - 0.58f));
                float alpha = t * t * (3f - 2f * t);
                pixels[y * resolution + x] = new Color(0.82f, 0.015f, 0.02f, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, resolution, resolution), new Vector2(0.5f, 0.5f));
            sprite.name = "Procedural Damage Vignette";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static AudioClip CreateImpactClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.42f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            uint noiseState = 0x5EED1234u;
            float gravel = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = (float)i / sampleRate;
                noiseState ^= noiseState << 13;
                noiseState ^= noiseState >> 17;
                noiseState ^= noiseState << 5;
                float noise = (noiseState / (float)uint.MaxValue) * 2f - 1f;
                gravel += (noise - gravel) * 0.16f;
                float thump = Mathf.Sin(2f * Mathf.PI * (62f - 24f * time) * time) * Mathf.Exp(-11f * time);
                float grit = gravel * Mathf.Exp(-27f * time);
                samples[i] = Mathf.Clamp((thump * 0.72f + grit * 0.48f) * 0.7f, -1f, 1f);
            }

            var clip = AudioClip.Create("Rockfall Impact", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        private IEnumerator FadeVignette()
        {
            float elapsed = 0f;
            while (elapsed < vignetteDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = vignetteStrength * (1f - Mathf.Clamp01(elapsed / vignetteDuration));
                vignette.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }
            vignette.color = new Color(1f, 1f, 1f, 0f);
            fadeRoutine = null;
        }

        private void OnDestroy()
        {
            if (vignette != null && vignette.sprite != null)
            {
                var texture = vignette.sprite.texture;
                Destroy(vignette.sprite);
                Destroy(texture);
            }
            if (impactClip != null) Destroy(impactClip);
            if (vignetteRoot != null) Destroy(vignetteRoot);
        }
    }
}
