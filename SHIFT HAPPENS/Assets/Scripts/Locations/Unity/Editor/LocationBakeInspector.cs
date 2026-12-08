using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Baking;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.Locations.Editor
{
    public sealed class LocationBakeInspector
    {
        private static readonly string[] KindOptions = { "(auto)", "Room (closed)", "Hallway (open)" };

        private readonly Dictionary<int, bool> floorOpen = new Dictionary<int, bool>();
        private bool issuesOpen = true;
        private string status;
        private string[] typeIds = Array.Empty<string>();
        private string[] typeOptions = { "(auto)" };

        public void RefreshTypes()
        {
            typeIds = LocationBaker.FindRoomTypes().Select(type => type.Id).Distinct().ToArray();
            typeOptions = new[] { "(auto)" }.Concat(typeIds).ToArray();
        }

        public void Draw(ILocationSetupTarget setup)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bake", EditorStyles.boldLabel);

            if (setup == null || setup.Bake == null)
            {
                EditorGUILayout.HelpBox("Assign a Location Bake asset to bake locations.", MessageType.Info);
                return;
            }

            DrawBakeControls(setup);
            if (!setup.Bake.HasMap) return;

            DrawIssues(setup.Bake);
            if (setup.Overrides == null)
            {
                EditorGUILayout.HelpBox("Assign a Location Overrides asset to fix names, types or room vs hallway.", MessageType.Info);
                return;
            }
            DrawSpaces(setup.Bake.Map, setup.Overrides);
        }

        private void DrawBakeControls(ILocationSetupTarget setup)
        {
            LocationBake bake = setup.Bake;
            EditorGUILayout.LabelField(bake.HasMap ? $"Baked {bake.BakedAt}: {bake.Map.FloorCount} floors, {bake.Map.Spaces.Count} spaces" : "Not baked yet");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Bake now"))
            {
                LocationBaker.Bake(setup);
                status = null;
            }
            if (GUILayout.Button("Check if out of date"))
            {
                status = LocationBaker.IsOutOfDate(setup) ? "Out of date: bake to update." : "Up to date.";
            }
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.None);
        }

        private void DrawIssues(LocationBake bake)
        {
            BakedIssue[] issues = bake.Data.issues;
            issuesOpen = EditorGUILayout.Foldout(issuesOpen, $"Check me ({issues.Length})", true);
            if (!issuesOpen) return;

            foreach (BakedIssue issue in issues)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(issue.message, EditorStyles.wordWrappedLabel);
                if (GUILayout.Button("Show", GUILayout.Width(50))) Frame(bake.Map.Layout.WorldRectOf(new CellRect(issue.cellX, issue.cellY, 1, 1)));
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawSpaces(LocationMap map, LocationOverrides overrides)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Spaces", EditorStyles.boldLabel);
            for (int floor = 0; floor < map.FloorCount; floor++)
            {
                IReadOnlyList<SpaceId> spaces = map.SpacesOn(new FloorId(floor));
                bool open = floorOpen.TryGetValue(floor, out bool value) && value;
                floorOpen[floor] = EditorGUILayout.Foldout(open, $"Floor {floor} ({spaces.Count} spaces)", true);
                if (floorOpen[floor])
                {
                    foreach (SpaceId id in spaces) DrawSpace(map, map.Get(id), overrides);
                }
            }
        }

        private void DrawSpace(LocationMap map, LocationSpace space, LocationOverrides overrides)
        {
            BakedOverride entry = overrides.Find(space.Key);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(entry != null ? $"{space.Name} (fixed)" : space.Name, EditorStyles.boldLabel);
            if (GUILayout.Button("Show", GUILayout.Width(50))) Frame(map.Layout.WorldRectOf(space.Bounds));
            EditorGUILayout.EndHorizontal();

            string type = space.Label.HasType ? space.Label.TypeId : "no type";
            EditorGUILayout.LabelField($"{type} · {space.Kind} · {space.Key}", EditorStyles.miniLabel);

            EditorGUI.BeginChangeCheck();
            string newName = EditorGUILayout.TextField("Name", entry?.name ?? string.Empty);
            int typeIndex = EditorGUILayout.Popup("Type", TypeIndexOf(entry), typeOptions);
            int kindIndex = EditorGUILayout.Popup("Room or hallway", entry != null && entry.overrideKind ? (int)entry.kind + 1 : 0, KindOptions);
            if (EditorGUI.EndChangeCheck()) Apply(overrides, space, newName, typeIndex, kindIndex);

            EditorGUILayout.EndVertical();
        }

        private int TypeIndexOf(BakedOverride entry)
        {
            int index = entry == null ? -1 : Array.IndexOf(typeIds, entry.typeId);
            return index + 1;
        }

        private void Apply(LocationOverrides overrides, LocationSpace space, string newName, int typeIndex, int kindIndex)
        {
            Undo.RecordObject(overrides, "Edit Location Override");
            BakedOverride entry = overrides.GetOrAdd(space.Key, space.Name);
            entry.name = newName;
            entry.typeId = typeIndex > 0 ? typeIds[typeIndex - 1] : string.Empty;
            entry.overrideKind = kindIndex > 0;
            entry.kind = kindIndex == 2 ? SpaceKind.Open : SpaceKind.Closed;
            overrides.RemoveEmpty();
            EditorUtility.SetDirty(overrides);
            LocationDirtyWatcher.MarkDirty();
        }

        private static void Frame(Rect rect)
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(rect.center, new Vector3(rect.width + 8f, rect.height + 8f, 1f)), false);
        }
    }
}
