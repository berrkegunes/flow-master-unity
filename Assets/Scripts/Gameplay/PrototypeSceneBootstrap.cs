using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using FlowMaster.Data;
using FlowMaster.Input;
using FlowMaster.Presentation;
using FlowMaster.UI;

namespace FlowMaster.Gameplay
{
    /// <summary>
    /// Ensures the prototype scene has every required component wired cleanly at runtime
    /// (Portrait camera fitter, BoardView, TileInputController, GameHudView, EventSystem with InputSystemUIInputModule, and GameController).
    /// Allows pressing Play in MainScene with zero manual wiring required.
    /// </summary>
    public sealed class PrototypeSceneBootstrap : MonoBehaviour
    {
        [Header("Optional Pre-Assigned Assets")]
        [SerializeField] private ColorPaletteSO colorPalette = null;
        [SerializeField] private List<LevelDefinitionSO> levelAssets = new List<LevelDefinitionSO>();

        [Header("Optional Pre-Assigned Scene Objects")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private TileInputController inputController;
        [SerializeField] private GameHudView hudView;
        [SerializeField] private GameController gameController;

        private void Awake()
        {
            EnsureEventSystem();
            Camera mainCam = EnsureCamera();
            PortraitCameraFitter cameraFitter = EnsureCameraFitter(mainCam);
            EnsureLighting();
            EnsureCyberpunkEnvironment();

            if (boardView == null)
            {
                boardView = FindAnyObjectByType<BoardView>();
                if (boardView == null)
                {
                    GameObject boardGo = new GameObject("BoardView");
                    boardView = boardGo.AddComponent<BoardView>();
                }
            }

            if (colorPalette != null)
            {
                boardView.SetPalette(colorPalette);
            }

            if (inputController == null)
            {
                inputController = FindAnyObjectByType<TileInputController>();
                if (inputController == null)
                {
                    GameObject inputGo = new GameObject("TileInputController");
                    inputController = inputGo.AddComponent<TileInputController>();
                }
            }
            inputController.SetCamera(mainCam);

            if (hudView == null)
            {
                hudView = FindAnyObjectByType<GameHudView>();
                if (hudView == null)
                {
                    GameObject hudGo = new GameObject("GameHUD");
                    hudView = hudGo.AddComponent<GameHudView>();
                }
            }
            hudView.EnsureBuilt();

            if (gameController == null)
            {
                gameController = FindAnyObjectByType<GameController>();
                if (gameController == null)
                {
                    GameObject controllerGo = new GameObject("GameController");
                    gameController = controllerGo.AddComponent<GameController>();
                }
            }

            gameController.InjectDependencies(boardView, inputController, hudView, cameraFitter, levelAssets);
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                {
                    Destroy(legacy);
                }

                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            return cam;
        }

        private static PortraitCameraFitter EnsureCameraFitter(Camera cam)
        {
            PortraitCameraFitter fitter = cam.GetComponent<PortraitCameraFitter>();
            if (fitter == null)
            {
                fitter = cam.gameObject.AddComponent<PortraitCameraFitter>();
            }

            return fitter;
        }

        private static void EnsureLighting()
        {
            Light dirLight = FindAnyObjectByType<Light>();
            if (dirLight == null)
            {
                GameObject lightGo = new GameObject("Directional Light");
                dirLight = lightGo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            dirLight.transform.rotation = Quaternion.Euler(56f, -24f, 0f);
            dirLight.intensity = 0.72f;
            dirLight.color = new Color(0.76f, 0.88f, 1.0f, 1f);
        }

        private static void EnsureCyberpunkEnvironment()
        {
            if (FindAnyObjectByType<CyberpunkEnvironment>() == null)
            {
                GameObject envGo = new GameObject("CyberpunkEnvironment");
                envGo.AddComponent<CyberpunkEnvironment>();
            }
        }
    }
}
