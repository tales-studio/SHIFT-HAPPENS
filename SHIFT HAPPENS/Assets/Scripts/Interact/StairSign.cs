using System.Collections.Generic;
using ShiftHappens.Dialogue;
using UnityEngine;
using UnityEngine.Localization;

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

    private string HeadingFormat => Translations.GetOr(headingFormat, "{0}");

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
        interactable.SetCanInteract(TargetFloor() != null);
    }

    public void Read()
    {
        Floor target = TargetFloor();
        if (target == null || IsReading) return;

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

    private Floor TargetFloor()
    {
        Floor current = Locations.FloorAt(transform.position);
        if (current == null) return null;

        BuildingFloor wanted = current.Value + Step;
        foreach (Floor floor in Locations.Floors)
        {
            if (floor.Value == wanted) return floor;
        }

        return null;
    }

    private string Heading(Floor target)
    {
        return string.Format(HeadingFormat, target.DisplayName);
    }

    private static string RoomList(Floor target)
    {
        return string.Join(RoomSeparator, RoomNames(target));
    }

    private static List<string> RoomNames(Floor target)
    {
        List<string> names = new List<string>();
        foreach (Zone zone in Locations.Zones)
        {
            if (zone.Floor != target || names.Contains(zone.DisplayName)) continue;
            names.Add(zone.DisplayName);
        }

        names.Sort();
        return names;
    }
}
