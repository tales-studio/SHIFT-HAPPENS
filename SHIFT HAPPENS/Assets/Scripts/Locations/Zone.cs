using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

[DisallowMultipleComponent]
public class Zone : MonoBehaviour
{
    [SerializeField] private LocalizedString displayName;
    [SerializeField] private bool shadeWithHallway;

    private RoomShape[] shapes = new RoomShape[0];

    public string DisplayName => Translations.GetOr(displayName, name);
    public Floor Floor { get; private set; }
    public bool ShadesWithHallway => shadeWithHallway;

    private void Awake()
    {
        Floor = GetComponentInParent<Floor>();
        shapes = GetComponentsInChildren<RoomShape>(true);

        if (Floor == null) Debug.LogWarning($"{name}: this Zone is not under a Floor.", this);
        if (shapes.Length == 0) Debug.LogWarning($"{name}: this Zone has no RoomShape children.", this);
    }

    private void OnEnable() => Locations.Register(this);

    private void OnDisable() => Locations.Unregister(this);

    public bool Contains(Vector2 point)
    {
        foreach (RoomShape shape in shapes)
        {
            if (shape.Bounds.Contains(point)) return true;
        }

        return false;
    }

    public List<Rect> ShapeRects()
    {
        List<Rect> rects = new List<Rect>();
        foreach (RoomShape shape in shapes)
        {
            rects.Add(shape.Bounds);
        }

        return rects;
    }
}
