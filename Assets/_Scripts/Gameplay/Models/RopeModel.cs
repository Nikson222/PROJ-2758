using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Models
{
    public sealed class RopeModel
    {
        public readonly List<Vector3> Nodes = new List<Vector3>();
        public readonly List<Vector3> Prev = new List<Vector3>();
        public readonly List<Vector3> Velocities = new List<Vector3>();
        public readonly List<int> BeadNodeIndices = new List<int>();
        public readonly List<float> Masses = new List<float>();

        private Vector3? _leftAnchor;
        private Vector3? _rightAnchor;

        public float StartupPulseRemaining;

        public float SegmentRestLengthCurrent;
        public float SegmentRestLengthTarget;

        public void SetAnchors(Vector3 left, Vector3 right)
        {
            _leftAnchor = left;
            _rightAnchor = right;
        }

        public void SetSingleAnchor(Vector3 left)
        {
            _leftAnchor = left;
            _rightAnchor = null;
        }

        public Vector3 LeftAnchor => _leftAnchor ?? Vector3.zero;
        public Vector3 RightAnchor => _rightAnchor ?? Vector3.zero;
        public bool LeftAnchored => _leftAnchor.HasValue;
        public bool RightAnchored => _rightAnchor.HasValue;

        public void Clear()
        {
            Nodes.Clear();
            Prev.Clear();
            Velocities.Clear();
            BeadNodeIndices.Clear();
            Masses.Clear();
            _leftAnchor = null;
            _rightAnchor = null;
            StartupPulseRemaining = 0f;
            SegmentRestLengthCurrent = 0f;
            SegmentRestLengthTarget = 0f;
        }

        public void SetSegmentRestLength(float segmentRestLength)
        {
            float value = Mathf.Max(1e-4f, segmentRestLength);

            SegmentRestLengthTarget = value;

            if (SegmentRestLengthCurrent <= 0f)
            {
                SegmentRestLengthCurrent = value;
            }
        }
    }
}