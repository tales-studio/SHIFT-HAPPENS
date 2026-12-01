using UnityEngine;

public class TaskLightSwitch : MonoBehaviour
{
    [SerializeField] private TaskLogic task;
    [SerializeField] private LightSwitch lightSwitch;

    private void Reset()
    {
        task = GetComponentInParent<TaskLogic>();
        lightSwitch = GetComponent<LightSwitch>();
    }

    private void OnEnable()
    {
        if (task == null || lightSwitch == null)
        {
            Debug.LogWarning($"{name}: TaskLightSwitch is missing its Task or Light Switch reference.", this);
            return;
        }

        task.ActiveChanged += HandleActiveChanged;
        HandleActiveChanged(task.isActive);
    }

    private void OnDisable()
    {
        if (task != null)
            task.ActiveChanged -= HandleActiveChanged;
    }

    private void HandleActiveChanged(bool active)
    {
        lightSwitch.SetOn(!active);
    }
}
