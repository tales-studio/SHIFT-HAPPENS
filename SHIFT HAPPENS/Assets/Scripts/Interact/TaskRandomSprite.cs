using UnityEngine;

public class TaskRandomSprite : MonoBehaviour
{
    [SerializeField] private TaskLogic task;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] sprites = new Sprite[0];

    private ShuffleBag<Sprite> bag;

    private bool HasSprites => sprites != null && sprites.Length > 0;

    private void Awake()
    {
        if (HasSprites) bag = new ShuffleBag<Sprite>(sprites);
    }

    private void Reset()
    {
        task = GetComponent<TaskLogic>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
    }

    private void OnEnable()
    {
        if (task == null || spriteRenderer == null)
        {
            Debug.LogWarning($"{name}: TaskRandomSprite is missing its Task or Sprite Renderer reference.", this);
            return;
        }

        task.ActiveChanged += HandleActiveChanged;
    }

    private void Start()
    {
        if (task != null && !task.isActive) PickNext();
    }

    private void OnDisable()
    {
        if (task != null)
            task.ActiveChanged -= HandleActiveChanged;
    }

    private void HandleActiveChanged(bool active)
    {
        if (!active) PickNext();
    }

    private void PickNext()
    {
        if (spriteRenderer == null || bag == null) return;
        if (!bag.TryGetNext(AnySprite, out Sprite next)) return;

        bag.MarkUsed(next);
        spriteRenderer.sprite = next;
    }

    private static bool AnySprite(Sprite sprite) => sprite != null;
}
