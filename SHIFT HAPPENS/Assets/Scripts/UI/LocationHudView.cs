using System.Globalization;
using TMPro;
using UnityEngine;
using ShiftHappens.Localization;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;

public class LocationHudView : MonoBehaviour
{
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private GameObject background;
    [SerializeField, Min(1f)] private float floorSizePercent = 130f;
    [SerializeField, Min(1f)] private float roomSizePercent = 85f;
    [SerializeField, Min(0f)] private float changeFadeDuration = 0.25f;

    private SpaceTracker tracker;
    private float baseAlpha = 1f;
    private float fadeElapsed = float.MaxValue;

    private FloorId ShownFloor => LocationPreview.IsActive ? LocationPreview.Floor : PlayerFloor;
    private SpaceId ShownSpace => LocationPreview.IsActive ? LocationPreview.Space : PlayerSpace;
    private FloorId PlayerFloor => tracker != null ? tracker.Floor : FloorId.None;
    private SpaceId PlayerSpace => tracker != null ? tracker.Space : SpaceId.None;

    private void Start()
    {
        if (locationText != null) baseAlpha = locationText.alpha;
        Translations.Changed += HandleTranslationsChanged;
        LocationPreview.Changed += HandleLocationChanged;

        if (Player.Instance != null) tracker = Player.Instance.Tracker;
        if (tracker != null) tracker.Changed += HandleSpaceChanged;

        Show(false);
    }

    private void OnDestroy()
    {
        if (tracker != null) tracker.Changed -= HandleSpaceChanged;
        Translations.Changed -= HandleTranslationsChanged;
        LocationPreview.Changed -= HandleLocationChanged;
    }

    private void HandleTranslationsChanged() => Show(false);

    private void HandleLocationChanged() => Show(true);

    private void HandleSpaceChanged(SpaceChange change) => Show(true);

    private void Update()
    {
        if (locationText == null || fadeElapsed >= changeFadeDuration) return;

        fadeElapsed += Time.unscaledDeltaTime;
        locationText.alpha = baseAlpha * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fadeElapsed / changeFadeDuration));
    }

    private void Show(bool animate)
    {
        if (locationText == null) return;

        string text = Format();
        locationText.text = text;
        if (background != null) background.SetActive(!string.IsNullOrEmpty(text));

        if (animate && changeFadeDuration > 0f)
        {
            fadeElapsed = 0f;
            locationText.alpha = 0f;
            return;
        }

        fadeElapsed = float.MaxValue;
        locationText.alpha = baseAlpha;
    }

    private string Format()
    {
        FloorId floor = ShownFloor;
        if (!floor.IsValid) return string.Empty;

        string floorLine = Sized(SpaceNames.Floor(floor), floorSizePercent);
        SpaceId space = ShownSpace;
        if (!space.IsValid || !LocationServices.IsAvailable || LocationServices.Map.IsHallway(space)) return floorLine;

        return floorLine + "\n" + Sized($"- {SpaceNames.Of(space)} -", roomSizePercent);
    }

    private static string Sized(string text, float percent)
    {
        return $"<size={percent.ToString("0.##", CultureInfo.InvariantCulture)}%>{text}</size>";
    }
}
