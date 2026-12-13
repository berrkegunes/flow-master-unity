using System;
using System.Collections.Generic;

namespace FlowMaster.Core
{
    /// <summary>
    /// Pure C# blueprint describing a single tile in a level definition.
    /// </summary>
    [Serializable]
    public struct TileConfig
    {
        public GridCoord Coord;
        public TileType Type;
        public Direction Direction;
        public FlowColor Color;
        public bool IsRotatable;

        public TileConfig(
            GridCoord coord,
            TileType type,
            Direction direction = Direction.North,
            FlowColor color = FlowColor.None,
            bool isRotatable = false)
        {
            Coord = coord;
            Type = type;
            Direction = direction;
            Color = color;
            IsRotatable = isRotatable;
        }
    }

    /// <summary>
    /// Pure C# blueprint describing a sphere spawn in a level definition.
    /// </summary>
    [Serializable]
    public struct SphereSpawnConfig
    {
        public int Id;
        public FlowColor Color;
        public GridCoord StartCoord;

        public SphereSpawnConfig(int id, FlowColor color, GridCoord startCoord)
        {
            Id = id;
            Color = color;
            StartCoord = startCoord;
        }
    }

    /// <summary>
    /// Immutable level configuration consumed by the simulation engine and board builder.
    /// </summary>
    public sealed class LevelConfig
    {
        public string LevelId { get; }
        public string DisplayName { get; }
        public int Width { get; }
        public int Height { get; }
        public int MaxTicks { get; }
        public IReadOnlyList<TileConfig> Tiles { get; }
        public IReadOnlyList<SphereSpawnConfig> Spheres { get; }

        public LevelConfig(
            string levelId,
            string displayName,
            int width,
            int height,
            IReadOnlyList<TileConfig> tiles,
            IReadOnlyList<SphereSpawnConfig> spheres,
            int maxTicks = 64)
        {
            LevelId = string.IsNullOrWhiteSpace(levelId) ? "level_unnamed" : levelId;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? LevelId : displayName;
            Width = width;
            Height = height;
            MaxTicks = maxTicks > 0 ? maxTicks : 64;
            Tiles = tiles ?? Array.Empty<TileConfig>();
            Spheres = spheres ?? Array.Empty<SphereSpawnConfig>();
        }

        public BoardState CreateBoardState()
        {
            BoardState board = new BoardState(Width, Height);
            for (int i = 0; i < Tiles.Count; i++)
            {
                TileConfig cfg = Tiles[i];
                if (board.IsInBounds(cfg.Coord))
                {
                    board.SetTile(new TileState(
                        cfg.Coord,
                        cfg.Type,
                        cfg.Direction,
                        cfg.Color,
                        cfg.IsRotatable));
                }
            }

            return board;
        }
    }
}
