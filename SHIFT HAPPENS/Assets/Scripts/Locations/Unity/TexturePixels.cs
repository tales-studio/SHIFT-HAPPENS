using UnityEngine;

namespace ShiftHappens.Locations.Unity
{
    public sealed class TexturePixels
    {
        private readonly Color32[] colors;

        public TexturePixels(Color32[] colors, int width, int height)
        {
            this.colors = colors;
            Width = width;
            Height = height;
        }

        public int Width { get; }
        public int Height { get; }

        public float AlphaAt(float textureX, float textureY, Texture2D source) =>
            PixelAt(textureX, textureY, source).a / 255f;

        public float BrightnessAt(float textureX, float textureY, Texture2D source)
        {
            Color32 color = PixelAt(textureX, textureY, source);
            return (color.r + color.g + color.b) / (3f * 255f);
        }

        private Color32 PixelAt(float textureX, float textureY, Texture2D source)
        {
            int x = Mathf.Clamp((int)(textureX * Width / source.width), 0, Width - 1);
            int y = Mathf.Clamp((int)(textureY * Height / source.height), 0, Height - 1);
            return colors[y * Width + x];
        }
    }
}
