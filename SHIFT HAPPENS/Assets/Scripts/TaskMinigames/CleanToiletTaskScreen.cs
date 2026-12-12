using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Task screen behaviour for the clean-toilet minigame.
/// The cleaning interaction will call CompleteCleaning when its objective is done.
/// </summary>
[DisallowMultipleComponent]
public sealed class CleanToiletTaskScreen : TaskMinigameBase
{
    [Header("Wiping")]
    [SerializeField] private Image dirtImage;
    [SerializeField] private Image wipeCursor;
    [SerializeField, Min(1f)] private float brushRadius = 48f;
    [SerializeField, Range(0.5f, 1f)] private float completionThreshold = 0.9f;

    [Header("Progress UI")]
    [SerializeField] private TMP_Text progressText;

    [Header("WebGL texture budget")]
    [SerializeField, Min(128)] private int maxRuntimeTextureSide = 1024;

    private Sprite originalDirtSprite;
    private Sprite runtimeDirtSprite;
    private Texture2D runtimeDirtTexture;
    private Color32[] dirtPixels;
    private int totalDirtPixels;
    private int cleanedDirtPixels;
    private bool previousCursorVisible;
    private bool cursorVisibilityCaptured;
    private bool hasPreviousDirtPoint;
    private bool completionTriggered;
    private Vector2 previousDirtPoint;

    public float CleaningProgress => totalDirtPixels == 0 ? 0f : (float)cleanedDirtPixels / totalDirtPixels;

    protected override void OnBegin()
    {
        previousCursorVisible = Cursor.visible;
        cursorVisibilityCaptured = true;

        if (!PrepareDirtTexture())
            return;

        Cursor.visible = false;

        if (wipeCursor != null)
        {
            wipeCursor.raycastTarget = false;
            wipeCursor.gameObject.SetActive(true);
            wipeCursor.transform.SetAsLastSibling();
        }

        UpdateProgressText();
    }

    private void Update()
    {
        if (completionTriggered || runtimeDirtTexture == null || Mouse.current == null)
            return;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        MoveWipeCursor(screenPosition);

        if (!TryGetDirtTexturePoint(screenPosition, out Vector2 currentPoint))
        {
            hasPreviousDirtPoint = false;
            return;
        }

        bool changed = false;
        if (hasPreviousDirtPoint)
            changed = EraseAlongLine(previousDirtPoint, currentPoint);
        else
            changed = EraseAt(currentPoint);

        previousDirtPoint = currentPoint;
        hasPreviousDirtPoint = true;

        if (changed)
        {
            runtimeDirtTexture.SetPixels32(dirtPixels);
            runtimeDirtTexture.Apply(false, false);
            UpdateProgressText();

            if (CleaningProgress >= completionThreshold)
            {
                completionTriggered = true;
                CompleteCleaning();
            }
        }
    }

    private bool PrepareDirtTexture()
    {
        if (dirtImage == null || dirtImage.sprite == null)
        {
            Debug.LogError($"{name}: assign the Dirt Image and its sprite before opening this minigame.", this);
            return false;
        }

        originalDirtSprite = dirtImage.sprite;
        Texture2D sourceTexture = originalDirtSprite.texture;
        if (sourceTexture == null || !sourceTexture.isReadable)
        {
            Debug.LogError($"{name}: the Toilet_Dirt texture must have Read/Write enabled in its import settings.", this);
            return false;
        }

        Rect sourceRect = originalDirtSprite.rect;
        int sourceX = Mathf.RoundToInt(sourceRect.x);
        int sourceY = Mathf.RoundToInt(sourceRect.y);
        int sourceWidth = Mathf.RoundToInt(sourceRect.width);
        int sourceHeight = Mathf.RoundToInt(sourceRect.height);
        int largestSide = Mathf.Max(sourceWidth, sourceHeight);
        float scale = Mathf.Min(1f, (float)maxRuntimeTextureSide / largestSide);
        int runtimeWidth = Mathf.Max(1, Mathf.RoundToInt(sourceWidth * scale));
        int runtimeHeight = Mathf.Max(1, Mathf.RoundToInt(sourceHeight * scale));

        Color32[] sourcePixels = sourceTexture.GetPixels32();
        dirtPixels = DownsampleSprite(sourcePixels, sourceTexture.width, sourceX, sourceY,
            sourceWidth, sourceHeight, runtimeWidth, runtimeHeight);

        runtimeDirtTexture = new Texture2D(runtimeWidth, runtimeHeight, TextureFormat.RGBA32, false, false)
        {
            name = $"{originalDirtSprite.name}_RuntimeClean",
            filterMode = sourceTexture.filterMode,
            wrapMode = TextureWrapMode.Clamp
        };
        runtimeDirtTexture.SetPixels32(dirtPixels);
        runtimeDirtTexture.Apply(false, false);

        Vector2 normalizedPivot = new Vector2(
            originalDirtSprite.pivot.x / sourceWidth,
            originalDirtSprite.pivot.y / sourceHeight);
        float runtimePixelsPerUnit = originalDirtSprite.pixelsPerUnit * runtimeWidth / sourceWidth;
        runtimeDirtSprite = Sprite.Create(runtimeDirtTexture,
            new Rect(0f, 0f, runtimeWidth, runtimeHeight), normalizedPivot, runtimePixelsPerUnit);
        runtimeDirtSprite.name = $"{originalDirtSprite.name}_RuntimeClean";
        dirtImage.sprite = runtimeDirtSprite;

        totalDirtPixels = 0;
        cleanedDirtPixels = 0;
        foreach (Color32 pixel in dirtPixels)
            if (pixel.a > 0) totalDirtPixels++;

        UpdateProgressText();

        if (totalDirtPixels == 0)
        {
            Debug.LogError($"{name}: the Toilet_Dirt sprite contains no visible pixels.", this);
            return false;
        }

        return true;
    }

    private void UpdateProgressText()
    {
        if (progressText != null)
            progressText.text = $"Limpiado: {Mathf.RoundToInt(CleaningProgress * 100f)}%";
    }

    private static Color32[] DownsampleSprite(Color32[] source, int sourceTextureWidth,
        int sourceX, int sourceY, int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
    {
        Color32[] result = new Color32[targetWidth * targetHeight];

        for (int y = 0; y < targetHeight; y++)
        {
            float sourceYPosition = sourceY + ((y + 0.5f) * sourceHeight / targetHeight) - 0.5f;
            int y0 = Mathf.Clamp(Mathf.FloorToInt(sourceYPosition), sourceY, sourceY + sourceHeight - 1);
            int y1 = Mathf.Min(y0 + 1, sourceY + sourceHeight - 1);
            float yLerp = Mathf.Clamp01(sourceYPosition - Mathf.Floor(sourceYPosition));

            for (int x = 0; x < targetWidth; x++)
            {
                float sourceXPosition = sourceX + ((x + 0.5f) * sourceWidth / targetWidth) - 0.5f;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(sourceXPosition), sourceX, sourceX + sourceWidth - 1);
                int x1 = Mathf.Min(x0 + 1, sourceX + sourceWidth - 1);
                float xLerp = Mathf.Clamp01(sourceXPosition - Mathf.Floor(sourceXPosition));

                Color top = Color.Lerp(source[y0 * sourceTextureWidth + x0], source[y0 * sourceTextureWidth + x1], xLerp);
                Color bottom = Color.Lerp(source[y1 * sourceTextureWidth + x0], source[y1 * sourceTextureWidth + x1], xLerp);
                result[y * targetWidth + x] = Color.Lerp(top, bottom, yLerp);
            }
        }

        return result;
    }

    private bool TryGetDirtTexturePoint(Vector2 screenPosition, out Vector2 texturePoint)
    {
        texturePoint = default;
        Canvas canvas = dirtImage.canvas;
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        RectTransform dirtRect = dirtImage.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dirtRect, screenPosition, camera, out Vector2 localPoint))
            return false;

        Rect drawRect = GetDrawRect(dirtImage, runtimeDirtSprite);
        if (!drawRect.Contains(localPoint))
            return false;

        float u = Mathf.InverseLerp(drawRect.xMin, drawRect.xMax, localPoint.x);
        float v = Mathf.InverseLerp(drawRect.yMin, drawRect.yMax, localPoint.y);
        texturePoint = new Vector2(u * (runtimeDirtTexture.width - 1), v * (runtimeDirtTexture.height - 1));
        return true;
    }

    private static Rect GetDrawRect(Image image, Sprite sprite)
    {
        Rect rect = image.rectTransform.rect;
        if (!image.preserveAspect || sprite.rect.height <= 0f)
            return rect;

        float spriteAspect = sprite.rect.width / sprite.rect.height;
        float rectAspect = rect.width / rect.height;
        if (rectAspect > spriteAspect)
        {
            float width = rect.height * spriteAspect;
            rect.xMin += (rect.width - width) * 0.5f;
            rect.width = width;
        }
        else
        {
            float height = rect.width / spriteAspect;
            rect.yMin += (rect.height - height) * 0.5f;
            rect.height = height;
        }

        return rect;
    }

    private void MoveWipeCursor(Vector2 screenPosition)
    {
        if (wipeCursor == null || !(wipeCursor.transform.parent is RectTransform cursorParent))
            return;

        Canvas canvas = wipeCursor.canvas;
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                cursorParent, screenPosition, camera, out Vector2 localPoint))
            wipeCursor.rectTransform.anchoredPosition = localPoint;
    }

    private bool EraseAlongLine(Vector2 from, Vector2 to)
    {
        float pixelRadius = brushRadius * runtimeDirtTexture.width / GetDrawRect(dirtImage, runtimeDirtSprite).width;
        float spacing = Mathf.Max(1f, pixelRadius * 0.35f);
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / spacing));
        bool changed = false;

        for (int step = 0; step <= steps; step++)
            changed |= EraseAt(Vector2.Lerp(from, to, (float)step / steps));

        return changed;
    }

    private bool EraseAt(Vector2 center)
    {
        Rect drawRect = GetDrawRect(dirtImage, runtimeDirtSprite);
        float radiusX = Mathf.Max(1f, brushRadius * runtimeDirtTexture.width / drawRect.width);
        float radiusY = Mathf.Max(1f, brushRadius * runtimeDirtTexture.height / drawRect.height);
        int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radiusX));
        int maxX = Mathf.Min(runtimeDirtTexture.width - 1, Mathf.CeilToInt(center.x + radiusX));
        int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radiusY));
        int maxY = Mathf.Min(runtimeDirtTexture.height - 1, Mathf.CeilToInt(center.y + radiusY));
        bool changed = false;

        for (int y = minY; y <= maxY; y++)
        {
            float normalizedY = (y - center.y) / radiusY;
            for (int x = minX; x <= maxX; x++)
            {
                float normalizedX = (x - center.x) / radiusX;
                if (normalizedX * normalizedX + normalizedY * normalizedY > 1f)
                    continue;

                int index = y * runtimeDirtTexture.width + x;
                if (dirtPixels[index].a == 0)
                    continue;

                dirtPixels[index].a = 0;
                cleanedDirtPixels++;
                changed = true;
            }
        }

        return changed;
    }

    private void OnDestroy()
    {
        if (cursorVisibilityCaptured)
            Cursor.visible = previousCursorVisible;

        if (dirtImage != null && originalDirtSprite != null)
            dirtImage.sprite = originalDirtSprite;

        if (runtimeDirtSprite != null)
            Destroy(runtimeDirtSprite);
        if (runtimeDirtTexture != null)
            Destroy(runtimeDirtTexture);
    }

    /// <summary>
    /// Completes the task and closes the shared task overlay.
    /// Called automatically when the erased area reaches the completion threshold.
    /// </summary>
    public void CompleteCleaning()
    {
        CompleteTask();
    }

    /// <summary>
    /// Closes the screen and leaves the task active.
    /// </summary>
    public void CancelCleaning()
    {
        CancelTask();
    }
}
