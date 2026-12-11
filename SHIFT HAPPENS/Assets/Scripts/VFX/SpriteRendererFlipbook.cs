using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteRendererFlipbook : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.1f)] private float framesPerSecond = 3f;

    private SpriteRenderer spriteRenderer;
    private int frameIndex;
    private float timer;

    private bool HasFrames => frames != null && frames.Length > 0;
    private float FrameDuration => 1f / framesPerSecond;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        frameIndex = 0;
        timer = 0f;
        ShowFrame();
    }

    private void Update()
    {
        if (frames == null || frames.Length < 2) return;

        timer += Time.deltaTime;
        while (timer >= FrameDuration)
        {
            timer -= FrameDuration;
            frameIndex = (frameIndex + 1) % frames.Length;
            ShowFrame();
        }
    }

    private void ShowFrame()
    {
        if (HasFrames) spriteRenderer.sprite = frames[frameIndex];
    }
}
