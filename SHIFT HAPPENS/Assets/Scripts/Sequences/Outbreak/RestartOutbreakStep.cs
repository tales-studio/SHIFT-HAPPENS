using ShiftHappens.Sequences;
using UnityEngine;

// Paso de la secuencia de reinicio: deja el mundo como al empezar el Outbreak
public class RestartOutbreakStep : SequenceStep
{
    protected override void OnEnter()
    {
        Restart();
        Complete();
    }

    protected override void OnFastForward()
    {
        Restart();
    }

    private void Restart()
    {
        OutbreakRestart restart = GetComponentInParent<OutbreakRestart>();
        if (restart != null) restart.ResetWorld();
        else Debug.LogWarning(name + ": RestartOutbreakStep necesita un OutbreakRestart en un padre.", this);
    }
}
