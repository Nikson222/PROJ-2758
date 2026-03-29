using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;

namespace _Scripts.Gameplay.Services
{
    public sealed class GridRopeMappingService
    {
        private readonly IWorldGrid _grid;
        private readonly RopePhysicsConfig _physics;

        public GridRopeMappingService(IWorldGrid grid, RopePhysicsConfig physics)
        {
            _grid = grid;
            _physics = physics;
        }

        public RopeSpec ToWorldSpec(RopeGridSpec g)
        {
            Vector3 cell = _grid.CellSizeWorld;

            float beadSpacing = g.BeadSpacingCells * cell.x;
            int beadSegments = Mathf.Max(1, g.BeadCount - 1);
            float restLength = beadSpacing * beadSegments;

            RopeSpec s = new RopeSpec
            {
                Mode = g.Mode,
                LeftAnchor = _grid.ToWorldCenter(g.Left),
                RightAnchor = _grid.ToWorldCenter(g.Right),
                BeadCount = g.BeadCount,
                BeadSpacing = beadSpacing,
                RestLength = restLength,
                SegmentRestLength = g.SegmentRestLengthCells * cell.x,

                Gravity = _physics.Gravity,
                ConstraintIterations = _physics.ConstraintIterations,
                StretchStiffness = _physics.StretchStiffness,
                VelocityDamping = _physics.VelocityDamping,
                MaxStretchRatio = _physics.MaxStretchRatio,
                BendStiffness = _physics.BendStiffness,
                Substeps = _physics.Substeps,
                EdgeSubdivisions = _physics.EdgeSubdivisions,
                SegmentSubdivisions = _physics.SegmentSubdivisions,
                SpringK = _physics.SpringK,
                LinkDamping = _physics.LinkDamping,
                BeadMass = _physics.BeadMass,
                InternalNodeMass = _physics.InternalNodeMass,
                StartupPulse = _physics.StartupPulse,
                StartupPulseTime = _physics.StartupPulseTime
            };

            return s;
        }
    }
}
