using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Pool;
using ShiftHappens.Localization;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Unity;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class TaskListView : MonoBehaviour
{
    [SerializeField] private PhoneView phone;
    [SerializeField] private TaskEntryView entryTemplate;
    [SerializeField] private GameObject emptyMessage;
    [SerializeField] private LocalizedString unknownLocation;
    [SerializeField] private TaskHeaderBuilder headers = new TaskHeaderBuilder();
    [SerializeField] private TaskListLayout layout = new TaskListLayout();

    private readonly TaskGroups groups = new TaskGroups();
    private UIPool<TaskEntryView> entryPool;
    private ObjectPool<TaskFloorHeader> floorHeaderPool;
    private ObjectPool<TaskRoomHeader> roomHeaderPool;
    private Action<TaskEntryView> onEntryFinished;
    private ITaskEvents tasks;
    private IHudInput hud;

    private bool IsPhoneOpen => phone == null || phone.IsOpen;

    private float ViewHeight => ((RectTransform)transform).rect.height;

    private void Awake()
    {
        RectTransform header = headers.TemplateRect;
        layout.SetOrigin(header.anchoredPosition.y, header.anchoredPosition.x, entryTemplate.Rect.anchoredPosition.x);

        headers.HideTemplate();
        entryTemplate.gameObject.SetActive(false);

        onEntryFinished = RemoveEntry;
        entryPool = new UIPool<TaskEntryView>(
            entryTemplate,
            entryTemplate.transform.parent,
            onRelease: ReleaseEntryView,
            defaultCapacity: 8,
            maxSize: 32);

        floorHeaderPool = new ObjectPool<TaskFloorHeader>(
            headers.CreateFloorHeader,
            actionOnGet: h => h.SetActive(true),
            actionOnRelease: h => h.SetActive(false),
            actionOnDestroy: h => h.Destroy(),
            collectionCheck: false,
            defaultCapacity: 4,
            maxSize: 16);

        roomHeaderPool = new ObjectPool<TaskRoomHeader>(
            headers.CreateRoomHeader,
            actionOnGet: h => h.SetActive(true),
            actionOnRelease: h => h.SetActive(false),
            actionOnDestroy: h => h.Destroy(),
            collectionCheck: false,
            defaultCapacity: 8,
            maxSize: 32);
    }

    private void OnEnable()
    {
        hud = UIServices.Hud;
        hud.TasksScrolled += HandleScroll;
    }

    private void OnDisable()
    {
        hud.TasksScrolled -= HandleScroll;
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

        entryPool?.Dispose();
        floorHeaderPool?.Dispose();
        roomHeaderPool?.Dispose();
    }

    private void HandleScroll(float scroll)
    {
        if (!IsPhoneOpen) return;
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
        FloorId floor = LocationServices.IsAvailable ? LocationServices.Map.FloorNear(position) : FloorId.None;

        TaskRoomGroup room = groups.GetOrCreate(floor, RoomAt(position), out TaskFloorGroup floorGroup);
        if (floorGroup.Header == null) floorGroup.Header = floorHeaderPool.Get();

        TaskEntryView entry = CreateEntry(task);
        room.Entries.Add(entry);
        Rebuild();
        return entry;
    }

    private TaskEntryView CreateEntry(TaskLogic task)
    {
        TaskEntryView entry = entryPool.Get();
        entry.Bind(task, task.ActivatedAt, onEntryFinished);
        entry.SetTicking(IsPhoneOpen);
        return entry;
    }

    private void RemoveEntry(TaskEntryView entry)
    {
        groups.Remove(entry, out TaskRoomGroup emptiedRoom, out TaskFloorGroup emptiedFloor);
        if (emptiedRoom != null && emptiedRoom.Header != null)
        {
            roomHeaderPool.Release(emptiedRoom.Header);
            emptiedRoom.Header = null;
        }

        if (emptiedFloor != null && emptiedFloor.Header != null)
        {
            floorHeaderPool.Release(emptiedFloor.Header);
            emptiedFloor.Header = null;
        }

        entryPool.Release(entry);
        Rebuild();
    }

    private static void ReleaseEntryView(TaskEntryView entry)
    {
        entry.Unbind();
    }

    private static SpaceId RoomAt(Vector2 position)
    {
        if (!LocationServices.IsAvailable) return SpaceId.None;

        ILocationQuery map = LocationServices.Map;
        SpaceId root = map.RootOf(map.SpaceNear(position));
        return map.IsHallway(root) ? SpaceId.None : root;
    }

    private string FloorTitle(TaskFloorGroup floor)
    {
        return floor.Floor.IsValid ? SpaceNames.Floor(floor.Floor) : Translations.Get(unknownLocation);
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
                if (room.Room.IsValid) ApplyRoomTexts(room);
            }
        }
    }

    private void ApplyRoomTexts(TaskRoomGroup room)
    {
        if (room.Header == null) room.Header = roomHeaderPool.Get();
        room.Header.SetTitle(SpaceNames.Of(room.Room));
        room.Header.SetCount(room.Entries.Count);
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
