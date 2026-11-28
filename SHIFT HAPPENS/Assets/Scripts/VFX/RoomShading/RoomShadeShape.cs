using UnityEngine;

public class RoomShadeShape : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(10f, 10f);

    public Rect Bounds => new Rect((Vector2)transform.position - size * 0.5f, size);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(transform.position, size);
    }
}
