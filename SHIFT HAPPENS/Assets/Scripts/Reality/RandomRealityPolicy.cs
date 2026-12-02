using UnityEngine;

[DisallowMultipleComponent]
public class RandomRealityPolicy : MonoBehaviour, IRealityPolicy
{
    [SerializeField, Range(0f, 1f)] private float roomChance = 0.05f;
    [SerializeField, Range(0f, 1f)] private float taskChance = 0.05f;
    [SerializeField, Min(1f)] private float maxAnxietyMultiplier = 2f;

    public float CurrentRoomChance => WithAnxiety(roomChance);
    public float CurrentTaskChance => WithAnxiety(taskChance);

    private float AnxietyMultiplier => Mathf.Lerp(1f, maxAnxietyMultiplier, Anxiety);

    private static float Anxiety => AnxietyManager.Instance != null ? AnxietyManager.Instance.NormalizedAnxiety : 0f;

    public RealityLayer DecideRoom(RealityRegion room) => Roll(CurrentRoomChance);

    public RealityLayer DecideTask(TaskLogic task, RealityRegion room) => Roll(CurrentTaskChance);

    private float WithAnxiety(float chance) => Mathf.Clamp01(chance * AnxietyMultiplier);

    private static RealityLayer Roll(float chance) => Random.value < chance ? RealityLayer.Squizo : RealityLayer.Normal;
}
