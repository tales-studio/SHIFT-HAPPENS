using ShiftHappens.Sequences;
using UnityEngine;

public class PlacePlayerStep : SequenceStep
{
    [SerializeField] private Transform destination;
    [SerializeField] private bool turnPlayer = true;
    [SerializeField] private Vector2 facing = Vector2.down;

    protected override void OnEnter()
    {
        Place();
        Complete();
    }

    protected override void OnFastForward()
    {
        Place();
    }

    private void Place()
    {
        Player player = Player.Instance;
        if (destination == null || player == null) return;

        player.Teleporter.PlaceAt(destination.position);
        if (turnPlayer) player.Movement.Face(facing);
    }
}
