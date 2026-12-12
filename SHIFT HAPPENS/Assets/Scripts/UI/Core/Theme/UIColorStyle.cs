using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public class UIColorStyle : MonoBehaviour
    {
        [SerializeField] private UIColorToken token;
        [SerializeField] private UITheme themeOverride;
        [SerializeField] private bool preserveAlpha;

        private Graphic cachedGraphic;

        private UITheme ActiveTheme => themeOverride != null ? themeOverride : UIThemeServices.Current;
        private Graphic TargetGraphic => cachedGraphic != null ? cachedGraphic : (cachedGraphic = GetComponent<Graphic>());

        private void OnEnable()
        {
            UIThemeServices.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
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

        public void SetToken(UIColorToken newToken)
        {
            token = newToken;
            Apply();
        }

        public void Apply()
        {
            if (token == null) return;

            Graphic graphic = TargetGraphic;
            if (graphic == null) return;

            UITheme theme = ActiveTheme;
            Color resolved = theme != null ? theme.ResolveColor(token) : token.DefaultColor;
            if (preserveAlpha) resolved.a = graphic.color.a;

            if (graphic.color != resolved) graphic.color = resolved;
        }
    }
}
