using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ShiftHappens.Sequences;
using ShiftHappens.UI;
using ShiftHappens.Input;

[DisallowMultipleComponent]
public class PhoneView : MonoBehaviour, ILockable, ISnapshotSource
{
    [SerializeField] private RectTransform body;
    [SerializeField] private Vector2 hiddenPosition = new Vector2(-40f, -720f);
    [SerializeField] private Vector2 shownPosition = new Vector2(-40f, 40f);
    [SerializeField, Min(0f)] private float slideDuration = 0.25f;

    [Header("Sounds")]
    [SerializeField] private SoundId openSound = SoundId.PhoneOpen;
    [SerializeField] private SoundId closeSound = SoundId.PhoneClose;

    [Header("Input")]
    [SerializeField] private InputActionReference toggleAction;

    private GameManager gameManager;
    private Coroutine slideRoutine;
    private readonly LockSet locks = new LockSet();

    public bool IsOpen { get; private set; }
    public LockTarget LockTarget => LockTarget.Phone;
    public bool IsLocked => locks.IsLocked;

    public event Action<bool> OnOpenChanged;

    public void AddLock(object source)
    {
        locks.Add(source);
    }

    public void RemoveLock(object source)
    {
        locks.Remove(source);
    }

    private void Awake()
    {
        body.anchoredPosition = hiddenPosition;
    }

    private void OnEnable()
    {
        toggleAction.AddPerformed(HandleToggle);
        Lockables.Register(this);
    }

    private void OnDisable()
    {
        toggleAction.RemovePerformed(HandleToggle);
        Lockables.Unregister(this);
    }

    private void Start()
    {
        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.OnShiftEnded += HandleShiftEnded;
    }

    private void OnDestroy()
    {
        if (gameManager != null) gameManager.OnShiftEnded -= HandleShiftEnded;
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;

        IsOpen = open;
        AudioServices.Sfx.Play(open ? openSound : closeSound);

        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(Slide(open ? shownPosition : hiddenPosition));

        OnOpenChanged?.Invoke(open);
    }

    public void SetOpenInstantly(bool open)
    {
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = null;
        body.anchoredPosition = open ? shownPosition : hiddenPosition;

        if (IsOpen == open) return;

        IsOpen = open;
        OnOpenChanged?.Invoke(open);
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void HandleToggle(InputAction.CallbackContext context)
    {
        if (IsLocked) return;

        SetOpen(!IsOpen);
    }

    private void HandleShiftEnded(ShiftResult result)
    {
        SetOpen(false);
    }

    private IEnumerator Slide(Vector2 target)
    {
        yield return UITween.Move(body, target, slideDuration);
        slideRoutine = null;
    }

    private sealed class Snapshot : ISnapshot
    {
        private readonly PhoneView phone;
        private readonly bool isOpen;

        public Snapshot(PhoneView phone)
        {
            this.phone = phone;
            isOpen = phone.IsOpen;
        }

        public void Restore()
        {
            if (phone != null) phone.SetOpenInstantly(isOpen);
        }
    }
}
