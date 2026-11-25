namespace BlindDelivery.Core.Run
{
    /// <summary>
    /// Holds the active run for components composed before the level prefab exists. The runner
    /// publishes its context here once; consumers read the current snapshot through this seam.
    /// </summary>
    public sealed class RunContextProvider
    {
        public RunContext Current { get; private set; }

        public void Set(RunContext context)
        {
            Current = context;
        }

        public RunSnapshot Snapshot => Current != null
            ? Current.Snapshot
            : default;
    }
}
