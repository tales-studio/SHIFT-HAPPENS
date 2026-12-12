using System;
using TMPro;
using UnityEngine;

namespace ShiftHappens.UI
{
    public enum TextRole { Title, Body }

    [CreateAssetMenu(menuName = "UI/Typography Theme")]
    public class TypographyTheme : ScriptableObject
    {
        private const string ResourcesPath = "TypographyTheme";

        [Serializable]
        public struct RoleFont
        {
            public TextRole role;
            public TMP_FontAsset font;
        }

        [SerializeField] private RoleFont[] fonts;

        private static TypographyTheme cachedDefault;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedDefault = null;
            Changed = null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
        }
#endif

        public static TypographyTheme Default
        {
            get
            {
                UITheme activeTheme = UIThemeServices.Current;
                if (activeTheme != null && activeTheme.Typography != null) return activeTheme.Typography;

                if (cachedDefault == null) cachedDefault = Resources.Load<TypographyTheme>(ResourcesPath);
                return cachedDefault;
            }
        }

        public static void SetDefault(TypographyTheme theme)
        {
            if (ReferenceEquals(cachedDefault, theme)) return;

            cachedDefault = theme;
            Changed?.Invoke();
        }

        public bool TryGetFont(TextRole role, out TMP_FontAsset font)
        {
            if (fonts != null)
            {
                foreach (RoleFont entry in fonts)
                {
                    if (entry.role == role && entry.font != null)
                    {
                        font = entry.font;
                        return true;
                    }
                }
            }

            font = null;
            return false;
        }
    }
}
