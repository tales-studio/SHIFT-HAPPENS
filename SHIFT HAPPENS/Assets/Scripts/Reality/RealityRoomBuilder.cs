using System.Collections.Generic;

public class RealityRoomBuilder
{
    public Dictionary<LocationArea, RealityRoom> BuildAll()
    {
        Dictionary<LocationArea, RealityRoom> rooms = new Dictionary<LocationArea, RealityRoom>();
        Dictionary<BuildingFloor, RealityRoom> hallways = new Dictionary<BuildingFloor, RealityRoom>();

        foreach (LocationArea area in LocationArea.All)
        {
            if (area.IsFloorArea)
            {
                RealityRoom hallway = new RealityRoom(area.DisplayName, area.Floor, AreaShapes.HallwayOf(area));
                hallways[area.Floor] = hallway;
                rooms[area] = hallway;
            }
        }

        foreach (LocationArea area in LocationArea.All)
        {
            if (!area.IsFloorArea)
            {
                if (area.ShadeWithHallway && hallways.TryGetValue(area.Floor, out RealityRoom hallway))
                    rooms[area] = hallway;
                else
                    rooms[area] = new RealityRoom(area.DisplayName, area.Floor, AreaShapes.Of(area));
            }
        }

        return rooms;
    }
}
