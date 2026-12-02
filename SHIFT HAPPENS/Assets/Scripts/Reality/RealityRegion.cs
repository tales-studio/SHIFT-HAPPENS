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
    public RealityLayer Target { get; private set; }
    public bool IsPending => Target != Layer;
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

    public float AreaInside(Rect area)
    {
        float inside = 0f;
        foreach (Rect shape in shapes)
        {
            float width = Mathf.Min(shape.xMax, area.xMax) - Mathf.Max(shape.xMin, area.xMin);
            float height = Mathf.Min(shape.yMax, area.yMax) - Mathf.Max(shape.yMin, area.yMin);
            if (width > 0f && height > 0f) inside += width * height;
        }

        return inside;
    }

    public void Add(IRealityView view)
    {
        if (views.Contains(view)) return;

        views.Add(view);
        view.SetLayer(this, Layer);
    }

    public void Remove(IRealityView view)
    {
        if (views.Remove(view)) view.SetLayer(this, RealityLayer.Normal);
    }

    public void SetTarget(RealityLayer layer) => Target = layer;

    public void ApplyTarget()
    {
        Layer = Target;

        foreach (IRealityView view in views)
        {
            view.SetLayer(this, Layer);
        }
    }

    public void SetLayerNow(RealityLayer layer)
    {
        SetTarget(layer);
        ApplyTarget();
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
