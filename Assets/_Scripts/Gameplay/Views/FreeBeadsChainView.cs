using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Views
{
    public sealed class FreeBeadsChainView : MonoBehaviour
    {
        [SerializeField] private LineRenderer _line;
        private readonly List<Rigidbody2D> _bodies = new List<Rigidbody2D>();
        private readonly List<DistanceJoint2D> _joints = new List<DistanceJoint2D>();
        private bool _destroyed;

        public void Init(
            IReadOnlyList<Rigidbody2D> bodies,
            float lineWidth,
            Material material,
            string sortingLayer,
            int sortingOrder,
            IReadOnlyList<DistanceJoint2D> joints)
        {
            _bodies.Clear();
            for (int i = 0; i < bodies.Count; i++)
            {
                if (bodies[i] != null)
                {
                    _bodies.Add(bodies[i]);
                }
            }

            _joints.Clear();
            if (joints != null)
            {
                for (int i = 0; i < joints.Count; i++)
                {
                    if (joints[i] != null)
                    {
                        _joints.Add(joints[i]);
                    }
                }
            }

            if (_line == null)
            {
                _line = gameObject.AddComponent<LineRenderer>();
            }

            _line.useWorldSpace = true;
            _line.widthMultiplier = lineWidth > 0f ? lineWidth : 0.02f;
            if (material != null)
            {
                _line.material = material;
            }
            if (!string.IsNullOrEmpty(sortingLayer))
            {
                _line.sortingLayerName = sortingLayer;
            }
            _line.sortingOrder = sortingOrder;
        }

        private void LateUpdate()
        {
            if (_destroyed)
            {
                return;
            }

            if (_bodies.Count == 0)
            {
                DestroyChain();
                return;
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                if (_bodies[i] == null)
                {
                    DestroyChain();
                    return;
                }
            }

            if (_bodies.Count < 2)
            {
                DestroyChain();
                return;
            }

            _line.positionCount = _bodies.Count;
            for (int i = 0; i < _bodies.Count; i++)
            {
                Transform tr = _bodies[i].transform;
                _line.SetPosition(i, tr.position);
            }
        }

        private void DestroyChain()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;

            for (int i = 0; i < _joints.Count; i++)
            {
                if (_joints[i] != null)
                {
                    Destroy(_joints[i]);
                }
            }

            _joints.Clear();
            _bodies.Clear();

            Destroy(gameObject);
        }
    }
}
