using UnityEngine;

[DisallowMultipleComponent]
public class FlashlightHand : MonoBehaviour
{
    [SerializeField] private SpriteRenderer hand;
    [SerializeField] private Vector2 frontWrist = new Vector2(0.92f, 3.17f);
    [SerializeField] private Vector2 backWrist = new Vector2(-0.92f, 3.17f);
    [SerializeField] private Vector2 rightWrist = new Vector2(-0.82f, 3.08f);
    [SerializeField, Min(0f)] private float lensDistance = 1.825f;
    [SerializeField] private int frontSortingOrder = 1;
    [SerializeField] private int backSortingOrder = -1;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;

    private FlashlightBattery battery;
    private PlayerMovement movement;
    private float handAlpha = -1f;
    private Vector3 lastLocalPosition = new Vector3(float.NaN, float.NaN, float.NaN);
    private int lastSortingOrder = int.MinValue;

    private Vector2 AimDirection => transform.localRotation * Vector3.up;
    private Vector2 Facing => movement != null ? movement.Facing : Vector2.down;
    private bool IsSide => Mathf.Abs(Facing.x) > Mathf.Abs(Facing.y);
    private bool IsBack => !IsSide && Facing.y > 0f;
    private bool IsShown => battery == null || battery.IsShown;
    public Vector2 AimOrigin => transform.parent != null ? (Vector2)transform.parent.TransformPoint(Wrist) : Wrist;

    private Vector2 LeftWrist => new Vector2(-rightWrist.x, rightWrist.y);
    private Vector2 SideWrist => Facing.x > 0f ? rightWrist : LeftWrist;
    private Vector2 Wrist => IsSide ? SideWrist : IsBack ? backWrist : frontWrist;

    private void Awake()
    {
        battery = GetComponent<FlashlightBattery>();
        movement = GetComponentInParent<PlayerMovement>();
    }

    private void LateUpdate()
    {
        Vector2 targetPos2D = Wrist + AimDirection * lensDistance;
        Vector3 targetPos = new Vector3(targetPos2D.x, targetPos2D.y, 0f);
        if ((targetPos - lastLocalPosition).sqrMagnitude > 0.000001f || float.IsNaN(lastLocalPosition.x))
        {
            lastLocalPosition = targetPos;
            transform.localPosition = targetPos;
        }
        if (hand == null) return;

        FadeHand(Time.deltaTime);
        int order = IsBack ? backSortingOrder : frontSortingOrder;
        if (order != lastSortingOrder)
        {
            lastSortingOrder = order;
            hand.sortingOrder = order;
        }
    }

    private void FadeHand(float seconds)
    {
        float current = handAlpha < 0f ? 0f : handAlpha;
        float target = IsShown ? 1f : 0f;
        float next = Mathf.MoveTowards(current, target, seconds / fadeDuration);
        if (Mathf.Approximately(next, handAlpha)) return;

        handAlpha = next;
        Color color = hand.color;
        color.a = handAlpha;
        hand.color = color;
        hand.enabled = handAlpha > 0f;
    }
}
