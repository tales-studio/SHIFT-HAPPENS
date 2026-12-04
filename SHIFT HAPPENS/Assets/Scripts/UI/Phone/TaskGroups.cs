using System.Collections.Generic;

public class TaskFloorGroup
{
    public Floor Floor;
    public TaskFloorHeader Header;
    public readonly List<TaskRoomGroup> Rooms = new List<TaskRoomGroup>();
}

public class TaskRoomGroup
{
    public Zone Room;
    public TaskRoomHeader Header;
    public readonly List<TaskEntryView> Entries = new List<TaskEntryView>();
}

public class TaskGroups
{
    private readonly List<TaskFloorGroup> floors = new List<TaskFloorGroup>();

    public IReadOnlyList<TaskFloorGroup> Floors => floors;
    public int Count => floors.Count;

    public TaskRoomGroup GetOrCreate(Floor floor, Zone zone, out TaskFloorGroup floorGroup)
    {
        floorGroup = GetOrCreateFloor(floor);
        return GetOrCreateRoom(floorGroup, zone);
    }

    public void Remove(TaskEntryView entry, out TaskRoomGroup emptiedRoom, out TaskFloorGroup emptiedFloor)
    {
        emptiedRoom = null;
        emptiedFloor = null;

        foreach (TaskFloorGroup floor in floors)
        {
            TaskRoomGroup room = floor.Rooms.Find(r => r.Entries.Contains(entry));
            if (room == null) continue;

            room.Entries.Remove(entry);
            if (room.Entries.Count == 0)
            {
                emptiedRoom = room;
                floor.Rooms.Remove(room);
            }

            if (floor.Rooms.Count == 0)
            {
                emptiedFloor = floor;
                floors.Remove(floor);
            }
            return;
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

    private TaskFloorGroup GetOrCreateFloor(Floor floor)
    {
        TaskFloorGroup group = floors.Find(f => f.Floor == floor);
        if (group != null) return group;

        group = new TaskFloorGroup { Floor = floor };

        int index = floors.FindIndex(f => ComesAfter(f.Floor, floor));
        if (index < 0) floors.Add(group);
        else floors.Insert(index, group);

        return group;
    }

    private static bool ComesAfter(Floor existing, Floor added)
    {
        if (existing == null) return true;
        return added != null && existing.Value > added.Value;
    }

    private static TaskRoomGroup GetOrCreateRoom(TaskFloorGroup floor, Zone zone)
    {
        TaskRoomGroup room = floor.Rooms.Find(r => r.Room == zone);
        if (room != null) return room;

        room = new TaskRoomGroup { Room = zone };

        if (zone == null) floor.Rooms.Insert(0, room);
        else floor.Rooms.Add(room);

        return room;
    }
}
