namespace FlowMaster.Core
{
    /// <summary>
    /// Functional type of each tile on the puzzle board.
    /// </summary>
    public enum TileType
    {
        /// <summary>Open void/floor with no conveyor track; entering fails the run.</summary>
        Empty = 0,

        /// <summary>Directional conveyor that advances spheres by one cell in its facing direction.</summary>
        Conveyor = 1,

        /// <summary>Sphere spawn emitter that launches its sphere in a fixed direction.</summary>
        Source = 2,

        /// <summary>Color-coded destination goal that captures a matching energy sphere.</summary>
        Target = 3,

        /// <summary>Impassable obstacle pillar; entering fails the run.</summary>
        Blocked = 4
    }
}
