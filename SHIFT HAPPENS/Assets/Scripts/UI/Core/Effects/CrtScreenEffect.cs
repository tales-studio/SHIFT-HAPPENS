using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class CrtScreenEffect : MonoBehaviour
    {
        [Header("Scanlines")]
        [SerializeField, Range(0f, 1f)] private float scanlineAlpha = 0.32f;
        [SerializeField, Min(1f)] private float scanlineSpacing = 6f;
        [SerializeField] private Color tint = new Color(0.02f, 0.02f, 0.04f, 1f);

        [Header("Screen Edge")]
        [SerializeField, Range(0f, 0.5f)] private float cornerRadius = 0.12f;
        [SerializeField, Range(0.01f, 0.5f)] private float edgeSoftness = 0.08f;
        [SerializeField, Range(0f, 1f)] private float edgeDarkening = 0.55f;

        [Header("Rolling Bar")]
        [SerializeField] private Color barColor = new Color(1f, 1f, 1f, 0.06f);
        [SerializeField, Min(1f)] private float barHeight = 90f;
        [SerializeField, Min(0.1f)] private float barCycleSeconds = 7f;

        [Header("Flicker")]
        [SerializeField, Range(0f, 0.5f)] private float flickerAmount = 0.08f;
        [SerializeField, Min(0.1f)] private float flickerSpeed = 9f;

        private RectTransform rect;
        private CanvasGroup group;
        private RectTransform bar;
        private Texture2D screenTexture;
        private Texture2D barTexture;
        private float time;

        private void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            if (GetComponent<RectMask2D>() == null) gameObject.AddComponent<RectMask2D>();

            Vector2 size = rect.rect.size;
            screenTexture = BuildScreenTexture(Mathf.Max(8, Mathf.RoundToInt(size.x / 2f)),
                                               Mathf.Max(8, Mathf.RoundToInt(size.y / 2f)));
            barTexture = BuildBarTexture();

            CreateLayer("Scanlines", screenTexture, Color.white, stretch: true);
            bar = CreateLayer("RollingBar", barTexture, barColor, stretch: false);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(-size.x * 0.06f, barHeight);
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;

            float noise = Mathf.PerlinNoise(time * flickerSpeed, 0.37f);
            group.alpha = 1f - flickerAmount * noise;

            if (bar == null) return;
            float height = rect.rect.height + barHeight;
            float t = (time % barCycleSeconds) / barCycleSeconds;
            bar.anchoredPosition = new Vector2(0f, barHeight * 0.5f - t * height);
        }

        private void OnDestroy()
        {
            if (screenTexture != null) Destroy(screenTexture);
            if (barTexture != null) Destroy(barTexture);
        }

        private RectTransform CreateLayer(string layerName, Texture texture, Color color, bool stretch)
        {
            var layer = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            layer.layer = gameObject.layer;
            var layerRect = (RectTransform)layer.transform;
            layerRect.SetParent(transform, false);
            if (stretch)
            {
                layerRect.anchorMin = Vector2.zero;
                layerRect.anchorMax = Vector2.one;
                layerRect.offsetMin = Vector2.zero;
                layerRect.offsetMax = Vector2.zero;
            }

            var image = layer.GetComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return layerRect;
        }

        private Texture2D BuildScreenTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "CrtScreen",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float aspect = (float)width / height;
            float lineEvery = Mathf.Max(1f, scanlineSpacing / 2f);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float line = Mathf.Repeat(y, lineEvery) < lineEvery * 0.5f ? scanlineAlpha : 0f;
                float v = (y + 0.5f) / height;

                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float edge = RoundedRectDistance(u, v, aspect);

                    float inside = Mathf.Clamp01(-edge / edgeSoftness);
                    float vignette = (1f - inside) * edgeDarkening;
                    float alpha = Mathf.Max(line, vignette);

                    alpha *= Mathf.Clamp01(1f - edge / (edgeSoftness * 0.35f));

                    pixels[y * width + x] = new Color(tint.r, tint.g, tint.b, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private float RoundedRectDistance(float u, float v, float aspect)
        {
            float px = Mathf.Abs(u - 0.5f) * aspect;
            float py = Mathf.Abs(v - 0.5f);
            float hx = 0.5f * aspect - cornerRadius;
            float hy = 0.5f - cornerRadius;
            float dx = Mathf.Max(px - hx, 0f);
            float dy = Mathf.Max(py - hy, 0f);
            float outside = Mathf.Sqrt(dx * dx + dy * dy);
            float insideDist = Mathf.Min(Mathf.Max(px - hx, py - hy), 0f);
            return outside + insideDist - cornerRadius;
        }

        private static Texture2D BuildBarTexture()
        {
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                name = "CrtBar",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            for (int y = 0; y < height; y++)
            {
                float t = (y + 0.5f) / height;
                float a = Mathf.Sin(t * Mathf.PI);
                texture.SetPixel(0, y, new Color(1f, 1f, 1f, a * a));
            }

            texture.Apply(false, true);
            return texture;
        }
    }
}
