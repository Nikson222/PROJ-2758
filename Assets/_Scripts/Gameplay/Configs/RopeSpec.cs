using System;
using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [Serializable]
    public sealed class RopeSpec
    {
        public AnchorMode Mode = AnchorMode.TwoAnchors;
        public Vector3 LeftAnchor;
        public Vector3 RightAnchor;
        public int BeadCount = 8;

        public float BeadSpacing = 0.25f;
        public float RestLength = 0.25f;
        public float SegmentRestLength = 0.25f;

        public float Gravity = 9.81f;
        public int ConstraintIterations = 8; 
        public float StretchStiffness = 0.6f;
        public float VelocityDamping = 0.996f;
        public float MaxStretchRatio = 1.6f;
        public float BendStiffness = 0.15f;
        public int Substeps = 2;
        public int EdgeSubdivisions = 4;
        public int SegmentSubdivisions = 4;
        public float SpringK = 550f;
        public float LinkDamping = 1.2f;
        public float BeadMass = 1f;
        public float InternalNodeMass = 0.45f;
        public float StartupPulse = 11f;
        public float StartupPulseTime = 0.35f;
    }
}