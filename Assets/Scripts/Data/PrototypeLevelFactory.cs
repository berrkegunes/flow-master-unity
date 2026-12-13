using System.Collections.Generic;
using FlowMaster.Core;

namespace FlowMaster.Data
{
    /// <summary>
    /// Curated, breathing 6x6 prototype levels with clean negative space (Empty floor tiles)
    /// and a gentle difficulty curve: 1 sphere -> 2 separated lanes -> 2 weaving lanes -> 3 simultaneous lanes.
    /// </summary>
    public static class PrototypeLevelFactory
    {
        public static List<LevelConfig> CreateDefaultLevels()
        {
            return new List<LevelConfig>
            {
                CreateLevel1_FirstSpark(),
                CreateLevel2_DualFlow(),
                CreateLevel3_TwinWeave(),
                CreateLevel4_TriCore()
            };
        }

        /// <summary>
        /// Level 1 (1 sphere: Cyan) — Instant, clutter-free onboarding.
        /// Only 9 rotatable conveyors with generous empty space so the player grasps the mechanic in 3 seconds.
        /// Verified solutions (both upper and lower bypasses work!):
        /// - Upper (7 steps): (0,3) E -> (1,3) E -> (2,3) N -> (2,4) E -> (3,4) E -> (4,4) S -> (4,3) E -> (5,3)
        /// - Lower (7 steps): (0,3) E -> (1,3) E -> (2,3) S -> (2,2) E -> (3,2) E -> (4,2) N -> (4,3) E -> (5,3)
        /// </summary>
        public static LevelConfig CreateLevel1_FirstSpark()
        {
            TileConfig[,] grid = CreateEmptyGrid();

            SetTile(grid, 0, 3, TileType.Source, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 5, 3, TileType.Target, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 3, 3, TileType.Blocked);

            // Clean corridor around the central obstacle
            SetConveyor(grid, 1, 3, Direction.East);
            SetConveyor(grid, 2, 3, Direction.East);  // Hits obstacle unless rotated North or South
            SetConveyor(grid, 4, 3, Direction.East);

            // Upper bypass
            SetConveyor(grid, 2, 4, Direction.East);
            SetConveyor(grid, 3, 4, Direction.East);
            SetConveyor(grid, 4, 4, Direction.East);  // Rotate 1x -> South

            // Lower bypass (optional alternative route)
            SetConveyor(grid, 2, 2, Direction.South); // Rotate -> East if choosing lower lane
            SetConveyor(grid, 3, 2, Direction.East);
            SetConveyor(grid, 4, 2, Direction.East);  // Rotate -> North if choosing lower lane

            List<SphereSpawnConfig> spheres = new List<SphereSpawnConfig>
            {
                new SphereSpawnConfig(1, FlowColor.Cyan, new GridCoord(0, 3))
            };

            return new LevelConfig(
                "level_01",
                "01  FIRST SPARK",
                6,
                6,
                FlattenGrid(grid),
                spheres,
                maxTicks: 40);
        }

        /// <summary>
        /// Level 2 (2 spheres: Cyan & Coral) — Clean dual corridors separated by calm empty space.
        /// Verified solution (7 steps):
        /// - Cyan:  (0,4) E -> (1,4) E -> (2,4) N -> (2,5) E -> (3,5) E -> (4,5) S -> (4,4) E -> (5,4)
        /// - Coral: (0,1) E -> (1,1) S -> (1,0) E -> (2,0) E -> (3,0) N -> (3,1) E -> (4,1) E -> (5,1)
        /// </summary>
        public static LevelConfig CreateLevel2_DualFlow()
        {
            TileConfig[,] grid = CreateEmptyGrid();

            // Upper Cyan channel
            SetTile(grid, 0, 4, TileType.Source, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 5, 4, TileType.Target, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 3, 4, TileType.Blocked);

            SetConveyor(grid, 1, 4, Direction.East);
            SetConveyor(grid, 2, 4, Direction.East);  // Rotate -> North
            SetConveyor(grid, 2, 5, Direction.East);
            SetConveyor(grid, 3, 5, Direction.East);
            SetConveyor(grid, 4, 5, Direction.East);  // Rotate -> South
            SetConveyor(grid, 4, 4, Direction.East);

            // Lower Coral channel
            SetTile(grid, 0, 1, TileType.Source, Direction.East, FlowColor.Coral, false);
            SetTile(grid, 5, 1, TileType.Target, Direction.East, FlowColor.Coral, false);
            SetTile(grid, 2, 1, TileType.Blocked);

            SetConveyor(grid, 1, 1, Direction.East);  // Rotate -> South
            SetConveyor(grid, 1, 0, Direction.East);
            SetConveyor(grid, 2, 0, Direction.East);
            SetConveyor(grid, 3, 0, Direction.South); // Rotate -> North
            SetConveyor(grid, 3, 1, Direction.East);
            SetConveyor(grid, 4, 1, Direction.East);

            List<SphereSpawnConfig> spheres = new List<SphereSpawnConfig>
            {
                new SphereSpawnConfig(1, FlowColor.Cyan, new GridCoord(0, 4)),
                new SphereSpawnConfig(2, FlowColor.Coral, new GridCoord(0, 1))
            };

            return new LevelConfig(
                "level_02",
                "02  DUAL FLOW",
                6,
                6,
                FlattenGrid(grid),
                spheres,
                maxTicks: 48);
        }

        /// <summary>
        /// Level 3 (2 spheres: Cyan & Amber) — Intertwined center with wrong-target & collision possibilities.
        /// Verified solution (7 steps):
        /// - Cyan:  (0,4) E -> (1,4) N -> (1,5) E -> (2,5) E -> (3,5) E -> (4,5) S -> (4,4) E -> (5,4)
        /// - Amber: (1,0) N -> (1,1) N -> (1,2) E -> (2,2) S -> (2,1) E -> (3,1) E -> (4,1) E -> (5,1)
        /// </summary>
        public static LevelConfig CreateLevel3_TwinWeave()
        {
            TileConfig[,] grid = CreateEmptyGrid();

            // Sources & Targets
            SetTile(grid, 0, 4, TileType.Source, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 5, 4, TileType.Target, Direction.East, FlowColor.Cyan, false);

            SetTile(grid, 1, 0, TileType.Source, Direction.North, FlowColor.Amber, false);
            SetTile(grid, 5, 1, TileType.Target, Direction.East, FlowColor.Amber, false);

            // Obstacles framing the middle weave
            SetTile(grid, 2, 4, TileType.Blocked);
            SetTile(grid, 3, 2, TileType.Blocked);
            SetTile(grid, 3, 3, TileType.Blocked);

            // Upper Cyan weave
            SetConveyor(grid, 1, 4, Direction.East);  // Needs North
            SetConveyor(grid, 1, 5, Direction.South); // Needs East
            SetConveyor(grid, 2, 5, Direction.East);
            SetConveyor(grid, 3, 5, Direction.North); // Needs East
            SetConveyor(grid, 4, 5, Direction.West);  // Needs South
            SetConveyor(grid, 4, 4, Direction.North); // Needs East

            // Lower Amber weave
            SetConveyor(grid, 1, 1, Direction.North);
            SetConveyor(grid, 1, 2, Direction.North); // Needs East
            SetConveyor(grid, 2, 2, Direction.East);  // Needs South
            SetConveyor(grid, 2, 1, Direction.South); // Needs East
            SetConveyor(grid, 3, 1, Direction.East);
            SetConveyor(grid, 4, 1, Direction.North); // Needs East

            // Connecting decoy crossroads (lets players explore & test collisions/wrong targets)
            SetConveyor(grid, 1, 3, Direction.East);
            SetConveyor(grid, 2, 3, Direction.South);
            SetConveyor(grid, 4, 3, Direction.South);
            SetConveyor(grid, 4, 2, Direction.East);

            List<SphereSpawnConfig> spheres = new List<SphereSpawnConfig>
            {
                new SphereSpawnConfig(1, FlowColor.Cyan, new GridCoord(0, 4)),
                new SphereSpawnConfig(2, FlowColor.Amber, new GridCoord(1, 0))
            };

            return new LevelConfig(
                "level_03",
                "03  TWIN WEAVE",
                6,
                6,
                FlattenGrid(grid),
                spheres,
                maxTicks: 48);
        }

        /// <summary>
        /// Level 4 (3 spheres: Cyan, Emerald, Coral) — Full 3-stream 6x6 puzzle.
        /// Verified vertex-disjoint solution (7 steps):
        /// - Cyan:    (0,5) E -> (1,5) E -> (2,5) S -> (2,4) E -> (3,4) E -> (4,4) N -> (4,5) E -> (5,5)
        /// - Emerald: (0,3) E -> (1,3) E -> (2,3) E -> (3,3) S -> (3,2) E -> (4,2) E -> (5,2)
        /// - Coral:   (0,0) E -> (1,0) E -> (2,0) E -> (3,0) E -> (4,0) N -> (4,1) E -> (5,1)
        /// </summary>
        public static LevelConfig CreateLevel4_TriCore()
        {
            TileConfig[,] grid = CreateEmptyGrid();

            // Obstacles
            SetTile(grid, 3, 5, TileType.Blocked);
            SetTile(grid, 2, 2, TileType.Blocked);
            SetTile(grid, 3, 1, TileType.Blocked);

            // Sources
            SetTile(grid, 0, 5, TileType.Source, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 0, 3, TileType.Source, Direction.East, FlowColor.Emerald, false);
            SetTile(grid, 0, 0, TileType.Source, Direction.East, FlowColor.Coral, false);

            // Targets
            SetTile(grid, 5, 5, TileType.Target, Direction.East, FlowColor.Cyan, false);
            SetTile(grid, 5, 2, TileType.Target, Direction.East, FlowColor.Emerald, false);
            SetTile(grid, 5, 1, TileType.Target, Direction.East, FlowColor.Coral, false);

            // Cyan lane
            SetConveyor(grid, 1, 5, Direction.East);
            SetConveyor(grid, 2, 5, Direction.North); // Needs South
            SetConveyor(grid, 2, 4, Direction.South); // Needs East
            SetConveyor(grid, 3, 4, Direction.East);
            SetConveyor(grid, 4, 4, Direction.East);  // Needs North
            SetConveyor(grid, 4, 5, Direction.South); // Needs East

            // Emerald lane
            SetConveyor(grid, 1, 3, Direction.South); // Needs East
            SetConveyor(grid, 2, 3, Direction.East);
            SetConveyor(grid, 3, 3, Direction.North); // Needs South
            SetConveyor(grid, 3, 2, Direction.West);  // Needs East
            SetConveyor(grid, 4, 2, Direction.East);

            // Coral lane
            SetConveyor(grid, 1, 0, Direction.East);
            SetConveyor(grid, 2, 0, Direction.North); // Needs East
            SetConveyor(grid, 3, 0, Direction.East);
            SetConveyor(grid, 4, 0, Direction.East);  // Needs North
            SetConveyor(grid, 4, 1, Direction.South); // Needs East

            // Extra tactical decoys
            SetConveyor(grid, 4, 3, Direction.South);
            SetConveyor(grid, 1, 2, Direction.East);
            SetConveyor(grid, 2, 1, Direction.East);

            List<SphereSpawnConfig> spheres = new List<SphereSpawnConfig>
            {
                new SphereSpawnConfig(1, FlowColor.Cyan, new GridCoord(0, 5)),
                new SphereSpawnConfig(2, FlowColor.Emerald, new GridCoord(0, 3)),
                new SphereSpawnConfig(3, FlowColor.Coral, new GridCoord(0, 0))
            };

            return new LevelConfig(
                "level_04",
                "04  TRI-CORE",
                6,
                6,
                FlattenGrid(grid),
                spheres,
                maxTicks: 64);
        }

        private static TileConfig[,] CreateEmptyGrid()
        {
            TileConfig[,] grid = new TileConfig[6, 6];
            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    grid[x, y] = new TileConfig(new GridCoord(x, y), TileType.Empty);
                }
            }

            return grid;
        }

        private static void SetTile(
            TileConfig[,] grid,
            int x,
            int y,
            TileType type,
            Direction direction = Direction.North,
            FlowColor color = FlowColor.None,
            bool isRotatable = false)
        {
            grid[x, y] = new TileConfig(new GridCoord(x, y), type, direction, color, isRotatable);
        }

        private static void SetConveyor(TileConfig[,] grid, int x, int y, Direction direction)
        {
            grid[x, y] = new TileConfig(new GridCoord(x, y), TileType.Conveyor, direction, FlowColor.None, isRotatable: true);
        }

        private static List<TileConfig> FlattenGrid(TileConfig[,] grid)
        {
            List<TileConfig> list = new List<TileConfig>(36);
            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    list.Add(grid[x, y]);
                }
            }

            return list;
        }
    }
}
