using UnityEngine;

[DisallowMultipleComponent]
public class StairEntry : MonoBehaviour
{
    [SerializeField] private Stair stair;

    public Stair Stair => stair;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (stair != null) stair.Enter(this, other);
    }
}
