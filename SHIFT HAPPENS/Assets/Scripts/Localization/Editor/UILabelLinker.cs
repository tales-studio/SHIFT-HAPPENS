using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

public static class UILabelLinker
{
    private const string MenuPath = "Shift Happens/Localization/Link UI Labels";
    private const string TableName = "UI";
    private const string SourceLocale = "en";
    private const string PrefabFolder = "Assets/Prefabs/UI";

    private sealed class Run
    {
        public StringTableCollection collection;
        public readonly Dictionary<string, long> keys = new Dictionary<string, long>();
        public readonly Dictionary<string, List<string>> ambiguous = new Dictionary<string, List<string>>();
        public readonly List<string> skipped = new List<string>();
    }

    [MenuItem(MenuPath)]
    private static void Link()
    {
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
        StringTable english = collection != null ? collection.GetTable(SourceLocale) as StringTable : null;
        if (english == null)
        {
            Debug.LogError("UILabelLinker: there is no " + SourceLocale + " table in the " + TableName + " collection.");
            return;
        }

        Run run = new Run { collection = collection };
        CollectKeys(run, english);

        int linkedInPrefabs = 0;
        int linkedInScenes = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            linkedInPrefabs += LinkPrefab(AssetDatabase.GUIDToAssetPath(guid), run);

        for (int i = 0; i < SceneManager.sceneCount; i++)
            linkedInScenes += LinkScene(SceneManager.GetSceneAt(i), run);

        Report(run, linkedInPrefabs, linkedInScenes);
    }

    private static void CollectKeys(Run run, StringTable table)
    {
        Dictionary<string, List<long>> idsByText = new Dictionary<string, List<long>>();
        foreach (StringTableEntry entry in table.Values)
        {
            if (!string.IsNullOrEmpty(entry.Value))
            {
                if (!idsByText.ContainsKey(entry.Value)) idsByText.Add(entry.Value, new List<long>());
                idsByText[entry.Value].Add(entry.KeyId);
            }
        }

        foreach (KeyValuePair<string, List<long>> pair in idsByText)
        {
            if (pair.Value.Count == 1) run.keys.Add(pair.Key, pair.Value[0]);
            else run.ambiguous.Add(pair.Key, KeyNames(run.collection, pair.Value));
        }
    }

    private static List<string> KeyNames(StringTableCollection collection, List<long> ids)
    {
        List<string> names = new List<string>();
        foreach (long id in ids) names.Add(collection.SharedData.GetKey(id));
        return names;
    }

    private static int LinkPrefab(string path, Run run)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        int linked = 0;

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(text) && TryLink(text, run, false, path)) linked++;
        }

        if (linked > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return linked;
    }

    private static int LinkScene(Scene scene, Run run)
    {
        if (!scene.isLoaded) return 0;

        int linked = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!ComesFromLinkedPrefab(text) && TryLink(text, run, true, scene.path)) linked++;
            }
        }

        if (linked > 0) EditorSceneManager.MarkSceneDirty(scene);
        return linked;
    }

    private static bool ComesFromLinkedPrefab(TMP_Text text)
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(text)) return false;

        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(text);
        return !string.IsNullOrEmpty(path) && path.StartsWith(PrefabFolder);
    }

    private static bool TryLink(TMP_Text text, Run run, bool recordUndo, string location)
    {
        if (text.GetComponent<LocalizeStringEvent>() != null) return false;

        if (run.ambiguous.TryGetValue(text.text, out List<string> names))
        {
            run.skipped.Add("\"" + text.text + "\" on " + location + " > " + text.name + " (keys: " + string.Join(", ", names) + ")");
            return false;
        }

        if (!run.keys.TryGetValue(text.text, out long keyId)) return false;

        LocalizeStringEvent localize = recordUndo
            ? Undo.AddComponent<LocalizeStringEvent>(text.gameObject)
            : text.gameObject.AddComponent<LocalizeStringEvent>();

        localize.StringReference.SetReference(run.collection.TableCollectionNameReference, keyId);
        UnityEventTools.AddPersistentListener(localize.OnUpdateString, TextSetter(text));
        localize.OnUpdateString.SetPersistentListenerState(localize.OnUpdateString.GetPersistentEventCount() - 1, UnityEventCallState.EditorAndRuntime);
        return true;
    }

    private static void Report(Run run, int linkedInPrefabs, int linkedInScenes)
    {
        string summary = "UILabelLinker: linked " + linkedInPrefabs + " labels in prefabs and " + linkedInScenes + " in open scenes.";
        if (run.skipped.Count == 0)
        {
            Debug.Log(summary);
            return;
        }

        Debug.LogWarning(summary + " Skipped " + run.skipped.Count + " labels whose English text belongs to several keys; link them by hand:\n" + string.Join("\n", run.skipped));
    }

    private static UnityAction<string> TextSetter(TMP_Text text)
    {
        return (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, typeof(TMP_Text).GetProperty("text").GetSetMethod());
    }
}
