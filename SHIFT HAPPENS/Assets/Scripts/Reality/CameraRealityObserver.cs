using UnityEngine;

[DisallowMultipleComponent]
public class CameraRealityObserver : MonoBehaviour, IRealityObserver
{
    [SerializeField] private Camera targetCamera;
    [SerializeField, Min(0f)] private float margin = 3f;

    public float Margin => margin;
    public Rect ViewRect => VisibleArea(ActiveCamera);
    public Rect LockRect => Expand(ViewRect, margin);

    private Camera ActiveCamera => targetCamera != null ? targetCamera : Camera.main;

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
