public interface IRealityPolicy
{
    RealityLayer DecideRoom(RealityRoom room);
    RealityLayer DecideTask(TaskLogic task, RealityRoom room);
}
