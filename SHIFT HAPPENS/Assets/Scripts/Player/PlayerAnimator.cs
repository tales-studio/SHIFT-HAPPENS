using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement), typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Shift = Animator.StringToHash("Shift");

    [SerializeField] private RuntimeAnimatorController flashlightController;

    private PlayerMovement movement;
    private Animator animator;
    private FlashlightHand flashlightHand;
    private FlashlightBattery flashlightBattery;
    private RuntimeAnimatorController baseController;
    private bool usingFlashlightController;

    private bool ShouldUseFlashlightController =>
        flashlightController != null &&
        (flashlightHand != null
            ? flashlightHand.IsActive
            : flashlightBattery != null && flashlightBattery.IsShown);

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        animator = GetComponent<Animator>();
        baseController = animator.runtimeAnimatorController;
        flashlightHand = GetComponentInChildren<FlashlightHand>(true);
        flashlightBattery = GetComponentInChildren<FlashlightBattery>(true);
    }

    private void LateUpdate()
    {
        SyncController();

        if (!movement.enabled) return;

        Vector2 facing = movement.Facing;
        animator.SetFloat(MoveX, facing.x);
        animator.SetFloat(MoveY, facing.y);
        animator.SetFloat(Speed, movement.CurrentMovement.sqrMagnitude);
        animator.SetBool(Shift, movement.IsSneaking);
    }

    private void SyncController()
    {
        bool wantFlashlight = ShouldUseFlashlightController;
        if (wantFlashlight == usingFlashlightController) return;
        if (!animator.isActiveAndEnabled) return;

        bool initialized = animator.isInitialized;
        AnimatorStateInfo state = initialized ? animator.GetCurrentAnimatorStateInfo(0) : default;
        float moveX = initialized ? animator.GetFloat(MoveX) : movement.Facing.x;
        float moveY = initialized ? animator.GetFloat(MoveY) : movement.Facing.y;
        float speed = initialized ? animator.GetFloat(Speed) : 0f;
        bool shift = initialized && animator.GetBool(Shift);

        usingFlashlightController = wantFlashlight;
        animator.runtimeAnimatorController = wantFlashlight ? flashlightController : baseController;

        animator.SetFloat(MoveX, moveX);
        animator.SetFloat(MoveY, moveY);
        animator.SetFloat(Speed, speed);
        animator.SetBool(Shift, shift);

        if (initialized && state.fullPathHash != 0)
        {
            animator.Play(state.fullPathHash, 0, state.normalizedTime);
        }

        animator.Update(0f);
    }
}
