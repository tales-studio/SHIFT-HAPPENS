using System.Collections.Generic;
using UnityEngine;

public class RealityRegion
{
    private readonly List<Rect> shapes;
    private readonly List<IRealityView> views = new List<IRealityView>();

    public RealityRegion(string name, List<Rect> shapes)
    {
        Name = name;
        this.shapes = shapes;
        TotalArea = AreaOf(shapes);
    }

    public string Name { get; }
    public float TotalArea { get; }
    public RealityLayer Layer { get; private set; }
    public IReadOnlyList<IRealityView> Views => views;
    public IReadOnlyList<Rect> Shapes => shapes;

    public bool Touches(Rect area)
    {
        foreach (Rect shape in shapes)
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

    private static float AreaOf(List<Rect> rects)
    {
        float area = 0f;
        foreach (Rect rect in rects)
        {
            area += rect.width * rect.height;
        }

        return area;
    }
}
