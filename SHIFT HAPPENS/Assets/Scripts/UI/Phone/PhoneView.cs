using System;
using UnityEngine;
using ShiftHappens.Sequences;
using ShiftHappens.UI;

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

    private IShiftFlowEvents shiftFlow;
    private IHudInput hud;
    private TweenHandle slideTween;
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
        UIServices.Changed += BindServices;
        BindServices();
        Lockables.Register(this);
    }

    private void OnDisable()
    {
        UIServices.Changed -= BindServices;
        UnbindHud();
        Lockables.Unregister(this);

        if (slideTween.IsActive)
        {
            slideTween.Cancel();
            body.anchoredPosition = IsOpen ? shownPosition : hiddenPosition;
        }
    }

    private void OnDestroy()
    {
        UnbindShiftFlow();
    }

    private void BindServices()
    {
        BindHud(UIServices.Hud);
        BindShiftFlow(UIServices.ShiftFlow);
    }

    private void BindHud(IHudInput source)
    {
        if (ReferenceEquals(hud, source)) return;

        UnbindHud();
        hud = source;
        if (hud != null) hud.PhoneToggled += HandleToggle;
    }

    private void UnbindHud()
    {
        if (hud == null) return;

        hud.PhoneToggled -= HandleToggle;
        hud = null;
    }

    private void BindShiftFlow(IShiftFlowEvents source)
    {
        if (ReferenceEquals(shiftFlow, source)) return;

        UnbindShiftFlow();
        shiftFlow = source;
        if (shiftFlow != null) shiftFlow.OnShiftEnded += HandleShiftEnded;
    }

    private void UnbindShiftFlow()
    {
        if (shiftFlow == null) return;

        shiftFlow.OnShiftEnded -= HandleShiftEnded;
        shiftFlow = null;
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;

        IsOpen = open;
        AudioServices.Sfx.Play(open ? openSound : closeSound);

        slideTween.Cancel();
        slideTween = UITween.Move(body, open ? shownPosition : hiddenPosition, slideDuration);

        OnOpenChanged?.Invoke(open);
    }

    public void SetOpenInstantly(bool open)
    {
        slideTween.Cancel();
        body.anchoredPosition = open ? shownPosition : hiddenPosition;

        if (IsOpen == open) return;

        IsOpen = open;
        OnOpenChanged?.Invoke(open);
    }

    public ISnapshot Capture() => new Snapshot(this);

    private void HandleToggle()
    {
        if (IsLocked) return;

        SetOpen(!IsOpen);
    }

    private void HandleShiftEnded(ShiftResult result)
    {
        SetOpen(false);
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
