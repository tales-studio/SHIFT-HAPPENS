using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ShiftHappens.UI;

public static partial class OptionsScreenBuilder
{
    private const string ControlsScreenPath = "Assets/Prefabs/UI/Screens/ControlsScreen.prefab";
    private const string ControlsScreenName = "ControlsScreen";
    private const string ControlsButtonName = "ControlsButton";
    private const string ControlsRowsName = "ControlsRows";
    private const string ResetButtonName = "ResetControlsButton";
    private const string ActionsAssetPath = "Assets/Settings/Input/InputSystem_Actions.inputactions";
    private const string MainMenuScenePath = "Assets/Scenes/Main/MainMenu.unity";
    private const string KeyboardGroup = "Keyboard&Mouse";
    private const string ControlsTitle = "CONTROLS";
    private const string ControlsButtonLabel = "Controls";
    private const string ResetLabel = "Reset controls";
    private const string PressKeyKey = "ui.controls.press_key";
    private const float ControlsRowHeight = 56f;
    private const float ControlsRowSpacing = 8f;
    private const float ButtonGap = 30f;

    private static readonly (string label, string action, string part)[] ControlRows =
    {
        ("MOVE UP", "Player/Move", "up"),
        ("MOVE DOWN", "Player/Move", "down"),
        ("MOVE LEFT", "Player/Move", "left"),
        ("MOVE RIGHT", "Player/Move", "right"),
        ("INTERACT", "Player/Interact", null),
        ("SNEAK", "Player/Sneak", null),
        ("RELOAD", "Player/Reload", null),
        ("PHONE", "HUD/Phone", null),
        ("NEXT LINE", "Story/Advance", null),
        ("SKIP", "Story/Skip", null)
    };

    [MenuItem("Shift Happens/UI/Build Controls Screen")]
    private static void BuildControls()
    {
        if (!AssetExists(OptionsScreenPath)) return;
        if (!EnsureControlsScreenAsset()) return;

        BuildControlsScreen();
        BuildOptionsControlsButton();
        LinkControlsInPrefab(GameplayUIPath);
        LinkControlsInScene(MainMenuScenePath);

        Debug.Log("OptionsScreenBuilder: built " + ControlsScreenPath + ", added the Controls button to " + OptionsScreenPath + " and linked it in " + GameplayUIPath + " and " + MainMenuScenePath + ". Run Shift Happens/Localization/Link UI Labels next.");
    }

    private static bool EnsureControlsScreenAsset()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ControlsScreenPath) != null) return true;

        if (!AssetDatabase.CopyAsset(OptionsScreenPath, ControlsScreenPath))
        {
            Debug.LogError("OptionsScreenBuilder: could not copy " + OptionsScreenPath + " to " + ControlsScreenPath + ".");
            return false;
        }

        StripCopiedScreen();
        return true;
    }

    private static void StripCopiedScreen()
    {
        GameObject screen = PrefabUtility.LoadPrefabContents(ControlsScreenPath);
        try
        {
            screen.name = ControlsScreenName;

            Transform rows = screen.transform.Find(ContainerName);
            if (rows != null) Object.DestroyImmediate(rows.gameObject);

            Transform replay = screen.transform.Find(ReplayButtonName);
            if (replay != null) TurnIntoResetButton(replay);

            RemoveLocalization(screen.transform);
            SetLabel(screen.transform.Find(TitleName), ControlsTitle);

            PrefabUtility.SaveAsPrefabAsset(screen, ControlsScreenPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(screen);
        }
    }

    private static void TurnIntoResetButton(Transform button)
    {
        button.name = ResetButtonName;

        ReplayTutorialButton replay = button.GetComponent<ReplayTutorialButton>();
        if (replay != null) Object.DestroyImmediate(replay);

        button.gameObject.AddComponent<ResetBindingsButton>();
        SetLabel(button, ResetLabel);
    }

    private static void BuildControlsScreen()
    {
        GameObject screen = PrefabUtility.LoadPrefabContents(ControlsScreenPath);
        try
        {
            Transform oldRows = screen.transform.Find(ControlsRowsName);
            if (oldRows != null) Object.DestroyImmediate(oldRows.gameObject);

            RectTransform container = CreateControlsContainer(screen.transform);
            InputActionReference[] references = LoadActionReferences();

            List<Selectable> chain = new List<Selectable>();
            foreach ((string label, string action, string part) row in ControlRows)
            {
                Button button = BuildRebindRow(container, row.label, FindReference(references, row.action), row.part);
                if (button != null) chain.Add(button);
            }

            Transform reset = screen.transform.Find(ResetButtonName);
            if (reset != null) chain.Add(reset.GetComponent<Button>());
            chain.Add(FindBackButton(screen.transform));
            LinkChain(chain.ToArray());

            UIScreen uiScreen = screen.GetComponent<UIScreen>();
            if (uiScreen != null && chain.Count > 0)
            {
                SerializedObject so = new SerializedObject(uiScreen);
                so.FindProperty("firstSelected").objectReferenceValue = chain[0];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            FitControls(screen.transform, container);
            PrefabUtility.SaveAsPrefabAsset(screen, ControlsScreenPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(screen);
        }
    }

    private static RectTransform CreateControlsContainer(Transform screen)
    {
        GameObject go = new GameObject(ControlsRowsName, typeof(RectTransform), typeof(VerticalLayoutGroup));
        go.layer = screen.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(screen, false);
        Button back = FindBackButton(screen);
        rect.SetSiblingIndex(back != null ? back.transform.GetSiblingIndex() : screen.childCount - 1);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(RowWidth, ControlsRowHeight);

        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.spacing = ControlsRowSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private static Button BuildRebindRow(RectTransform container, string label, InputActionReference reference, string part)
    {
        string bindingId = reference != null ? FindBindingId(reference.action, part) : null;
        if (bindingId == null)
        {
            Debug.LogWarning("OptionsScreenBuilder: no keyboard binding found for the " + label + " row.");
            return null;
        }

        GameObject row = new GameObject(Capitalize(label).Replace(" ", string.Empty) + "Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.layer = container.gameObject.layer;
        row.transform.SetParent(container, false);
        row.GetComponent<LayoutElement>().preferredHeight = ControlsRowHeight;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 25f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        TMP_Text rowLabel = CreateText(row.transform, "Label", label, TextRole.Body, RowLabelSize, HorizontalAlignmentOptions.Right, LabelWidth);
        rowLabel.GetComponent<LayoutElement>().preferredHeight = ControlsRowHeight;

        GameObject go = DefaultControls.CreateButton(LoadResources());
        go.name = "KeyButton";
        SetLayerRecursive(go, row.layer);
        go.transform.SetParent(row.transform, false);

        foreach (Text legacyText in go.GetComponentsInChildren<Text>(true))
            Object.DestroyImmediate(legacyText.gameObject);

        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredWidth = CycleBoxWidth;
        element.preferredHeight = ControlsRowHeight - 10f;

        Button button = go.GetComponent<Button>();
        button.colors = MenuColors();
        ((Image)button.targetGraphic).color = PanelColor;

        TMP_Text value = CreateText(go.transform, "Value", CurrentKey(reference.action, bindingId), TextRole.Body, RowLabelSize, HorizontalAlignmentOptions.Center, 0f);
        Object.DestroyImmediate(value.GetComponent<LayoutElement>());
        Stretch(value.rectTransform, Vector2.zero);

        AddFeedback(go, true);

        RebindSetting setting = go.AddComponent<RebindSetting>();
        SerializedObject so = new SerializedObject(setting);
        so.FindProperty("action").objectReferenceValue = reference;
        so.FindProperty("bindingId").stringValue = bindingId;
        so.FindProperty("valueLabel").objectReferenceValue = value;
        SetLocalizedString(so.FindProperty("waitingText"), PressKeyKey);
        so.ApplyModifiedPropertiesWithoutUndo();

        return button;
    }

    private static InputActionReference[] LoadActionReferences()
    {
        List<InputActionReference> references = new List<InputActionReference>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionsAssetPath))
        {
            if (asset is InputActionReference reference) references.Add(reference);
        }
        return references.ToArray();
    }

    private static InputActionReference FindReference(InputActionReference[] references, string actionPath)
    {
        foreach (InputActionReference reference in references)
        {
            InputAction action = reference.action;
            if (action != null && action.actionMap != null && action.actionMap.name + "/" + action.name == actionPath) return reference;
        }
        return null;
    }

    private static string FindBindingId(InputAction action, string part)
    {
        if (action == null) return null;

        InputBinding mask = InputBinding.MaskByGroup(KeyboardGroup);
        foreach (InputBinding binding in action.bindings)
        {
            if (IsRebindTarget(binding, part, mask)) return binding.id.ToString();
        }
        return null;
    }

    private static bool IsRebindTarget(InputBinding binding, string part, InputBinding mask)
    {
        if (!mask.Matches(binding)) return false;
        if (part == null) return !binding.isComposite && !binding.isPartOfComposite;

        return binding.isPartOfComposite && binding.name == part;
    }

    private static string CurrentKey(InputAction action, string bindingId)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            if (action.bindings[i].id.ToString() == bindingId) return action.GetBindingDisplayString(i);
        }
        return CyclePlaceholder;
    }

    private static void FitControls(Transform screen, RectTransform container)
    {
        float height = 0f;
        int count = 0;
        foreach (Transform child in container)
        {
            LayoutElement element = child.GetComponent<LayoutElement>();
            if (element != null)
            {
                height += element.preferredHeight;
                count++;
            }
        }
        if (count > 1) height += ControlsRowSpacing * (count - 1);

        container.sizeDelta = new Vector2(container.sizeDelta.x, height);

        RectTransform title = screen.Find(TitleName) as RectTransform;
        RectTransform reset = screen.Find(ResetButtonName) as RectTransform;
        if (title == null || reset == null) return;

        float resetTop = reset.anchoredPosition.y + reset.sizeDelta.y * (1f - reset.pivot.y);
        float titleBottom = title.anchoredPosition.y - title.sizeDelta.y * title.pivot.y;
        float missing = height + FitMargin * 2f - (titleBottom - resetTop);
        if (missing > 0f)
        {
            title.anchoredPosition += new Vector2(0f, missing);
            titleBottom += missing;
        }

        float center = (titleBottom + resetTop) * 0.5f;
        container.anchoredPosition = new Vector2(-VisualCenterOffset(container), center + height * (container.pivot.y - 0.5f));
    }

    private static void BuildOptionsControlsButton()
    {
        GameObject options = PrefabUtility.LoadPrefabContents(OptionsScreenPath);
        try
        {
            Transform replay = options.transform.Find(ReplayButtonName);
            if (replay == null)
            {
                Debug.LogWarning("OptionsScreenBuilder: no " + ReplayButtonName + " in " + OptionsScreenPath + " to copy the Controls button from.");
                return;
            }

            RectTransform replayRect = (RectTransform)replay;
            Transform old = options.transform.Find(ControlsButtonName);
            bool existed = old != null;
            Vector2 oldPosition = existed ? ((RectTransform)old).anchoredPosition : Vector2.zero;
            if (existed) Object.DestroyImmediate(old.gameObject);

            GameObject go = Object.Instantiate(replay.gameObject, options.transform, false);
            go.name = ControlsButtonName;
            go.transform.SetSiblingIndex(replay.GetSiblingIndex());

            ReplayTutorialButton replayButton = go.GetComponent<ReplayTutorialButton>();
            if (replayButton != null) Object.DestroyImmediate(replayButton);
            RemoveLocalization(go.transform);
            SetLabel(go.transform, ControlsButtonLabel);
            go.AddComponent<OpenScreenButton>();

            RectTransform rect = (RectTransform)go.transform;
            if (existed)
            {
                rect.anchoredPosition = oldPosition;
            }
            else
            {
                float shift = replayRect.sizeDelta.x * 0.5f + ButtonGap * 0.5f;
                rect.anchoredPosition = replayRect.anchoredPosition - new Vector2(shift, 0f);
                replayRect.anchoredPosition += new Vector2(shift, 0f);
            }

            LinkSideBySide(go.GetComponent<Button>(), replay.GetComponent<Button>());
            PrefabUtility.SaveAsPrefabAsset(options, OptionsScreenPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(options);
        }
    }

    private static void LinkSideBySide(Button controls, Button replay)
    {
        if (controls == null || replay == null) return;

        Navigation replayNavigation = replay.navigation;
        if (replayNavigation.mode != Navigation.Mode.Explicit) return;

        Navigation controlsNavigation = replayNavigation;
        controlsNavigation.selectOnLeft = replay;
        controlsNavigation.selectOnRight = replay;
        controls.navigation = controlsNavigation;

        replayNavigation.selectOnLeft = controls;
        replayNavigation.selectOnRight = controls;
        replay.navigation = replayNavigation;
    }

    private static void LinkControlsInPrefab(string path)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (LinkControls(root.transform)) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void LinkControlsInScene(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        bool linked = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            linked = LinkControls(root.transform);
            if (linked) break;
        }

        if (linked)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }

    private static bool LinkControls(Transform searchRoot)
    {
        UIScreen options = FindScreen(searchRoot, ScreenName);
        if (options == null) return false;

        Transform button = options.transform.Find(ControlsButtonName);
        OpenScreenButton open = button != null ? button.GetComponent<OpenScreenButton>() : null;
        if (open == null) return false;

        UIScreen controls = FindOrAddControlsScreen(options);
        if (controls == null) return false;

        SerializedObject so = new SerializedObject(open);
        so.FindProperty("target").objectReferenceValue = controls;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static UIScreen FindOrAddControlsScreen(UIScreen options)
    {
        Transform parent = options.transform.parent;
        Transform existing = parent != null ? parent.Find(ControlsScreenName) : null;
        if (existing != null) return existing.GetComponent<UIScreen>();

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ControlsScreenPath);
        if (asset == null || parent == null) return null;

        GameObject created = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        created.name = ControlsScreenName;
        created.transform.SetSiblingIndex(options.transform.GetSiblingIndex() + 1);
        CopyRect((RectTransform)options.transform, (RectTransform)created.transform);
        created.SetActive(options.gameObject.activeSelf);
        return created.GetComponent<UIScreen>();
    }

    private static UIScreen FindScreen(Transform root, string screenName)
    {
        foreach (UIScreen screen in root.GetComponentsInChildren<UIScreen>(true))
        {
            if (screen.name == screenName) return screen;
        }
        return null;
    }

    private static void CopyRect(RectTransform from, RectTransform to)
    {
        to.anchorMin = from.anchorMin;
        to.anchorMax = from.anchorMax;
        to.pivot = from.pivot;
        to.anchoredPosition = from.anchoredPosition;
        to.sizeDelta = from.sizeDelta;
        to.localScale = from.localScale;
    }

    private static void RemoveLocalization(Transform root)
    {
        foreach (LocalizeStringEvent localize in root.GetComponentsInChildren<LocalizeStringEvent>(true))
            Object.DestroyImmediate(localize);
    }

    private static void SetLabel(Transform target, string text)
    {
        TMP_Text label = target != null ? target.GetComponentInChildren<TMP_Text>(true) : null;
        if (label != null) label.text = text;
    }
}
