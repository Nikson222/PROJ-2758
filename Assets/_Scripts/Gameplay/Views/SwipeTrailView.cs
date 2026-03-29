using System;
using System.Collections.Generic;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Views
{
    public sealed class SwipeTrailView : MonoBehaviour, IInitializable, IDisposable
    {
        [SerializeField] private LineRenderer _line;
        [SerializeField] private int _maxPoints = 64;
        [SerializeField] private float _minDistance = 0.05f;
        [SerializeField] private float _fadeDuration = 0.25f;

        private readonly List<Vector3> _points = new List<Vector3>();

        private IInputProvider _input;
        private float _baseWidth;
        private Coroutine _fadeCoroutine;

        [Inject]
        public void Construct(IInputProvider input)
        {
            _input = input;
        }

        public void Initialize()
        {
            if (_line == null)
            {
                _line = GetComponent<LineRenderer>();
            }

            if (_line == null)
            {
                return;
            }

            _baseWidth = _line.widthMultiplier;
            ClearLine();

            if (_input == null)
            {
                return;
            }

            _input.SwipeStarted += OnSwipeStarted;
            _input.SwipeUpdated += OnSwipeUpdated;
            _input.SwipeEnded += OnSwipeEnded;
        }

        public void Dispose()
        {
            if (_input != null)
            {
                _input.SwipeStarted -= OnSwipeStarted;
                _input.SwipeUpdated -= OnSwipeUpdated;
                _input.SwipeEnded -= OnSwipeEnded;
            }

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }
        }

        private void OnSwipeStarted(Vector3 worldPos)
        {
            if (_line == null)
            {
                return;
            }

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            _line.widthMultiplier = _baseWidth;

            ClearLine();
            AddPoint(worldPos);
        }

        private void OnSwipeUpdated(Vector3 worldPos)
        {
            if (_line == null)
            {
                return;
            }

            int count = _points.Count;
            if (count == 0)
            {
                AddPoint(worldPos);
                return;
            }

            Vector3 last = _points[count - 1];
            float dist = Vector3.Distance(last, worldPos);

            if (dist >= _minDistance)
            {
                AddPoint(worldPos);
                return;
            }

            _points[count - 1] = worldPos;
            _line.SetPosition(count - 1, worldPos);
        }

        private void OnSwipeEnded()
        {
            if (_line == null)
            {
                return;
            }

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            if (_points.Count == 0)
            {
                return;
            }

            _fadeCoroutine = StartCoroutine(FadeOut());
        }

        private void AddPoint(Vector3 worldPos)
        {
            if (_line == null)
            {
                return;
            }

            if (_points.Count >= _maxPoints)
            {
                _points.RemoveAt(0);
            }

            _points.Add(worldPos);

            int count = _points.Count;
            _line.positionCount = count;

            for (int i = 0; i < count; i++)
            {
                _line.SetPosition(i, _points[i]);
            }
        }

        private void ClearLine()
        {
            _points.Clear();

            if (_line != null)
            {
                _line.positionCount = 0;
            }
        }

        private System.Collections.IEnumerator FadeOut()
        {
            float t = 0f;
            float startWidth = _line.widthMultiplier;
            if (startWidth <= 0f)
            {
                startWidth = _baseWidth;
            }

            while (t < _fadeDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / _fadeDuration);
                float w = Mathf.Lerp(startWidth, 0f, k);
                _line.widthMultiplier = w;
                yield return null;
            }

            ClearLine();
            _line.widthMultiplier = _baseWidth;
            _fadeCoroutine = null;
        }
    }
}
