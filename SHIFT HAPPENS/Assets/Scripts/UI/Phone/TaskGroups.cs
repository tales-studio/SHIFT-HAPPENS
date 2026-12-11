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

        for (int f = 0; f < floors.Count; f++)
        {
            TaskFloorGroup floor = floors[f];
            for (int r = 0; r < floor.Rooms.Count; r++)
            {
                TaskRoomGroup owner = floor.Rooms[r];
                if (!owner.Entries.Remove(entry)) continue;

                if (owner.Entries.Count == 0)
                {
                    emptiedRoom = owner;
                    floor.Rooms.RemoveAt(r);
                }

                if (floor.Rooms.Count == 0)
                {
                    emptiedFloor = floor;
                    floors.RemoveAt(f);
                }

                return;
            }
        }
    }

    public EntryEnumerable AllEntries() => new EntryEnumerable(floors);

    public readonly struct EntryEnumerable
    {
        private readonly List<TaskFloorGroup> floors;

        public EntryEnumerable(List<TaskFloorGroup> floors) => this.floors = floors;

        public EntryEnumerator GetEnumerator() => new EntryEnumerator(floors);
    }

    public struct EntryEnumerator
    {
        private readonly List<TaskFloorGroup> floors;
        private int floorIndex;
        private int roomIndex;
        private int entryIndex;

        public TaskEntryView Current { get; private set; }

        public EntryEnumerator(List<TaskFloorGroup> floors)
        {
            this.floors = floors;
            floorIndex = 0;
            roomIndex = 0;
            entryIndex = 0;
            Current = null;
        }

        public bool MoveNext()
        {
            while (floorIndex < floors.Count)
            {
                List<TaskRoomGroup> rooms = floors[floorIndex].Rooms;
                while (roomIndex < rooms.Count)
                {
                    List<TaskEntryView> entries = rooms[roomIndex].Entries;
                    if (entryIndex < entries.Count)
                    {
                        Current = entries[entryIndex++];
                        return true;
                    }

                    entryIndex = 0;
                    roomIndex++;
                }

                roomIndex = 0;
                floorIndex++;
            }

            Current = null;
            return false;
        }
    }

    private TaskFloorGroup GetOrCreateFloor(FloorId floor)
    {
        int insertIndex = -1;
        for (int i = 0; i < floors.Count; i++)
        {
            TaskFloorGroup existing = floors[i];
            if (existing.Floor == floor) return existing;
            if (insertIndex < 0 && ComesAfter(existing.Floor, floor)) insertIndex = i;
        }

        TaskFloorGroup group = new TaskFloorGroup { Floor = floor };
        if (insertIndex < 0) floors.Add(group);
        else floors.Insert(insertIndex, group);

        return group;
    }

    private static bool ComesAfter(FloorId existing, FloorId added)
    {
        if (!existing.IsValid) return true;
        return added.IsValid && existing.Value > added.Value;
    }

    private static TaskRoomGroup GetOrCreateRoom(TaskFloorGroup floor, SpaceId room)
    {
        for (int i = 0; i < floor.Rooms.Count; i++)
        {
            if (floor.Rooms[i].Room == room) return floor.Rooms[i];
        }

        TaskRoomGroup group = new TaskRoomGroup { Room = room };

        if (!room.IsValid) floor.Rooms.Insert(0, group);
        else floor.Rooms.Add(group);

        return group;
    }
}
