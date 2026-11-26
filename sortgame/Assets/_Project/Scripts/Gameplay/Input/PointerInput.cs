using System;
using System.Collections.Generic;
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
    /// every press event. The tap is queued and handled in Update with a UI raycast at the press position.
    /// </summary>
    public sealed class PointerInput : MonoBehaviour
    {
        /// <summary>Vertical travel, as a fraction of screen height, that turns a press into a swipe.</summary>
        private const float SwipeScreenFraction = 0.06f;

        private const int MaxQueuedGestures = 8;

        // A queue, not a single slot: at low frame rates several presses arrive in one frame and none may be lost.
        private readonly Queue<(bool swipe, Vector2 screen)> _gestures = new Queue<(bool, Vector2)>();
        private Camera _camera;
        private InputAction _press;
        private Vector2 _pressScreen;
        private bool _pressBlocked;

        public bool Enabled { get; set; } = true;

        /// <summary>Raised with the world position of the tap (on press, for an instant response).</summary>
        public event Action<Vector2> Tapped;

        /// <summary>Raised on release after a mostly vertical drag, with the world position where it started.</summary>
        public event Action<Vector2> Swiped;

        public void Initialize(Camera worldCamera)
        {
            _camera = worldCamera;
        }

        private void OnEnable()
        {
            _press = new InputAction("Tap", InputActionType.Button, "<Pointer>/press");
            _press.performed += OnPressed;
            _press.canceled += OnReleased;
            _press.Enable();
        }

        private void OnDisable()
        {
            if (_press == null)
            {
                return;
            }

            _press.performed -= OnPressed;
            _press.canceled -= OnReleased;
            _press.Disable();
            _press.Dispose();
            _press = null;
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (context.control.device is Pointer pointer)
            {
                _pressScreen = pointer.position.ReadValue();
                Enqueue(false, _pressScreen);
            }
        }

        private void Enqueue(bool swipe, Vector2 screen)
        {
            if (_gestures.Count < MaxQueuedGestures)
            {
                _gestures.Enqueue((swipe, screen));
            }
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Pointer pointer))
            {
                return;
            }

            Vector2 delta = pointer.position.ReadValue() - _pressScreen;
            bool vertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 1.5f;
            if (vertical && Mathf.Abs(delta.y) > Screen.height * SwipeScreenFraction)
            {
                Enqueue(true, _pressScreen);
            }
        }

        private void Update()
        {
            while (_gestures.Count > 0)
            {
                (bool swipe, Vector2 screen) = _gestures.Dequeue();
                if (!swipe)
                {
                    _pressBlocked = !CanUse(screen); // a press that began on UI must not become a board swipe either
                    if (!_pressBlocked)
                    {
                        Tapped?.Invoke(ToWorld(screen));
                    }
                }
                else if (!_pressBlocked && Enabled && _camera != null)
                {
                    Swiped?.Invoke(ToWorld(screen));
                }
            }
        }

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private PointerEventData _uiProbe;

        private bool CanUse(Vector2 screen) => Enabled && _camera != null && !IsOverUi(screen);

        /// <summary>
        /// Raycasts the UI at the press position itself. EventSystem.IsPointerOverGameObject() answers from the
        /// last processed hover, which is stale when the pointer jumps (every touch, synthetic clicks): the first
        /// board tap after pressing a UI button was swallowed.
        /// </summary>
        private bool IsOverUi(Vector2 screen)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            _uiProbe ??= new PointerEventData(events);
            _uiProbe.position = screen;
            _uiHits.Clear();
            events.RaycastAll(_uiProbe, _uiHits);
            return _uiHits.Count > 0;
        }

        private Vector2 ToWorld(Vector2 screen) =>
            _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
    }
}
