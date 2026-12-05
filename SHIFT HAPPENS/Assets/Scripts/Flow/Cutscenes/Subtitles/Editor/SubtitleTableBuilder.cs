using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using ShiftHappens.Cutscenes;

public static class SubtitleTableBuilder
{
    private const string MenuPath = "Shift Happens/Localization/Build Subtitle Table";
    private const string TableName = "Subtitles";
    private const string TableFolder = "Assets/Localization/Tables";
    private const string SubtitleFolder = "Assets/Localization/Subtitles";
    private const string SubtitleExtension = ".srt";

    [MenuItem(MenuPath)]
    private static void Build()
    {
        AssetTableCollection collection = LocalizationEditorSettings.GetAssetTableCollection(TableName);
        if (collection == null) collection = LocalizationEditorSettings.CreateAssetTableCollection(TableName, TableFolder);

        List<string> skipped = new List<string>();
        int added = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { SubtitleFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (TryAdd(collection, path)) added++;
            else if (path.EndsWith(SubtitleExtension)) skipped.Add(path);
        }

        int linked = LinkCutscenes(collection);
        AssetDatabase.SaveAssets();

        string summary = "SubtitleTableBuilder: added " + added + " subtitle files and linked " + linked + " cutscenes to the " + TableName + " table.";
        if (skipped.Count == 0) Debug.Log(summary);
        else Debug.LogWarning(summary + " Skipped (name must be <Cutscene>.<locale code>.srt and the locale must exist): " + string.Join(", ", skipped));
    }

    private static bool TryAdd(AssetTableCollection collection, string path)
    {
        if (!path.EndsWith(SubtitleExtension)) return false;

        string name = Path.GetFileNameWithoutExtension(path);
        int dot = name.LastIndexOf('.');
        if (dot <= 0) return false;

        string key = name.Substring(0, dot);
        string code = name.Substring(dot + 1);
        if (LocalizationEditorSettings.GetLocale(code) == null) return false;

        collection.AddAssetToTable(code, key, AssetDatabase.LoadAssetAtPath<TextAsset>(path));
        return true;
    }

    private static int LinkCutscenes(AssetTableCollection collection)
    {
        string tableReference = "GUID:" + collection.SharedData.TableCollectionNameGuid.ToString("N");
        int linked = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Cutscene"))
        {
            Cutscene cutscene = AssetDatabase.LoadAssetAtPath<Cutscene>(AssetDatabase.GUIDToAssetPath(guid));
            SharedTableData.SharedTableEntry entry = cutscene != null ? collection.SharedData.GetEntry(cutscene.name) : null;
            if (entry != null)
            {
                Link(cutscene, tableReference, entry.Id);
                linked++;
            }
        }

        return linked;
    }

    private static void Link(Cutscene cutscene, string tableReference, long keyId)
    {
        SerializedObject serialized = new SerializedObject(cutscene);
        serialized.FindProperty("subtitles.m_TableReference.m_TableCollectionName").stringValue = tableReference;
        serialized.FindProperty("subtitles.m_TableEntryReference.m_KeyId").longValue = keyId;
        serialized.FindProperty("subtitles.m_TableEntryReference.m_Key").stringValue = string.Empty;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(cutscene);
    }
}
