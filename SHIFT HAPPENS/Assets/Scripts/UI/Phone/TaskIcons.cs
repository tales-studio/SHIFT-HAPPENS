using UnityEngine;

public static class TaskIcons
{
    public static Sprite Resolve(TaskLogic task)
    {
        if (task == null) return null;
        if (task.Data != null && task.Data.icon != null) return task.Data.icon;

        SpriteRenderer source = task.GetComponentInChildren<SpriteRenderer>(true);
        return source != null ? source.sprite : null;
    }
}
