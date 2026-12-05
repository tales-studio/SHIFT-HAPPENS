namespace ShiftHappens.Locations.Generation
{
    public interface IGenerationPass
    {
        void Run(GenerationContext context);
    }
}
