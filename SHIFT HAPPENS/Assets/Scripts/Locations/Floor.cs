using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

[DisallowMultipleComponent]
public class Floor : MonoBehaviour
{
    [SerializeField] private BuildingFloor floor;
    [SerializeField] private LocalizedString displayName;
    [SerializeField] private Vector2 size = new Vector2(10f, 10f);

    public BuildingFloor Value => floor;
    public string DisplayName => Translations.GetOr(displayName, floor.ToString());
    public Rect Bounds => new Rect((Vector2)transform.position - size * 0.5f, size);

    public bool Contains(Vector2 point) => Bounds.Contains(point);

    private void OnEnable() => Locations.Register(this);

    private void OnDisable() => Locations.Unregister(this);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireCube(transform.position, size);
    }
}
