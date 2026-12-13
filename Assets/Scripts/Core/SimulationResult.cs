using System.Collections.Generic;

namespace FlowMaster.Core
{
    public enum SimulationOutcome
    {
        Idle = 0,
        Running = 1,
        Won = 2,
        Failed = 3
    }

    public enum FailureReason
    {
        None = 0,
        OutOfBounds = 1,
        EnteredEmptyTile = 2,
        HitBlockedTile = 3,
        WrongTargetColor = 4,
        TargetAlreadyOccupied = 5,
        SphereCollision = 6,
        InfiniteLoop = 7,
        MaxTicksExceeded = 8,
        InvalidStartTile = 9
    }

    /// <summary>
    /// Snapshot of one deterministic simulation tick produced by <see cref="SimulationEngine"/>.
    /// Consumed by the presentation layer to interpolate movement and show feedback.
    /// </summary>
    public sealed class SimulationStepReport
    {
        public int TickIndex { get; }
        public SimulationOutcome Outcome { get; }
        public FailureReason FailureReason { get; }
        public string Message { get; }
        public IReadOnlyList<int> FailedSphereIds { get; }
        public IReadOnlyList<GridCoord> HighlightedErrorCoords { get; }

        public SimulationStepReport(
            int tickIndex,
            SimulationOutcome outcome,
            FailureReason failureReason,
            string message,
            IReadOnlyList<int> failedSphereIds,
            IReadOnlyList<GridCoord> highlightedErrorCoords)
        {
            TickIndex = tickIndex;
            Outcome = outcome;
            FailureReason = failureReason;
            Message = message;
            FailedSphereIds = failedSphereIds;
            HighlightedErrorCoords = highlightedErrorCoords;
        }
    }
}
