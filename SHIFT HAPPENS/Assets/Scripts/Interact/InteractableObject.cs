using UnityEngine;
using UnityEngine.Events;

public class InteractableObject : MonoBehaviour, IInteractable
{
    [SerializeField] private bool canInteract = true;

    public UnityEvent onInteract;

    private Vector3 signLocalAnchor;

    public bool CanInteract => canInteract && isActiveAndEnabled;

    public Vector3 SignPosition => transform.TransformPoint(signLocalAnchor);

    private void Start()
    {
        signLocalAnchor = transform.InverseTransformPoint(MeasureSignAnchor(FindVisuals()));
    }

    private SpriteRenderer[] FindVisuals()
    {
        SpriteRenderer[] children = GetComponentsInChildren<SpriteRenderer>(true);
        if (children.Length > 0) return children;

        SpriteRenderer parentVisual = GetComponentInParent<SpriteRenderer>();
        return parentVisual != null ? new[] { parentVisual } : new SpriteRenderer[0];
    }

    private Vector3 MeasureSignAnchor(SpriteRenderer[] visuals)
    {
        bool found = false;
        Bounds bounds = new Bounds();

        foreach (SpriteRenderer visual in visuals)
        {
            if (!IsShown(visual)) continue;

            Bounds visualBounds = VisibleBounds(visual);
            if (found) bounds.Encapsulate(visualBounds);
            else bounds = visualBounds;
            found = true;
        }

        if (!found) return transform.position;
        return new Vector3(bounds.center.x, bounds.max.y, transform.position.z);
    }

    private static bool IsShown(SpriteRenderer visual)
    {
        return visual != null && visual.enabled && visual.gameObject.activeInHierarchy && visual.sprite != null;
    }

    private static Bounds VisibleBounds(SpriteRenderer visual)
    {
        if (visual.drawMode != SpriteDrawMode.Simple) return visual.bounds;

        Vector2[] vertices = visual.sprite.vertices;
        Matrix4x4 toWorld = visual.transform.localToWorldMatrix;
        Vector2 flip = new Vector2(visual.flipX ? -1f : 1f, visual.flipY ? -1f : 1f);

        Bounds bounds = new Bounds(toWorld.MultiplyPoint3x4(vertices[0] * flip), Vector3.zero);
        for (int i = 1; i < vertices.Length; i++)
        {
            bounds.Encapsulate(toWorld.MultiplyPoint3x4(vertices[i] * flip));
        }

        return bounds;
    }

    public void SetCanInteract(bool value)
    {
        canInteract = value;
    }

    public void Interact()
    {
        if (!CanInteract) return;
        onInteract.Invoke();
    }

    public Transform GetTransform()
    {
        return transform;
    }
}
