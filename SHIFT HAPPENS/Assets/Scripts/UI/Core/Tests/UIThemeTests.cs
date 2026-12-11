using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI.Tests
{
    public class UIThemeTests
    {
        private readonly List<Object> created = new List<Object>();
        private UITheme previousTheme;

        [SetUp]
        public void SetUp()
        {
            previousTheme = UIThemeServices.Current;
        }

        [TearDown]
        public void TearDown()
        {
            UIThemeServices.SetTheme(previousTheme);

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }

            created.Clear();
        }

        [Test]
        public void ResolveColor_ReturnsOverrideWhenPresentAndDefaultOtherwise()
        {
            UIColorToken accent = CreateColorToken(Color.blue);
            UIColorToken neutral = CreateColorToken(Color.gray);
            UITheme theme = CreateThemeWithColor(accent, Color.red);

            Assert.AreEqual(Color.red, theme.ResolveColor(accent));
            Assert.AreEqual(Color.gray, theme.ResolveColor(neutral));
        }

        [Test]
        public void ColorStyle_UpdatesGraphicWhenActiveThemeChanges()
        {
            UIColorToken token = CreateColorToken(new Color(0.2f, 0.3f, 0.4f, 1f));
            UITheme theme = CreateThemeWithColor(token, new Color(0.9f, 0.1f, 0.2f, 1f));

            UIThemeServices.SetTheme(null);

            GameObject go = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            created.Add(go);

            Image image = go.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.5f);

            UIColorStyle style = go.AddComponent<UIColorStyle>();
            SerializedObject serialized = new SerializedObject(style);
            serialized.FindProperty("token").objectReferenceValue = token;
            serialized.FindProperty("preserveAlpha").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);
            Assert.AreEqual(new Color(0.2f, 0.3f, 0.4f, 0.5f), image.color);

            UIThemeServices.SetTheme(theme);
            Assert.AreEqual(new Color(0.9f, 0.1f, 0.2f, 0.5f), image.color);
        }

        [Test]
        public void ClearTheme_OnlyClearsMatchingOwner()
        {
            UITheme themeA = ScriptableObject.CreateInstance<UITheme>();
            UITheme themeB = ScriptableObject.CreateInstance<UITheme>();
            created.Add(themeA);
            created.Add(themeB);

            UIThemeServices.SetTheme(themeA);
            UIThemeServices.ClearTheme(themeB);
            Assert.AreSame(themeA, UIThemeServices.Current);

            UIThemeServices.ClearTheme(themeA);
            Assert.IsNull(UIThemeServices.Current);
        }

        private UIColorToken CreateColorToken(Color defaultColor)
        {
            UIColorToken token = ScriptableObject.CreateInstance<UIColorToken>();
            created.Add(token);

            SerializedObject serialized = new SerializedObject(token);
            serialized.FindProperty("defaultColor").colorValue = defaultColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return token;
        }

        private UITheme CreateThemeWithColor(UIColorToken token, Color overrideColor)
        {
            UITheme theme = ScriptableObject.CreateInstance<UITheme>();
            created.Add(theme);

            SerializedObject serialized = new SerializedObject(theme);
            SerializedProperty colors = serialized.FindProperty("colors");
            colors.arraySize = 1;
            SerializedProperty entry = colors.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("token").objectReferenceValue = token;
            entry.FindPropertyRelative("color").colorValue = overrideColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return theme;
        }
    }
}
