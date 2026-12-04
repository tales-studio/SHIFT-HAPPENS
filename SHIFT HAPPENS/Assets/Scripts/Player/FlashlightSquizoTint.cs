using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class FlashlightSquizoTint : MonoBehaviour
{
    [SerializeField] private Color squizoColor = new Color(1f, 0.1f, 0.1f, 1f);

    private Light2D[] beams;
    private Color[] normalColors;
    private RealityDirector director;

    private static Vector2 PlayerPosition => Player.Instance != null ? (Vector2)Player.Instance.Position : Vector2.zero;

    private void Awake()
    {
        beams = GetComponentsInChildren<Light2D>(true);
        normalColors = new Color[beams.Length];

        for (int i = 0; i < beams.Length; i++)
        {
            normalColors[i] = beams[i].color;
        }
    }

    private void Start()
    {
        director = FindFirstObjectByType<RealityDirector>();
        if (director != null) director.Ticked += Refresh;
    }

    private void OnDestroy()
    {
        if (director != null) director.Ticked -= Refresh;
    }

    private void Refresh()
    {
        bool squizo = InSquizoRoom();

        for (int i = 0; i < beams.Length; i++)
        {
            beams[i].color = squizo ? squizoColor : normalColors[i];
        }
    }

    private bool InSquizoRoom()
    {
        RealityRegion room = director.RegionAt(PlayerPosition);
        return room != null && room.Layer == RealityLayer.Squizo;
    }
}
