using UnityEngine;

public interface IRealityView
{
    Vector2 Position { get; }

    void SetLayer(RealityLayer layer);
}
