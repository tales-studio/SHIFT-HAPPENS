using System.Collections.Generic;
using UnityEngine;

public class HighlightVFX : MonoBehaviour, IHighlightable
{
    [SerializeField] private Color _outlineColor = Color.white;
    [SerializeField] private Color _taskOutlineColor = new Color(0f, 0.6f, 1f, 1f);
    [SerializeField] private bool _darkVariant;
    [SerializeField] private Color _darkOutlineColor = new Color(0.12f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color _darkTaskOutlineColor = new Color(0f, 0.22f, 0.5f, 1f);
    [SerializeField] private Color _darkSweepColor = Color.black;
    [SerializeField, Range(0f, 64f)] private float _outlineThickness = 9f;
    [SerializeField] private int _outlineSortingOrderOffset = 0;
    [SerializeField] private Material _outlineMaterialTemplate;

    private static readonly int _ColorID = Shader.PropertyToID("_OutlineColor");
    private static readonly int _SweepColorID = Shader.PropertyToID("_SweepColor");
    private static readonly int _ThicknessID = Shader.PropertyToID("_OutlineThickness");
    private static readonly int _EnabledID = Shader.PropertyToID("_OutlineEnabled");
    private static readonly int _OnlyID = Shader.PropertyToID("_OutlineOnly");
    private static readonly int _UVRectID = Shader.PropertyToID("_SpriteUVRect");
    private static readonly int _BoundsID = Shader.PropertyToID("_SpriteBounds");

    private readonly struct OutlineMaterialKey : System.IEquatable<OutlineMaterialKey>
    {
        public readonly Material Source;
        public readonly Sprite Sprite;
        public readonly Color32 Color;
        public readonly Color32 SweepColor;
        public readonly int ThicknessKey;

        public OutlineMaterialKey(Material source, Sprite sprite, Color color, Color sweepColor, float thickness)
        {
            Source = source;
            Sprite = sprite;
            Color = color;
            SweepColor = sweepColor;
            ThicknessKey = Mathf.RoundToInt(thickness * 100f);
        }

        public bool Equals(OutlineMaterialKey other)
        {
            return Source == other.Source
                && Sprite == other.Sprite
                && Color.r == other.Color.r
                && Color.g == other.Color.g
                && Color.b == other.Color.b
                && Color.a == other.Color.a
                && SweepColor.r == other.SweepColor.r
                && SweepColor.g == other.SweepColor.g
                && SweepColor.b == other.SweepColor.b
                && SweepColor.a == other.SweepColor.a
                && ThicknessKey == other.ThicknessKey;
        }

        public override bool Equals(object obj) => obj is OutlineMaterialKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Source != null ? Source.GetHashCode() : 0;
                hash = (hash * 397) ^ (Sprite != null ? Sprite.GetHashCode() : 0);
                hash = (hash * 397) ^ (Color.r | (Color.g << 8) | (Color.b << 16) | (Color.a << 24));
                hash = (hash * 397) ^ (SweepColor.r | (SweepColor.g << 8) | (SweepColor.b << 16) | (SweepColor.a << 24));
                hash = (hash * 397) ^ ThicknessKey;
                return hash;
            }
        }
    }

    private static readonly Dictionary<Sprite, Vector4> _uvRectCache = new Dictionary<Sprite, Vector4>();
    private static readonly Dictionary<OutlineMaterialKey, Material> _outlineMaterialCache = new Dictionary<OutlineMaterialKey, Material>();
    private static readonly List<HighlightVFX> _activeHighlights = new List<HighlightVFX>();

    private SpriteRenderer _spriteRenderer;
    private SpriteRenderer _outlineRenderer;
    private Sprite _outlineSprite;
    private bool _isHighlighted;
    private bool _isInRange;
    private bool _isRegistered;
    private IInteractable _interactable;
    private bool _isTask;

    private bool CanShow => _interactable == null || _interactable.CanInteract;
    private bool UseDark => _darkVariant;
    private Color OutlineColor => _isTask
        ? (UseDark ? _darkTaskOutlineColor : _taskOutlineColor)
        : (UseDark ? _darkOutlineColor : _outlineColor);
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
        _outlineMaterialCache.Clear();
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
        else if (OwnsSprite) _spriteRenderer.SetPropertyBlock(null);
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

    private void UpdateOutlineProperties()
    {
        Material source = OutlineMaterialSource;
        Sprite sprite = _outlineRenderer.sprite;
        if (source == null) return;

        Color sweepColor = SweepColorFor(source);
        OutlineMaterialKey key = new OutlineMaterialKey(source, sprite, OutlineColor, sweepColor, _outlineThickness);
        if (!_outlineMaterialCache.TryGetValue(key, out Material cached) || cached == null)
        {
            cached = new Material(source) { name = $"{source.name}_Outline_{(sprite != null ? sprite.name : "None")}" };
            cached.SetColor(_ColorID, OutlineColor);
            cached.SetColor(_SweepColorID, sweepColor);
            cached.SetFloat(_ThicknessID, _outlineThickness);
            cached.SetFloat(_EnabledID, 1f);
            cached.SetFloat(_OnlyID, 1f);
            cached.SetVector(_UVRectID, UVRectOf(sprite));
            cached.SetVector(_BoundsID, BoundsOf(sprite));
            _outlineMaterialCache[key] = cached;
        }

        if (_outlineRenderer.sharedMaterial != cached) _outlineRenderer.sharedMaterial = cached;
    }

    private Color SweepColorFor(Material source)
    {
        if (UseDark) return _darkSweepColor;
        return source != null && source.HasProperty(_SweepColorID) ? source.GetColor(_SweepColorID) : Color.white;
    }

    private static Vector4 UVRectOf(Sprite sprite)
    {
        if (sprite == null) return new Vector4(0f, 0f, 1f, 1f);
        if (Application.isPlaying && _uvRectCache.TryGetValue(sprite, out Vector4 cached)) return cached;

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        Vector2[] uvs = sprite.uv;
        for (int i = 0; i < uvs.Length; i++)
        {
            min = Vector2.Min(min, uvs[i]);
            max = Vector2.Max(max, uvs[i]);
        }
        Vector4 rect = new Vector4(min.x, min.y, max.x, max.y);
        if (Application.isPlaying) _uvRectCache[sprite] = rect;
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
