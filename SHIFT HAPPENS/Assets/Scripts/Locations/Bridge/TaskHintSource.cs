using System.Collections.Generic;
using System.Linq;
using ShiftHappens.Locations;
using ShiftHappens.Locations.Generation;
using ShiftHappens.Locations.Unity;
using UnityEngine;

public static class TaskHintSource
{
    public static List<Hint> FromScene(CellLayout layout) =>
        From(Object.FindObjectsByType<TaskLogic>(FindObjectsInactive.Include, FindObjectsSortMode.None), layout);

    public static List<Hint> From(IEnumerable<TaskLogic> tasks, CellLayout layout) =>
        tasks
            .Where(task => task != null && task.Data != null)
            .Select(task => new Hint(layout.CellAt(task.transform.position), task.Data.name))
            .ToList();
}
