using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using FlowMaster.Core;
using FlowMaster.Data;
using FlowMaster.Gameplay;
using FlowMaster.Input;
using FlowMaster.Presentation;
using FlowMaster.UI;

namespace FlowMaster.Editor
{
    /// <summary>
    /// Editor utility that generates placeholder URP materials, ScriptableObject level definitions,
    /// color palette asset, and wires MainScene cleanly for portrait mobile testing.
    /// </summary>
    public static class FlowMasterSceneSetup
    {
        private const string MaterialsFolder = "Assets/Materials/FlowMaster";
        private const string DataFolder = "Assets/Data";
        private const string LevelsFolder = "Assets/Data/Levels";

        [MenuItem("Flow Master/Setup Prototype Scene & Assets")]
        public static void SetupPrototypeSceneAndAssets()
        {
            EnsureFolder("Assets/Materials", "FlowMaster");
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Levels");

            ColorPaletteSO palette = CreateOrLoadColorPalette();
            List<LevelDefinitionSO> levelAssets = CreateOrUpdatePrototypeLevels();
            GeneratePlaceholderMaterials(palette);
            ConfigureActiveScene(palette, levelAssets);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[FlowMaster] Prototype scene, URP materials, palette, and {levelAssets.Count} ScriptableObject levels are ready. Press Play to test!");
        }

        private static ColorPaletteSO CreateOrLoadColorPalette()
        {
            string path = $"{DataFolder}/FlowColorPalette.asset";
            ColorPaletteSO palette = AssetDatabase.LoadAssetAtPath<ColorPaletteSO>(path);
            ColorPaletteSO defaults = ScriptableObject.CreateInstance<ColorPaletteSO>();

            if (palette == null)
            {
                AssetDatabase.CreateAsset(defaults, path);
                return defaults;
            }

            palette.PaletteVersion = ColorPaletteSO.LatestPaletteVersion;
            palette.BoardFrameColor = defaults.BoardFrameColor;
            palette.EmptyTileColor = defaults.EmptyTileColor;
            palette.ConveyorBaseColor = defaults.ConveyorBaseColor;
            palette.ConveyorArrowColor = defaults.ConveyorArrowColor;
            palette.ConveyorArrowEmission = defaults.ConveyorArrowEmission;
            palette.BlockedPillarColor = defaults.BlockedPillarColor;
            palette.ErrorHighlightColor = defaults.ErrorHighlightColor;
            palette.ConflictHighlightColor = defaults.ConflictHighlightColor;
            palette.DeckRimEmission = defaults.DeckRimEmission;
            palette.BarrierHazardEmission = defaults.BarrierHazardEmission;
            palette.Entries = defaults.Entries;
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static List<LevelDefinitionSO> CreateOrUpdatePrototypeLevels()
        {
            List<LevelConfig> defaults = PrototypeLevelFactory.CreateDefaultLevels();
            List<LevelDefinitionSO> assets = new List<LevelDefinitionSO>(defaults.Count);

            for (int i = 0; i < defaults.Count; i++)
            {
                LevelConfig cfg = defaults[i];
                string assetPath = $"{LevelsFolder}/Level_{i + 1:00}_{cfg.LevelId}.asset";
                LevelDefinitionSO levelSo = AssetDatabase.LoadAssetAtPath<LevelDefinitionSO>(assetPath);
                if (levelSo == null)
                {
                    levelSo = ScriptableObject.CreateInstance<LevelDefinitionSO>();
                    levelSo.PopulateFromConfig(cfg);
                    AssetDatabase.CreateAsset(levelSo, assetPath);
                }
                else
                {
                    levelSo.PopulateFromConfig(cfg);
                    EditorUtility.SetDirty(levelSo);
                }

                assets.Add(levelSo);
            }

            return assets;
        }

        private static void GeneratePlaceholderMaterials(ColorPaletteSO palette)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                return;
            }

            CreateOrUpdateMaterial(urpLit, "Mat_BoardFrame", palette.BoardFrameColor, Color.black, 0.35f, 0.65f);
            CreateOrUpdateMaterial(urpLit, "Mat_ConveyorBase", palette.ConveyorBaseColor, Color.black, 0.25f, 0.58f);
            CreateOrUpdateMaterial(urpLit, "Mat_ConveyorArrow", palette.ConveyorArrowColor, palette.ConveyorArrowEmission, 0.15f, 0.72f);
            CreateOrUpdateMaterial(urpLit, "Mat_BlockedPillar", palette.BlockedPillarColor, Color.black, 0.40f, 0.48f);
            CreateOrUpdateMaterial(urpLit, "Mat_ErrorHighlight", palette.ErrorHighlightColor, palette.ErrorHighlightColor * 1.6f, 0.10f, 0.75f);

            FlowColor[] energyColors = { FlowColor.Cyan, FlowColor.Coral, FlowColor.Amber, FlowColor.Emerald, FlowColor.Violet };
            for (int i = 0; i < energyColors.Length; i++)
            {
                FlowColor fc = energyColors[i];
                CreateOrUpdateMaterial(urpLit, $"Mat_Energy_{fc}", palette.GetBaseColor(fc), palette.GetEmissionColor(fc), 0.12f, 0.86f);
            }
        }

        private static void CreateOrUpdateMaterial(Shader shader, string name, Color baseColor, Color emissionColor, float metallic, float smoothness)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emissionColor.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
        }

        private static void ConfigureActiveScene(ColorPaletteSO palette, List<LevelDefinitionSO> levelAssets)
        {
            // Remove leftover placeholder cube if present
            GameObject placeholderCube = GameObject.Find("Cube");
            if (placeholderCube != null)
            {
                Object.DestroyImmediate(placeholderCube);
            }

            // Camera + PortraitCameraFitter
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            PortraitCameraFitter fitter = cam.GetComponent<PortraitCameraFitter>();
            if (fitter == null)
            {
                fitter = cam.gameObject.AddComponent<PortraitCameraFitter>();
            }

            // EventSystem with New Input System module
            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }
            else if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                {
                    Object.DestroyImmediate(legacy);
                }
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            // BoardView
            BoardView boardView = Object.FindAnyObjectByType<BoardView>();
            if (boardView == null)
            {
                GameObject go = new GameObject("BoardView");
                boardView = go.AddComponent<BoardView>();
            }

            // TileInputController
            TileInputController inputCtrl = Object.FindAnyObjectByType<TileInputController>();
            if (inputCtrl == null)
            {
                GameObject go = new GameObject("TileInputController");
                inputCtrl = go.AddComponent<TileInputController>();
            }

            // GameHUD
            GameHudView hud = Object.FindAnyObjectByType<GameHudView>();
            if (hud == null)
            {
                GameObject go = new GameObject("GameHUD");
                hud = go.AddComponent<GameHudView>();
            }

            // GameController
            GameController controller = Object.FindAnyObjectByType<GameController>();
            if (controller == null)
            {
                GameObject go = new GameObject("GameController");
                controller = go.AddComponent<GameController>();
            }

            // PrototypeSceneBootstrap
            PrototypeSceneBootstrap bootstrap = Object.FindAnyObjectByType<PrototypeSceneBootstrap>();
            if (bootstrap == null)
            {
                GameObject go = new GameObject("FlowMasterBootstrap");
                bootstrap = go.AddComponent<PrototypeSceneBootstrap>();
            }

            // Wire serialized fields cleanly via SerializedObject
            SerializedObject boardSo = new SerializedObject(boardView);
            boardSo.FindProperty("colorPalette").objectReferenceValue = palette;
            boardSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject inputSo = new SerializedObject(inputCtrl);
            inputSo.FindProperty("targetCamera").objectReferenceValue = cam;
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("boardView").objectReferenceValue = boardView;
            ctrlSo.FindProperty("inputController").objectReferenceValue = inputCtrl;
            ctrlSo.FindProperty("hudView").objectReferenceValue = hud;
            ctrlSo.FindProperty("cameraFitter").objectReferenceValue = fitter;
            SerializedProperty levelsProp = ctrlSo.FindProperty("levelAssets");
            levelsProp.ClearArray();
            for (int i = 0; i < levelAssets.Count; i++)
            {
                levelsProp.InsertArrayElementAtIndex(i);
                levelsProp.GetArrayElementAtIndex(i).objectReferenceValue = levelAssets[i];
            }
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject bootSo = new SerializedObject(bootstrap);
            bootSo.FindProperty("colorPalette").objectReferenceValue = palette;
            bootSo.FindProperty("boardView").objectReferenceValue = boardView;
            bootSo.FindProperty("inputController").objectReferenceValue = inputCtrl;
            bootSo.FindProperty("hudView").objectReferenceValue = hud;
            bootSo.FindProperty("gameController").objectReferenceValue = controller;
            SerializedProperty bootLevelsProp = bootSo.FindProperty("levelAssets");
            bootLevelsProp.ClearArray();
            for (int i = 0; i < levelAssets.Count; i++)
            {
                bootLevelsProp.InsertArrayElementAtIndex(i);
                bootLevelsProp.GetArrayElementAtIndex(i).objectReferenceValue = levelAssets[i];
            }
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = Path.Combine(parent, child).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
