using TMPro;
using UnityEngine;

namespace ShiftHappens.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class TextStyle : MonoBehaviour
    {
        [SerializeField] private TextStylePreset preset;
        [SerializeField] private TextRole role = TextRole.Body;
        [SerializeField] private TypographyTheme theme;

        private TMP_Text cachedText;

        private TypographyTheme Theme => theme != null ? theme : TypographyTheme.Default;
        private TMP_Text TargetText => cachedText != null ? cachedText : (cachedText = GetComponent<TMP_Text>());

        private void OnEnable()
        {
            TypographyTheme.Changed += Apply;
            TextStylePreset.Changed += Apply;
            UIThemeServices.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            TypographyTheme.Changed -= Apply;
            TextStylePreset.Changed -= Apply;
            UIThemeServices.Changed -= Apply;
        }

#if UNITY_EDITOR
        private void Reset() => Apply();

        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) Apply();
            };
        }
#endif

        public void SetPreset(TextStylePreset newPreset)
        {
            preset = newPreset;
            Apply();
        }

        public void SetRole(TextRole newRole)
        {
            preset = null;
            role = newRole;
            Apply();
        }

        public void Apply()
        {
            TMP_Text text = TargetText;
            if (text == null) return;

            if (preset != null)
            {
                UITheme activeTheme = UIThemeServices.Current;
                TextStylePreset resolved = activeTheme != null ? activeTheme.ResolveTextPreset(preset) : preset;
                resolved.ApplyTo(text, activeTheme);
                return;
            }

            TypographyTheme current = Theme;
            if (current == null || !current.TryGetFont(role, out TMP_FontAsset font)) return;
            if (text.font == font) return;

            text.font = font;
            text.fontSharedMaterial = font.material;
        }
    }
}
