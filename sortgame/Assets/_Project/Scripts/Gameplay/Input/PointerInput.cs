using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hourglass.Gameplay.Input
{
    /// <summary>
    /// Turns a press of any pointer (mouse or touch, via the Input System) into a world-space tap, ignoring
    /// presses that land on UI.
    /// An InputAction is used instead of polling <c>press.wasPressedThisFrame</c>: polling misses a press that is
    /// released within the same frame (quick taps, low frame rates, synthetic clicks), while the action sees
    /// every press event. The tap is queued and handled in Update, where the UI hit test reflects this frame.
    /// </summary>
    public sealed class PointerInput : MonoBehaviour
    {
        private Camera _camera;
        private InputAction _press;
        private Vector2? _pendingTap;

        public bool Enabled { get; set; } = true;

        /// <summary>Raised with the world position of the tap.</summary>
        public event Action<Vector2> Tapped;

        public void Initialize(Camera worldCamera)
        {
            _camera = worldCamera;
        }

        private void OnEnable()
        {
            _press = new InputAction("Tap", InputActionType.Button, "<Pointer>/press");
            _press.performed += OnPressed;
            _press.Enable();
        }

        private void OnDisable()
        {
            if (_press == null)
            {
                return;
            }

            _press.performed -= OnPressed;
            _press.Disable();
            _press.Dispose();
            _press = null;
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (context.control.device is Pointer pointer)
            {
                _pendingTap = pointer.position.ReadValue();
            }
        }

        private void Update()
        {
            if (!_pendingTap.HasValue)
            {
                return;
            }

            Vector2 screen = _pendingTap.Value;
            _pendingTap = null;
            if (!Enabled || _camera == null)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            Tapped?.Invoke(world);
        }
    }
}
