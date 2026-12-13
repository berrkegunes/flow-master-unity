using System;
using System.Collections.Generic;
using UnityEngine;
using FlowMaster.Core;

namespace FlowMaster.Data
{
    /// <summary>
    /// ScriptableObject asset representing a puzzle level editable in the Unity Inspector.
    /// Converts cleanly into an immutable <see cref="LevelConfig"/> for the Core simulation engine.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "Flow Master/Level Definition")]
    public sealed class LevelDefinitionSO : ScriptableObject
    {
        [Serializable]
        public struct SerializedTile
        {
            public int X;
            public int Y;
            public TileType Type;
            public Direction Direction;
            public FlowColor Color;
            public bool IsRotatable;
        }

        [Serializable]
        public struct SerializedSphere
        {
            public int Id;
            public FlowColor Color;
            public int StartX;
            public int StartY;
        }

        [Header("Metadata")]
        public string LevelId = "level_01";
        public string DisplayName = "Level 1 - First Flow";

        [Header("Board Settings")]
        [Min(2)] public int Width = BoardState.DefaultSize;
        [Min(2)] public int Height = BoardState.DefaultSize;
        [Min(8)] public int MaxTicks = 64;

        [Header("Tiles & Spheres")]
        public List<SerializedTile> Tiles = new List<SerializedTile>();
        public List<SerializedSphere> Spheres = new List<SerializedSphere>();

        public LevelConfig ToLevelConfig()
        {
            List<TileConfig> tileConfigs = new List<TileConfig>(Tiles.Count);
            for (int i = 0; i < Tiles.Count; i++)
            {
                SerializedTile t = Tiles[i];
                tileConfigs.Add(new TileConfig(
                    new GridCoord(t.X, t.Y),
                    t.Type,
                    t.Direction,
                    t.Color,
                    t.IsRotatable));
            }

            List<SphereSpawnConfig> sphereConfigs = new List<SphereSpawnConfig>(Spheres.Count);
            for (int i = 0; i < Spheres.Count; i++)
            {
                SerializedSphere s = Spheres[i];
                sphereConfigs.Add(new SphereSpawnConfig(
                    s.Id,
                    s.Color,
                    new GridCoord(s.StartX, s.StartY)));
            }

            return new LevelConfig(LevelId, DisplayName, Width, Height, tileConfigs, sphereConfigs, MaxTicks);
        }

        public void PopulateFromConfig(LevelConfig config)
        {
            if (config == null)
            {
                return;
            }

            LevelId = config.LevelId;
            DisplayName = config.DisplayName;
            Width = config.Width;
            Height = config.Height;
            MaxTicks = config.MaxTicks;

            Tiles.Clear();
            for (int i = 0; i < config.Tiles.Count; i++)
            {
                TileConfig t = config.Tiles[i];
                Tiles.Add(new SerializedTile
                {
                    X = t.Coord.X,
                    Y = t.Coord.Y,
                    Type = t.Type,
                    Direction = t.Direction,
                    Color = t.Color,
                    IsRotatable = t.IsRotatable
                });
            }

            Spheres.Clear();
            for (int i = 0; i < config.Spheres.Count; i++)
            {
                SphereSpawnConfig s = config.Spheres[i];
                Spheres.Add(new SerializedSphere
                {
                    Id = s.Id,
                    Color = s.Color,
                    StartX = s.StartCoord.X,
                    StartY = s.StartCoord.Y
                });
            }
        }
    }
}
