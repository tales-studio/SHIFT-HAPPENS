using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PropHintSource
{
    public const string DefaultFolder = "Assets/Prefabs/Objects/WorldDecor";

    public static List<Hint> FromScene(Scene scene, CellLayout layout, string folder = DefaultFolder) =>
        From(AllObjects(scene), layout, folder);

    public static List<Hint> From(IEnumerable<GameObject> objects, CellLayout layout, string folder = DefaultFolder) =>
        PropsIn(objects, folder)
            .Select(pair => new Hint(layout.CellAt(pair.prop.transform.position), pair.source.name))
            .ToList();

    public static List<Collider2D> CollidersInScene(Scene scene, string folder = DefaultFolder) =>
        PropsIn(AllObjects(scene), folder)
            .SelectMany(pair => pair.prop.GetComponentsInChildren<Collider2D>(true))
            .Where(collider => collider.enabled && !collider.isTrigger)
            .ToList();

    public static List<SpriteRenderer> SpriteRenderersInScene(Scene scene, string folder = DefaultFolder) =>
        PropsIn(AllObjects(scene), folder)
            .SelectMany(pair => pair.prop.GetComponentsInChildren<SpriteRenderer>(false))
            .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sprite != null)
            .ToList();

    public static bool IsPropObject(GameObject candidate, string folder = DefaultFolder)
    {
        if (candidate == null || !IsProp(candidate)) return false;

        GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(candidate);
        return source != null && AssetDatabase.GetAssetPath(source).StartsWith(folder);
    }

    private static IEnumerable<(GameObject prop, GameObject source)> PropsIn(IEnumerable<GameObject> objects, string folder)
    {
        var matchesFolder = new Dictionary<GameObject, bool>();
        foreach (GameObject prop in objects)
        {
            if (!IsProp(prop)) continue;

            GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(prop);
            if (source == null) continue;

            if (!matchesFolder.TryGetValue(source, out bool inFolder))
            {
                inFolder = AssetDatabase.GetAssetPath(source).StartsWith(folder);
                matchesFolder[source] = inFolder;
            }

            if (inFolder) yield return (prop, source);
        }
    }

    private static IEnumerable<GameObject> AllObjects(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(child => child.gameObject);

    private static bool IsProp(GameObject candidate) =>
        PrefabUtility.IsOutermostPrefabInstanceRoot(candidate) &&
        candidate.GetComponentInChildren<TaskLogic>(true) == null &&
        candidate.GetComponentInChildren<Door>(true) == null;
}
