using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Models;
using UnityEngine;

namespace _Scripts.Gameplay.Factories
{
    public sealed class RopeFactory
    {
        private const float MinCellSize = 0.01f;

        public void Init(RopeModel model, RopeSpec spec)
        {
            model.Clear();

            int beads = Mathf.Max(0, spec.BeadCount);
            int segSub = Mathf.Max(0, spec.SegmentSubdivisions);
            int edgeSub = Mathf.Max(0, spec.EdgeSubdivisions);

            if (edgeSub == 0 && segSub > 0)
            {
                edgeSub = segSub;
            }

            bool twoAnchors = spec.Mode == AnchorMode.TwoAnchors;
            int baseNodeCount = twoAnchors ? beads + 2 : beads + 1;

            Vector3 start = spec.LeftAnchor;
            Vector3 baseDir = twoAnchors
                ? spec.RightAnchor - start
                : Vector3.down * (spec.SegmentRestLength * Mathf.Max(1, beads));

            Vector3[] basePositions = BuildBasePositions(baseNodeCount, start, baseDir);

            model.BeadNodeIndices.Clear();

            if (twoAnchors)
            {
                BuildTwoAnchorRope(model, spec, beads, segSub, edgeSub, baseNodeCount, basePositions);
            }
            else
            {
                BuildSingleAnchorRope(model, spec, beads, segSub, edgeSub, baseNodeCount, basePositions);
            }

            model.SetAnchors(spec.LeftAnchor, spec.RightAnchor);

            RecalculateRestLengthsFromBeads(spec, model);

            if (!twoAnchors)
            {
                ApplyInitialSag(model, spec);
            }

            model.StartupPulseRemaining = Mathf.Max(0f, spec.StartupPulseTime);
        }

        private static Vector3[] BuildBasePositions(int count, Vector3 start, Vector3 dir)
        {
            Vector3[] basePositions = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0f;
                basePositions[i] = start + dir * t;
            }

            return basePositions;
        }

        private static void BuildTwoAnchorRope(
            RopeModel model,
            RopeSpec spec,
            int beads,
            int segSub,
            int edgeSub,
            int baseNodeCount,
            Vector3[] basePositions)
        {
            AddNode(model, basePositions[0], spec.InternalNodeMass);

            AddEdgeSubdivisions(model, spec, edgeSub, basePositions[0], basePositions[1]);

            for (int i = 1; i <= beads; i++)
            {
                AddBeadNode(model, spec, basePositions[i]);

                if (i < beads)
                {
                    AddSegmentSubdivisions(model, spec, segSub, basePositions[i], basePositions[i + 1]);
                }
            }

            AddEdgeSubdivisions(
                model,
                spec,
                edgeSub,
                basePositions[baseNodeCount - 2],
                basePositions[baseNodeCount - 1]);

            AddNode(model, basePositions[baseNodeCount - 1], spec.InternalNodeMass);
        }

        private static void BuildSingleAnchorRope(
            RopeModel model,
            RopeSpec spec,
            int beads,
            int segSub,
            int edgeSub,
            int baseNodeCount,
            Vector3[] basePositions)
        {
            AddNode(model, basePositions[0], spec.InternalNodeMass);

            if (baseNodeCount > 1)
            {
                AddEdgeSubdivisions(model, spec, edgeSub, basePositions[0], basePositions[1]);
            }

            for (int i = 1; i <= beads; i++)
            {
                AddBeadNode(model, spec, basePositions[i]);

                if (i < beads)
                {
                    AddSegmentSubdivisions(model, spec, segSub, basePositions[i], basePositions[i + 1]);
                }
            }
        }

        private static void AddEdgeSubdivisions(
            RopeModel model,
            RopeSpec spec,
            int edgeSub,
            Vector3 from,
            Vector3 to)
        {
            for (int k = 1; k <= edgeSub; k++)
            {
                float f = (float)k / (edgeSub + 1);
                Vector3 p = Vector3.Lerp(from, to, f);
                AddNode(model, p, spec.InternalNodeMass);
            }
        }

        private static void AddSegmentSubdivisions(
            RopeModel model,
            RopeSpec spec,
            int segSub,
            Vector3 from,
            Vector3 to)
        {
            for (int k = 1; k <= segSub; k++)
            {
                float f = (float)k / (segSub + 1);
                Vector3 p = Vector3.Lerp(from, to, f);
                AddNode(model, p, spec.InternalNodeMass);
            }
        }

        private static void AddBeadNode(RopeModel model, RopeSpec spec, Vector3 position)
        {
            AddNode(model, position, spec.BeadMass);
            model.BeadNodeIndices.Add(model.Nodes.Count - 1);
        }

        private static void AddNode(RopeModel model, Vector3 position, float mass)
        {
            model.Nodes.Add(position);
            model.Prev.Add(position);
            model.Velocities.Add(Vector3.zero);
            model.Masses.Add(mass);
        }

        public static void RecalculateRestLengthsFromBeads(RopeSpec spec, RopeModel model)
        {
            int links = Mathf.Max(1, model.Nodes.Count - 1);

            if (links <= 0)
            {
                spec.RestLength = 0f;
                spec.SegmentRestLength = 0f;
                model.SetSegmentRestLength(0.01f);
                return;
            }

            float restLength;

            if (spec.BeadCount <= 0)
            {
                restLength = 0f;
                for (int i = 0; i < model.Nodes.Count - 1; i++)
                {
                    restLength += Vector3.Distance(model.Nodes[i], model.Nodes[i + 1]);
                }
            }
            else
            {
                int beadSegments = Mathf.Max(1, spec.BeadCount - 1);

                if (spec.BeadSpacing > 0f)
                {
                    restLength = spec.BeadSpacing * beadSegments;
                }
                else
                {
                    float baseRest = spec.SegmentRestLength > 0f ? spec.SegmentRestLength : 0.25f;
                    restLength = baseRest * links;
                }
            }

            spec.RestLength = restLength;
            spec.SegmentRestLength = restLength / links;

            model.SetSegmentRestLength(spec.SegmentRestLength);
        }

        private static void ApplyInitialSag(RopeModel model, RopeSpec spec)
        {
            float eps = Mathf.Clamp(
                spec.SegmentRestLength * 0.2f,
                MinCellSize,
                spec.SegmentRestLength * 0.8f);

            for (int i = 1; i < model.Prev.Count; i++)
            {
                model.Prev[i] = model.Nodes[i] - new Vector3(0f, eps, 0f);
            }
        }
    }
}
