using System;
using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace ShiftHappens.Locations.Editor
{
    public interface ILocationDirtySource
    {
        bool IsLocationObject(Object target);
    }

    [InitializeOnLoad]
    public static class LocationDirtyWatcher
    {
        private const string Note = "Scene changed since the last check. Bake to update.";
        private const string DirtyKey = "ShiftHappens.Locations.MaybeDirty";

        private static List<ILocationDirtySource> dirtySources;

        static LocationDirtyWatcher()
        {
            SyncStatusNote();
            Tilemap.tilemapTileChanged += OnTilesChanged;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.newSceneCreated += OnNewSceneCreated;
        }

        public static bool MaybeDirty
        {
            get => SessionState.GetBool(DirtyKey, true);
            private set => SessionState.SetBool(DirtyKey, value);
        }

        public static void MarkClean()
        {
            MaybeDirty = false;
            LocationOverlaySettings.StatusNote = string.Empty;
        }

        public static void MarkDirty()
        {
            if (Application.isPlaying) return;

            MaybeDirty = true;
            LocationOverlaySettings.StatusNote = Note;
        }

        private static void SyncStatusNote()
        {
            LocationOverlaySettings.StatusNote = MaybeDirty ? Note : string.Empty;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode) => MarkDirty();

        private static void OnNewSceneCreated(Scene scene, NewSceneSetup setup, NewSceneMode mode) => MarkDirty();

        private static void OnTilesChanged(Tilemap tilemap, Tilemap.SyncTile[] tiles)
        {
            if (IsRelevantTilemap(tilemap)) MarkDirty();
        }

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            if (MaybeDirty) return;

            for (int i = 0; i < stream.length; i++)
            {
                if (DoesEventAffectLocations(ref stream, i))
                {
                    MarkDirty();
                    return;
                }
            }
        }

        private static bool DoesEventAffectLocations(ref ObjectChangeEventStream stream, int index)
        {
            switch (stream.GetEventType(index))
            {
                case ObjectChangeKind.ChangeAssetObjectProperties:
                    stream.GetChangeAssetObjectPropertiesEvent(index, out ChangeAssetObjectPropertiesEventArgs assetChange);
                    return IsRelevantAsset(LookupObject(assetChange.instanceId));
                case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                    stream.GetChangeGameObjectOrComponentPropertiesEvent(index, out ChangeGameObjectOrComponentPropertiesEventArgs propChange);
                    return IsRelevantSceneObject(LookupObject(propChange.instanceId));
                case ObjectChangeKind.CreateGameObjectHierarchy:
                    stream.GetCreateGameObjectHierarchyEvent(index, out CreateGameObjectHierarchyEventArgs created);
                    return HasRelevantHierarchy(LookupObject(created.instanceId) as GameObject);
                case ObjectChangeKind.ChangeGameObjectStructure:
                    stream.GetChangeGameObjectStructureEvent(index, out ChangeGameObjectStructureEventArgs structure);
                    return IsRelevantSceneObject(LookupObject(structure.instanceId));
                case ObjectChangeKind.ChangeGameObjectStructureHierarchy:
                    stream.GetChangeGameObjectStructureHierarchyEvent(index, out ChangeGameObjectStructureHierarchyEventArgs hierarchy);
                    return HasRelevantHierarchy(LookupObject(hierarchy.instanceId) as GameObject);
                case ObjectChangeKind.ChangeGameObjectParent:
                    stream.GetChangeGameObjectParentEvent(index, out ChangeGameObjectParentEventArgs parentChange);
                    return IsRelevantSceneObject(LookupObject(parentChange.instanceId));
                case ObjectChangeKind.UpdatePrefabInstances:
                    stream.GetUpdatePrefabInstancesEvent(index, out UpdatePrefabInstancesEventArgs prefabUpdate);
                    return AnyRelevantInstance(prefabUpdate);
                case ObjectChangeKind.DestroyGameObjectHierarchy:
                case ObjectChangeKind.ChangeScene:
                    return true;
                default:
                    return false;
            }
        }

        private static bool AnyRelevantInstance(UpdatePrefabInstancesEventArgs args)
        {
            for (int i = 0; i < args.instanceIds.Length; i++)
            {
                if (HasRelevantHierarchy(LookupObject(args.instanceIds[i]) as GameObject)) return true;
            }
            return false;
        }

        private static bool IsRelevantAsset(Object asset)
        {
            if (asset == null || asset is LocationBake) return false;
            if (asset is LocationOverrides || asset is GameObject) return true;
            return IsCustomLocationObject(asset);
        }

        private static bool IsRelevantSceneObject(Object target)
        {
            if (target == null) return false;
            if (target is GameObject go) return IsRelevantGameObject(go);
            if (target is Component component)
            {
                return IsRelevantComponent(component) || (component is Transform && IsRelevantGameObject(component.gameObject));
            }
            return IsCustomLocationObject(target);
        }

        private static bool HasRelevantHierarchy(GameObject root)
        {
            if (root == null) return true;
            if (IsRelevantGameObject(root)) return true;

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (IsRelevantGameObject(child.gameObject)) return true;
            }
            return false;
        }

        private static bool IsRelevantGameObject(GameObject go)
        {
            if (go == null) return false;
            if (go.GetComponent<ILocationSetupTarget>() != null) return true;
            if (go.GetComponent<OpenSpaceArea>() != null || go.GetComponent<ExcludedArea>() != null) return true;
            if (go.GetComponent<LocationConnectorId>() != null) return true;
            if (go.GetComponent<Tilemap>() != null || go.GetComponent<Grid>() != null) return true;
            return IsCustomLocationObject(go);
        }

        private static bool IsRelevantComponent(Component component) =>
            component is ILocationSetupTarget ||
            component is OpenSpaceArea ||
            component is ExcludedArea ||
            component is LocationConnectorId ||
            component is Tilemap ||
            component is TilemapCollider2D ||
            component is Grid ||
            IsCustomLocationObject(component);

        private static bool IsRelevantTilemap(Tilemap tilemap)
        {
            if (tilemap == null) return false;

            ILocationSetupTarget setup = LocationBaker.FindSetup();
            if (setup == null || setup.FloorTilemap == null) return false;
            if (tilemap == setup.FloorTilemap || setup.WallTilemaps.Contains(tilemap)) return true;

            Grid setupGrid = setup.FloorTilemap.GetComponentInParent<Grid>();
            if (setupGrid == null || tilemap.GetComponentInParent<Grid>() != setupGrid) return false;
            return tilemap.TryGetComponent(out TilemapCollider2D collider) && collider.enabled && !collider.isTrigger;
        }

        private static bool IsCustomLocationObject(Object target)
        {
            foreach (ILocationDirtySource source in GetDirtySources())
            {
                if (source.IsLocationObject(target)) return true;
            }
            return false;
        }

        private static List<ILocationDirtySource> GetDirtySources() =>
            dirtySources ??= LocationBaker.CreateProviders<ILocationDirtySource>();

        private static Object LookupObject(int instanceId) => EditorUtility.EntityIdToObject(instanceId);
    }
}
