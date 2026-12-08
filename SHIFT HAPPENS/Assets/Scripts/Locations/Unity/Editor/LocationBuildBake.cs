using System.Linq;
using ShiftHappens.Locations.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftHappens.Locations.Editor
{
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

            ILocationSetupTarget setup = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .OfType<ILocationSetupTarget>()
                .FirstOrDefault();

            if (setup != null) LocationBaker.BakeIfOutOfDate(setup, $"Bake Locations: {scene.name} was out of date, baking before the build.");

            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
