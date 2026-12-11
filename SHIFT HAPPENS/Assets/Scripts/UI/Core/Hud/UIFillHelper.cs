using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    public static class UIFillHelper
    {
        private static Sprite whiteSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            whiteSprite = null;
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (whiteSprite == null)
                {
                    Texture2D tex = Texture2D.whiteTexture;
                    whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                    whiteSprite.name = "UIWhiteFallback";
                    whiteSprite.hideFlags = HideFlags.HideAndDontSave;
                }

                return whiteSprite;
            }
        }

        public static void ConfigureHorizontalFill(Image image)
        {
            if (image == null) return;

            if (image.sprite == null) image.sprite = WhiteSprite;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
        }
    }
}
