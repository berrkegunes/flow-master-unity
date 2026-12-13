using System;

namespace FlowMaster.Core
{
    /// <summary>
    /// Logical state of a single cell on the board.
    /// </summary>
    public sealed class TileState
    {
        public GridCoord Coord { get; }
        public TileType Type { get; }
        public FlowColor Color { get; }
        public bool IsRotatable { get; }
        public Direction InitialDirection { get; }
        public Direction CurrentDirection { get; private set; }

        public TileState(
            GridCoord coord,
            TileType type,
            Direction initialDirection = Direction.North,
            FlowColor color = FlowColor.None,
            bool isRotatable = false)
        {
            Coord = coord;
            Type = type;
            InitialDirection = initialDirection;
            CurrentDirection = initialDirection;
            Color = color;
            IsRotatable = isRotatable;
        }

        public bool TryRotateClockwise()
        {
            if (!IsRotatable)
            {
                return false;
            }

            CurrentDirection = CurrentDirection.RotateClockwise();
            return true;
        }

        public void ResetDirection()
        {
            CurrentDirection = InitialDirection;
        }

        public TileState Clone()
        {
            TileState copy = new TileState(Coord, Type, InitialDirection, Color, IsRotatable);
            copy.CurrentDirection = CurrentDirection;
            return copy;
        }
    }
}
