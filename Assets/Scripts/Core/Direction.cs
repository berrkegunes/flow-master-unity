namespace FlowMaster.Core
{
    /// <summary>
    /// Cardinal movement directions on the 6x6 board.
    /// Ordered clockwise so rotating +90 degrees increments the enum value modulo 4.
    /// </summary>
    public enum Direction
    {
        North = 0, // +Y (world +Z)
        East = 1,  // +X (world +X)
        South = 2, // -Y (world -Z)
        West = 3   // -X (world -X)
    }

    public static class DirectionExtensions
    {
        public static Direction RotateClockwise(this Direction direction)
        {
            return (Direction)(((int)direction + 1) & 3);
        }

        public static Direction RotateCounterClockwise(this Direction direction)
        {
            return (Direction)(((int)direction + 3) & 3);
        }

        public static GridCoord ToDelta(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return new GridCoord(0, 1);
                case Direction.East: return new GridCoord(1, 0);
                case Direction.South: return new GridCoord(0, -1);
                case Direction.West: return new GridCoord(-1, 0);
                default: return new GridCoord(0, 0);
            }
        }

        public static float ToYawDegrees(this Direction direction)
        {
            return (int)direction * 90f;
        }
    }
}
