using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using ShiftHappens.Input;

[DisallowMultipleComponent]
public class TaskListView : MonoBehaviour
{
    [SerializeField] private PhoneView phone;
    [SerializeField] private TaskEntryView entryTemplate;
    [SerializeField] private GameObject emptyMessage;
    [SerializeField] private LocalizedString unknownLocation;
    [SerializeField] private InputActionReference scrollAction;
    [SerializeField] private TaskHeaderBuilder headers = new TaskHeaderBuilder();
    [SerializeField] private TaskListLayout layout = new TaskListLayout();

    private readonly TaskGroups groups = new TaskGroups();
    private ITaskEvents tasks;

    private bool IsPhoneOpen => phone == null || phone.IsOpen;

    private float ViewHeight => ((RectTransform)transform).rect.height;

    private void Awake()
    {
        RectTransform header = headers.TemplateRect;
        layout.SetOrigin(header.anchoredPosition.y, header.anchoredPosition.x, entryTemplate.Rect.anchoredPosition.x);

        headers.HideTemplate();
        entryTemplate.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        scrollAction.AddPerformed(HandleScroll);
    }

    private void OnDisable()
    {
        scrollAction.RemovePerformed(HandleScroll);
    }

    private void Start()
    {
        tasks = UIServices.Tasks;
        if (tasks != null)
        {
            tasks.OnTaskActivated += HandleTaskActivated;
            tasks.OnTaskRestored += HandleTaskRestored;
        }
        if (phone != null) phone.OnOpenChanged += HandlePhoneOpenChanged;
        Translations.Changed += Rebuild;

        Rebuild();
    }

    private void OnDestroy()
    {
        if (tasks != null)
        {
            tasks.OnTaskActivated -= HandleTaskActivated;
            tasks.OnTaskRestored -= HandleTaskRestored;
        }
        if (phone != null) phone.OnOpenChanged -= HandlePhoneOpenChanged;
        Translations.Changed -= Rebuild;
    }

    private void HandleScroll(InputAction.CallbackContext context)
    {
        if (!IsPhoneOpen) return;

        float scroll = context.ReadValue<float>();
        if (scroll == 0f) return;

        layout.Scroll(scroll > 0f ? -1 : 1);
        Refresh();
    }

    private void HandlePhoneOpenChanged(bool open)
    {
        foreach (TaskEntryView entry in groups.AllEntries())
            entry.SetTicking(open);

        if (open)
        {
            layout.ResetScroll();
            Refresh();
            return;
        }

        foreach (TaskEntryView entry in groups.AllEntries())
            entry.SetNew(false);
    }

    private void HandleTaskActivated(TaskLogic task) => AddEntry(task);

    private void HandleTaskRestored(TaskLogic task) => AddEntry(task).SetNew(false);

    private TaskEntryView AddEntry(TaskLogic task)
    {
        Vector2 position = task.transform.position;
        Zone zone = Locations.ZoneAt(position);
        Floor floor = zone != null ? zone.Floor : Locations.FloorAt(position);

        TaskRoomGroup room = groups.GetOrCreate(floor, zone, out TaskFloorGroup floorGroup);
        if (floorGroup.Header == null) floorGroup.Header = headers.CreateFloorHeader();

        TaskEntryView entry = CreateEntry(task);
        room.Entries.Add(entry);
        Rebuild();
        return entry;
    }

    private TaskEntryView CreateEntry(TaskLogic task)
    {
        TaskEntryView entry = Instantiate(entryTemplate, entryTemplate.transform.parent);
        entry.gameObject.SetActive(true);
        entry.Bind(task, task.ActivatedAt, RemoveEntry);
        entry.SetTicking(IsPhoneOpen);
        return entry;
    }

    private void RemoveEntry(TaskEntryView entry)
    {
        groups.Remove(entry, out TaskRoomGroup emptiedRoom, out TaskFloorGroup emptiedFloor);
        if (emptiedRoom != null && emptiedRoom.Header != null) emptiedRoom.Header.Destroy();
        if (emptiedFloor != null) emptiedFloor.Header.Destroy();

        Destroy(entry.gameObject);
        Rebuild();
    }

    private string FloorTitle(TaskFloorGroup floor)
    {
        return floor.Floor != null ? floor.Floor.DisplayName : Translations.Get(unknownLocation);
    }

    private void Rebuild()
    {
        ApplyTexts();
        Refresh();
    }

    private void ApplyTexts()
    {
        foreach (TaskFloorGroup floor in groups.Floors)
        {
            floor.Header.SetTitle(FloorTitle(floor));

            foreach (TaskRoomGroup room in floor.Rooms)
            {
                if (room.Room == null) continue;

                if (room.Header == null) room.Header = headers.CreateRoomHeader();
                room.Header.SetTitle(room.Room.DisplayName);
                room.Header.SetCount(room.Entries.Count);
            }
        }
    }

    private void Refresh()
    {
        layout.Clear();
        foreach (TaskFloorGroup floor in groups.Floors)
        {
            floor.Header.PlaceDividers();
            layout.AddFloorHeader(floor.Header.Rect);

            foreach (TaskRoomGroup room in floor.Rooms)
                AddRoomRows(room);
        }

        layout.Apply(ViewHeight);

        if (emptyMessage != null) emptyMessage.SetActive(groups.Count == 0);
    }

    private void AddRoomRows(TaskRoomGroup room)
    {
        if (room.Header != null)
        {
            room.Header.PlaceBadge();
            layout.AddRoomHeader(room.Header.Rect);
        }

        foreach (TaskEntryView entry in room.Entries)
            layout.AddEntry(entry.Rect);
    }
}
