using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class RoomDoorway : MonoBehaviour
{
    public enum Side
    {
        Above,
        Below,
        Left,
        Right
    }

    [SerializeField] private Zone room;
    [SerializeField] private Zone outside;
    [SerializeField] private Side roomSide = Side.Above;

    private const float SideMargin = 0.2f;

    private bool hasSide;
    private bool wasInside;

    private Vector2 Inside => DirectionOf(roomSide);

    private void Reset()
    {
        room = GetComponentInParent<Zone>();
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Awake()
    {
        if (room == null) room = GetComponentInParent<Zone>();
        if (room == null) Debug.LogWarning($"{name}: this RoomDoorway has no Zone.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (PlayerLocationOf(other) == null) return;

        hasSide = true;
        wasInside = IsInside(other.bounds.center);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        PlayerLocation location = PlayerLocationOf(other);
        if (location == null || room == null) return;

        float distance = DistanceInside(other.bounds.center);
        if (Mathf.Abs(distance) < SideMargin) return;

        bool inside = distance > 0f;
        if (hasSide && inside == wasInside) return;

        hasSide = true;
        wasInside = inside;
        Apply(location, inside);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerLocation location = PlayerLocationOf(other);
        if (location == null || room == null) return;

        hasSide = false;
        Apply(location, IsInside(other.bounds.center));
    }

    private void Apply(PlayerLocation location, bool inside)
    {
        if (inside) location.Enter(room);
        else LeaveTo(location);
    }

    private void LeaveTo(PlayerLocation location)
    {
        location.Exit(room);
        if (outside != null) location.Enter(outside);
    }

    private bool IsInside(Vector2 point) => DistanceInside(point) > 0f;

    private float DistanceInside(Vector2 point) => Vector2.Dot(point - (Vector2)transform.position, Inside);

    private static Vector2 DirectionOf(Side side) => side switch
    {
        Side.Below => Vector2.down,
        Side.Left => Vector2.left,
        Side.Right => Vector2.right,
        _ => Vector2.up
    };

    private static PlayerLocation PlayerLocationOf(Collider2D other)
    {
        if (other.isTrigger || Player.Instance == null || other.attachedRigidbody == null) return null;
        if (other.attachedRigidbody.gameObject != Player.Instance.gameObject) return null;

        return Player.Instance.Location;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Vector2 direction = Inside;
        Vector2 sideways = new Vector2(-direction.y, direction.x);
        Vector3 from = transform.position - (Vector3)(direction * 2f);
        Vector3 tip = transform.position + (Vector3)(direction * 3f);
        Vector3 headBase = tip - (Vector3)(direction * 1.5f);

        UnityEditor.Handles.color = new Color(0.3f, 1f, 0.4f, 0.9f);
        UnityEditor.Handles.DrawLine(from, headBase, 6f);
        UnityEditor.Handles.DrawAAConvexPolygon(tip, headBase + (Vector3)(sideways * 1.2f), headBase - (Vector3)(sideways * 1.2f));
    }
#endif
}
