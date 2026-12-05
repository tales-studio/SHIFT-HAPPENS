using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LocationBuildBake : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
        {
            BakeScene(buildScene.path);
        }
    }

    private static void BakeScene(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        LocationSetup setup = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<LocationSetup>(true))
            .FirstOrDefault();

        if (setup != null && LocationBaker.IsOutOfDate(setup))
        {
            Debug.Log($"Bake Locations: {scene.name} was out of date, baking before the build.", setup);
            LocationBaker.Bake(setup);
        }

        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }
}
