using System;
using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Views
{
    public sealed class RopeView : MonoBehaviour, IRopeView
    {
        [SerializeField] private LineRenderer _line;

        private RopeVisualConfig _visual;
        private IBeadView[] _beads;
        private IBeadView _anchorLeft;
        private IBeadView _anchorRight;
        private IReadOnlyList<int> _beadNodeIndices;

        private Color _beadColor = Color.white;

        [Inject]
        public void Construct(RopeVisualConfig visual)
        {
            _visual = visual;
        }

        private void Awake()
        {
            EnsureLineRenderer();
            ConfigureLineRendererVisual();
        }

        public void ConfigureBeads(IBeadView[] beads)
        {
            _beads = beads;

            CacheInitialBeadColor();
            ApplyBeadsSorting();
            ApplyBeadsColor();
        }

        public void ConfigureAnchorBeads(IBeadView left, IBeadView right)
        {
            _anchorLeft = left;
            _anchorRight = right;

            if (left is MonoBehaviour lmb)
            {
                lmb.transform.position = transform.position;
                var bv = lmb.GetComponent<BeadView>();
                if (bv != null) bv.MarkAsAnchor();
            }
            if (right is MonoBehaviour rmb)
            {
                rmb.transform.position = transform.position;
                var bv = rmb.GetComponent<BeadView>();
                if (bv != null) bv.MarkAsAnchor();
            }
        }

        public void ConfigureBeadNodeIndices(IReadOnlyList<int> beadNodeIndices)
        {
            _beadNodeIndices = beadNodeIndices;
        }

        public void SetNodePositions(IReadOnlyList<Vector3> nodes)
        {
            UpdateLinePositions(nodes);
            UpdateAnchorPositions(nodes);
            UpdateBeadPositions(nodes);
        }

        public void RemoveLeftAnchor()
        {
            if (_anchorLeft == null)
            {
                return;
            }

            MonoBehaviour mb = _anchorLeft as MonoBehaviour;
            if (mb != null)
            {
                Destroy(mb.gameObject);
            }

            _anchorLeft = null;
        }

        public void RemoveRightAnchor()
        {
            if (_anchorRight == null)
            {
                return;
            }

            MonoBehaviour mb = _anchorRight as MonoBehaviour;
            if (mb != null)
            {
                Destroy(mb.gameObject);
            }

            _anchorRight = null;
        }

        public IBeadView GetLeftAnchor()
        {
            return _anchorLeft;
        }

        public IBeadView GetRightAnchor()
        {
            return _anchorRight;
        }

        public void ReplaceLeftAnchor(IBeadView bead)
        {
            _anchorLeft = bead;
        }

        public void DestroySelf()
        {
            Destroy(gameObject);
        }

        public void SetBeadColor(Color color)
        {
            _beadColor = color;
            ApplyBeadsColor();
        }

        public Color GetBeadColor()
        {
            return _beadColor;
        }

        public void RemoveBeadsFrom(int beadStartIndex)
        {
            if (_beads == null || _beads.Length == 0)
            {
                return;
            }

            int start = Mathf.Clamp(beadStartIndex, 0, _beads.Length);

            for (int i = start; i < _beads.Length; i++)
            {
                MonoBehaviour mb = _beads[i] as MonoBehaviour;
                if (mb != null)
                {
                    Destroy(mb.gameObject);
                }
            }

            if (start == _beads.Length)
            {
                return;
            }

            IBeadView[] newBeads = new IBeadView[start];
            Array.Copy(_beads, 0, newBeads, 0, start);
            _beads = newBeads;
        }

        public void DetachBeadsFrom(int beadStartIndex)
        {
            if (_beads == null || _beads.Length == 0)
            {
                return;
            }

            int start = Mathf.Clamp(beadStartIndex, 0, _beads.Length);

            for (int i = start; i < _beads.Length; i++)
            {
                IBeadView bv = _beads[i];
                if (bv == null)
                {
                    continue;
                }

                bv.DetachAsRigidbody();
            }

            if (start == _beads.Length)
            {
                return;
            }

            IBeadView[] newBeads = new IBeadView[start];
            Array.Copy(_beads, 0, newBeads, 0, start);
            _beads = newBeads;
        }

        public void DetachBeadsFrom(int beadStartIndex, IReadOnlyList<Vector2> initialVelocities)
        {
            if (_beads == null || _beads.Length == 0)
            {
                return;
            }

            int start = Mathf.Clamp(beadStartIndex, 0, _beads.Length);
            int count = _beads.Length - start;
            if (count <= 0)
            {
                return;
            }

            List<Rigidbody2D> bodies = new List<Rigidbody2D>(count);
            List<DistanceJoint2D> joints = new List<DistanceJoint2D>(Mathf.Max(0, count - 1));

            for (int i = start; i < _beads.Length; i++)
            {
                IBeadView bead = _beads[i];
                MonoBehaviour mb = bead as MonoBehaviour;
                if (mb == null)
                {
                    continue;
                }

                bead.DetachAsRigidbody();
                Rigidbody2D rb = mb.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    int velIdx = i - start;
                    if (initialVelocities != null && velIdx >= 0 && velIdx < initialVelocities.Count)
                    {
                        rb.linearVelocity = initialVelocities[velIdx];
                    }
                    bodies.Add(rb);
                }
            }

            for (int i = 0; i < bodies.Count - 1; i++)
            {
                Rigidbody2D a = bodies[i];
                Rigidbody2D b = bodies[i + 1];
                if (a == null || b == null)
                {
                    continue;
                }

                DistanceJoint2D joint = a.gameObject.AddComponent<DistanceJoint2D>();
                joint.autoConfigureDistance = true;
                joint.connectedBody = b;
                joint.enableCollision = false;
                joint.autoConfigureConnectedAnchor = true;
                joints.Add(joint);
            }

            GameObject chainGo = new GameObject("FreeBeadsChain");
            chainGo.transform.SetParent(transform.parent, worldPositionStays: true);
            var chainView = chainGo.AddComponent<FreeBeadsChainView>();
            float lw = _visual != null ? _visual.LineWidth : 0.02f;
            Material mat = _visual != null ? _visual.LineMaterial : null;
            string layer = _visual != null ? _visual.SortingLayer : string.Empty;
            int order = _visual != null ? _visual.SortingOrder : 0;
            chainView.Init(bodies, lw, mat, layer, order, joints);

            if (start > 0)
            {
                IBeadView[] newBeads = new IBeadView[start];
                Array.Copy(_beads, 0, newBeads, 0, start);
                _beads = newBeads;
            }
            else
            {
                _beads = Array.Empty<IBeadView>();
            }
        }

        private void EnsureLineRenderer()
        {
            if (_line != null)
            {
                return;
            }

            _line = gameObject.AddComponent<LineRenderer>();
        }

        private void ConfigureLineRendererVisual()
        {
            _line.useWorldSpace = true;
            _line.widthMultiplier = _visual != null ? _visual.LineWidth : 0.03f;

            if (_visual == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_visual.SortingLayer))
            {
                _line.sortingLayerName = _visual.SortingLayer;
            }

            _line.sortingOrder = _visual.SortingOrder;

            if (_visual.LineMaterial != null)
            {
                _line.material = _visual.LineMaterial;
            }
        }

        private void CacheInitialBeadColor()
        {
            if (_beads == null || _beads.Length == 0)
            {
                return;
            }

            MonoBehaviour mb = _beads[0] as MonoBehaviour;
            if (mb == null)
            {
                return;
            }

            SpriteRenderer r = mb.GetComponent<SpriteRenderer>();
            if (r == null)
            {
                return;
            }

            _beadColor = r.color;
        }

        private void ApplyBeadsSorting()
        {
            if (_visual == null || string.IsNullOrEmpty(_visual.SortingLayer) || _beads == null)
            {
                return;
            }

            for (int i = 0; i < _beads.Length; i++)
            {
                MonoBehaviour beadMb = _beads[i] as MonoBehaviour;
                if (beadMb == null)
                {
                    continue;
                }

                SpriteRenderer r = beadMb.GetComponent<SpriteRenderer>();
                if (r == null)
                {
                    continue;
                }

                r.sortingLayerName = _visual.SortingLayer;
                r.sortingOrder = _visual.BeadSortingBase + i;
            }
        }

        private void ApplyBeadsColor()
        {
            if (_beads == null)
            {
                return;
            }

            for (int i = 0; i < _beads.Length; i++)
            {
                MonoBehaviour beadMb = _beads[i] as MonoBehaviour;
                if (beadMb == null)
                {
                    continue;
                }

                SpriteRenderer r = beadMb.GetComponent<SpriteRenderer>();
                if (r == null)
                {
                    continue;
                }

                r.color = _beadColor;
            }
        }

        private void UpdateLinePositions(IReadOnlyList<Vector3> nodes)
        {
            if (_line == null)
            {
                return;
            }

            int count = nodes.Count;
            _line.positionCount = count;

            for (int i = 0; i < count; i++)
            {
                _line.SetPosition(i, nodes[i]);
            }
        }

        private void UpdateAnchorPositions(IReadOnlyList<Vector3> nodes)
        {
            int nodeCount = nodes.Count;
            bool hasRightAnchor = _anchorRight != null && nodeCount >= 2;

            if (_anchorLeft != null && nodeCount > 0)
            {
                _anchorLeft.SetPosition(nodes[0]);
            }

            if (hasRightAnchor)
            {
                _anchorRight.SetPosition(nodes[nodeCount - 1]);
            }
        }

        private void UpdateBeadPositions(IReadOnlyList<Vector3> nodes)
        {
            if (_beads == null)
            {
                return;
            }

            if (_beadNodeIndices != null)
            {
                UpdateBeadPositionsByNodeIndices(nodes);
                return;
            }

            UpdateBeadPositionsSequential(nodes);
        }

        private void UpdateBeadPositionsByNodeIndices(IReadOnlyList<Vector3> nodes)
        {
            int nodeCount = nodes.Count;
            int maxBeads = Mathf.Min(_beads.Length, _beadNodeIndices.Count);

            for (int i = 0; i < maxBeads; i++)
            {
                int nodeIndex = _beadNodeIndices[i];
                if (nodeIndex < 0 || nodeIndex >= nodeCount)
                {
                    continue;
                }

                MonoBehaviour mb = _beads[i] as MonoBehaviour;
                if (mb == null)
                {
                    continue;
                }

                _beads[i].SetPosition(nodes[nodeIndex]);
            }
        }

        private void UpdateBeadPositionsSequential(IReadOnlyList<Vector3> nodes)
        {
            int nodeCount = nodes.Count;
            bool hasRightAnchor = _anchorRight != null && nodeCount >= 2;

            int nodeIdxCursor = 1;
            int maxExclusive = hasRightAnchor ? Mathf.Max(1, nodeCount - 1) : nodeCount;

            for (int i = 0; i < _beads.Length; i++)
            {
                if (nodeIdxCursor >= maxExclusive)
                {
                    break;
                }

                MonoBehaviour mb = _beads[i] as MonoBehaviour;
                if (mb != null)
                {
                    _beads[i].SetPosition(nodes[nodeIdxCursor]);
                }

                nodeIdxCursor++;
            }
        }

        public void EnableBeadColliders(bool asTrigger)
        {
            if (_beads == null)
            {
                return;
            }

            for (int i = 0; i < _beads.Length; i++)
            {
                var bead = _beads[i];
                if (bead == null)
                {
                    continue;
                }

                // Важно: проверяем Unity-объект
                var mb = bead as MonoBehaviour;
                if (mb == null)
                {
                    continue; // уничтожено или не MonoBehaviour
                }

                bead.EnableColliders(asTrigger);
            }
        }

        public IReadOnlyList<IBeadView> GetBeads()
        {
            return _beads;
        }
    }
}
