using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Editor;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;

public sealed class ShiftHappensLocationSources : ILocationConnectorSource, ILocationHintSource, IRoomTypeSource, ILocationDirtySource, ILocationWallCoverSource
{
    public List<Connector> CollectConnectors(ILocationSetupTarget setup, CellLayout layout, ICellSource cells) =>
        SceneConnectorSource.FromScene(layout, cells, setup.MaxDoorGrow);

    public List<Collider2D> CollectBlockingTriggers(ILocationSetupTarget setup) =>
        Object.FindObjectsByType<StairEntry>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SelectMany(entry => entry.GetComponents<Collider2D>())
            .Where(collider => collider.isTrigger)
            .ToList();

    public List<Hint> CollectHints(ILocationSetupTarget setup, CellLayout layout)
    {
        List<Hint> hints = TaskHintSource.FromScene(layout);
        if (setup is LocationSetup gameSetup)
        {
            hints.AddRange(PropHintSource.FromScene(gameSetup.gameObject.scene, layout, gameSetup.PropFolder));
        }
        return hints;
    }

    public List<Collider2D> CollectObstacles(ILocationSetupTarget setup) =>
        setup is LocationSetup gameSetup && gameSetup.IncludePropColliders
            ? PropHintSource.CollidersInScene(gameSetup.gameObject.scene, gameSetup.PropFolder)
            : new List<Collider2D>();

    public IReadOnlyList<SpriteRenderer> CollectWallCovers(ILocationSetupTarget setup) =>
        setup is LocationSetup gameSetup
            ? PropHintSource.SpriteRenderersInScene(gameSetup.gameObject.scene, gameSetup.PropFolder)
            : new SpriteRenderer[0];

    public List<RoomTypeEntry> CollectRoomTypes() =>
        AssetDatabase.FindAssets("t:RoomType")
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(AssetDatabase.LoadAssetAtPath<RoomType>)
            .Where(type => type != null)
            .Select(type => new RoomTypeEntry(type.Id, type.Role, type.ToInfo()))
            .ToList();

    public bool IsLocationObject(Object target)
    {
        if (target is RoomType) return true;
        if (target is Component component) return IsLocationComponent(component) || IsLocationGameObject(component.gameObject);
        return target is GameObject go && IsLocationGameObject(go);
    }

    private static bool IsLocationComponent(Component component) =>
        component is Door ||
        component is Stair ||
        component is StairEntry ||
        component is TaskLogic ||
        (component is Collider2D && IsLocationHierarchyObject(component.gameObject));

    private static bool IsLocationHierarchyObject(GameObject go)
    {
        if (go == null) return false;
        if (go.GetComponentInParent<Door>(true) != null || go.GetComponentInParent<StairEntry>(true) != null) return true;
        GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
        return PropHintSource.IsPropObject(root);
    }

    private static bool IsLocationGameObject(GameObject go)
    {
        if (go == null) return false;
        if (go.GetComponent<Door>() != null || go.GetComponent<Stair>() != null) return true;
        if (go.GetComponent<StairEntry>() != null || go.GetComponent<TaskLogic>() != null) return true;
        return PropHintSource.IsPropObject(go);
    }
}
