using ShiftHappens.Sequences;
using UnityEngine;

// Paso de secuencia: todos los estudiantes dejan lo que hacen y aparecen en su habitación.
// Sirve para la secuencia del apagón y para la del reinicio.
public class SendStudentsToBedStep : SequenceStep
{
    protected override void OnEnter()
    {
        SendAll();
        Complete();
    }

    protected override void OnFastForward()
    {
        SendAll();
    }

    private static void SendAll()
    {
        foreach (StudentBehaviour student in Object.FindObjectsByType<StudentBehaviour>(FindObjectsSortMode.None))
            student.ResetToBedroom();
    }
}
