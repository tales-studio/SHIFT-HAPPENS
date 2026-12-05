using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PropHintSource : IHintSource
{
    public const string DefaultFolder = "Assets/Prefabs/Objects/WorldDecor";

    private readonly List<Hint> hints;

    public PropHintSource(IEnumerable<GameObject> objects, CellLayout layout, string folder = DefaultFolder)
    {
        hints = PropsIn(objects, folder)
            .Select(pair => new Hint(layout.CellAt(pair.prop.transform.position), pair.source.name))
            .ToList();
    }

    public IReadOnlyList<Hint> Hints => hints;

    public static PropHintSource FromScene(Scene scene, CellLayout layout, string folder = DefaultFolder) =>
        new PropHintSource(AllObjects(scene), layout, folder);

    public static List<Collider2D> CollidersInScene(Scene scene, string folder = DefaultFolder) =>
        PropsIn(AllObjects(scene), folder)
            .SelectMany(pair => pair.prop.GetComponentsInChildren<Collider2D>(true))
            .Where(collider => collider.enabled && !collider.isTrigger)
            .ToList();

    private static IEnumerable<(GameObject prop, GameObject source)> PropsIn(IEnumerable<GameObject> objects, string folder) =>
        objects
            .Where(IsProp)
            .Select(prop => (prop, source: PrefabUtility.GetCorrespondingObjectFromOriginalSource(prop)))
            .Where(pair => pair.source != null && AssetDatabase.GetAssetPath(pair.source).StartsWith(folder));

    private static IEnumerable<GameObject> AllObjects(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(child => child.gameObject);

    private static bool IsProp(GameObject candidate) =>
        PrefabUtility.IsOutermostPrefabInstanceRoot(candidate) &&
        candidate.GetComponentInChildren<TaskLogic>(true) == null &&
        candidate.GetComponentInChildren<Door>(true) == null;
}
