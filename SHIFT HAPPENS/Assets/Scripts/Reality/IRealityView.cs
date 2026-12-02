using UnityEngine;

public interface IRealityView
{
    Vector2 Position { get; }

    void SetLayer(RealityRegion source, RealityLayer layer);
}
