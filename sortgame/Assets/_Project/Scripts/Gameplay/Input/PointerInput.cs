using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hourglass.Gameplay.Input
{
    /// <summary>
    /// Turns a press of any pointer (mouse or touch, via the Input System) into a world-space tap, ignoring
    /// presses that land on UI.
    /// </summary>
    public sealed class PointerInput : MonoBehaviour
    {
        private Camera _camera;

        public bool Enabled { get; set; } = true;

        /// <summary>Raised with the world position of the tap.</summary>
        public event Action<Vector2> Tapped;

        public void Initialize(Camera worldCamera)
        {
            _camera = worldCamera;
        }

        private void Update()
        {
            if (!Enabled || _camera == null)
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointer.deviceId))
            {
                return;
            }

            Vector2 screen = pointer.position.ReadValue();
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            Tapped?.Invoke(world);
        }
    }
}
