using System;
using System.Collections.Generic;
using System.Text;

namespace FlowMaster.Core
{
    /// <summary>
    /// Pure, deterministic tick-based simulation engine for FLOW MASTER.
    /// Evaluates all active spheres simultaneously each tick, detecting:
    /// - Off-grid movement (OutOfBounds)
    /// - Entering Empty or Blocked tiles (Invalid path / obstacle)
    /// - Entering a mismatched target or already-occupied target
    /// - Same-cell and head-on swap collisions between spheres
    /// - Exact state cycles (InfiniteLoop) and max-tick timeouts
    /// </summary>
    public sealed class SimulationEngine
    {
        public BoardState Board { get; private set; }
        public SimulationOutcome Outcome { get; private set; }
        public FailureReason LastFailureReason { get; private set; }
        public int CurrentTick { get; private set; }
        public int MaxTicks { get; private set; }
        public IReadOnlyList<SphereState> Spheres => _spheres;

        private readonly List<SphereState> _spheres = new List<SphereState>();
        private readonly HashSet<GridCoord> _occupiedTargets = new HashSet<GridCoord>();
        private readonly HashSet<string> _visitedStates = new HashSet<string>();

        private struct PlannedMove
        {
            public SphereState Sphere;
            public GridCoord From;
            public GridCoord To;
            public bool ReachesMatchingTarget;
        }

        public void LoadLevel(LevelConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Board = config.CreateBoardState();
            MaxTicks = config.MaxTicks;
            _spheres.Clear();

            List<SphereSpawnConfig> sortedSpawns = new List<SphereSpawnConfig>(config.Spheres);
            sortedSpawns.Sort((a, b) => a.Id.CompareTo(b.Id));

            for (int i = 0; i < sortedSpawns.Count; i++)
            {
                SphereSpawnConfig spawn = sortedSpawns[i];
                _spheres.Add(new SphereState(spawn.Id, spawn.Color, spawn.StartCoord));
            }

            ResetExecutionState();
        }

        public bool TryRotateTile(GridCoord coord, out Direction newDirection)
        {
            if (Board == null || Outcome == SimulationOutcome.Running)
            {
                newDirection = Direction.North;
                return false;
            }

            return Board.TryRotateTile(coord, out newDirection);
        }

        /// <summary>
        /// Resets all spheres to their start positions and clears run state,
        /// preserving the player's current tile rotations.
        /// </summary>
        public void ResetExecutionState()
        {
            CurrentTick = 0;
            Outcome = SimulationOutcome.Idle;
            LastFailureReason = FailureReason.None;
            _occupiedTargets.Clear();
            _visitedStates.Clear();

            for (int i = 0; i < _spheres.Count; i++)
            {
                _spheres[i].ResetToStart();
            }
        }

        /// <summary>
        /// Resets both tile rotations and sphere positions to level defaults.
        /// </summary>
        public void ResetBoardAndExecution()
        {
            Board?.ResetAllTileDirections();
            ResetExecutionState();
        }

        /// <summary>
        /// Transitions from Planning/Idle into deterministic Execution.
        /// </summary>
        public SimulationStepReport StartSimulation()
        {
            ResetExecutionState();

            if (Board == null || _spheres.Count == 0)
            {
                Outcome = SimulationOutcome.Failed;
                LastFailureReason = FailureReason.InvalidStartTile;
                return new SimulationStepReport(
                    0,
                    Outcome,
                    LastFailureReason,
                    "No spheres configured in level.",
                    Array.Empty<int>(),
                    Array.Empty<GridCoord>());
            }

            for (int i = 0; i < _spheres.Count; i++)
            {
                SphereState sphere = _spheres[i];
                if (!Board.IsInBounds(sphere.StartCoord))
                {
                    sphere.MarkFailed(sphere.StartCoord);
                    Outcome = SimulationOutcome.Failed;
                    LastFailureReason = FailureReason.InvalidStartTile;
                    return new SimulationStepReport(
                        0,
                        Outcome,
                        LastFailureReason,
                        $"{sphere.Color} sphere starts outside the grid.",
                        new[] { sphere.Id },
                        Array.Empty<GridCoord>());
                }

                TileState startTile = Board.GetTile(sphere.StartCoord);
                if (startTile.Type != TileType.Source && startTile.Type != TileType.Conveyor)
                {
                    sphere.MarkFailed(sphere.StartCoord);
                    Outcome = SimulationOutcome.Failed;
                    LastFailureReason = FailureReason.InvalidStartTile;
                    return new SimulationStepReport(
                        0,
                        Outcome,
                        LastFailureReason,
                        $"{sphere.Color} sphere has no valid launcher tile.",
                        new[] { sphere.Id },
                        new[] { sphere.StartCoord });
                }

                sphere.BeginExecution();
            }

            Outcome = SimulationOutcome.Running;
            _visitedStates.Add(BuildStateSignature());

            return new SimulationStepReport(
                0,
                Outcome,
                FailureReason.None,
                "Simulation running...",
                Array.Empty<int>(),
                Array.Empty<GridCoord>());
        }

        /// <summary>
        /// Advances the simulation by exactly one deterministic grid tick.
        /// </summary>
        public SimulationStepReport Step()
        {
            if (Outcome != SimulationOutcome.Running)
            {
                return new SimulationStepReport(
                    CurrentTick,
                    Outcome,
                    LastFailureReason,
                    string.Empty,
                    Array.Empty<int>(),
                    Array.Empty<GridCoord>());
            }

            CurrentTick++;

            List<PlannedMove> moves = new List<PlannedMove>(_spheres.Count);
            List<int> failedSphereIds = new List<int>();
            List<GridCoord> errorCoords = new List<GridCoord>();
            FailureReason primaryFailure = FailureReason.None;
            string failureMessage = string.Empty;

            // 1. Compute intended next coordinate for every actively moving sphere.
            for (int i = 0; i < _spheres.Count; i++)
            {
                SphereState sphere = _spheres[i];
                if (sphere.Status != SphereStatus.Moving)
                {
                    sphere.StayStill();
                    continue;
                }

                TileState currentTile = Board.GetTile(sphere.CurrentCoord);
                GridCoord nextCoord = sphere.CurrentCoord.Step(currentTile.CurrentDirection);

                // Validate bounds and destination tile rules.
                if (!Board.IsInBounds(nextCoord))
                {
                    RegisterFailure(
                        sphere,
                        nextCoord,
                        FailureReason.OutOfBounds,
                        $"{sphere.Color} sphere left the 6x6 board!",
                        ref primaryFailure,
                        ref failureMessage,
                        failedSphereIds,
                        errorCoords,
                        addCoordIfInBounds: false);
                    errorCoords.Add(sphere.CurrentCoord);
                    continue;
                }

                TileState nextTile = Board.GetTile(nextCoord);
                bool reachesMatchingTarget = false;

                switch (nextTile.Type)
                {
                    case TileType.Empty:
                        RegisterFailure(
                            sphere,
                            nextCoord,
                            FailureReason.EnteredEmptyTile,
                            $"{sphere.Color} sphere ran onto an empty tile!",
                            ref primaryFailure,
                            ref failureMessage,
                            failedSphereIds,
                            errorCoords,
                            addCoordIfInBounds: true);
                        continue;

                    case TileType.Blocked:
                        RegisterFailure(
                            sphere,
                            nextCoord,
                            FailureReason.HitBlockedTile,
                            $"{sphere.Color} sphere hit an obstacle!",
                            ref primaryFailure,
                            ref failureMessage,
                            failedSphereIds,
                            errorCoords,
                            addCoordIfInBounds: true);
                        continue;

                    case TileType.Target:
                        if (nextTile.Color != sphere.Color)
                        {
                            RegisterFailure(
                                sphere,
                                nextCoord,
                                FailureReason.WrongTargetColor,
                                $"{sphere.Color} sphere entered {nextTile.Color} target!",
                                ref primaryFailure,
                                ref failureMessage,
                                failedSphereIds,
                                errorCoords,
                                addCoordIfInBounds: true);
                            continue;
                        }

                        if (_occupiedTargets.Contains(nextCoord))
                        {
                            RegisterFailure(
                                sphere,
                                nextCoord,
                                FailureReason.TargetAlreadyOccupied,
                                $"{sphere.Color} target is already occupied!",
                                ref primaryFailure,
                                ref failureMessage,
                                failedSphereIds,
                                errorCoords,
                                addCoordIfInBounds: true);
                            continue;
                        }

                        reachesMatchingTarget = true;
                        break;

                    case TileType.Conveyor:
                    case TileType.Source:
                        break;
                }

                moves.Add(new PlannedMove
                {
                    Sphere = sphere,
                    From = sphere.CurrentCoord,
                    To = nextCoord,
                    ReachesMatchingTarget = reachesMatchingTarget
                });
            }

            // 2. Detect sphere-to-sphere collisions among valid planned moves.
            //    a) Two spheres moving into the exact same cell.
            //    b) Two spheres swapping cells head-on (A->B and B->A on the same tick).
            for (int i = 0; i < moves.Count; i++)
            {
                for (int j = i + 1; j < moves.Count; j++)
                {
                    PlannedMove a = moves[i];
                    PlannedMove b = moves[j];

                    bool sameDestination = a.To == b.To;
                    bool headOnSwap = a.From == b.To && a.To == b.From;

                    if (sameDestination || headOnSwap)
                    {
                        string msg = sameDestination
                            ? $"Collision! {a.Sphere.Color} and {b.Sphere.Color} met at {a.To}."
                            : $"Head-on collision between {a.Sphere.Color} and {b.Sphere.Color}!";

                        RegisterFailure(
                            a.Sphere,
                            a.To,
                            FailureReason.SphereCollision,
                            msg,
                            ref primaryFailure,
                            ref failureMessage,
                            failedSphereIds,
                            errorCoords,
                            addCoordIfInBounds: true);

                        RegisterFailure(
                            b.Sphere,
                            b.To,
                            FailureReason.SphereCollision,
                            msg,
                            ref primaryFailure,
                            ref failureMessage,
                            failedSphereIds,
                            errorCoords,
                            addCoordIfInBounds: true);
                    }
                }
            }

            // 3. Abort tick if any failure occurred so failure state is cleanly visible.
            if (primaryFailure != FailureReason.None)
            {
                // Non-failing moving spheres still advance visually? Better to freeze them or advance cleanly;
                // advancing valid non-failed spheres makes the collision moment clear and physical.
                for (int i = 0; i < moves.Count; i++)
                {
                    PlannedMove move = moves[i];
                    if (move.Sphere.Status == SphereStatus.Failed)
                    {
                        continue;
                    }

                    move.Sphere.AdvanceTo(move.To, move.ReachesMatchingTarget);
                    if (move.ReachesMatchingTarget)
                    {
                        _occupiedTargets.Add(move.To);
                    }
                }

                Outcome = SimulationOutcome.Failed;
                LastFailureReason = primaryFailure;
                return new SimulationStepReport(
                    CurrentTick,
                    Outcome,
                    LastFailureReason,
                    failureMessage,
                    failedSphereIds,
                    errorCoords);
            }

            // 4. Commit all valid moves deterministically.
            for (int i = 0; i < moves.Count; i++)
            {
                PlannedMove move = moves[i];
                move.Sphere.AdvanceTo(move.To, move.ReachesMatchingTarget);
                if (move.ReachesMatchingTarget)
                {
                    _occupiedTargets.Add(move.To);
                }
            }

            // 5. Check victory: every sphere reached its matching target.
            bool allReached = true;
            for (int i = 0; i < _spheres.Count; i++)
            {
                if (_spheres[i].Status != SphereStatus.ReachedTarget)
                {
                    allReached = false;
                    break;
                }
            }

            if (allReached)
            {
                Outcome = SimulationOutcome.Won;
                LastFailureReason = FailureReason.None;
                return new SimulationStepReport(
                    CurrentTick,
                    Outcome,
                    FailureReason.None,
                    $"Level Complete in {CurrentTick} steps!",
                    Array.Empty<int>(),
                    Array.Empty<GridCoord>());
            }

            // 6. Detect exact repeating state (deterministic infinite loop detection).
            string signature = BuildStateSignature();
            if (!_visitedStates.Add(signature))
            {
                for (int i = 0; i < _spheres.Count; i++)
                {
                    if (_spheres[i].Status == SphereStatus.Moving)
                    {
                        _spheres[i].MarkFailed(_spheres[i].CurrentCoord);
                        failedSphereIds.Add(_spheres[i].Id);
                        errorCoords.Add(_spheres[i].CurrentCoord);
                    }
                }

                Outcome = SimulationOutcome.Failed;
                LastFailureReason = FailureReason.InfiniteLoop;
                return new SimulationStepReport(
                    CurrentTick,
                    Outcome,
                    LastFailureReason,
                    "Infinite loop detected! Adjust conveyor directions.",
                    failedSphereIds,
                    errorCoords);
            }

            // 7. Safeguard max tick limit.
            if (CurrentTick >= MaxTicks)
            {
                for (int i = 0; i < _spheres.Count; i++)
                {
                    if (_spheres[i].Status == SphereStatus.Moving)
                    {
                        _spheres[i].MarkFailed(_spheres[i].CurrentCoord);
                        failedSphereIds.Add(_spheres[i].Id);
                        errorCoords.Add(_spheres[i].CurrentCoord);
                    }
                }

                Outcome = SimulationOutcome.Failed;
                LastFailureReason = FailureReason.MaxTicksExceeded;
                return new SimulationStepReport(
                    CurrentTick,
                    Outcome,
                    LastFailureReason,
                    "Simulation timed out before all spheres reached targets.",
                    failedSphereIds,
                    errorCoords);
            }

            return new SimulationStepReport(
                CurrentTick,
                SimulationOutcome.Running,
                FailureReason.None,
                $"Running... Step {CurrentTick}",
                Array.Empty<int>(),
                Array.Empty<GridCoord>());
        }

        private void RegisterFailure(
            SphereState sphere,
            GridCoord failedCoord,
            FailureReason reason,
            string message,
            ref FailureReason primaryFailure,
            ref string failureMessage,
            List<int> failedSphereIds,
            List<GridCoord> errorCoords,
            bool addCoordIfInBounds)
        {
            sphere.MarkFailed(failedCoord);

            if (!failedSphereIds.Contains(sphere.Id))
            {
                failedSphereIds.Add(sphere.Id);
            }

            if (addCoordIfInBounds && Board.IsInBounds(failedCoord) && !errorCoords.Contains(failedCoord))
            {
                errorCoords.Add(failedCoord);
            }

            if (primaryFailure == FailureReason.None)
            {
                primaryFailure = reason;
                failureMessage = message;
            }
        }

        private string BuildStateSignature()
        {
            StringBuilder sb = new StringBuilder(_spheres.Count * 12);
            for (int i = 0; i < _spheres.Count; i++)
            {
                SphereState s = _spheres[i];
                sb.Append(s.Id)
                  .Append(':')
                  .Append(s.CurrentCoord.X)
                  .Append(',')
                  .Append(s.CurrentCoord.Y)
                  .Append(':')
                  .Append((int)s.Status)
                  .Append(';');
            }

            return sb.ToString();
        }
    }
}
