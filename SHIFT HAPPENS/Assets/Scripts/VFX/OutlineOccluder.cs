using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class OutlineOccluder : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _alphaCutoff = 0.2f;

    private SpriteRenderer _spriteRenderer;
    private SpriteMask _mask;
    private Sprite _lastSprite;
    private bool _lastEnabled;
    private bool _lastFlipX;
    private bool _lastFlipY;
    private bool _initialized;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();

        GameObject maskObject = new GameObject($"{name}_OutlineMask");
        maskObject.transform.SetParent(transform, false);
        _mask = maskObject.AddComponent<SpriteMask>();
        _mask.alphaCutoff = _alphaCutoff;
    }

    private void OnEnable()
    {
        _initialized = false;
        if (_mask != null) _mask.enabled = true;
    }

    private void OnDisable()
    {
        if (_mask != null) _mask.enabled = false;
    }

    private void LateUpdate()
    {
        Sprite sprite = _spriteRenderer.sprite;
        bool isEnabled = _spriteRenderer.enabled;
        bool flipX = _spriteRenderer.flipX;
        bool flipY = _spriteRenderer.flipY;

        if (!_initialized || sprite != _lastSprite)
        {
            _lastSprite = sprite;
            _mask.sprite = sprite;
        }

        if (!_initialized || isEnabled != _lastEnabled)
        {
            _lastEnabled = isEnabled;
            _mask.enabled = isEnabled;
        }

        if (!_initialized || flipX != _lastFlipX || flipY != _lastFlipY)
        {
            _lastFlipX = flipX;
            _lastFlipY = flipY;
            _mask.transform.localScale = new Vector3(
                flipX ? -1f : 1f,
                flipY ? -1f : 1f,
                1f);
        }

        _initialized = true;
    }
}
