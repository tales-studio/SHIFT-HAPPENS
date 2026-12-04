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

    private SpriteRenderer _spriteRenderer;
    private SpriteRenderer _outlineRenderer;
    private Material _outlineMaterial;
    private Sprite _outlineSprite;
    private MaterialPropertyBlock _propertyBlock;
    private bool _isHighlighted;
    private bool _isInRange;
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
        Apply();
    }

    private void OnDisable()
    {
        if (_outlineRenderer != null) _outlineRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (_outlineRenderer != null) Destroy(_outlineRenderer.gameObject);
        if (_outlineMaterial != null) Destroy(_outlineMaterial);
    }

    public void SetHighlighted(bool highlighted)
    {
        _isInRange = highlighted;
        Refresh();
    }

    private void LateUpdate()
    {
        Refresh();
        if (_isHighlighted && _outlineRenderer != null) SyncOutlineRenderer();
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
        UpdateOutlineMaterial();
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

    private void UpdateOutlineMaterial()
    {
        _outlineMaterial.SetColor(_ColorID, OutlineColor);
        _outlineMaterial.SetFloat(_ThicknessID, _outlineThickness);
        _outlineMaterial.SetFloat(_EnabledID, 1f);
        _outlineMaterial.SetFloat(_OnlyID, 1f);
        _outlineMaterial.SetVector(_UVRectID, UVRectOf(_outlineRenderer.sprite));
        _outlineMaterial.SetVector(_BoundsID, BoundsOf(_outlineRenderer.sprite));
    }

    private static Vector4 UVRectOf(Sprite sprite)
    {
        if (sprite == null) return new Vector4(0f, 0f, 1f, 1f);

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Vector2 uv in sprite.uv)
        {
            min = Vector2.Min(min, uv);
            max = Vector2.Max(max, uv);
        }
        return new Vector4(min.x, min.y, max.x, max.y);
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
        _outlineMaterial = new Material(OutlineMaterialSource) { name = $"{name}_OutlineMaterial" };
        _outlineRenderer = outline.AddComponent<SpriteRenderer>();
        _outlineRenderer.sharedMaterial = _outlineMaterial;
        _outlineRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
    }

    private void SyncOutlineRenderer()
    {
        _outlineRenderer.sprite = _spriteRenderer.sprite;
        _outlineRenderer.flipX = _spriteRenderer.flipX;
        _outlineRenderer.flipY = _spriteRenderer.flipY;
        _outlineRenderer.drawMode = _spriteRenderer.drawMode;
        _outlineRenderer.size = _spriteRenderer.size;
        _outlineRenderer.spriteSortPoint = _spriteRenderer.spriteSortPoint;
        _outlineRenderer.sortingLayerID = _spriteRenderer.sortingLayerID;
        _outlineRenderer.sortingOrder = _spriteRenderer.sortingOrder + _outlineSortingOrderOffset;

        if (_outlineSprite == _outlineRenderer.sprite) return;

        _outlineSprite = _outlineRenderer.sprite;
        UpdateOutlineMaterial();
    }

    private void OnValidate()
    {
        Apply();
    }
}
