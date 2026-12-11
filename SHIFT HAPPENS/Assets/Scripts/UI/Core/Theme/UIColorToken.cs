using UnityEngine;

namespace ShiftHappens.UI
{
    [CreateAssetMenu(menuName = "UI/Theme/Color Token")]
    public class UIColorToken : ScriptableObject
    {
        [SerializeField] private Color defaultColor = Color.white;

        public Color DefaultColor => defaultColor;

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += UIThemeServices.NotifyChanged;
        }
#endif
    }
}
