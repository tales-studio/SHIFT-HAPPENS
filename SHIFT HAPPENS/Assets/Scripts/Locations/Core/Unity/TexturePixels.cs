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

        public float AlphaAt(float textureX, float textureY, Texture2D source)
        {
            int x = Mathf.Clamp((int)(textureX * Width / source.width), 0, Width - 1);
            int y = Mathf.Clamp((int)(textureY * Height / source.height), 0, Height - 1);
            return colors[y * Width + x].a / 255f;
        }
    }
}
