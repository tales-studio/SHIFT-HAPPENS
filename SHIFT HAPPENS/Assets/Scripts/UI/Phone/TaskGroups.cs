using System.Collections.Generic;
using ShiftHappens.Locations;

public class TaskFloorGroup
{
    public FloorId Floor = FloorId.None;
    public TaskFloorHeader Header;
    public readonly List<TaskRoomGroup> Rooms = new List<TaskRoomGroup>();
}

public class TaskRoomGroup
{
    public SpaceId Room = SpaceId.None;
    public TaskRoomHeader Header;
    public readonly List<TaskEntryView> Entries = new List<TaskEntryView>();
}

public class TaskGroups
{
    private readonly List<TaskFloorGroup> floors = new List<TaskFloorGroup>();

    public IReadOnlyList<TaskFloorGroup> Floors => floors;
    public int Count => floors.Count;

    public TaskRoomGroup GetOrCreate(FloorId floor, SpaceId room, out TaskFloorGroup floorGroup)
    {
        floorGroup = GetOrCreateFloor(floor);
        return GetOrCreateRoom(floorGroup, room);
    }

    public void Remove(TaskEntryView entry, out TaskRoomGroup emptiedRoom, out TaskFloorGroup emptiedFloor)
    {
        emptiedRoom = null;
        emptiedFloor = null;

        TaskFloorGroup floor = floors.Find(group => group.Rooms.Exists(room => room.Entries.Contains(entry)));
        if (floor == null) return;

        TaskRoomGroup owner = floor.Rooms.Find(room => room.Entries.Contains(entry));
        owner.Entries.Remove(entry);
        if (owner.Entries.Count == 0)
        {
            emptiedRoom = owner;
            floor.Rooms.Remove(owner);
        }

        if (floor.Rooms.Count == 0)
        {
            emptiedFloor = floor;
            floors.Remove(floor);
        }
    }

    public IEnumerable<TaskEntryView> AllEntries()
    {
        foreach (TaskFloorGroup floor in floors)
        {
            foreach (TaskRoomGroup room in floor.Rooms)
            {
                foreach (TaskEntryView entry in room.Entries)
                    yield return entry;
            }
        }
    }

    private TaskFloorGroup GetOrCreateFloor(FloorId floor)
    {
        TaskFloorGroup group = floors.Find(f => f.Floor == floor);
        if (group != null) return group;

        group = new TaskFloorGroup { Floor = floor };

        int index = floors.FindIndex(f => ComesAfter(f.Floor, floor));
        if (index < 0) floors.Add(group);
        else floors.Insert(index, group);

        return group;
    }

    private static bool ComesAfter(FloorId existing, FloorId added)
    {
        if (!existing.IsValid) return true;
        return added.IsValid && existing.Value > added.Value;
    }

    private static TaskRoomGroup GetOrCreateRoom(TaskFloorGroup floor, SpaceId room)
    {
        TaskRoomGroup group = floor.Rooms.Find(r => r.Room == room);
        if (group != null) return group;

        group = new TaskRoomGroup { Room = room };

        if (!room.IsValid) floor.Rooms.Insert(0, group);
        else floor.Rooms.Add(group);

        return group;
    }
}
