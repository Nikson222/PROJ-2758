using System.Collections.Generic;
using _Scripts._Infrastructure.Configs;
using _Scripts._Infrastructure.Services;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Controllers;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Services;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Views
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CollectorView : MonoBehaviour, ICollectorView
    {
        [Header("Wheel Transforms (optional)")]
        [SerializeField] private Transform _wheelLeft;
        [SerializeField] private Transform _wheelRight;
        [SerializeField] private float _wheelRadius = 0.25f;
        [SerializeField] private float _wheelAngleSign = -1f;

        [Header("Colliders")]
        [SerializeField] private Collider2D _physicalCollider;
        [SerializeField] private Collider2D _triggerCollider;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer _bodyRenderer;

        private readonly List<Vector3> _path = new List<Vector3>();
        private int _pathIndex;
        private bool _forward = true;
        private float _moveSpeed;

        private Color _collectorColor = Color.white;
        private int _target;
        private int _collected;

        private Vector3 _prevPos;

        private BeadColorType _colorType = BeadColorType.None;

        private LevelGoalsService _goals;
        private LevelHubView _hub;
        private LevelCompletionService _completion;
        private LevelFailService _failService;
        private LevelGridController _gridController;
        private AudioService _audioService;

        private Rigidbody2D _rb;
        private bool _loggedRigidbodyWarning;

        [Inject]
        public void Construct(
            LevelGoalsService goals,
            LevelHubView hub,
            LevelCompletionService completion,
            LevelFailService failService,
            LevelGridController grid,
            AudioService audioService)
        {
            _goals = goals;
            _hub = hub;
            _completion = completion;
            _failService = failService;
            _gridController = grid;
            _audioService = audioService;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb != null)
            {
                // Конфиг для корректной физики триггеров при перемещении объекта-сборщика
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.useFullKinematicContacts = false; // нам нужны только триггеры
                _rb.gravityScale = 0f;
                _rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
                _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                _rb.freezeRotation = true;
            }

            if (_physicalCollider != null)
            {
                _physicalCollider.isTrigger = false;
            }

            if (_triggerCollider != null)
            {
                _triggerCollider.isTrigger = true;
            }

            _prevPos = transform.position;
        }

        private void Update()
        {
            // В Update больше не двигаем трансформ напрямую.
        }

        private void FixedUpdate()
        {
            if (_path.Count > 1 && _moveSpeed > 0f && !IsComplete())
            {
                MoveAlongPathFixed();
                RotateWheels();
            }
        }

        public void SetColorType(BeadColorType type)
        {
            _colorType = type;
        }

        public BeadColorType GetColorType()
        {
            return _colorType;
        }

        public void SetCollectorColor(Color c)
        {
            _collectorColor = c;
            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = c;
            }
        }

        public void SetTarget(int target)
        {
            _target = Mathf.Max(0, target);
        }

        public void InitializeStatic(Vector3 position)
        {
            _path.Clear();
            _path.Add(position);
            if (_rb != null)
                _rb.position = position;
            else
                transform.position = position;
            _prevPos = position;
        }

        public void InitializeMoving(IReadOnlyList<Vector3> path, float speed)
        {
            _path.Clear();
            if (path != null)
            {
                for (int i = 0; i < path.Count; i++)
                {
                    _path.Add(path[i]);
                }
            }

            _moveSpeed = Mathf.Max(0f, speed);

            if (_path.Count > 0)
            {
                if (_rb != null)
                    _rb.position = _path[0];
                else
                    transform.position = _path[0];
                _prevPos = (_rb != null) ? (Vector3)_rb.position : transform.position;
            }
            _pathIndex = 0;
            _forward = true;
        }

        public void NotifyBeadCollected()
        {
            if (IsComplete())
            {
                return;
            }

            _collected++;
        }

        public int GetCollected()
        {
            return _collected;
        }

        public int GetTarget()
        {
            return _target;
        }

        public bool IsComplete()
        {
            return _collected >= _target && _target > 0;
        }

        private void MoveAlongPathFixed()
        {
            Vector3 current = (_rb != null) ? (Vector3)_rb.position : transform.position;
            Vector3 target = _path[_pathIndex];
            float step = _moveSpeed * Time.fixedDeltaTime;
            Vector3 next = Vector3.MoveTowards(current, target, step);

            if (_rb != null)
            {
                _rb.MovePosition(next);
            }
            else
            {
                if (!_loggedRigidbodyWarning)
                {
                    Debug.LogWarning("CollectorView: Rigidbody2D отсутствует, движение через Transform может пропускать триггеры. Добавлен [RequireComponent], проверьте, что Rigidbody2D есть на этом же объекте, что и коллайдеры.", this);
                    _loggedRigidbodyWarning = true;
                }
                transform.position = next;
            }

            if (Vector3.Distance(next, target) <= 0.001f)
            {
                if (_forward)
                {
                    _pathIndex++;
                    if (_pathIndex >= _path.Count)
                    {
                        _forward = false;
                        _pathIndex = _path.Count - 2;
                    }
                }
                else
                {
                    _pathIndex--;
                    if (_pathIndex < 0)
                    {
                        _forward = true;
                        _pathIndex = 1;
                    }
                }
            }
        }

        private void RotateWheels()
        {
            if (_wheelLeft == null && _wheelRight == null)
            {
                return;
            }

            Vector3 pos = (_rb != null) ? (Vector3)_rb.position : transform.position;
            float dx = pos.x - _prevPos.x;
            _prevPos = pos;

            if (Mathf.Abs(dx) < 1e-5f || _wheelRadius <= 1e-5f)
            {
                return;
            }

            float radians = dx / _wheelRadius;
            float deg = radians * Mathf.Rad2Deg * _wheelAngleSign;

            if (_wheelLeft != null)
            {
                _wheelLeft.Rotate(0f, 0f, deg, Space.Self);
            }

            if (_wheelRight != null)
            {
                _wheelRight.Rotate(0f, 0f, deg, Space.Self);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryProcessBead(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Подстраховка на случай пропуска Enter из-за большого шага или порядка обновления
            TryProcessBead(other);
        }

        private void TryProcessBead(Collider2D other)
        {
            if (IsComplete() || other == null)
                return;

            // Определяем корневой объект бусинки
            Rigidbody2D beadRb = other.attachedRigidbody;
            GameObject beadRoot = beadRb != null ? beadRb.gameObject : other.gameObject;
            if (beadRoot == null)
                return;

            // Если уже выключены все коллайдеры — считаем обработанной
            var beadColliders = beadRoot.GetComponentsInChildren<Collider2D>();
            bool anyEnabled = false;
            for (int i = 0; i < beadColliders.Length; i++)
            {
                if (beadColliders[i] != null && beadColliders[i].enabled)
                {
                    anyEnabled = true;
                    break;
                }
            }
            if (!anyEnabled)
                return;

            // Цвет берём с рут-объекта (или его детей)
            SpriteRenderer beadSr = beadRoot.GetComponentInChildren<SpriteRenderer>();
            if (beadSr == null)
                return;

            Color beadColor = beadSr.color;
            bool matches = IsSameColor(beadColor, _collectorColor);

            if (!matches)
            {
                // Чужой цвет — просто удаляем бусинку
                for (int i = 0; i < beadColliders.Length; i++)
                {
                    if (beadColliders[i] != null) beadColliders[i].enabled = false;
                }
                Destroy(beadRoot);
                return;
            }

            _audioService?.PlaySound(SoundType.Collect);

            NotifyBeadCollected();
            _goals?.NotifyCollected(_colorType, 1);
            _hub?.UpdateSlot(_colorType);

            IRopeView ropeView = beadRoot.GetComponentInParent<IRopeView>();

            // Отключаем все коллайдеры бусинки, чтобы не ловить повторные триггеры
            for (int i = 0; i < beadColliders.Length; i++)
            {
                if (beadColliders[i] != null) beadColliders[i].enabled = false;
            }

            if (ropeView != null)
            {
                _gridController?.ConvertRopeToChain(ropeView);
            }

            Destroy(beadRoot);

            if (AreGoalsCompleted())
            {
                _completion?.CompleteWin();
            }
            else if (_failService != null)
            {
                // Оцениваем проигрыш чуть позже, когда счётчики обновятся
                Invoke(nameof(CheckLoseAfterCollect), 0f);
            }
        }

        private void ConvertRopeForBead(Collider2D beadCollider)
        {
            if (beadCollider == null)
            {
                return;
            }

            IRopeView ropeView = beadCollider.GetComponentInParent<IRopeView>();
            if (ropeView == null)
            {
                return;
            }

            beadCollider.enabled = false;

            _gridController?.ConvertRopeToChain(ropeView);
        }

        private void CheckLoseAfterCollect()
        {
            if (_completion == null || _completion.IsCompleted)
            {
                return;
            }

            if (_failService == null)
            {
                return;
            }

            if (AreGoalsCompleted())
            {
                return;
            }

            if (_failService.ActiveBeads <= 0)
            {
                _completion.CompleteLose();
            }
        }

        private bool AreGoalsCompleted()
        {
            if (_goals == null || _goals.Targets == null)
            {
                return false;
            }

            foreach (KeyValuePair<BeadColorType, int> kv in _goals.Targets)
            {
                BeadColorType type = kv.Key;
                int collected = _goals.GetCollected(type);
                int target = _goals.GetTarget(type);

                if (collected < target)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsSameColor(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return dr * dr + dg * dg + db * db < 0.0004f;
        }
    }
}
