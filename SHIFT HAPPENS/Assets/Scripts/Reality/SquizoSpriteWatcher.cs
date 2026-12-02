using System.Collections.Generic;
using UnityEngine;

public class SquizoSpriteWatcher : MonoBehaviour
{
    private static readonly List<SquizoSprite> watched = new List<SquizoSprite>();
    private static SquizoSpriteWatcher instance;

    public static void Watch(SquizoSprite sprite)
    {
        if (watched.Contains(sprite)) return;

        watched.Add(sprite);
        EnsureInstance();
    }

    public static void Unwatch(SquizoSprite sprite) => watched.Remove(sprite);

    private static void EnsureInstance()
    {
        if (instance != null) return;

        instance = new GameObject(nameof(SquizoSpriteWatcher)).AddComponent<SquizoSpriteWatcher>();
    }

    private void LateUpdate()
    {
        for (int i = watched.Count - 1; i >= 0; i--)
        {
            watched[i].RefreshIfChanged();
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        watched.Clear();
        instance = null;
    }
}
