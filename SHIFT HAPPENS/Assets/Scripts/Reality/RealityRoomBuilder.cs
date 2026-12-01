using System.Collections.Generic;
using UnityEngine;

public class RealityRoomBuilder
{
    public ZoneLayout<RealityRoom> BuildAll() => new ZoneLayout<RealityRoom>(Build);

    private static RealityRoom Build(string name, Floor floor, List<Rect> shapes)
    {
        return new RealityRoom(name, floor != null ? floor.Value : default, shapes);
    }
}
