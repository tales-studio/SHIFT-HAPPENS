using System.Collections;
using UnityEngine;

namespace ShiftHappens.Sequences
{
    public class WaitStep : SequenceStep
    {
        [SerializeField, Min(0f)] private float seconds = 1f;

        private Coroutine routine;

        protected override void OnEnter()
        {
            routine = StartCoroutine(Wait());
        }

        protected override void OnExit()
        {
            if (routine == null) return;

            StopCoroutine(routine);
            routine = null;
        }

        private IEnumerator Wait()
        {
            yield return new WaitForSeconds(seconds);
            routine = null;
            Complete();
        }
    }
}
