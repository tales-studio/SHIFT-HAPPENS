using UnityEngine;

namespace ShiftHappens.UI
{
    [DisallowMultipleComponent]
    public class BouncingDots : MonoBehaviour
    {
        [SerializeField] private Transform[] dots = new Transform[0];
        [SerializeField, Min(0f)] private float height = 6f;
        [SerializeField, Min(0f)] private float speed = 6f;
        [SerializeField, Min(0f)] private float stagger = 0.6f;
        [SerializeField] private bool useUnscaledTime = true;

        private Vector3[] basePositions;
        private float time;

        private void Awake()
        {
            basePositions = new Vector3[dots.Length];
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] != null) basePositions[i] = dots[i].localPosition;
            }
        }

        private void OnEnable()
        {
            time = 0f;
        }

        private void OnDisable()
        {
            if (basePositions == null) return;

            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] != null) dots[i].localPosition = basePositions[i];
            }
        }

        private void Update()
        {
            time += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] == null) continue;

                float wave = Mathf.Max(0f, Mathf.Sin(time * speed - i * stagger));
                dots[i].localPosition = basePositions[i] + Vector3.up * wave * height;
            }
        }
    }
}
