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
        hints = objects
            .Where(IsProp)
            .Select(prop => (prop, source: PrefabUtility.GetCorrespondingObjectFromOriginalSource(prop)))
            .Where(pair => pair.source != null && AssetDatabase.GetAssetPath(pair.source).StartsWith(folder))
            .Select(pair => new Hint(layout.CellAt(pair.prop.transform.position), pair.source.name))
            .ToList();
    }

    public IReadOnlyList<Hint> Hints => hints;

    public static PropHintSource FromScene(Scene scene, CellLayout layout, string folder = DefaultFolder) =>
        new PropHintSource(
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(child => child.gameObject),
            layout,
            folder);

    private static bool IsProp(GameObject candidate) =>
        PrefabUtility.IsOutermostPrefabInstanceRoot(candidate) &&
        candidate.GetComponentInChildren<TaskLogic>(true) == null &&
        candidate.GetComponentInChildren<Door>(true) == null;
}
