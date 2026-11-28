using System.Collections.Generic;
using UnityEngine;

public static class HallwayShape
{
    private const float Epsilon = 0.001f;

    public static List<Rect> Subtract(Rect outer, IReadOnlyList<Rect> holes)
    {
        List<float> xs = Edges(outer.xMin, outer.xMax, holes, true);
        List<float> ys = Edges(outer.yMin, outer.yMax, holes, false);

        List<Rect> pieces = new List<Rect>();
        List<Rect> previousRow = new List<Rect>();

        for (int row = 0; row < ys.Count - 1; row++)
        {
            List<Rect> currentRow = new List<Rect>();
            float yMin = ys[row];
            float yMax = ys[row + 1];
            int runStart = -1;

            for (int column = 0; column < xs.Count; column++)
            {
                bool open = column < xs.Count - 1 && !IsInsideHole(new Vector2((xs[column] + xs[column + 1]) * 0.5f, (yMin + yMax) * 0.5f), holes);

                if (open && runStart < 0) runStart = column;
                if (open || runStart < 0) continue;

                currentRow.Add(Rect.MinMaxRect(xs[runStart], yMin, xs[column], yMax));
                runStart = -1;
            }

            for (int i = 0; i < currentRow.Count; i++)
            {
                int match = previousRow.FindIndex(r => Same(r.xMin, currentRow[i].xMin) && Same(r.xMax, currentRow[i].xMax));
                if (match < 0) continue;

                Rect merged = Rect.MinMaxRect(previousRow[match].xMin, previousRow[match].yMin, currentRow[i].xMax, currentRow[i].yMax);
                previousRow.RemoveAt(match);
                currentRow[i] = merged;
            }

            pieces.AddRange(previousRow);
            previousRow = currentRow;
        }

        pieces.AddRange(previousRow);
        return pieces;
    }

    private static List<float> Edges(float min, float max, IReadOnlyList<Rect> holes, bool horizontal)
    {
        List<float> edges = new List<float> { min, max };

        foreach (Rect hole in holes)
        {
            AddEdge(edges, horizontal ? hole.xMin : hole.yMin, min, max);
            AddEdge(edges, horizontal ? hole.xMax : hole.yMax, min, max);
        }

        edges.Sort();
        for (int i = edges.Count - 1; i > 0; i--)
        {
            if (Same(edges[i], edges[i - 1])) edges.RemoveAt(i);
        }

        return edges;
    }

    private static void AddEdge(List<float> edges, float value, float min, float max)
    {
        if (value > min && value < max) edges.Add(value);
    }

    private static bool IsInsideHole(Vector2 point, IReadOnlyList<Rect> holes)
    {
        foreach (Rect hole in holes)
        {
            if (hole.Contains(point)) return true;
        }

        return false;
    }

    private static bool Same(float a, float b) => Mathf.Abs(a - b) < Epsilon;
}
