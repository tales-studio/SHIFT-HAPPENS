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

        Dictionary<string, long> keys = KeysByText(english);
        int linkedInPrefabs = 0;
        int linkedInScenes = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            linkedInPrefabs += LinkPrefab(AssetDatabase.GUIDToAssetPath(guid), collection, keys);

        for (int i = 0; i < SceneManager.sceneCount; i++)
            linkedInScenes += LinkScene(SceneManager.GetSceneAt(i), collection, keys);

        Debug.Log("UILabelLinker: linked " + linkedInPrefabs + " labels in prefabs and " + linkedInScenes + " in open scenes.");
    }

    private static Dictionary<string, long> KeysByText(StringTable table)
    {
        Dictionary<string, long> keys = new Dictionary<string, long>();
        foreach (StringTableEntry entry in table.Values)
        {
            if (!string.IsNullOrEmpty(entry.Value) && !keys.ContainsKey(entry.Value)) keys.Add(entry.Value, entry.KeyId);
        }
        return keys;
    }

    private static int LinkPrefab(string path, StringTableCollection collection, Dictionary<string, long> keys)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        int linked = 0;

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(text) && TryLink(text, collection, keys, false)) linked++;
        }

        if (linked > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return linked;
    }

    private static int LinkScene(Scene scene, StringTableCollection collection, Dictionary<string, long> keys)
    {
        if (!scene.isLoaded) return 0;

        int linked = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!ComesFromLinkedPrefab(text) && TryLink(text, collection, keys, true)) linked++;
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

    private static bool TryLink(TMP_Text text, StringTableCollection collection, Dictionary<string, long> keys, bool recordUndo)
    {
        if (text.GetComponent<LocalizeStringEvent>() != null) return false;
        if (!keys.TryGetValue(text.text, out long keyId)) return false;

        LocalizeStringEvent localize = recordUndo
            ? Undo.AddComponent<LocalizeStringEvent>(text.gameObject)
            : text.gameObject.AddComponent<LocalizeStringEvent>();

        localize.StringReference.SetReference(collection.TableCollectionNameReference, keyId);
        UnityEventTools.AddPersistentListener(localize.OnUpdateString, TextSetter(text));
        localize.OnUpdateString.SetPersistentListenerState(localize.OnUpdateString.GetPersistentEventCount() - 1, UnityEventCallState.EditorAndRuntime);
        return true;
    }

    private static UnityAction<string> TextSetter(TMP_Text text)
    {
        return (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, typeof(TMP_Text).GetProperty("text").GetSetMethod());
    }
}
