using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Sequences
{
    public sealed class SceneSnapshot : ISnapshot
    {
        private readonly List<ISnapshot> snapshots = new List<ISnapshot>();

        private SceneSnapshot() { }

        public static SceneSnapshot Capture()
        {
            SceneSnapshot scene = new SceneSnapshot();

            foreach (MonoBehaviour behaviour in FindBehaviours())
            {
                if (behaviour is ISnapshotSource source) scene.Add(source.Capture());
            }

            return scene;
        }

        public void Restore()
        {
            for (int i = snapshots.Count - 1; i >= 0; i--)
            {
                snapshots[i].Restore();
            }
        }

        private void Add(ISnapshot snapshot)
        {
            if (snapshot != null) snapshots.Add(snapshot);
        }

        private static MonoBehaviour[] FindBehaviours() =>
            Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }
}
