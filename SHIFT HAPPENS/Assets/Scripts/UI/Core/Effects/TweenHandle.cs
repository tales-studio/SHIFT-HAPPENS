namespace ShiftHappens.UI
{
    public readonly struct TweenHandle
    {
        public static readonly TweenHandle None = default;

        internal readonly int Index;
        internal readonly uint Version;

        internal TweenHandle(int index, uint version)
        {
            Index = index;
            Version = version;
        }

        public bool IsActive => Version != 0 && UITweenRunner.IsAlive(Index, Version);

        public void Cancel()
        {
            if (Version != 0) UITweenRunner.Cancel(Index, Version);
        }

        public void Complete()
        {
            if (Version != 0) UITweenRunner.Complete(Index, Version);
        }
    }
}
