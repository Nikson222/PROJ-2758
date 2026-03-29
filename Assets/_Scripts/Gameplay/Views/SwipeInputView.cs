using System;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;

namespace _Scripts.Gameplay.Views
{
    public sealed class SwipeInputView : MonoBehaviour, IInputProvider
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private float _minSwipeDistance = 20f;
        [SerializeField] private float _worldPlaneZ = 0f;
        [SerializeField] private float _minUpdateDistanceWorld = 0.05f;

        private bool _enabled;
        private bool _isDragging;
        private Vector2 _startScreen;
        private Vector3 _lastWorld;

        public event Action<Vector3, Vector3> Swipe;

        public event Action<Vector3> SwipeStarted;
        public event Action<Vector3> SwipeUpdated;
        public event Action SwipeEnded;

        public void Enable(bool isOn)
        {
            _enabled = isOn;
        }

        private void OnEnable()
        {
            _enabled = true;
        }

        private void Update()
        {
            if (!_enabled)
            {
                return;
            }

            if (_camera == null)
            {
                return;
            }

            HandleMouseDown();
            HandleMouseDrag();
            HandleMouseUp();
        }

        private void HandleMouseDown()
        {
            if (!Input.GetMouseButtonDown(0))
            {
                return;
            }

            _isDragging = true;
            _startScreen = Input.mousePosition;

            Vector3 startWorld = ScreenToWorldOnPlane(_startScreen);
            _lastWorld = startWorld;

            SwipeStarted?.Invoke(startWorld);
        }

        private void HandleMouseDrag()
        {
            if (!_isDragging)
            {
                return;
            }

            if (!Input.GetMouseButton(0))
            {
                return;
            }

            Vector2 currentScreen = Input.mousePosition;
            Vector3 currentWorld = ScreenToWorldOnPlane(currentScreen);

            float dist = Vector3.Distance(_lastWorld, currentWorld);
            if (dist < _minUpdateDistanceWorld)
            {
                return;
            }

            _lastWorld = currentWorld;
            SwipeUpdated?.Invoke(currentWorld);
        }

        private void HandleMouseUp()
        {
            if (!Input.GetMouseButtonUp(0))
            {
                return;
            }

            if (!_isDragging)
            {
                return;
            }

            _isDragging = false;

            Vector2 endScreen = Input.mousePosition;
            Vector3 startWorld = ScreenToWorldOnPlane(_startScreen);
            Vector3 endWorld = ScreenToWorldOnPlane(endScreen);

            SwipeEnded?.Invoke();

            if (!IsSwipeLongEnough(endScreen))
            {
                return;
            }

            Swipe?.Invoke(startWorld, endWorld);
        }

        private bool IsSwipeLongEnough(Vector2 end)
        {
            float distance = (end - _startScreen).magnitude;
            return distance >= _minSwipeDistance;
        }

        private Vector3 ScreenToWorldOnPlane(Vector2 screen)
        {
            Ray ray = _camera.ScreenPointToRay(screen);
            float t = (_worldPlaneZ - ray.origin.z) / ray.direction.z;
            return ray.origin + ray.direction * t;
        }
    }
}
