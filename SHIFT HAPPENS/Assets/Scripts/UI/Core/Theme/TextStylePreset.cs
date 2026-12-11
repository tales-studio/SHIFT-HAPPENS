using System;
using TMPro;
using UnityEngine;

namespace ShiftHappens.UI
{
    [CreateAssetMenu(menuName = "UI/Theme/Text Style Preset")]
    public class TextStylePreset : ScriptableObject
    {
        [Header("Font")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material materialPreset;

        [Header("Optional Overrides")]
        [SerializeField] private bool overrideColor;
        [SerializeField] private UIColorToken colorToken;
        [SerializeField] private Color fallbackColor = Color.white;
        [SerializeField] private bool overrideFontSize;
        [SerializeField, Min(1f)] private float fontSize = 24f;
        [SerializeField] private bool overrideFontStyle;
        [SerializeField] private FontStyles fontStyle = FontStyles.Normal;
        [SerializeField] private bool overrideCharacterSpacing;
        [SerializeField] private float characterSpacing;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
        }
#endif

        public void ApplyTo(TMP_Text text, UITheme theme = null)
        {
            if (text == null) return;

            if (font != null)
            {
                if (text.font != font) text.font = font;

                Material targetMaterial = materialPreset != null ? materialPreset : font.material;
                if (targetMaterial != null && text.fontSharedMaterial != targetMaterial)
                    text.fontSharedMaterial = targetMaterial;
            }

            if (overrideColor)
            {
                Color targetColor = ResolveColor(theme);
                if (text.color != targetColor) text.color = targetColor;
            }

            if (overrideFontSize && !Mathf.Approximately(text.fontSize, fontSize))
                text.fontSize = fontSize;

            if (overrideFontStyle && text.fontStyle != fontStyle)
                text.fontStyle = fontStyle;

            if (overrideCharacterSpacing && !Mathf.Approximately(text.characterSpacing, characterSpacing))
                text.characterSpacing = characterSpacing;
        }

        private Color ResolveColor(UITheme theme)
        {
            if (colorToken == null) return fallbackColor;
            return theme != null ? theme.ResolveColor(colorToken) : colorToken.DefaultColor;
        }
    }
}
