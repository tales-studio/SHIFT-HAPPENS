using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public sealed class TaskHintSource : IHintSource
{
    private readonly List<Hint> hints;

    public TaskHintSource(IEnumerable<TaskLogic> tasks, CellLayout layout)
    {
        hints = tasks
            .Where(task => task != null && task.Data != null)
            .Select(task => new Hint(layout.CellAt(task.transform.position), task.Data.name))
            .ToList();
    }

    public IReadOnlyList<Hint> Hints => hints;

    public static TaskHintSource FromScene(CellLayout layout) =>
        new TaskHintSource(Object.FindObjectsByType<TaskLogic>(FindObjectsInactive.Include, FindObjectsSortMode.None), layout);
}
