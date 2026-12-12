using UnityEngine;

namespace ShiftHappens.UI
{
    public class IdleWobble : MonoBehaviour
    {
        [SerializeField] private float rotationAmplitude = 3f;
        [SerializeField, Min(0f)] private float rotationSpeed = 1.3f;
        [SerializeField, Min(0f)] private float scaleAmplitude = 0f;
        [SerializeField, Min(0f)] private float scaleSpeed = 2.2f;
        [SerializeField] private float phase;

        private Quaternion baseRotation;
        private Vector3 baseScale;
        private float time;

        private void Awake()
        {
            baseRotation = transform.localRotation;
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            transform.localRotation = baseRotation;
            if (scaleAmplitude > 0f) transform.localScale = baseScale;
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;

            float angle = Mathf.Sin((time + phase) * rotationSpeed) * rotationAmplitude;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);

            if (scaleAmplitude <= 0f) return;
            float pulse = 1f + Mathf.Sin((time + phase) * scaleSpeed) * scaleAmplitude;
            transform.localScale = baseScale * pulse;
        }
    }
}
