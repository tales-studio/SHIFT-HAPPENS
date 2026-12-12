using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class Stair : MonoBehaviour
{
    private static readonly List<Stair> active = new List<Stair>();

    [SerializeField] private Transform landingA;
    [SerializeField] private Transform landingB;

    [Header("Player")]
    [SerializeField] private StairEntry entryA;
    [SerializeField] private StairEntry entryB;
    [SerializeField] private Collider2D playerStairCollider;

    public static IReadOnlyList<Stair> All => active;

    public Transform LandingA => landingA;
    public Transform LandingB => landingB;
    public bool IsValid => landingA != null && landingB != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active.Clear();

    private void OnEnable()
    {
        if (!active.Contains(this)) active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    public Transform OtherLanding(Transform landing) => landing == landingA ? landingB : landingA;

    public void Enter(StairEntry entry, Collider2D other)
    {
        if (!IsPlayer(other)) return;

        Transform destination = DestinationFrom(entry);
        if (destination == null) return;

        PlayerTeleporter teleporter = other.GetComponentInParent<PlayerTeleporter>();
        if (teleporter == null)
        {
            Debug.LogError($"{name}: no PlayerTeleporter on the collider that entered the stairs.", this);
            return;
        }

        teleporter.Teleport(destination);
    }

    private Transform DestinationFrom(StairEntry entry)
    {
        if (entry == entryA) return landingB;
        return entry == entryB ? landingA : null;
    }

    private bool IsPlayer(Collider2D other) =>
        playerStairCollider != null ? other == playerStairCollider : other.GetComponentInParent<Player>() != null;

    private void OnDrawGizmos()
    {
        if (!IsValid) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(landingA.position, 1f);
        Gizmos.DrawWireSphere(landingB.position, 1f);
        Gizmos.DrawLine(landingA.position, landingB.position);
        DrawEntry(entryA, landingB);
        DrawEntry(entryB, landingA);
    }

    private static void DrawEntry(StairEntry entry, Transform destination)
    {
        if (entry == null) return;

        Gizmos.DrawWireCube(entry.transform.position, Vector3.one * 2f);
        Gizmos.DrawLine(entry.transform.position, destination.position);
    }
}