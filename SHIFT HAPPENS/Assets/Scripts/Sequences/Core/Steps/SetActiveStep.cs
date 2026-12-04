using UnityEngine;

namespace ShiftHappens.Sequences
{
    public class SetActiveStep : SequenceStep
    {
        [SerializeField] private GameObject[] targets = new GameObject[0];
        [SerializeField] private bool active = true;

        protected override void OnEnter()
        {
            Apply();
            Complete();
        }

        protected override void OnFastForward()
        {
            Apply();
        }

        private void Apply()
        {
            foreach (GameObject target in targets)
            {
                if (target != null) target.SetActive(active);
            }
        }
    }
}
