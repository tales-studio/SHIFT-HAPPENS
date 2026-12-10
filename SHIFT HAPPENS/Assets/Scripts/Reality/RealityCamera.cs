using UnityEngine;

[DisallowMultipleComponent]
public class RealityCamera : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField, Min(0f)] private float margin = 3f;

    private Camera cachedMainCamera;
    private int cachedFrame = -1;
    private Rect cachedViewRect;
    private Rect cachedLockRect;

    public Rect ViewRect => Application.isPlaying ? GetCachedViewRect() : VisibleArea(ActiveCamera);
    public Rect LockRect => Application.isPlaying ? GetCachedLockRect() : Expand(VisibleArea(ActiveCamera), margin);

    private Camera ActiveCamera
    {
        get
        {
            if (targetCamera != null) return targetCamera;
            if (!Application.isPlaying) return Camera.main;
            if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled) cachedMainCamera = Camera.main;
            return cachedMainCamera;
        }
    }

    private Rect GetCachedViewRect()
    {
        RefreshCache();
        return cachedViewRect;
    }

    private Rect GetCachedLockRect()
    {
        RefreshCache();
        return cachedLockRect;
    }

    private void RefreshCache()
    {
        int frame = Time.frameCount;
        if (cachedFrame == frame) return;

        cachedFrame = frame;
        cachedViewRect = VisibleArea(ActiveCamera);
        cachedLockRect = Expand(cachedViewRect, margin);
    }

    public bool IsHidden(RealityRegion region)
    {
        Rect lockRect = LockRect;
        return lockRect == Rect.zero || !region.Touches(lockRect);
    }

    public float VisibleFraction(RealityRegion region)
    {
        Rect view = ViewRect;
        float reference = Mathf.Min(region.TotalArea, view.width * view.height);
        return reference > 0f ? region.AreaInside(view) / reference : 0f;
    }

    private static Rect VisibleArea(Camera camera)
    {
        if (camera == null) return Rect.zero;

        float height = camera.orthographicSize * 2f;
        Vector2 size = new Vector2(height * camera.aspect, height);
        return new Rect((Vector2)camera.transform.position - size * 0.5f, size);
    }

    private static Rect Expand(Rect rect, float amount)
    {
        if (rect == Rect.zero) return rect;

        return Rect.MinMaxRect(rect.xMin - amount, rect.yMin - amount, rect.xMax + amount, rect.yMax + amount);
    }

    private void OnDrawGizmos()
    {
        DrawRect(ViewRect, new Color(1f, 1f, 1f, 0.8f));
        DrawRect(LockRect, new Color(1f, 0.3f, 0.3f, 0.8f));
    }

    private static void DrawRect(Rect rect, Color color)
    {
        if (rect == Rect.zero) return;

        Gizmos.color = color;
        Gizmos.DrawWireCube(rect.center, rect.size);
    }
}
