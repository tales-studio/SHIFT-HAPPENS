using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ShiftHappens.UI;

[DisallowMultipleComponent]
public class PhoneIcon : MonoBehaviour
{
    [SerializeField] private PhoneView phone;
    [SerializeField] private RectTransform visuals;
    [SerializeField] private GameObject badge;
    [SerializeField] private TMP_Text badgeCount;
    [SerializeField, Min(1)] private int maxBadgeCount = 9;

    [Header("Buzz")]
    [SerializeField, Min(0f)] private float buzzAngle = 12f;
    [SerializeField, Min(0f)] private float buzzDuration = 0.5f;
    [SerializeField, Min(1)] private int buzzShakes = 4;

    private readonly HashSet<TaskLogic> unread = new HashSet<TaskLogic>();
    private ITaskEvents tasks;
    private Coroutine buzzRoutine;

    private void Start()
    {
        phone.OnOpenChanged += HandleOpenChanged;

        tasks = UIServices.Tasks;
        if (tasks != null)
        {
            tasks.OnTaskActivated += HandleTaskActivated;
            tasks.OnTaskCompleted += HandleTaskFinished;
            tasks.OnTaskFailed += HandleTaskFinished;
            tasks.OnTaskCleared += HandleTaskFinished;
        }

        HandleOpenChanged(phone.IsOpen);
        UpdateBadge();
    }

    private void OnDestroy()
    {
        if (phone != null) phone.OnOpenChanged -= HandleOpenChanged;

        if (tasks == null) return;

        tasks.OnTaskActivated -= HandleTaskActivated;
        tasks.OnTaskCompleted -= HandleTaskFinished;
        tasks.OnTaskFailed -= HandleTaskFinished;
        tasks.OnTaskCleared -= HandleTaskFinished;
    }

    private void HandleTaskActivated(TaskLogic task)
    {
        if (phone.IsOpen) return;

        unread.Add(task);
        UpdateBadge();
        Buzz();
    }

    private void HandleTaskFinished(TaskLogic task)
    {
        if (unread.Remove(task)) UpdateBadge();
    }

    private void HandleOpenChanged(bool open)
    {
        visuals.gameObject.SetActive(!open);

        if (!open) return;

        StopBuzz();
        unread.Clear();
        UpdateBadge();
    }

    private void UpdateBadge()
    {
        int count = unread.Count;
        bool visible = count > 0;
        badge.SetActive(visible);
        if (!visible) return;

        if (count > maxBadgeCount) badgeCount.SetText("{0}+", maxBadgeCount);
        else badgeCount.SetText("{0}", count);
    }

    private void Buzz()
    {
        StopBuzz();
        buzzRoutine = StartCoroutine(Shake());
    }

    private void StopBuzz()
    {
        if (buzzRoutine != null) StopCoroutine(buzzRoutine);
        buzzRoutine = null;
        visuals.localRotation = Quaternion.identity;
    }

    private IEnumerator Shake()
    {
        yield return UITween.Shake(visuals, buzzDuration, buzzShakes, buzzAngle);
        buzzRoutine = null;
    }
}
