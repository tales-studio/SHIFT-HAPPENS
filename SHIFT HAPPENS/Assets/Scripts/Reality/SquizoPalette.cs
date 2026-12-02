using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SquizoPalette", menuName = "Reality/Squizo Palette")]
public class SquizoPalette : ScriptableObject
{
    [SerializeField] private SpritePair[] pairs = new SpritePair[0];

    private Dictionary<Sprite, Sprite> squizoOf;

    public IReadOnlyList<SpritePair> Pairs => pairs;

    public Sprite SquizoOf(Sprite normal)
    {
        if (normal == null) return null;
        if (squizoOf == null) Build();

        return squizoOf.TryGetValue(normal, out Sprite squizo) ? squizo : null;
    }

    private void OnEnable() => squizoOf = null;

    private void OnValidate() => squizoOf = null;

    private void Build()
    {
        squizoOf = new Dictionary<Sprite, Sprite>();

        foreach (SpritePair pair in pairs)
        {
            if (pair.normal != null && pair.squizo != null) squizoOf[pair.normal] = pair.squizo;
        }
    }
}
