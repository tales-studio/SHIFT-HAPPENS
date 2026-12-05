using System.Globalization;
using TMPro;
using UnityEngine;
using ShiftHappens.Localization;

public class LocationHudView : MonoBehaviour
{
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private GameObject background;
    [SerializeField, Min(1f)] private float floorSizePercent = 130f;
    [SerializeField, Min(1f)] private float roomSizePercent = 85f;
    [SerializeField, Min(0f)] private float changeFadeDuration = 0.25f;

    private PlayerLocation location;
    private float baseAlpha = 1f;
    private float fadeElapsed = float.MaxValue;

    private Floor ShownFloor => LocationPreview.IsActive ? LocationPreview.Floor : PlayerFloor;
    private Zone ShownRoom => LocationPreview.IsActive ? LocationPreview.Room : PlayerRoom;
    private Floor PlayerFloor => location != null ? location.Floor : null;
    private Zone PlayerRoom => location != null ? location.Room : null;

    private void Start()
    {
        if (locationText != null) baseAlpha = locationText.alpha;
        Translations.Changed += HandleTranslationsChanged;
        LocationPreview.Changed += HandleLocationChanged;

        if (Player.Instance != null) location = Player.Instance.Location;
        if (location != null) location.Changed += HandleLocationChanged;

        Show(false);
    }

    private void OnDestroy()
    {
        if (location != null) location.Changed -= HandleLocationChanged;
        Translations.Changed -= HandleTranslationsChanged;
        LocationPreview.Changed -= HandleLocationChanged;
    }

    private void HandleTranslationsChanged() => Show(false);

    private void HandleLocationChanged() => Show(true);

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
        Floor floor = ShownFloor;
        if (floor == null) return string.Empty;

        string floorLine = Sized(floor.DisplayName, floorSizePercent);
        Zone room = ShownRoom;
        if (room == null) return floorLine;

        return floorLine + "\n" + Sized($"- {room.DisplayName} -", roomSizePercent);
    }

    private static string Sized(string text, float percent)
    {
        return $"<size={percent.ToString("0.##", CultureInfo.InvariantCulture)}%>{text}</size>";
    }
}
