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

        foreach (Zone zone in Object.FindObjectsByType<Zone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string key = KeyFor(zone.name);
            SharedTableData.SharedTableEntry entry = collection.SharedData.GetEntry(key);
            if (entry == null)
            {
                missing.Add("\"" + zone.name + "\" in " + zone.gameObject.scene.name + " needs key " + key);
            }
            else
            {
                Link(zone, tableReference, entry.Id);
                linked++;
            }
        }

        string summary = "RoomNameLinker: linked " + linked + " room names to the " + TableName + " table.";
        if (missing.Count == 0) Debug.Log(summary);
        else Debug.LogWarning(summary + " " + missing.Count + " rooms have no key yet; add these keys to the " + TableName + " table and run again:\n" + string.Join("\n", missing));
    }

    private static void Link(Zone zone, string tableReference, long keyId)
    {
        SerializedObject serialized = new SerializedObject(zone);
        serialized.FindProperty("displayName.m_TableReference.m_TableCollectionName").stringValue = tableReference;
        serialized.FindProperty("displayName.m_TableEntryReference.m_KeyId").longValue = keyId;
        serialized.FindProperty("displayName.m_TableEntryReference.m_Key").stringValue = string.Empty;
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(zone.gameObject.scene);
    }

    private static string KeyFor(string zoneName)
    {
        StringBuilder key = new StringBuilder(KeyPrefix);
        foreach (char character in (zoneName ?? string.Empty).Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character)) key.Append(character);
            else if (char.IsWhiteSpace(character)) key.Append('_');
        }
        return key.ToString();
    }
}
