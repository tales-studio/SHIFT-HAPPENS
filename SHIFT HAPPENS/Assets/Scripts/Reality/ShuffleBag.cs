using System;
using System.Collections.Generic;

public class ShuffleBag<T>
{
    private readonly List<T> items;
    private readonly bool[] used;
    private readonly Random random = new Random();
    private int usedCount;

    public ShuffleBag(IEnumerable<T> items)
    {
        this.items = new List<T>(items);
        used = new bool[this.items.Count];
        Shuffle();
    }

    public int Count => items.Count;

    public bool TryGetNext(Predicate<T> canPick, out T item)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (used[i] || !canPick(items[i])) continue;

            item = items[i];
            return true;
        }

        item = default;
        return false;
    }

    public void MarkUsed(T item)
    {
        int index = items.IndexOf(item);
        if (index < 0 || used[index]) return;

        used[index] = true;
        usedCount++;

        if (usedCount == items.Count) Refill(item);
    }

    public void StartNewRound()
    {
        Array.Clear(used, 0, used.Length);
        usedCount = 0;
        Shuffle();
    }

    private void Refill(T lastUsed)
    {
        StartNewRound();

        if (items.Count > 1 && EqualityComparer<T>.Default.Equals(items[0], lastUsed)) Swap(0, random.Next(1, items.Count));
    }

    private void Shuffle()
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            Swap(i, random.Next(i + 1));
        }
    }

    private void Swap(int a, int b)
    {
        (items[a], items[b]) = (items[b], items[a]);
    }
}
