using System;

namespace FlowMaster.Core
{
    /// <summary>
    /// Logical representation of the puzzle grid (default 6x6).
    /// </summary>
    public sealed class BoardState
    {
        public const int DefaultSize = 6;

        public int Width { get; }
        public int Height { get; }

        private readonly TileState[,] _tiles;

        public BoardState(int width = DefaultSize, int height = DefaultSize)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException("Board dimensions must be positive.");
            }

            Width = width;
            Height = height;
            _tiles = new TileState[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    GridCoord coord = new GridCoord(x, y);
                    _tiles[x, y] = new TileState(coord, TileType.Empty);
                }
            }
        }

        public bool IsInBounds(GridCoord coord)
        {
            return coord.X >= 0 && coord.X < Width && coord.Y >= 0 && coord.Y < Height;
        }

        public TileState GetTile(GridCoord coord)
        {
            if (!IsInBounds(coord))
            {
                throw new ArgumentOutOfRangeException(nameof(coord), $"Coordinate {coord} is outside {Width}x{Height} board.");
            }

            return _tiles[coord.X, coord.Y];
        }

        public TileState GetTile(int x, int y)
        {
            return GetTile(new GridCoord(x, y));
        }

        public void SetTile(TileState tile)
        {
            if (tile == null)
            {
                throw new ArgumentNullException(nameof(tile));
            }

            if (!IsInBounds(tile.Coord))
            {
                throw new ArgumentOutOfRangeException(nameof(tile), $"Tile coordinate {tile.Coord} is outside {Width}x{Height} board.");
            }

            _tiles[tile.Coord.X, tile.Coord.Y] = tile;
        }

        public bool TryRotateTile(GridCoord coord, out Direction newDirection)
        {
            if (!IsInBounds(coord))
            {
                newDirection = Direction.North;
                return false;
            }

            TileState tile = _tiles[coord.X, coord.Y];
            bool rotated = tile.TryRotateClockwise();
            newDirection = tile.CurrentDirection;
            return rotated;
        }

        public void ResetAllTileDirections()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    _tiles[x, y].ResetDirection();
                }
            }
        }

        public BoardState Clone()
        {
            BoardState copy = new BoardState(Width, Height);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    copy._tiles[x, y] = _tiles[x, y].Clone();
                }
            }

            return copy;
        }
    }
}
