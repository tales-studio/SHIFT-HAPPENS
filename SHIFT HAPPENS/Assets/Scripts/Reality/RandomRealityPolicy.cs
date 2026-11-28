using UnityEngine;

[DisallowMultipleComponent]
public class RandomRealityPolicy : MonoBehaviour, IRealityPolicy
{
    [SerializeField, Range(0f, 1f)] private float squizoChance = 0.3f;

    public RealityLayer Decide(RealityRoom room) => Random.value < squizoChance ? RealityLayer.Squizo : RealityLayer.Normal;
}
