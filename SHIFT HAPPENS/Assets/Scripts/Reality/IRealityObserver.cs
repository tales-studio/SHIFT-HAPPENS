using UnityEngine;

public interface IRealityObserver
{
    Rect ViewRect { get; }
    Rect LockRect { get; }
}
