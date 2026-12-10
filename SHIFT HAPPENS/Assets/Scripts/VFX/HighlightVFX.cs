using System.Collections.Generic;
using UnityEngine;

public class HighlightVFX : MonoBehaviour, IHighlightable
{
    [SerializeField] private Color _outlineColor = new Color(1f, 0.45f, 0f, 1f);
    [SerializeField] private Color _taskOutlineColor = new Color(0f, 0.6f, 1f, 1f);
    [SerializeField, Range(0f, 64f)] private float _outlineThickness = 5.5f;
    [SerializeField] private int _outlineSortingOrderOffset = 0;
    [SerializeField] private bool _previewInEditor;
    [SerializeField] private Material _outlineMaterialTemplate;

    private static readonly int _ColorID = Shader.PropertyToID("_OutlineColor");
    private static readonly int _ThicknessID = Shader.PropertyToID("_OutlineThickness");
    private static readonly int _EnabledID = Shader.PropertyToID("_OutlineEnabled");
    private static readonly int _OnlyID = Shader.PropertyToID("_OutlineOnly");
    private static readonly int _UVRectID = Shader.PropertyToID("_SpriteUVRect");
    private static readonly int _BoundsID = Shader.PropertyToID("_SpriteBounds");

    private static readonly Dictionary<Sprite, Vector4> _uvRectCache = new Dictionary<Sprite, Vector4>();
    private static readonly List<HighlightVFX> _activeHighlights = new List<HighlightVFX>();

    private SpriteRenderer _spriteRenderer;
    private SpriteRenderer _outlineRenderer;
    private Sprite _outlineSprite;
    private MaterialPropertyBlock _propertyBlock;
    private bool _isHighlighted;
    private bool _isInRange;
    private bool _isRegistered;
    private IInteractable _interactable;
    private bool _isTask;

    private bool CanShow => _interactable == null || _interactable.CanInteract;
    private Color OutlineColor => _isTask ? _taskOutlineColor : _outlineColor;
    private bool OwnsSprite => _spriteRenderer.gameObject == gameObject;
    private Material OutlineMaterialSource => _outlineMaterialTemplate != null ? _outlineMaterialTemplate : _spriteRenderer.sharedMaterial;

    private void Awake()
    {
        _interactable = GetComponentInParent<IInteractable>(true);
        _isTask = GetComponentInParent<TaskLogic>(true) != null;
    }

    private void OnEnable()
    {
        _isInRange = false;
        _isHighlighted = false;
        UnregisterActive();
        Apply();
    }

    private void OnDisable()
    {
        _isInRange = false;
        _isHighlighted = false;
        UnregisterActive();
        if (_outlineRenderer != null) _outlineRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        UnregisterActive();
        if (_outlineRenderer != null) Destroy(_outlineRenderer.gameObject);
    }

    public void SetHighlighted(bool highlighted)
    {
        _isInRange = highlighted;
        if (_isInRange && isActiveAndEnabled) RegisterActive();
        else UnregisterActive();
        Refresh();
    }

    private void TickActive()
    {
        Refresh();
        if (_isHighlighted && _outlineRenderer != null) SyncOutlineRenderer();
    }

    private void RegisterActive()
    {
        if (_isRegistered || !Application.isPlaying) return;
        _isRegistered = true;
        _activeHighlights.Add(this);
    }

    private void UnregisterActive()
    {
        if (!_isRegistered) return;
        _isRegistered = false;
        _activeHighlights.Remove(this);
    }

    internal static void TickAllActive()
    {
        for (int i = _activeHighlights.Count - 1; i >= 0; i--)
        {
            HighlightVFX item = _activeHighlights[i];
            if (item == null)
            {
                _activeHighlights.RemoveAt(i);
                continue;
            }
            item.TickActive();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _uvRectCache.Clear();
        _activeHighlights.Clear();
    }

    private void Refresh()
    {
        bool show = _isInRange && CanShow;
        if (show == _isHighlighted) return;

        _isHighlighted = show;
        Apply();
    }

    private void Apply()
    {
        if (_spriteRenderer == null) _spriteRenderer = GetComponentInParent<SpriteRenderer>(true);
        if (_spriteRenderer == null) return;

        if (Application.isPlaying) ApplyInPlayMode();
        else if (OwnsSprite) ApplyEditorPreview();
    }

    private void ApplyInPlayMode()
    {
        if (OwnsSprite) _spriteRenderer.SetPropertyBlock(null);

        if (_isHighlighted && _outlineRenderer == null) CreateOutlineRenderer();
        if (_outlineRenderer == null) return;

        _outlineRenderer.enabled = _isHighlighted;
        if (!_isHighlighted) return;

        SyncOutlineRenderer();
        UpdateOutlineProperties();
    }

    private void ApplyEditorPreview()
    {
        if (_propertyBlock == null) _propertyBlock = new MaterialPropertyBlock();

        _spriteRenderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetColor(_ColorID, OutlineColor);
        _propertyBlock.SetFloat(_ThicknessID, _outlineThickness);
        _propertyBlock.SetFloat(_EnabledID, _previewInEditor ? 1f : 0f);
        _propertyBlock.SetFloat(_OnlyID, 0f);
        _propertyBlock.SetVector(_UVRectID, UVRectOf(_spriteRenderer.sprite));
        _propertyBlock.SetVector(_BoundsID, BoundsOf(_spriteRenderer.sprite));
        _spriteRenderer.SetPropertyBlock(_propertyBlock);
    }

    private void UpdateOutlineProperties()
    {
        if (_propertyBlock == null) _propertyBlock = new MaterialPropertyBlock();

        _outlineRenderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetColor(_ColorID, OutlineColor);
        _propertyBlock.SetFloat(_ThicknessID, _outlineThickness);
        _propertyBlock.SetFloat(_EnabledID, 1f);
        _propertyBlock.SetFloat(_OnlyID, 1f);
        _propertyBlock.SetVector(_UVRectID, UVRectOf(_outlineRenderer.sprite));
        _propertyBlock.SetVector(_BoundsID, BoundsOf(_outlineRenderer.sprite));
        _outlineRenderer.SetPropertyBlock(_propertyBlock);
    }

    private static Vector4 UVRectOf(Sprite sprite)
    {
        if (sprite == null) return new Vector4(0f, 0f, 1f, 1f);
        if (_uvRectCache.TryGetValue(sprite, out Vector4 cached)) return cached;

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        Vector2[] uvs = sprite.uv;
        for (int i = 0; i < uvs.Length; i++)
        {
            min = Vector2.Min(min, uvs[i]);
            max = Vector2.Max(max, uvs[i]);
        }
        Vector4 rect = new Vector4(min.x, min.y, max.x, max.y);
        _uvRectCache[sprite] = rect;
        return rect;
    }

    private static Vector4 BoundsOf(Sprite sprite)
    {
        if (sprite == null) return Vector4.zero;

        Bounds bounds = sprite.bounds;
        return new Vector4(bounds.center.x, bounds.center.y, bounds.extents.x, bounds.extents.y);
    }

    private void CreateOutlineRenderer()
    {
        GameObject outline = new GameObject($"{name}_Outline");
        outline.transform.SetParent(_spriteRenderer.transform, false);
        _outlineRenderer = outline.AddComponent<SpriteRenderer>();
        _outlineRenderer.sharedMaterial = OutlineMaterialSource;
        _outlineRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
    }

    private void SyncOutlineRenderer()
    {
        Sprite sprite = _spriteRenderer.sprite;
        if (_outlineRenderer.sprite != sprite) _outlineRenderer.sprite = sprite;
        if (_outlineRenderer.flipX != _spriteRenderer.flipX) _outlineRenderer.flipX = _spriteRenderer.flipX;
        if (_outlineRenderer.flipY != _spriteRenderer.flipY) _outlineRenderer.flipY = _spriteRenderer.flipY;
        if (_outlineRenderer.drawMode != _spriteRenderer.drawMode) _outlineRenderer.drawMode = _spriteRenderer.drawMode;
        if (_outlineRenderer.size != _spriteRenderer.size) _outlineRenderer.size = _spriteRenderer.size;
        if (_outlineRenderer.spriteSortPoint != _spriteRenderer.spriteSortPoint) _outlineRenderer.spriteSortPoint = _spriteRenderer.spriteSortPoint;
        if (_outlineRenderer.sortingLayerID != _spriteRenderer.sortingLayerID) _outlineRenderer.sortingLayerID = _spriteRenderer.sortingLayerID;

        int order = _spriteRenderer.sortingOrder + _outlineSortingOrderOffset;
        if (_outlineRenderer.sortingOrder != order) _outlineRenderer.sortingOrder = order;

        if (_outlineSprite == sprite) return;

        _outlineSprite = sprite;
        UpdateOutlineProperties();
    }

    private void OnValidate()
    {
        Apply();
    }
}
