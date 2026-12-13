using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using FlowMaster.Core;
using FlowMaster.Presentation;

namespace FlowMaster.Input
{
    /// <summary>
    /// Handles tap/click selection of board tiles using Unity's New Input System (Pointer: touch + mouse).
    /// Automatically ignores pointer taps over UI elements.
    /// </summary>
    public sealed class TileInputController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private LayerMask tileLayerMask = ~0;

        public event Action<GridCoord> OnTileTapped;
        public event Action OnStartShortcutPressed;
        public event Action OnRestartShortcutPressed;

        public bool InputEnabled { get; set; } = true;

        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(8);

        public void SetCamera(Camera cam)
        {
            targetCamera = cam;
        }

        private void Update()
        {
            HandleKeyboardShortcuts();

            if (!InputEnabled)
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
            {
                return;
            }

            Vector2 screenPos = pointer.position.ReadValue();
            if (IsScreenPointOverUI(screenPos))
            {
                return;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, tileLayerMask))
            {
                TileView tileView = hit.collider.GetComponentInParent<TileView>();
                if (tileView != null)
                {
                    OnTileTapped?.Invoke(tileView.Coord);
                }
            }
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                OnStartShortcutPressed?.Invoke();
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                OnRestartShortcutPressed?.Invoke();
            }
        }

        private bool IsScreenPointOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            PointerEventData pointerData = new PointerEventData(eventSystem)
            {
                position = screenPosition
            };

            _uiRaycastResults.Clear();
            eventSystem.RaycastAll(pointerData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }
    }
}
