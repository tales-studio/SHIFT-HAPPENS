using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using ShiftHappens.Dialogue;
using UnityEngine;
using UnityEngine.Localization;
using ShiftHappens.Localization;

[RequireComponent(typeof(InteractableObject))]
public class StairSign : MonoBehaviour
{
    private const string RoomSeparator = " - ";

    [SerializeField] private StairDirection direction;
    [SerializeField] private LocalizedString headingFormat;

    private InteractableObject interactable;
    private DialogueHandle readHandle;

    private bool IsReading => readHandle != null;

    private int Step =>direction == StairDirection.Up ? 1 : -1;

    private void Awake()
    {
        interactable = GetComponent<InteractableObject>();
    }

    private void OnEnable()
    {
        interactable.onInteract.AddListener(Read);
    }

    private void OnDisable()
    {
        interactable.onInteract.RemoveListener(Read);
        StopReading();
    }

    private void Start()
    {
        interactable.SetCanInteract(TargetFloor().IsValid);
    }

    public void Read()
    {
        FloorId target = TargetFloor();
        if (!target.IsValid || IsReading) return;

        SetLocked(true);
        IDialogueSource sign = new TextDialogueSource(() => Heading(target), () => RoomList(target));
        readHandle = DialogueServices.Presenter.Play(sign, HandleReadEnded);
        if (readHandle.IsDone) readHandle = null;
    }

    private void HandleReadEnded()
    {
        readHandle = null;
        SetLocked(false);
    }

    private void StopReading()
    {
        if (!IsReading) return;

        DialogueServices.Presenter.Hide(readHandle);
        if (IsReading) HandleReadEnded();
    }

    private void SetLocked(bool locked)
    {
        LockStep.Apply(LockTarget.Movement, locked, this);
        LockStep.Apply(LockTarget.Interaction, locked, this);
    }

    private FloorId TargetFloor()
    {
        if (!LocationServices.IsAvailable) return FloorId.None;

        ILocationQuery map = LocationServices.Map;
        FloorId current = map.FloorNear(transform.position);
        if (!current.IsValid) return FloorId.None;

        int wanted = current.Value + Step;
        return wanted >= 0 && wanted < map.FloorCount ? new FloorId(wanted) : FloorId.None;
    }

    private string Heading(FloorId target)
    {
        string floorName = SpaceNames.Floor(target);
        return Translations.FormatOr(headingFormat, floorName, floorName);
    }

    private static string RoomList(FloorId target)
    {
        return string.Join(RoomSeparator, RoomNames(target));
    }

    private static List<string> RoomNames(FloorId target)
    {
        ILocationQuery map = LocationServices.Map;
        return map.SpacesOn(target)
            .Select(map.Get)
            .Where(space => !map.IsHallway(space.Id) && !space.IsPart)
            .Select(space => SpaceNames.Of(space))
            .Distinct()
            .OrderBy(name => name)
            .ToList();
    }
}
