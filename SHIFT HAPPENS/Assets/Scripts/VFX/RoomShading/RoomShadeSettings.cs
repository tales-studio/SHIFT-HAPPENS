using UnityEngine;

[CreateAssetMenu(fileName = "RoomShadeSettings", menuName = "Shift Happens/Locations/Room Shade Settings")]
public class RoomShadeSettings : ScriptableObject
{
    [SerializeField] private Color color = Color.black;
    [SerializeField, Range(0f, 1f)] private float strength = 0.6f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.3f;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 1000;

    public Color ShadeColor => new Color(color.r, color.g, color.b, strength);
    public float FadeDuration => fadeDuration;
    public int SortingLayerID => SortingLayer.NameToID(sortingLayerName);
    public int SortingOrder => sortingOrder;
}
