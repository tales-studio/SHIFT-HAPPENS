public interface IRealityPolicy
{
    RealityLayer DecideRoom(RealityRegion room);
    RealityLayer DecideTask(TaskLogic task, RealityRegion room);
}
