using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class OptionsScreenBuilder
{
    private const string ScreenName = "OptionsScreen";
    private const string ContainerName = "VolumeRows";
    private const string GameplayUIPath = "Assets/Prefabs/UI/GameplayUI.prefab";
    private const string OptionsScreenPath = "Assets/Prefabs/UI/Screens/OptionsScreen.prefab";
    private const string PauseScreenPath = "Assets/Prefabs/UI/Screens/PauseScreen.prefab";
    private const string PauseScreenName = "PauseScreen";
    private const string OptionsButtonName = "OptionsButton";
    private const string PauseOptionsNormalPath = "Assets/Art/Interfaces/Pause/Pause_Options_Normal.png";
    private const string PauseOptionsHighlightedPath = "Assets/Art/Interfaces/Pause/Pause_Options_Highlighted.png";
    private static readonly Vector2 OptionsSpriteSize = new Vector2(513f, 91f);
    private const float PauseArtScale = 0.664f;

    private static readonly Color PanelColor = new Color(0.16f, 0.16f, 0.2f, 1f);
    private static readonly Color AccentColor = new Color(0.6f, 0.6f, 0.75f, 1f);
    private static readonly Color TitleRed = new Color(0.65f, 0.12f, 0.11f, 1f);
    private static readonly Color ToggleBoxColor = new Color(0.92f, 0.92f, 0.96f, 1f);

    private const float RowWidth = 1000f;
    private const float RowHeight = 70f;
    private const float RowSpacing = 20f;
    private const float LabelWidth = 240f;
    private const float ToggleSize = 32f;
    private const float SliderWidth = 500f;
    private const float ValueWidth = 120f;

    private const string LanguageRowName = "LanguageRow";
    private const string MasterRowName = "MasterRow";
    private const string TitleName = "Title";
    private const string LanguageLabel = "LANGUAGE";
    private const string LanguagePlaceholder = "-";
    private const string UITable = "UI";
    private const string LanguageNameKey = "ui.options.language_name";
    private const float TitleLift = 60f;
    private const float LanguageBoxWidth = 300f;
    private const float ArrowSize = 50f;

    [MenuItem("Shift Happens/UI/Build Options Language Row")]
    private static void BuildLanguage()
    {
        if (!AssetExists(OptionsScreenPath)) return;

        GameObject screen = PrefabUtility.LoadPrefabContents(OptionsScreenPath);
        try
        {
            RectTransform container = screen.transform.Find(ContainerName) as RectTransform;
            Toggle master = FindMasterToggle(container);
            if (master == null)
            {
                Debug.LogWarning("OptionsScreenBuilder: build the volume rows first.");
                return;
            }

            Transform oldRow = container.Find(LanguageRowName);
            bool firstBuild = oldRow == null;
            if (!firstBuild) Object.DestroyImmediate(oldRow.gameObject);

            Button language = BuildLanguageRow(container);
            if (firstBuild) MakeRoomForLanguageRow(screen.transform, container);
            LinkLanguageNavigation(screen.transform, language, master);

            UIScreen uiScreen = screen.GetComponent<UIScreen>();
            if (uiScreen != null)
            {
                SerializedObject so = new SerializedObject(uiScreen);
                so.FindProperty("firstSelected").objectReferenceValue = language;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(screen, OptionsScreenPath);
            Debug.Log("OptionsScreenBuilder: built the language row in " + OptionsScreenPath + ". Run Shift Happens/Localization/Link UI Labels next.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(screen);
        }
    }

    [MenuItem("Shift Happens/UI/Build Options Volume Rows")]
    private static void Build()
    {
        if (!AssetExists(OptionsScreenPath)) return;

        GameObject screen = PrefabUtility.LoadPrefabContents(OptionsScreenPath);
        try
        {
            Transform existing = screen.transform.Find(ContainerName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            BuildVolumeRows(screen.transform);
            PrefabUtility.SaveAsPrefabAsset(screen, OptionsScreenPath);
            Debug.Log("OptionsScreenBuilder: built 4 volume rows in " + OptionsScreenPath + ". Main menu and pause menu both use it.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(screen);
        }
    }

    [MenuItem("Shift Happens/UI/Build Pause Options Button")]
    private static void BuildPause()
    {
        if (!AssetExists(PauseScreenPath) || !AssetExists(OptionsScreenPath)) return;

        BuildPauseButton();
        LinkPauseButton();
        Debug.Log("OptionsScreenBuilder: rebuilt the Options button in " + PauseScreenPath + " and linked it to " + ScreenName + " in " + GameplayUIPath + ".");
    }

    private static void BuildPauseButton()
    {
        GameObject pause = PrefabUtility.LoadPrefabContents(PauseScreenPath);
        try
        {
            Transform oldButton = pause.transform.Find(OptionsButtonName);
            bool buttonExisted = oldButton != null;
            if (buttonExisted) Object.DestroyImmediate(oldButton.gameObject);

            CreatePauseOptionsButton(pause.transform, null, !buttonExisted);
            PrefabUtility.SaveAsPrefabAsset(pause, PauseScreenPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(pause);
        }
    }

    private static void LinkPauseButton()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GameplayUIPath);
        try
        {
            Transform pause = root.transform.Find(PauseScreenName);
            Transform button = pause != null ? pause.Find(OptionsButtonName) : null;
            OpenScreenButton open = button != null ? button.GetComponent<OpenScreenButton>() : null;
            UIScreen options = FindOrAddOptionsScreen(root.transform, pause);
            if (open == null || options == null) return;

            SerializedObject so = new SerializedObject(open);
            so.FindProperty("target").objectReferenceValue = options;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, GameplayUIPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static UIScreen FindOrAddOptionsScreen(Transform root, Transform pause)
    {
        Transform existing = root.Find(ScreenName);
        if (existing != null) return existing.GetComponent<UIScreen>();

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(OptionsScreenPath);
        GameObject created = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
        if (pause != null) created.transform.SetSiblingIndex(pause.GetSiblingIndex() + 1);
        return created.GetComponent<UIScreen>();
    }

    private static bool AssetExists(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return true;
        EditorUtility.DisplayDialog("Options Screen Builder", "No prefab at " + path + ".", "OK");
        return false;
    }

    private static RectTransform BuildVolumeRows(Transform screen)
    {
        DefaultControls.Resources resources = LoadResources();

        RectTransform container = CreateContainer(screen);

        Slider master = BuildRow(container, "MASTER", VolumeSetting.Channel.Master, resources, out Toggle masterToggle);
        Slider music = BuildRow(container, "MUSIC", VolumeSetting.Channel.Music, resources, out Toggle musicToggle);
        Slider sfx = BuildRow(container, "SFX", VolumeSetting.Channel.Sfx, resources, out Toggle sfxToggle);
        Slider ui = BuildRow(container, "UI", VolumeSetting.Channel.UI, resources, out Toggle uiToggle);

        Button back = FindBackButton(screen);

        Selectable[] chain = { masterToggle, master, musicToggle, music, sfxToggle, sfx, uiToggle, ui, back };
        if (back != null && !EditorSceneManager.IsPreviewSceneObject(back)) Undo.RecordObject(back, "Link Back Button");
        LinkChain(chain);

        UIScreen uiScreen = screen.GetComponent<UIScreen>();
        if (uiScreen != null)
        {
            SerializedObject so = new SerializedObject(uiScreen);
            so.FindProperty("firstSelected").objectReferenceValue = master;
            so.ApplyModifiedProperties();
        }

        return container;
    }

    private static void CreatePauseOptionsButton(Transform pauseRoot, UIScreen optionsScreen, bool shiftButtonsBelow)
    {
        Transform resume = pauseRoot.Find("ResumeButton");
        Transform restart = pauseRoot.Find("RestartButton");
        Transform mainMenu = pauseRoot.Find("MainMenuButton");
        if (restart == null) return;

        GameObject go = Object.Instantiate(restart.gameObject, pauseRoot, false);
        go.name = OptionsButtonName;
        go.transform.SetSiblingIndex(resume != null ? resume.GetSiblingIndex() + 1 : restart.GetSiblingIndex());

        ReloadSceneButton reload = go.GetComponent<ReloadSceneButton>();
        if (reload != null) Object.DestroyImmediate(reload);

        OpenScreenButton open = go.AddComponent<OpenScreenButton>();
        if (optionsScreen != null)
        {
            SerializedObject so = new SerializedObject(open);
            so.FindProperty("target").objectReferenceValue = optionsScreen;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Sprite normal = AssetDatabase.LoadAssetAtPath<Sprite>(PauseOptionsNormalPath);
        Sprite highlighted = AssetDatabase.LoadAssetAtPath<Sprite>(PauseOptionsHighlightedPath);

        Button button = go.GetComponent<Button>();
        Image image = (Image)button.targetGraphic;
        if (normal != null) image.sprite = normal;
        if (highlighted != null)
        {
            SpriteState state = button.spriteState;
            state.highlightedSprite = highlighted;
            state.pressedSprite = highlighted;
            state.selectedSprite = highlighted;
            button.spriteState = state;
        }

        TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = "Options";

        RectTransform rect = (RectTransform)go.transform;
        RectTransform restartRect = (RectTransform)restart;
        rect.sizeDelta = new Vector2(OptionsSpriteSize.x * PauseArtScale, OptionsSpriteSize.y * PauseArtScale);
        float left = restartRect.anchoredPosition.x - restartRect.sizeDelta.x * 0.5f;
        rect.anchoredPosition = new Vector2(left + rect.sizeDelta.x * 0.5f, restartRect.anchoredPosition.y);

        if (!shiftButtonsBelow) return;

        float step = resume != null ? ((RectTransform)resume).anchoredPosition.y - restartRect.anchoredPosition.y : 117.6f;
        restartRect.anchoredPosition -= new Vector2(0f, step);
        if (mainMenu != null) ((RectTransform)mainMenu).anchoredPosition -= new Vector2(0f, step);
    }

    private static Toggle FindMasterToggle(Transform container)
    {
        Transform masterRow = container != null ? container.Find(MasterRowName) : null;
        return masterRow != null ? masterRow.GetComponentInChildren<Toggle>(true) : null;
    }

    private static Button BuildLanguageRow(RectTransform container)
    {
        GameObject row = new GameObject(LanguageRowName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.layer = container.gameObject.layer;
        row.transform.SetParent(container, false);
        row.transform.SetSiblingIndex(0);
        row.GetComponent<LayoutElement>().preferredHeight = RowHeight;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 25f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreateText(row.transform, "Label", LanguageLabel, TextRole.Body, 40f, HorizontalAlignmentOptions.Right, LabelWidth);

        Button previous = CreateArrowButton(row.transform, "PreviousButton", "<");

        GameObject go = DefaultControls.CreateButton(LoadResources());
        go.name = "LanguageButton";
        SetLayerRecursive(go, row.layer);
        go.transform.SetParent(row.transform, false);

        foreach (Text legacyText in go.GetComponentsInChildren<Text>(true))
            Object.DestroyImmediate(legacyText.gameObject);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = LanguageBoxWidth;
        element.preferredHeight = RowHeight - 10f;

        Button button = go.GetComponent<Button>();
        button.colors = MenuColors();
        ((Image)button.targetGraphic).color = PanelColor;

        TMP_Text value = CreateText(go.transform, "Value", LanguagePlaceholder, TextRole.Body, 36f, HorizontalAlignmentOptions.Center, 0f);
        Object.DestroyImmediate(value.GetComponent<LayoutElement>());
        Stretch(value.rectTransform, Vector2.zero);

        AddFeedback(go, true);

        Button next = CreateArrowButton(row.transform, "NextButton", ">");

        LanguageSetting setting = go.AddComponent<LanguageSetting>();
        SerializedObject so = new SerializedObject(setting);
        so.FindProperty("valueLabel").objectReferenceValue = value;
        so.FindProperty("previousButton").objectReferenceValue = previous;
        so.FindProperty("nextButton").objectReferenceValue = next;
        SetLocalizedString(so.FindProperty("languageName"), LanguageNameKey);
        so.ApplyModifiedPropertiesWithoutUndo();

        return button;
    }

    private static Button CreateArrowButton(Transform parent, string name, string arrow)
    {
        GameObject go = DefaultControls.CreateButton(LoadResources());
        go.name = name;
        SetLayerRecursive(go, parent.gameObject.layer);
        go.transform.SetParent(parent, false);

        foreach (Text legacyText in go.GetComponentsInChildren<Text>(true))
            Object.DestroyImmediate(legacyText.gameObject);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = ArrowSize;
        element.preferredHeight = ArrowSize;

        Button button = go.GetComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.colors = MenuColors();
        ((Image)button.targetGraphic).color = Color.clear;

        TMP_Text label = CreateText(go.transform, "Arrow", arrow, TextRole.Body, 44f, HorizontalAlignmentOptions.Center, 0f);
        Object.DestroyImmediate(label.GetComponent<LayoutElement>());
        Stretch(label.rectTransform, Vector2.zero);
        button.targetGraphic = label;

        go.AddComponent<UISoundButton>();
        return button;
    }

    private static void SetLocalizedString(SerializedProperty property, string key)
    {
        property.FindPropertyRelative("m_TableReference.m_TableCollectionName").stringValue = UITable;
        property.FindPropertyRelative("m_TableEntryReference.m_KeyId").longValue = 0;
        property.FindPropertyRelative("m_TableEntryReference.m_Key").stringValue = key;
    }

    private static void MakeRoomForLanguageRow(Transform screen, RectTransform container)
    {
        float extra = RowHeight + RowSpacing;
        container.sizeDelta += new Vector2(0f, extra);
        container.anchoredPosition += new Vector2(0f, extra * 0.5f);

        RectTransform title = screen.Find(TitleName) as RectTransform;
        if (title != null) title.anchoredPosition += new Vector2(0f, TitleLift);
    }

    private static void LinkLanguageNavigation(Transform screen, Button language, Toggle master)
    {
        Selectable above = FindAbove(screen, master, language);

        language.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = above, selectOnDown = master };

        Navigation masterNavigation = master.navigation;
        masterNavigation.selectOnUp = language;
        master.navigation = masterNavigation;

        if (above == null) return;

        Navigation aboveNavigation = above.navigation;
        aboveNavigation.selectOnDown = language;
        above.navigation = aboveNavigation;
    }

    private static Selectable FindAbove(Transform screen, Toggle master, Button language)
    {
        Selectable dangling = null;
        foreach (Selectable selectable in screen.GetComponentsInChildren<Selectable>(true))
        {
            if (selectable == language || selectable.navigation.mode != Navigation.Mode.Explicit) continue;
            if (selectable.navigation.selectOnDown == master) return selectable;
            if (selectable.navigation.selectOnDown == null && selectable.navigation.selectOnUp != null) dangling = selectable;
        }
        return dangling;
    }

    private static Button FindBackButton(Transform screen)
    {
        foreach (BackButton backButton in screen.GetComponentsInChildren<BackButton>(true))
            if (backButton.transform.parent == screen) return backButton.GetComponent<Button>();
        return null;
    }

    private static DefaultControls.Resources LoadResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd")
        };
    }

    private static RectTransform CreateContainer(Transform screen)
    {
        GameObject go = new GameObject(ContainerName, typeof(RectTransform), typeof(VerticalLayoutGroup));
        go.layer = screen.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(screen, false);
        int backIndex = FindBackButton(screen) != null ? FindBackButton(screen).transform.GetSiblingIndex() : screen.childCount - 1;
        rect.SetSiblingIndex(backIndex);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -10f);
        rect.sizeDelta = new Vector2(RowWidth, RowHeight * 4f + RowSpacing * 3f);

        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.spacing = RowSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        if (!EditorSceneManager.IsPreviewSceneObject(go)) Undo.RegisterCreatedObjectUndo(go, "Create Volume Rows");
        return rect;
    }

    private static Slider BuildRow(RectTransform container, string label, VolumeSetting.Channel channel, DefaultControls.Resources resources, out Toggle toggle)
    {
        GameObject row = new GameObject(Capitalize(label) + "Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.layer = container.gameObject.layer;
        row.transform.SetParent(container, false);
        row.GetComponent<LayoutElement>().preferredHeight = RowHeight;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 25f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreateText(row.transform, "Label", label, TextRole.Body, 40f, HorizontalAlignmentOptions.Right, LabelWidth);

        toggle = CreateToggle(row.transform, resources);

        Slider slider = CreateSlider(row.transform, resources);
        TMP_Text value = CreateText(row.transform, "Value", "100%", TextRole.Body, 36f, HorizontalAlignmentOptions.Right, ValueWidth);

        VolumeSetting setting = row.AddComponent<VolumeSetting>();
        SerializedObject so = new SerializedObject(setting);
        so.FindProperty("channel").enumValueIndex = (int)channel;
        so.FindProperty("slider").objectReferenceValue = slider;
        so.FindProperty("toggle").objectReferenceValue = toggle;
        so.FindProperty("valueLabel").objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();

        return slider;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, TextRole role, float size, HorizontalAlignmentOptions alignment, float width)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement), typeof(TextStyle));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.GetComponent<TextStyle>().SetRole(role);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = Color.white;
        tmp.horizontalAlignment = alignment;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        LayoutElement element = go.GetComponent<LayoutElement>();
        element.preferredWidth = width;
        element.preferredHeight = RowHeight;
        return tmp;
    }

    private static Toggle CreateToggle(Transform parent, DefaultControls.Resources resources)
    {
        GameObject go = DefaultControls.CreateToggle(resources);
        go.name = "Toggle";
        SetLayerRecursive(go, parent.gameObject.layer);
        go.transform.SetParent(parent, false);

        Transform legacyLabel = go.transform.Find("Label");
        if (legacyLabel != null) Object.DestroyImmediate(legacyLabel.gameObject);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = ToggleSize;
        element.preferredHeight = ToggleSize;

        RectTransform background = (RectTransform)go.transform.Find("Background");
        Stretch(background, Vector2.zero);
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = ToggleBoxColor;
        Outline border = background.gameObject.AddComponent<Outline>();
        border.effectColor = AccentColor;
        border.effectDistance = new Vector2(2f, -2f);

        RectTransform checkmark = (RectTransform)background.Find("Checkmark");
        Stretch(checkmark, new Vector2(-6f, -6f));
        checkmark.GetComponent<Image>().color = PanelColor;

        Toggle toggle = go.GetComponent<Toggle>();
        toggle.isOn = true;
        toggle.colors = MenuColors();

        AddFeedback(go, true);
        return toggle;
    }

    private static Slider CreateSlider(Transform parent, DefaultControls.Resources resources)
    {
        GameObject go = DefaultControls.CreateSlider(resources);
        go.name = "Slider";
        SetLayerRecursive(go, parent.gameObject.layer);
        go.transform.SetParent(parent, false);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = SliderWidth;
        element.preferredHeight = 24f;

        go.transform.Find("Background").GetComponent<Image>().color = PanelColor;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = TitleRed;

        RectTransform handle = (RectTransform)go.transform.Find("Handle Slide Area/Handle");
        handle.sizeDelta = new Vector2(30f, 20f);

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 1f;
        slider.colors = MenuColors();

        SerializedObject so = AddFeedback(go, true);
        so.FindProperty("scaleTarget").objectReferenceValue = handle;
        so.FindProperty("popScale").floatValue = 1.6f;
        so.FindProperty("selectedScale").floatValue = 1.35f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return slider;
    }

    private static SerializedObject AddFeedback(GameObject go, bool outline)
    {
        go.AddComponent<UISoundButton>();
        go.AddComponent<SelectOnHover>();
        ButtonFeedback feedback = go.AddComponent<ButtonFeedback>();
        SerializedObject so = new SerializedObject(feedback);
        so.FindProperty("showOutline").boolValue = outline;
        so.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    private static ColorBlock MenuColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = AccentColor;
        colors.pressedColor = new Color(0.45f, 0.45f, 0.55f, 1f);
        colors.selectedColor = AccentColor;
        colors.fadeDuration = 0.1f;
        return colors;
    }

    private static void LinkChain(Selectable[] chain)
    {
        System.Collections.Generic.List<Selectable> items = new System.Collections.Generic.List<Selectable>();
        foreach (Selectable item in chain)
            if (item != null) items.Add(item);

        for (int i = 0; i < items.Count; i++)
        {
            items[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = items[(i - 1 + items.Count) % items.Count],
                selectOnDown = items[(i + 1) % items.Count]
            };
        }
    }

    private static void Stretch(RectTransform rect, Vector2 sizeDelta)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = sizeDelta;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    private static string Capitalize(string label)
    {
        if (label.Length <= 2) return label;
        return label.Substring(0, 1) + label.Substring(1).ToLowerInvariant();
    }
}
