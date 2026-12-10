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
        Bounds = EnclosingOf(shapes);
    }

    public string Name { get; }
    public float TotalArea { get; }
    public Rect Bounds { get; }
    public RealityLayer Layer { get; private set; }
    public RealityLayer Target { get; private set; }
    public bool IsPending => Target != Layer;
    public IReadOnlyList<Rect> Shapes => shapes;

    public bool Touches(Rect area)
    {
        if (shapes.Count == 0 || !Bounds.Overlaps(area)) return false;

        for (int i = 0; i < shapes.Count; i++)
        {
            if (shapes[i].Overlaps(area)) return true;
        }

        return false;
    }

    public float AreaInside(Rect area)
    {
        if (shapes.Count == 0 || !Bounds.Overlaps(area)) return 0f;

        float inside = 0f;
        for (int i = 0; i < shapes.Count; i++)
        {
            Rect shape = shapes[i];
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
        for (int i = 0; i < rects.Count; i++)
        {
            area += rects[i].width * rects[i].height;
        }

        return area;
    }

    private static Rect EnclosingOf(List<Rect> rects)
    {
        if (rects == null || rects.Count == 0) return Rect.zero;

        float xMin = rects[0].xMin;
        float yMin = rects[0].yMin;
        float xMax = rects[0].xMax;
        float yMax = rects[0].yMax;
        for (int i = 1; i < rects.Count; i++)
        {
            Rect r = rects[i];
            if (r.xMin < xMin) xMin = r.xMin;
            if (r.yMin < yMin) yMin = r.yMin;
            if (r.xMax > xMax) xMax = r.xMax;
            if (r.yMax > yMax) yMax = r.yMax;
        }

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }
}
