namespace FlowMaster.Core
{
    public enum SphereStatus
    {
        Ready = 0,
        Moving = 1,
        ReachedTarget = 2,
        Failed = 3
    }

    /// <summary>
    /// Logical state of a single colored energy sphere during planning and simulation.
    /// </summary>
    public sealed class SphereState
    {
        public int Id { get; }
        public FlowColor Color { get; }
        public GridCoord StartCoord { get; }
        public GridCoord PreviousCoord { get; private set; }
        public GridCoord CurrentCoord { get; private set; }
        public GridCoord IntendedCoord { get; private set; }
        public SphereStatus Status { get; private set; }

        public SphereState(int id, FlowColor color, GridCoord startCoord)
        {
            Id = id;
            Color = color;
            StartCoord = startCoord;
            ResetToStart();
        }

        public void ResetToStart()
        {
            PreviousCoord = StartCoord;
            CurrentCoord = StartCoord;
            IntendedCoord = StartCoord;
            Status = SphereStatus.Ready;
        }

        public void BeginExecution()
        {
            PreviousCoord = StartCoord;
            CurrentCoord = StartCoord;
            IntendedCoord = StartCoord;
            Status = SphereStatus.Moving;
        }

        public void AdvanceTo(GridCoord nextCoord, bool reachedTarget)
        {
            PreviousCoord = CurrentCoord;
            CurrentCoord = nextCoord;
            IntendedCoord = nextCoord;
            Status = reachedTarget ? SphereStatus.ReachedTarget : SphereStatus.Moving;
        }

        public void StayStill()
        {
            PreviousCoord = CurrentCoord;
            IntendedCoord = CurrentCoord;
        }

        public void MarkFailed(GridCoord failedTargetCoord)
        {
            PreviousCoord = CurrentCoord;
            IntendedCoord = failedTargetCoord;
            Status = SphereStatus.Failed;
        }
    }
}
