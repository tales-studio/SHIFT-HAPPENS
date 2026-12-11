using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.UI
{
    [CreateAssetMenu(menuName = "UI/Theme/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Serializable]
        public struct ColorEntry
        {
            public UIColorToken token;
            public Color color;
        }

        [Serializable]
        public struct TextPresetEntry
        {
            public TextStylePreset token;
            public TextStylePreset overridePreset;
        }

        [Header("Colors")]
        [SerializeField] private ColorEntry[] colors = Array.Empty<ColorEntry>();

        [Header("Typography")]
        [SerializeField] private TypographyTheme typography;
        [SerializeField] private TextPresetEntry[] textPresets = Array.Empty<TextPresetEntry>();

        [Header("Motion")]
        [SerializeField, Min(0f)] private float fastDuration = 0.08f;
        [SerializeField, Min(0f)] private float normalDuration = 0.2f;
        [SerializeField, Min(0f)] private float slowDuration = 0.4f;
        [SerializeField] private UIEase defaultEase = UIEase.SmoothStep;

        private Dictionary<UIColorToken, Color> colorLookup;
        private Dictionary<TextStylePreset, TextStylePreset> presetLookup;

        public TypographyTheme Typography => typography;
        public float FastDuration => fastDuration;
        public float NormalDuration => normalDuration;
        public float SlowDuration => slowDuration;
        public UIEase DefaultEase => defaultEase;

        private void OnEnable()
        {
            InvalidateCaches();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            InvalidateCaches();
            UnityEditor.EditorApplication.delayCall += UIThemeServices.NotifyChanged;
        }
#endif

        public Color ResolveColor(UIColorToken token)
        {
            if (token == null) return Color.white;

            EnsureColorLookup();
            return colorLookup.TryGetValue(token, out Color color) ? color : token.DefaultColor;
        }

        public TextStylePreset ResolveTextPreset(TextStylePreset token)
        {
            if (token == null) return null;

            EnsurePresetLookup();
            return presetLookup.TryGetValue(token, out TextStylePreset mapped) && mapped != null ? mapped : token;
        }

        private void InvalidateCaches()
        {
            colorLookup = null;
            presetLookup = null;
        }

        private void EnsureColorLookup()
        {
            if (colorLookup != null) return;

            colorLookup = new Dictionary<UIColorToken, Color>(colors != null ? colors.Length : 0);
            if (colors == null) return;

            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i].token != null) colorLookup[colors[i].token] = colors[i].color;
            }
        }

        private void EnsurePresetLookup()
        {
            if (presetLookup != null) return;

            presetLookup = new Dictionary<TextStylePreset, TextStylePreset>(textPresets != null ? textPresets.Length : 0);
            if (textPresets == null) return;

            for (int i = 0; i < textPresets.Length; i++)
            {
                if (textPresets[i].token != null && textPresets[i].overridePreset != null)
                    presetLookup[textPresets[i].token] = textPresets[i].overridePreset;
            }
        }
    }
}
