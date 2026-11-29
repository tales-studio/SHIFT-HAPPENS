using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

public static class RoomNameLinker
{
    private const string MenuPath = "Shift Happens/Localization/Link Room Names";
    private const string TableName = "Locations";
    private const string KeyPrefix = "room.";

    [MenuItem(MenuPath)]
    private static void Link()
    {
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
        if (collection == null)
        {
            Debug.LogError("RoomNameLinker: there is no string table called " + TableName + ".");
            return;
        }

        string tableReference = "GUID:" + collection.SharedData.TableCollectionNameGuid.ToString("N");
        List<string> missing = new List<string>();
        int linked = 0;

        foreach (LocationArea area in Object.FindObjectsByType<LocationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string key = KeyFor(area.AreaName);
            SharedTableData.SharedTableEntry entry = collection.SharedData.GetEntry(key);
            if (entry == null)
            {
                missing.Add(key);
                continue;
            }

            SerializedObject serialized = new SerializedObject(area);
            serialized.FindProperty("localizedName.m_TableReference.m_TableCollectionName").stringValue = tableReference;
            serialized.FindProperty("localizedName.m_TableEntryReference.m_KeyId").longValue = entry.Id;
            serialized.FindProperty("localizedName.m_TableEntryReference.m_Key").stringValue = string.Empty;
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(area.gameObject.scene);
            linked++;
        }

        if (missing.Count == 0)
            Debug.Log("RoomNameLinker: linked " + linked + " room names to the " + TableName + " table.");
        else
            Debug.LogWarning("RoomNameLinker: linked " + linked + " room names. These keys are not in the " + TableName + " table: " + string.Join(", ", missing));
    }

    private static string KeyFor(string areaName)
    {
        StringBuilder key = new StringBuilder(KeyPrefix);
        foreach (char character in (areaName ?? string.Empty).Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character)) key.Append(character);
            else if (char.IsWhiteSpace(character)) key.Append('_');
        }
        return key.ToString();
    }
}
