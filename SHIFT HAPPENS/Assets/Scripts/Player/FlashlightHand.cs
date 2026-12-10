using UnityEngine;

[DisallowMultipleComponent]
public class FlashlightHand : MonoBehaviour
{
    private enum ArmPose { Right, Left, Front, Back }

    [SerializeField] private SpriteRenderer hand;

    [Header("Arm Sprites")]
    [SerializeField] private Sprite rightSprite;
    [SerializeField] private Sprite leftSprite;
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite backSprite;

    [Header("Shoulder Anchors")]
    [SerializeField] private Vector2 frontShoulder = new Vector2(-0.80f, 4.55f);
    [SerializeField] private Vector2 backShoulder = new Vector2(0.80f, 4.56f);
    [SerializeField] private Vector2 rightShoulder = new Vector2(-0.74f, 4.35f);
    [SerializeField] private Vector2 leftShoulder = new Vector2(-0.35f, 4.35f);
    [SerializeField] private Vector2 verticalSneakOffset = new Vector2(0f, -0.10f);
    [SerializeField] private Vector2 sideSneakOffset = new Vector2(-0.10f, -0.35f);

    [Header("Lens Distances")]
    [SerializeField, Min(0f)] private float sideLensDistance = 3.035f;
    [SerializeField, Min(0f)] private float frontLensDistance = 0.65f;
    [SerializeField, Min(0f)] private float backLensDistance = 1.01f;
    [SerializeField] private float backSpriteAngleOffset = 25.6f;

    [Header("Foreshortened Aim Cones")]
    [SerializeField, Range(0f, 60f)] private float frontConeHalfAngle = 25f;
    [SerializeField, Range(0f, 60f)] private float backConeHalfAngle = 25f;
    [SerializeField, Range(0f, 15f)] private float coneHysteresis = 3f;

    [Header("Rendering")]
    [SerializeField] private int frontSortingOrder = 1;
    [SerializeField] private int backSortingOrder = -1;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;

    private FlashlightBattery battery;
    private PlayerMovement movement;
    private ArmPose currentPose = ArmPose.Right;
    private float handAlpha = -1f;
    private Vector3 lastLocalPosition = new Vector3(float.NaN, float.NaN, float.NaN);
    private int lastSortingOrder = int.MinValue;
    private Sprite lastSprite;
    private bool lastFlipX;
    private float lastHandAngle = float.NaN;

    private Vector2 AimDirection => transform.localRotation * Vector3.up;
    private Vector2 Facing => movement != null ? movement.Facing : Vector2.down;
    private bool IsSide => Mathf.Abs(Facing.x) > Mathf.Abs(Facing.y);
    private bool IsRight => IsSide && Facing.x > 0f;
    private bool IsLeft => IsSide && Facing.x <= 0f;
    private bool IsBack => !IsSide && Facing.y > 0f;
    private bool IsShown => battery == null || battery.IsShown;

    public bool IsActive => IsShown || handAlpha > 0f;
    public Vector2 AimOrigin => transform.parent != null ? (Vector2)transform.parent.TransformPoint(Shoulder) : Shoulder;

    private Vector2 BaseShoulder => IsSide ? (IsRight ? rightShoulder : leftShoulder) : IsBack ? backShoulder : frontShoulder;
    private Vector2 SneakOffset => movement == null || !movement.IsSneaking
        ? Vector2.zero
        : IsSide
            ? new Vector2(IsRight ? sideSneakOffset.x : -sideSneakOffset.x, sideSneakOffset.y)
            : verticalSneakOffset;
    private Vector2 Shoulder => BaseShoulder + SneakOffset;

    private void Awake()
    {
        battery = GetComponent<FlashlightBattery>();
        movement = GetComponentInParent<PlayerMovement>();
        if (hand != null)
        {
            lastFlipX = hand.flipX;
            ApplyAlpha(IsShown ? 1f : 0f);
        }
    }

    private void LateUpdate()
    {
        Vector2 aim = AimDirection;
        Vector2 shoulder = Shoulder;
        ArmPose pose = ResolvePose(aim);
        currentPose = pose;

        float lensDistance = LensDistanceFor(pose);
        Vector2 targetPos2D = shoulder + aim * lensDistance;
        Vector3 targetPos = new Vector3(targetPos2D.x, targetPos2D.y, 0f);
        if ((targetPos - lastLocalPosition).sqrMagnitude > 0.000001f || float.IsNaN(lastLocalPosition.x))
        {
            lastLocalPosition = targetPos;
            transform.localPosition = targetPos;
        }
        if (hand == null) return;

        ApplyPoseVisuals(pose, shoulder);
        FadeHand(Time.deltaTime);

        bool isBehind = IsBack || IsLeft || (!IsRight && pose == ArmPose.Back);
        int order = isBehind ? backSortingOrder : frontSortingOrder;
        if (order != lastSortingOrder)
        {
            lastSortingOrder = order;
            hand.sortingOrder = order;
        }
    }

    private ArmPose ResolvePose(Vector2 aim)
    {
        if (frontSprite != null && frontConeHalfAngle > 0f)
        {
            float frontLimit = currentPose == ArmPose.Front
                ? Mathf.Min(89f, frontConeHalfAngle + coneHysteresis)
                : frontConeHalfAngle;
            if (-aim.y >= Mathf.Cos(frontLimit * Mathf.Deg2Rad)) return ArmPose.Front;
        }

        if (backSprite != null && backConeHalfAngle > 0f)
        {
            float backLimit = currentPose == ArmPose.Back
                ? Mathf.Min(89f, backConeHalfAngle + coneHysteresis)
                : backConeHalfAngle;
            if (aim.y >= Mathf.Cos(backLimit * Mathf.Deg2Rad)) return ArmPose.Back;
        }

        return aim.x >= 0f ? ArmPose.Right : ArmPose.Left;
    }

    private float LensDistanceFor(ArmPose pose)
    {
        switch (pose)
        {
            case ArmPose.Front: return frontLensDistance;
            case ArmPose.Back: return backLensDistance;
            default: return sideLensDistance;
        }
    }

    private void ApplyPoseVisuals(ArmPose pose, Vector2 shoulder)
    {
        Sprite sprite;
        bool flipX;
        float localAngle;

        switch (pose)
        {
            case ArmPose.Front:
                sprite = frontSprite;
                flipX = false;
                localAngle = 180f;
                break;

            case ArmPose.Back:
                bool mirrorBack = shoulder.x < 0f;
                sprite = backSprite;
                flipX = mirrorBack;
                localAngle = mirrorBack ? -backSpriteAngleOffset : backSpriteAngleOffset;
                break;

            case ArmPose.Left:
                sprite = leftSprite != null ? leftSprite : rightSprite;
                flipX = false;
                localAngle = -90f;
                break;

            default:
                sprite = rightSprite != null ? rightSprite : leftSprite;
                flipX = false;
                localAngle = 90f;
                break;
        }

        if (sprite != null && sprite != lastSprite)
        {
            lastSprite = sprite;
            hand.sprite = sprite;
        }

        if (flipX != lastFlipX)
        {
            lastFlipX = flipX;
            hand.flipX = flipX;
        }

        if (!Mathf.Approximately(localAngle, lastHandAngle))
        {
            lastHandAngle = localAngle;
            hand.transform.localRotation = Quaternion.Euler(0f, 0f, localAngle);
        }
    }

    private void FadeHand(float seconds)
    {
        float current = handAlpha < 0f ? 0f : handAlpha;
        float target = IsShown ? 1f : 0f;
        float next = Mathf.MoveTowards(current, target, seconds / fadeDuration);
        if (Mathf.Approximately(next, handAlpha)) return;

        ApplyAlpha(next);
    }

    private void ApplyAlpha(float alpha)
    {
        handAlpha = alpha;
        Color color = hand.color;
        color.a = handAlpha;
        hand.color = color;
        hand.enabled = handAlpha > 0f;
    }
}
