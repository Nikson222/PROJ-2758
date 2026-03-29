using System;
using _Scripts._Infrastructure.Configs;
using _Scripts._Infrastructure.Services;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Services;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Views
{
    public sealed class BeadView : MonoBehaviour, IBeadView
    {
        [SerializeField] private Rigidbody2D _rigidbody2D;
        [SerializeField] private bool _isAnchor;

        private int _floorLayer;

        public event Action TouchedFloor;

        private LevelFailService _failService;
        private AudioService _audioService;

        private bool _unregistered;
        private bool _detached;

        private void Awake()
        {
            if (_rigidbody2D == null)
            {
                return;
            }

            _rigidbody2D.bodyType = RigidbodyType2D.Kinematic;
            _rigidbody2D.simulated = true;
        }

        [Inject]
        public void Construct(PhysicsConfig physics, LevelFailService failService, AudioService audioService)
        {
            _floorLayer = physics.FloorLayer;
            _failService = failService;
            _audioService = audioService;
        }

        private void OnEnable()
        {
            if (_isAnchor)
            {
                return;
            }

            _failService?.RegisterBead();
            _unregistered = false;
        }

        private void OnDisable()
        {
            TryUnregister();
        }

        private void OnDestroy()
        {
            TryUnregister();
        }

        private void TryUnregister()
        {
            if (_unregistered || _isAnchor)
            {
                return;
            }

            _failService?.UnregisterBead();
            _unregistered = true;
        }

        public void SetPosition(Vector3 pos)
        {
            if (this == null)
            {
                return;
            }

            if (_rigidbody2D != null && _rigidbody2D.bodyType == RigidbodyType2D.Dynamic)
            {
                return;
            }

            Transform tr = transform;
            if (tr == null)
            {
                return;
            }

            tr.position = pos;
        }

        public void DetachAsRigidbody()
        {
            if (this == null || gameObject == null)
            {
                return;
            }

            if (_rigidbody2D == null)
            {
                Debug.LogWarning($"BeadView.DetachAsRigidbody: Rigidbody2D is null on {gameObject.name}");
                return;
            }

            transform.SetParent(null, true);

            EnableColliders();

            _rigidbody2D.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rigidbody2D.interpolation = RigidbodyInterpolation2D.Interpolate;

            _rigidbody2D.bodyType = RigidbodyType2D.Dynamic;
            _rigidbody2D.simulated = true;
            _rigidbody2D.gravityScale = 1f;
            _rigidbody2D.WakeUp();

            _detached = true;
        }

        public void EnableColliders(bool asTrigger)
        {
            if (this == null || gameObject == null)
            {
                return;
            }

            Collider2D[] colliders;
            try
            {
                colliders = GetComponentsInChildren<Collider2D>(true);
            }
            catch (MissingReferenceException)
            {
                return;
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D col = colliders[i];
                if (col == null)
                {
                    continue;
                }

                col.enabled = true;
                col.isTrigger = asTrigger;
            }
        }

        private void EnableColliders()
        {
            EnableColliders(false);
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            TryNotifyFloor(other.gameObject.layer);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryNotifyFloor(other.gameObject.layer);
        }

        private void TryNotifyFloor(int otherLayer)
        {
            if (otherLayer != _floorLayer)
            {
                return;
            }

            TouchedFloor?.Invoke();
            _audioService?.PlaySound(SoundType.BeadFall);

            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }

        private void OnBecameInvisible()
        {
            if (!_detached || this == null || gameObject == null)
            {
                return;
            }

            Destroy(gameObject);
        }

        public void MarkAsAnchor()
        {
            if (_isAnchor)
            {
                return;
            }

            _isAnchor = true;
            if (!_unregistered)
            {
                _failService?.UnregisterBead();
                _unregistered = true;
            }
        }
    }
}
