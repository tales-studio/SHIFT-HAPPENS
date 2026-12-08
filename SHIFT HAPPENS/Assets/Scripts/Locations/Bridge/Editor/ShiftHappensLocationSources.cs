using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;

public sealed class ShiftHappensLocationSources : ILocationConnectorSource, ILocationHintSource, IRoomTypeSource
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

    public List<RoomTypeEntry> CollectRoomTypes() =>
        AssetDatabase.FindAssets("t:RoomType")
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(AssetDatabase.LoadAssetAtPath<RoomType>)
            .Where(type => type != null)
            .Select(type => new RoomTypeEntry(type.Id, type.Role, type.ToInfo()))
            .ToList();
}
