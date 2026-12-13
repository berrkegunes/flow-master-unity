using System.Collections.Generic;
using UnityEngine;
using FlowMaster.Core;
using FlowMaster.Data;
using FlowMaster.Input;
using FlowMaster.Presentation;
using FlowMaster.UI;

namespace FlowMaster.Gameplay
{
    /// <summary>
    /// Top-level gameplay coordinator connecting deterministic Core simulation, live path previewing,
    /// Presentation views, Input handling, and context-aware Portrait HUD.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [Header("Level Data (Optional - falls back to built-in prototype levels)")]
        [SerializeField] private List<LevelDefinitionSO> levelAssets = new List<LevelDefinitionSO>();

        [Header("Simulation Timing")]
        [Tooltip("Duration in seconds for a sphere to smoothly travel across one grid cell.")]
        [SerializeField, Range(0.15f, 0.8f)] private float tickDuration = 0.32f;

        [Header("Scene References")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private TileInputController inputController;
        [SerializeField] private GameHudView hudView;
        [SerializeField] private PortraitCameraFitter cameraFitter;

        public GamePhase CurrentPhase { get; private set; } = GamePhase.Planning;
        public SimulationEngine Engine => _engine;

        private readonly SimulationEngine _engine = new SimulationEngine();
        private readonly List<LevelConfig> _levels = new List<LevelConfig>();

        private int _currentLevelIndex;
        private float _tickElapsed;
        private SimulationStepReport _activeStepReport;
        private bool _initialized;

        public void InjectDependencies(
            BoardView board,
            TileInputController input,
            GameHudView hud,
            PortraitCameraFitter camFitter,
            List<LevelDefinitionSO> customLevels = null)
        {
            boardView = board;
            inputController = input;
            hudView = hud;
            cameraFitter = camFitter;

            if (customLevels != null && customLevels.Count > 0)
            {
                levelAssets = customLevels;
            }
        }

        private void Start()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            LoadLevelCatalog();
            BindEvents();
            LoadLevel(0);
        }

        private void LoadLevelCatalog()
        {
            _levels.Clear();

            bool hasStalePrototypeAssets = levelAssets != null
                && levelAssets.Count > 0
                && levelAssets[0] != null
                && levelAssets[0].DisplayName == "01  FIRST FLOW";

            if (!hasStalePrototypeAssets && levelAssets != null && levelAssets.Count > 0)
            {
                for (int i = 0; i < levelAssets.Count; i++)
                {
                    if (levelAssets[i] != null)
                    {
                        _levels.Add(levelAssets[i].ToLevelConfig());
                    }
                }
            }

            if (_levels.Count == 0)
            {
                _levels.AddRange(PrototypeLevelFactory.CreateDefaultLevels());
            }
        }

        private void BindEvents()
        {
            if (inputController != null)
            {
                inputController.OnTileTapped += HandleTileTapped;
                inputController.OnStartShortcutPressed += HandlePrimaryAction;
                inputController.OnRestartShortcutPressed += RestartSimulation;
            }

            if (hudView != null)
            {
                hudView.EnsureBuilt();
                hudView.OnPrimaryActionClicked += HandlePrimaryAction;
                hudView.OnSecondaryActionClicked += HandleSecondaryAction;
                hudView.OnPreviousLevelClicked += LoadPreviousLevel;
                hudView.OnNextLevelClicked += LoadNextLevel;
            }
        }

        private void OnDestroy()
        {
            if (inputController != null)
            {
                inputController.OnTileTapped -= HandleTileTapped;
                inputController.OnStartShortcutPressed -= HandlePrimaryAction;
                inputController.OnRestartShortcutPressed -= RestartSimulation;
            }

            if (hudView != null)
            {
                hudView.OnPrimaryActionClicked -= HandlePrimaryAction;
                hudView.OnSecondaryActionClicked -= HandleSecondaryAction;
                hudView.OnPreviousLevelClicked -= LoadPreviousLevel;
                hudView.OnNextLevelClicked -= LoadNextLevel;
            }
        }

        public void LoadLevel(int index)
        {
            if (_levels.Count == 0)
            {
                return;
            }

            _currentLevelIndex = ((index % _levels.Count) + _levels.Count) % _levels.Count;
            LevelConfig config = _levels[_currentLevelIndex];

            _engine.LoadLevel(config);
            _tickElapsed = 0f;
            _activeStepReport = null;

            if (boardView != null)
            {
                boardView.BuildBoard(_engine.Board, _engine.Spheres);
            }

            if (cameraFitter != null)
            {
                cameraFitter.BindBoard(boardView);
            }

            if (hudView != null)
            {
                hudView.SetLevelTitle(config.DisplayName, _currentLevelIndex, _levels.Count);
            }

            RefreshPathPreview();
            SetPhase(GamePhase.Planning, "PLANNING  •  Route All Spheres");
        }

        public void LoadNextLevel()
        {
            LoadLevel(_currentLevelIndex + 1);
        }

        public void LoadPreviousLevel()
        {
            LoadLevel(_currentLevelIndex - 1);
        }

        public void StartSimulation()
        {
            if (CurrentPhase == GamePhase.Running)
            {
                return;
            }

            boardView?.ClearHighlights();
            SimulationStepReport startReport = _engine.StartSimulation();
            boardView?.SnapAllSpheresToState(_engine.Spheres);
            RefreshPathPreview();

            if (startReport.Outcome == SimulationOutcome.Failed)
            {
                boardView?.BeginStepVisuals(_engine.Spheres, startReport);
                SetPhase(GamePhase.Failed, startReport.Message);
                return;
            }

            SetPhase(GamePhase.Running, "RUNNING SIMULATION...");
            _tickElapsed = 0f;
            ExecuteNextSimulationTick();
        }

        /// <summary>
        /// Stops execution and resets spheres back to their start emitters while preserving the player's tile layout.
        /// </summary>
        public void RestartSimulation()
        {
            _engine.ResetExecutionState();
            _tickElapsed = 0f;
            _activeStepReport = null;

            boardView?.SnapAllSpheresToState(_engine.Spheres);
            RefreshPathPreview();
            SetPhase(GamePhase.Planning, "PLANNING  •  Edit Paths");
        }

        /// <summary>
        /// Restores all rotatable tiles to the level's default starting orientation and resets spheres.
        /// </summary>
        public void ResetCurrentLevelBoard()
        {
            if (CurrentPhase == GamePhase.Running)
            {
                return;
            }

            _engine.ResetBoardAndExecution();
            _tickElapsed = 0f;
            _activeStepReport = null;

            if (boardView != null)
            {
                boardView.SyncAllTileDirectionsImmediate(_engine.Board);
                boardView.SnapAllSpheresToState(_engine.Spheres);
            }

            RefreshPathPreview();
            SetPhase(GamePhase.Planning, "BOARD RESET  •  Route All Spheres");
        }

        private void HandlePrimaryAction()
        {
            switch (CurrentPhase)
            {
                case GamePhase.Planning:
                    StartSimulation();
                    break;

                case GamePhase.Running:
                case GamePhase.Failed:
                    RestartSimulation();
                    break;

                case GamePhase.Won:
                    LoadNextLevel();
                    break;
            }
        }

        private void HandleSecondaryAction()
        {
            switch (CurrentPhase)
            {
                case GamePhase.Planning:
                case GamePhase.Failed:
                    ResetCurrentLevelBoard();
                    break;

                case GamePhase.Won:
                    RestartSimulation();
                    break;
            }
        }

        private void HandleTileTapped(GridCoord coord)
        {
            if (CurrentPhase != GamePhase.Planning)
            {
                return;
            }

            if (_engine.TryRotateTile(coord, out Direction newDirection))
            {
                boardView?.AnimateTileRotation(coord, newDirection);
                RefreshPathPreview();
            }
        }

        private void RefreshPathPreview()
        {
            if (boardView == null || _engine.Board == null)
            {
                return;
            }

            Dictionary<GridCoord, TileFlowHighlight> highlights = PathPreviewer.ComputeTileHighlights(
                _engine.Board,
                _engine.Spheres,
                out List<SpherePathTrace> traces);

            boardView.ApplyPathPreview(highlights, traces);
        }

        private void Update()
        {
            if (CurrentPhase != GamePhase.Running)
            {
                return;
            }

            _tickElapsed += Time.deltaTime;
            float normalizedProgress = Mathf.Clamp01(_tickElapsed / tickDuration);
            boardView?.UpdateStepInterpolation(normalizedProgress);

            if (_tickElapsed < tickDuration)
            {
                return;
            }

            boardView?.UpdateStepInterpolation(1f);

            if (_activeStepReport != null && _activeStepReport.Outcome == SimulationOutcome.Won)
            {
                SetPhase(GamePhase.Won, _activeStepReport.Message);
                return;
            }

            if (_activeStepReport != null && _activeStepReport.Outcome == SimulationOutcome.Failed)
            {
                SetPhase(GamePhase.Failed, _activeStepReport.Message);
                return;
            }

            _tickElapsed -= tickDuration;
            ExecuteNextSimulationTick();
        }

        private void ExecuteNextSimulationTick()
        {
            _activeStepReport = _engine.Step();
            boardView?.BeginStepVisuals(_engine.Spheres, _activeStepReport);

            if (_activeStepReport.Outcome == SimulationOutcome.Running)
            {
                hudView?.UpdatePhase(GamePhase.Running, _activeStepReport.Message);
            }
        }

        private void SetPhase(GamePhase phase, string statusMessage)
        {
            CurrentPhase = phase;

            if (inputController != null)
            {
                inputController.InputEnabled = phase == GamePhase.Planning;
            }

            hudView?.UpdatePhase(phase, statusMessage);
        }
    }
}
