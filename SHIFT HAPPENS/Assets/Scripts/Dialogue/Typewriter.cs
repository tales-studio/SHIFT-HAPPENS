using System;
using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class Typewriter : MonoBehaviour
{
    private const int AllCharacters = 99999;

    [SerializeField] private TMP_Text target;
    [SerializeField, Min(1f)] private float charactersPerSecond = 40f;
    [SerializeField] private bool useUnscaledTime;

    private Coroutine routine;

    public event Action Finished;

    public bool IsTyping => routine != null;

    private float DeltaTime => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    private void OnDisable()
    {
        routine = null;
        ShowAll();
    }

    public void Type(string text)
    {
        Stop();
        target.text = text;
        target.maxVisibleCharacters = 0;
        routine = StartCoroutine(Reveal());
    }

    public void Complete()
    {
        if (!IsTyping) return;

        Stop();
        Finish();
    }

    public void Stop()
    {
        if (routine == null) return;

        StopCoroutine(routine);
        routine = null;
    }

    private IEnumerator Reveal()
    {
        target.ForceMeshUpdate();
        int total = target.textInfo.characterCount;
        float shown = 0f;

        while (shown < total)
        {
            shown += charactersPerSecond * DeltaTime;
            target.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }

        routine = null;
        Finish();
    }

    private void Finish()
    {
        ShowAll();
        Finished?.Invoke();
    }

    private void ShowAll()
    {
        if (target != null) target.maxVisibleCharacters = AllCharacters;
    }
}
