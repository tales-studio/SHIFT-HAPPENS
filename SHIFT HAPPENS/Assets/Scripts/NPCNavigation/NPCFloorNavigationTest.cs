using ShiftHappens.Locations;
using UnityEngine;
using UnityEngine.InputSystem;

public class NPCFloorNavigationTest : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NPCFloorNavigator floorNavigator;
    [SerializeField] private NPCDestinationManager destinationManager;

    [Header("Test Controls")]
    [SerializeField] private bool useNumpadControls;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (Keyboard.current == null)
            return;

        bool key1 = useNumpadControls
            ? Keyboard.current.numpad1Key.wasPressedThisFrame
            : Keyboard.current.digit1Key.wasPressedThisFrame;

        bool key2 = useNumpadControls
            ? Keyboard.current.numpad2Key.wasPressedThisFrame
            : Keyboard.current.digit2Key.wasPressedThisFrame;

        bool key3 = useNumpadControls
            ? Keyboard.current.kKey.wasPressedThisFrame
            : Keyboard.current.digit3Key.wasPressedThisFrame;

        bool key4 = useNumpadControls
            ? Keyboard.current.numpad4Key.wasPressedThisFrame
            : Keyboard.current.digit4Key.wasPressedThisFrame;

        bool key5 = useNumpadControls
            ? Keyboard.current.numpad5Key.wasPressedThisFrame
            : Keyboard.current.digit5Key.wasPressedThisFrame;

        bool key6 = useNumpadControls
            ? Keyboard.current.numpad6Key.wasPressedThisFrame
            : Keyboard.current.digit6Key.wasPressedThisFrame;

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            floorNavigator.CancelCurrentTrip();
        }

        if (key1)
            Request("bathroom", 1);

        if (key2)
            Request("study_room", 1);

        if (key3)
            Request("kitchen", 1);

        if (key4)
            Request("bathroom", 2);

        if (key5)
            Request("laundry_room", 0);

        if (key6)
            Request("bathroom", 3);
    }
#endif

    private void Request(
        string roomTypeId,
        int floor)
    {
        if (floorNavigator == null || destinationManager == null)
            return;

        destinationManager.TryRequestRandomDestination(
            NPCDestinationTarget.Room(roomTypeId),
            new FloorId(floor),
            floorNavigator,
            out NPCDestination destination
        );
    }
}
