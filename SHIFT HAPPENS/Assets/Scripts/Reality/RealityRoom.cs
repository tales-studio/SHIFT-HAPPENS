using System.Collections.Generic;
using UnityEngine;

public class RealityRoom
{
    private readonly List<Rect> areaShapes;
    private readonly List<IRealityView> views = new List<IRealityView>();

    public RealityRoom(string name, BuildingFloor floor, List<Rect> areaShapes)
    {
        Name = name;
        Floor = floor;
        this.areaShapes = areaShapes;
    }

    public string Name { get; }
    public BuildingFloor Floor { get; }
    public RealityLayer Layer { get; private set; }
    public IReadOnlyList<IRealityView> Views => views;

    public IReadOnlyList<Rect> Shapes => areaShapes;

    public bool Touches(Rect area)
    {
        foreach (Rect shape in areaShapes)
        {
            if (shape.Overlaps(area)) return true;
        }

        return false;
    }

    public void Add(IRealityView view)
    {
        if (views.Contains(view)) return;

        views.Add(view);
        view.SetLayer(Layer);
    }

    public void Remove(IRealityView view)
    {
        views.Remove(view);
    }

    public void SetLayer(RealityLayer layer)
    {
        Layer = layer;

        foreach (IRealityView view in views)
        {
            view.SetLayer(layer);
        }
    }
}
