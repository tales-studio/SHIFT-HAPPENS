using UnityEngine;

[DisallowMultipleComponent]
public class Stair : MonoBehaviour
{
    [SerializeField] private Transform landingA;
    [SerializeField] private Transform landingB;

    public Transform LandingA => landingA;
    public Transform LandingB => landingB;
    public bool IsValid => landingA != null && landingB != null;

    public Transform OtherLanding(Transform landing) => landing == landingA ? landingB : landingA;

    private void OnDrawGizmos()
    {
        if (!IsValid) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(landingA.position, 1f);
        Gizmos.DrawWireSphere(landingB.position, 1f);
        Gizmos.DrawLine(landingA.position, landingB.position);
    }
}
