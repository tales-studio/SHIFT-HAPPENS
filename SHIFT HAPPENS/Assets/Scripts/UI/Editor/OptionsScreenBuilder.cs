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
    private const float RowLabelSize = 32f;
    private const float ToggleSize = 32f;
    private const float SliderWidth = 500f;
    private const float ValueWidth = 120f;

    private const string LanguageRowName = "LanguageRow";
    private const string SubtitlesRowName = "SubtitlesRow";
    private const string MasterRowName = "MasterRow";
    private const string TitleName = "Title";
    private const string ReplayButtonName = "ReplayTutorialButton";
    private const string LanguageLabel = "LANGUAGE";
    private const string SubtitlesLabel = "SUBTITLES";
    private const string CyclePlaceholder = "-";
    private const string UITable = "UI";
    private const string LanguageNameKey = "ui.options.language_name";
    private const string SubtitlesSmallKey = "ui.options.subtitles_small";
    private const string SubtitlesMediumKey = "ui.options.subtitles_medium";
    private const string SubtitlesLargeKey = "ui.options.subtitles_large";
    private const float CycleBoxWidth = 300f;
    private const float ArrowSize = 50f;
    private const string DividerName = "Divider";
    private const string GeneralSectionName = "GeneralSection";
    private const string SoundSectionName = "SoundSection";
    private const string GeneralSectionLabel = "LANGUAGE & SUBTITLES";
    private const string SoundSectionLabel = "SOUND";
    private const float SectionTitleSize = 40f;
    private const float SectionTitleHeight = 64f;
    private const float SoundTitleDrop = 12f;
    private const float GeneralTitleLift = 0f;
    private static readonly Color SectionTitleColor = new Color(0.95f, 0.22f, 0.2f, 1f);
    private const float SectionRowSpacing = 12f;
    private const float FitMargin = 20f;

    [MenuItem("Shift Happens/UI/Build Options Language Row")]
    private static void BuildLanguage()
    {
        EditTopRows(LanguageRowName, BuildLanguageRow);
    }

    [MenuItem("Shift Happens/UI/Build Options Subtitles Row")]
    private static void BuildSubtitles()
    {
        EditTopRows(SubtitlesRowName, BuildSubtitlesRow);
    }

    private static void EditTopRows(string rowName, System.Action<RectTransform> buildRow)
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

            Transform oldRow = container.Find(rowName);
            if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);

            buildRow(container);
            EnsureSections(container);
            FitContainer(screen.transform, container);

            Selectable[] topItems = TopRowItems(container);
            LinkTopRows(screen.transform, topItems, master);

            UIScreen uiScreen = screen.GetComponent<UIScreen>();
            if (uiScreen != null)
            {
                SerializedObject so = new SerializedObject(uiScreen);
                so.FindProperty("firstSelected").objectReferenceValue = topItems[0];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(screen, OptionsScreenPath);
            Debug.Log("OptionsScreenBuilder: built " + rowName + " in " + OptionsScreenPath + ". Run Shift Happens/Localization/Link UI Labels next.");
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

    private static void BuildLanguageRow(RectTransform container)
    {
        LanguageSetting setting = BuildCycleRow<LanguageSetting>(container, LanguageRowName, "LanguageButton", LanguageLabel, 0);
        CreateToggleSpacer(setting.transform.parent).SetSiblingIndex(1);

        SerializedObject so = new SerializedObject(setting);
        SetLocalizedString(so.FindProperty("languageName"), LanguageNameKey);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildSubtitlesRow(RectTransform container)
    {
        Transform language = container.Find(LanguageRowName);
        Transform section = container.Find(GeneralSectionName);
        int index = language != null ? language.GetSiblingIndex() + 1 : (section != null ? section.GetSiblingIndex() + 1 : 0);
        SubtitleSetting setting = BuildCycleRow<SubtitleSetting>(container, SubtitlesRowName, "SubtitlesButton", SubtitlesLabel, index);

        Transform row = setting.transform.parent;
        Toggle toggle = CreateToggle(row, LoadResources());
        toggle.transform.SetSiblingIndex(1);

        SerializedObject so = new SerializedObject(setting);
        so.FindProperty("enabledToggle").objectReferenceValue = toggle;
        SetLocalizedString(so.FindProperty("smallText"), SubtitlesSmallKey);
        SetLocalizedString(so.FindProperty("mediumText"), SubtitlesMediumKey);
        SetLocalizedString(so.FindProperty("largeText"), SubtitlesLargeKey);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T BuildCycleRow<T>(RectTransform container, string rowName, string buttonName, string label, int siblingIndex) where T : CycleSetting
    {
        GameObject row = new GameObject(rowName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.layer = container.gameObject.layer;
        row.transform.SetParent(container, false);
        row.transform.SetSiblingIndex(siblingIndex);
        row.GetComponent<LayoutElement>().preferredHeight = RowHeight;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 25f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreateText(row.transform, "Label", label, TextRole.Body, RowLabelSize, HorizontalAlignmentOptions.Right, LabelWidth);

        Button previous = CreateArrowButton(row.transform, "PreviousButton", "<");

        GameObject go = DefaultControls.CreateButton(LoadResources());
        go.name = buttonName;
        SetLayerRecursive(go, row.layer);
        go.transform.SetParent(row.transform, false);

        foreach (Text legacyText in go.GetComponentsInChildren<Text>(true))
            Object.DestroyImmediate(legacyText.gameObject);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = CycleBoxWidth;
        element.preferredHeight = RowHeight - 10f;

        Button button = go.GetComponent<Button>();
        button.colors = MenuColors();
        ((Image)button.targetGraphic).color = PanelColor;

        TMP_Text value = CreateText(go.transform, "Value", CyclePlaceholder, TextRole.Body, 36f, HorizontalAlignmentOptions.Center, 0f);
        Object.DestroyImmediate(value.GetComponent<LayoutElement>());
        Stretch(value.rectTransform, Vector2.zero);

        AddFeedback(go, true);

        Button next = CreateArrowButton(row.transform, "NextButton", ">");

        T setting = go.AddComponent<T>();
        SerializedObject so = new SerializedObject(setting);
        so.FindProperty("valueLabel").objectReferenceValue = value;
        so.FindProperty("previousButton").objectReferenceValue = previous;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.ApplyModifiedPropertiesWithoutUndo();

        return setting;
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

    private static Transform CreateToggleSpacer(Transform row)
    {
        GameObject spacer = new GameObject("ToggleSpacer", typeof(RectTransform), typeof(LayoutElement));
        spacer.layer = row.gameObject.layer;
        spacer.transform.SetParent(row, false);

        LayoutElement element = spacer.GetComponent<LayoutElement>();
        element.preferredWidth = ToggleSize;
        element.preferredHeight = ToggleSize;
        return spacer.transform;
    }

    private static void EnsureSections(RectTransform container)
    {
        Transform oldDivider = container.Find(DividerName);
        if (oldDivider != null) Object.DestroyImmediate(oldDivider.gameObject);

        int topRows = 0;
        if (container.Find(LanguageRowName) != null) topRows++;
        if (container.Find(SubtitlesRowName) != null) topRows++;

        EnsureSectionTitle(container, GeneralSectionName, GeneralSectionLabel, -GeneralTitleLift).SetSiblingIndex(0);
        EnsureSectionTitle(container, SoundSectionName, SoundSectionLabel, SoundTitleDrop).SetSiblingIndex(topRows + 1);

        VerticalLayoutGroup layout = container.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.spacing = SectionRowSpacing;
    }

    private static Transform EnsureSectionTitle(RectTransform container, string name, string label, float drop)
    {
        Transform existing = container.Find(name);
        TMP_Text title = existing != null
            ? existing.GetComponent<TMP_Text>()
            : CreateText(container, name, label, TextRole.Title, SectionTitleSize, HorizontalAlignmentOptions.Center, 0f);

        title.fontSize = SectionTitleSize;
        title.color = SectionTitleColor;
        title.characterSpacing = 8f;
        title.verticalAlignment = VerticalAlignmentOptions.Bottom;
        title.margin = new Vector4(0f, 0f, 0f, -drop);
        title.GetComponent<LayoutElement>().preferredHeight = SectionTitleHeight;
        return title.transform;
    }

    private static void FitContainer(Transform screen, RectTransform container)
    {
        VerticalLayoutGroup layout = container.GetComponent<VerticalLayoutGroup>();
        float spacing = layout != null ? layout.spacing : RowSpacing;

        float height = 0f;
        int count = 0;
        foreach (Transform child in container)
        {
            LayoutElement element = child.GetComponent<LayoutElement>();
            if (!child.gameObject.activeSelf || element == null) continue;
            height += element.preferredHeight;
            count++;
        }
        if (count > 1) height += spacing * (count - 1);

        container.sizeDelta = new Vector2(container.sizeDelta.x, height);

        RectTransform title = screen.Find(TitleName) as RectTransform;
        RectTransform replay = screen.Find(ReplayButtonName) as RectTransform;
        if (title == null || replay == null) return;

        float replayTop = replay.anchoredPosition.y + replay.sizeDelta.y * (1f - replay.pivot.y);
        float titleBottom = title.anchoredPosition.y - title.sizeDelta.y * title.pivot.y;
        float needed = height + FitMargin * 2f;
        float missing = needed - (titleBottom - replayTop);
        if (missing > 0f)
        {
            title.anchoredPosition += new Vector2(0f, missing);
            titleBottom += missing;
        }

        float center = (titleBottom + replayTop) * 0.5f;
        float offset = VisualCenterOffset(container);
        container.anchoredPosition = new Vector2(-offset, center + height * (container.pivot.y - 0.5f));
        KeepSectionTitleCentered(container.Find(GeneralSectionName), offset);
        KeepSectionTitleCentered(container.Find(SoundSectionName), offset);
    }
    private static float VisualCenterOffset(Transform container)
    {
        float longestLabel = 0f;
        float widestValue = 0f;

        foreach (Transform row in container)
        {
            longestLabel = Mathf.Max(longestLabel, PreferredWidth(row.Find("Label")));
            widestValue = Mathf.Max(widestValue, PreferredWidth(row.Find("Value")));
        }

        float emptyLeft = longestLabel > 0f ? LabelWidth - longestLabel : 0f;
        float emptyRight = widestValue > 0f ? ValueWidth - widestValue : 0f;
        return (emptyLeft - emptyRight) * 0.5f;
    }

    private static void KeepSectionTitleCentered(Transform section, float offset)
    {
        TMP_Text title = section != null ? section.GetComponent<TMP_Text>() : null;
        if (title == null) return;

        Vector4 margin = title.margin;
        title.margin = new Vector4(Mathf.Max(0f, offset * 2f), margin.y, Mathf.Max(0f, -offset * 2f), margin.w);
    }

    private static float PreferredWidth(Transform target)
    {
        TMP_Text text = target != null ? target.GetComponent<TMP_Text>() : null;
        return text != null ? text.GetPreferredValues(text.text).x : 0f;
    }
    private static Selectable[] TopRowItems(Transform container)
    {
        System.Collections.Generic.List<Selectable> items = new System.Collections.Generic.List<Selectable>();
        foreach (string rowName in new[] { LanguageRowName, SubtitlesRowName })
        {
            Transform row = container.Find(rowName);
            if (row == null) continue;

            Toggle toggle = row.GetComponentInChildren<Toggle>(true);
            if (toggle != null) items.Add(toggle);

            CycleSetting setting = row.GetComponentInChildren<CycleSetting>(true);
            if (setting != null) items.Add(setting.GetComponent<Button>());
        }
        return items.ToArray();
    }

    private static void LinkTopRows(Transform screen, Selectable[] topItems, Toggle master)
    {
        Selectable above = FindAbove(screen, master, topItems);

        for (int i = 0; i < topItems.Length; i++)
        {
            Selectable up = i == 0 ? above : topItems[i - 1];
            Selectable down = i == topItems.Length - 1 ? master : topItems[i + 1];
            topItems[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
        }

        Navigation masterNavigation = master.navigation;
        masterNavigation.selectOnUp = topItems[topItems.Length - 1];
        master.navigation = masterNavigation;

        if (above == null) return;

        Navigation aboveNavigation = above.navigation;
        aboveNavigation.selectOnDown = topItems[0];
        above.navigation = aboveNavigation;
    }

    private static Selectable FindAbove(Transform screen, Toggle master, Selectable[] topItems)
    {
        Selectable dangling = null;
        foreach (Selectable selectable in screen.GetComponentsInChildren<Selectable>(true))
        {
            if (System.Array.IndexOf(topItems, selectable) >= 0 || selectable.navigation.mode != Navigation.Mode.Explicit) continue;

            Selectable down = selectable.navigation.selectOnDown;
            if (down == master || (down != null && System.Array.IndexOf(topItems, down) >= 0)) return selectable;
            if (down == null && selectable.navigation.selectOnUp != null) dangling = selectable;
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

        CreateText(row.transform, "Label", label, TextRole.Body, RowLabelSize, HorizontalAlignmentOptions.Right, LabelWidth);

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
