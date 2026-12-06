using System;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;

namespace ShiftHappens.Locations.Editor
{
    [Overlay(typeof(SceneView), "Locations")]
    public sealed class LocationOverlayPanel : IMGUIOverlay
    {
        public override void OnGUI()
        {
            foreach (LocationOverlayLayer layer in Enum.GetValues(typeof(LocationOverlayLayer)))
            {
                bool on = LocationOverlaySettings.IsOn(layer);
                bool next = EditorGUILayout.ToggleLeft(ObjectNames.NicifyVariableName(layer.ToString()), on);
                if (next != on) LocationOverlaySettings.SetOn(layer, next);
            }

            var bake = LocationSceneOverlay.FindBake();
            EditorGUILayout.LabelField(bake != null && bake.HasMap ? $"Baked {bake.BakedAt}" : "No bake yet", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(LocationOverlaySettings.StatusNote))
            {
                EditorGUILayout.LabelField(LocationOverlaySettings.StatusNote, EditorStyles.miniBoldLabel);
            }
        }
    }
}
