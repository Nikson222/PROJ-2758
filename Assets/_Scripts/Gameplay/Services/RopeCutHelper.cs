using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Factories;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Models;
using UnityEngine;

namespace _Scripts.Gameplay.Services
{
    public static class RopeCutHelper
    {
        public static void SplitIntoTwoRopesAtNodeCut(
            int ropeIndex,
            int segIndex,
            Vector3 cutPoint,
            RopeSpec originalSpec,
            List<RopeModel> models,
            List<RopeSpec> worldSpecs,
            ref IRopeView[] ropeViews,
            RopeViewFactory viewFactory,
            ILevelViewRegistry registry)
        {
            RopeModel oldModel = models[ropeIndex];
            IRopeView oldView = ropeViews[ropeIndex];

            int nodeCount = oldModel.Nodes.Count;
            int beadCount = oldModel.BeadNodeIndices.Count;

            if (originalSpec.Mode == AnchorMode.OneAnchor)
            {
                HandleOneAnchorCut(
                    ropeIndex,
                    segIndex,
                    cutPoint,
                    originalSpec,
                    models,
                    worldSpecs,
                    ref ropeViews,
                    viewFactory,
                    registry,
                    oldModel,
                    oldView,
                    nodeCount,
                    beadCount);
                return;
            }

            HandleTwoAnchorsCut(
                ropeIndex,
                segIndex,
                cutPoint,
                originalSpec,
                models,
                worldSpecs,
                ref ropeViews,
                viewFactory,
                registry,
                oldModel,
                oldView);
        }

        private static void HandleOneAnchorCut(
            int ropeIndex,
            int segIndex,
            Vector3 cutPoint,
            RopeSpec spec,
            List<RopeModel> models,
            List<RopeSpec> worldSpecs,
            ref IRopeView[] ropeViews,
            RopeViewFactory viewFactory,
            ILevelViewRegistry registry,
            RopeModel oldModel,
            IRopeView oldView,
            int nodeCount,
            int beadCount)
        {
            int beadStartToDetach = FindFirstBeadAfterSegment(oldModel, segIndex, beadCount);

            if (beadStartToDetach >= 0)
            {
                RopeSpec detachedSpec = CloneSpec(spec);
                detachedSpec.Mode = AnchorMode.Free;

                RopeModel detachedModel = BuildDetachedFreeRope(oldModel, detachedSpec, beadStartToDetach);

                Color color = oldView.GetBeadColor();
                Transform parent = ((MonoBehaviour)oldView).transform.parent;

                IRopeView detachedView = viewFactory.Create(parent, detachedSpec.BeadCount, AnchorMode.Free);
                detachedView.RemoveLeftAnchor();
                detachedView.RemoveRightAnchor();
                detachedView.SetBeadColor(color);
                detachedView.ConfigureBeadNodeIndices(detachedModel.BeadNodeIndices);
                detachedView.SetNodePositions(detachedModel.Nodes);

                models.Add(detachedModel);
                worldSpecs.Add(detachedSpec);
                registry.Add(detachedView);
                ropeViews = registry.GetAll();

                RemoveTailBeadsFromOriginalModel(oldModel, beadStartToDetach);
                beadCount = oldModel.BeadNodeIndices.Count;
            }

            RemoveNodesAfterSegment(oldModel, segIndex, nodeCount);
            AppendCutPointAsInternalNode(oldModel, cutPoint, spec.InternalNodeMass);
            RebuildBeadIndicesFromMasses(oldModel, spec.BeadMass);

            spec.BeadCount = oldModel.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, oldModel);
            ResetDynamicsAndJitter(oldModel, spec);

            worldSpecs[ropeIndex] = spec;

            oldView.ConfigureBeadNodeIndices(oldModel.BeadNodeIndices);
            oldView.SetNodePositions(oldModel.Nodes);
        }

        private static RopeModel BuildDetachedFreeRope(
            RopeModel source,
            RopeSpec spec,
            int beadStartIndex)
        {
            RopeModel model = new RopeModel();

            int beadCount = source.BeadNodeIndices.Count;
            int nodeCount = source.Nodes.Count;

            int firstNodeIndex = source.BeadNodeIndices[beadStartIndex];

            for (int i = firstNodeIndex; i < nodeCount; i++)
            {
                Vector3 pos = source.Nodes[i];
                Vector3 prev = source.Prev[i];
                float mass = i < source.Masses.Count ? source.Masses[i] : 1f;
                Vector3 vel = i < source.Velocities.Count ? source.Velocities[i] : Vector3.zero;

                model.Nodes.Add(pos);
                model.Prev.Add(prev);
                model.Masses.Add(mass);
                model.Velocities.Add(vel);
            }

            for (int i = beadStartIndex; i < beadCount; i++)
            {
                int srcNode = source.BeadNodeIndices[i];
                int localIndex = srcNode - firstNodeIndex;
                if (localIndex >= 0 && localIndex < model.Nodes.Count)
                {
                    model.BeadNodeIndices.Add(localIndex);
                }
            }

            spec.BeadCount = model.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, model);
            ResetDynamicsAndJitter(model, spec);

            return model;
        }

        private static void RemoveTailBeadsFromOriginalModel(RopeModel model, int beadStartIndex)
        {
            if (beadStartIndex < 0 || beadStartIndex >= model.BeadNodeIndices.Count)
            {
                return;
            }

            model.BeadNodeIndices.RemoveRange(beadStartIndex, model.BeadNodeIndices.Count - beadStartIndex);
        }

        private static void HandleTwoAnchorsCut(
            int ropeIndex,
            int segIndex,
            Vector3 cutPoint,
            RopeSpec originalSpec,
            List<RopeModel> models,
            List<RopeSpec> worldSpecs,
            ref IRopeView[] ropeViews,
            RopeViewFactory viewFactory,
            ILevelViewRegistry registry,
            RopeModel oldModel,
            IRopeView oldView)
        {
            Color beadColor = oldView.GetBeadColor();

            Transform parent = ((MonoBehaviour)oldView).transform.parent;
            IBeadView leftAnchorView = oldView.GetLeftAnchor();
            IBeadView rightAnchorView = oldView.GetRightAnchor();

            ReparentAnchorIfMono(leftAnchorView, parent);
            ReparentAnchorIfMono(rightAnchorView, parent);

            RopeSpec leftSpec = CloneSpec(originalSpec);
            RopeSpec rightSpec = CloneSpec(originalSpec);

            leftSpec.Mode = AnchorMode.OneAnchor;
            leftSpec.LeftAnchor = originalSpec.LeftAnchor;

            rightSpec.Mode = AnchorMode.OneAnchor;
            rightSpec.LeftAnchor = originalSpec.RightAnchor;

            RopeModel leftModel = BuildLeftSingleAnchorModel(leftSpec, oldModel, segIndex, cutPoint);
            RopeModel rightModel = BuildRightSingleAnchorModel(rightSpec, oldModel, segIndex, cutPoint);

            IRopeView leftView = viewFactory.Create(parent, leftSpec.BeadCount, AnchorMode.OneAnchor);
            IRopeView rightView = viewFactory.Create(parent, rightSpec.BeadCount, AnchorMode.OneAnchor);

            leftView.RemoveLeftAnchor();
            leftView.ReplaceLeftAnchor(leftAnchorView);

            rightView.RemoveLeftAnchor();
            rightView.ReplaceLeftAnchor(rightAnchorView);

            leftView.SetBeadColor(beadColor);
            rightView.SetBeadColor(beadColor);

            oldView.DestroySelf();

            models[ropeIndex] = leftModel;
            worldSpecs[ropeIndex] = leftSpec;

            models.Insert(ropeIndex + 1, rightModel);
            worldSpecs.Insert(ropeIndex + 1, rightSpec);

            List<IRopeView> views = new List<IRopeView>(registry.GetAll());
            views.RemoveAt(ropeIndex);
            views.Insert(ropeIndex, leftView);
            views.Insert(ropeIndex + 1, rightView);

            registry.Clear();
            for (int i = 0; i < views.Count; i++)
            {
                registry.Add(views[i]);
            }

            ropeViews = registry.GetAll();

            leftView.ConfigureBeadNodeIndices(leftModel.BeadNodeIndices);
            rightView.ConfigureBeadNodeIndices(rightModel.BeadNodeIndices);

            leftView.SetNodePositions(leftModel.Nodes);
            rightView.SetNodePositions(rightModel.Nodes);
        }

        private static int FindFirstBeadAfterSegment(RopeModel model, int segIndex, int beadCount)
        {
            for (int j = 0; j < beadCount; j++)
            {
                if (model.BeadNodeIndices[j] > segIndex)
                {
                    return j;
                }
            }

            return -1;
        }

        private static void RemoveNodesAfterSegment(RopeModel model, int segIndex, int nodeCount)
        {
            int removeStart = Mathf.Min(nodeCount, segIndex + 1);
            int removeCount = Mathf.Max(0, nodeCount - removeStart);

            if (removeCount <= 0)
            {
                return;
            }

            model.Nodes.RemoveRange(removeStart, removeCount);
            model.Prev.RemoveRange(removeStart, removeCount);

            if (model.Masses.Count >= nodeCount)
            {
                model.Masses.RemoveRange(removeStart, removeCount);
            }

            if (model.Velocities.Count >= nodeCount)
            {
                model.Velocities.RemoveRange(removeStart, removeCount);
            }
        }

        private static void AppendCutPointAsInternalNode(RopeModel model, Vector3 cutPoint, float internalMass)
        {
            model.Nodes.Add(cutPoint);
            model.Prev.Add(cutPoint);
            model.Masses.Add(internalMass);
            model.Velocities.Add(Vector3.zero);
        }

        private static void RebuildBeadIndicesFromMasses(RopeModel model, float beadMass)
        {
            model.BeadNodeIndices.Clear();

            for (int i = 0; i < model.Nodes.Count; i++)
            {
                bool hasMass = i < model.Masses.Count;
                bool isBeadMass = hasMass && Mathf.Approximately(model.Masses[i], beadMass);

                if (i != 0 && isBeadMass)
                {
                    model.BeadNodeIndices.Add(i);
                }
            }
        }

        private static void ReparentAnchorIfMono(IBeadView anchorView, Transform parent)
        {
            MonoBehaviour mb = anchorView as MonoBehaviour;
            if (mb == null)
            {
                return;
            }

            mb.transform.SetParent(parent, true);
        }

        private static RopeModel BuildLeftSingleAnchorModel(
            RopeSpec spec,
            RopeModel source,
            int segIndex,
            Vector3 cutPoint)
        {
            RopeModel model = new RopeModel();
            model.SetSingleAnchor(spec.LeftAnchor);

            int copyEndInclusive = Mathf.Clamp(segIndex, 0, source.Nodes.Count - 1);
            CopyNodesWithMasses(source, model, 0, copyEndInclusive);

            AppendCutPointAsInternalNode(model, cutPoint, spec.InternalNodeMass);
            RebuildBeadIndicesFromMasses(model, spec.BeadMass);

            spec.BeadCount = model.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, model);
            ResetDynamicsAndJitter(model, spec);

            return model;
        }

        private static RopeModel BuildRightSingleAnchorModel(
            RopeSpec spec,
            RopeModel source,
            int segIndex,
            Vector3 cutPoint)
        {
            RopeModel model = new RopeModel();
            model.SetSingleAnchor(spec.LeftAnchor);

            int lastIndex = source.Nodes.Count - 1;

            CopySingleNodeWithMass(source, model, lastIndex);

            for (int i = lastIndex - 1; i >= segIndex + 1; i--)
            {
                CopySingleNodeWithMass(source, model, i);
            }

            AppendCutPointAsInternalNode(model, cutPoint, spec.InternalNodeMass);
            RebuildBeadIndicesFromMasses(model, spec.BeadMass);

            spec.BeadCount = model.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, model);
            ResetDynamicsAndJitter(model, spec);

            return model;
        }

        private static void CopyNodesWithMasses(
            RopeModel source,
            RopeModel target,
            int startIndex,
            int endIndexInclusive)
        {
            for (int i = startIndex; i <= endIndexInclusive; i++)
            {
                CopySingleNodeWithMass(source, target, i);
            }
        }

        private static void CopySingleNodeWithMass(RopeModel source, RopeModel target, int index)
        {
            Vector3 node = source.Nodes[index];
            Vector3 prev = source.Prev[index];
            float mass = index < source.Masses.Count ? source.Masses[index] : 1f;
            Vector3 vel = index < source.Velocities.Count ? source.Velocities[index] : Vector3.zero;

            target.Nodes.Add(node);
            target.Prev.Add(prev);
            target.Masses.Add(mass);
            target.Velocities.Add(vel);
        }

        private static void ResetDynamicsAndJitter(RopeModel model, RopeSpec spec)
        {
            int nodeCount = model.Nodes.Count;

            for (int i = 0; i < nodeCount; i++)
            {
                model.Prev[i] = model.Nodes[i];

                if (i >= model.Velocities.Count)
                {
                    model.Velocities.Add(Vector3.zero);
                }
            }

            model.StartupPulseRemaining = 0f;
        }

        private static RopeSpec CloneSpec(RopeSpec s)
        {
            RopeSpec spec = new RopeSpec
            {
                Mode = s.Mode,
                LeftAnchor = s.LeftAnchor,
                RightAnchor = s.RightAnchor,
                BeadCount = s.BeadCount,
                BeadSpacing = s.BeadSpacing,
                RestLength = s.RestLength,
                SegmentRestLength = s.SegmentRestLength,
                Gravity = s.Gravity,
                ConstraintIterations = s.ConstraintIterations,
                StretchStiffness = s.StretchStiffness,
                VelocityDamping = s.VelocityDamping,
                MaxStretchRatio = s.MaxStretchRatio,
                BendStiffness = s.BendStiffness,
                Substeps = s.Substeps,
                EdgeSubdivisions = s.EdgeSubdivisions,
                SegmentSubdivisions = s.SegmentSubdivisions,
                SpringK = s.SpringK,
                LinkDamping = s.LinkDamping,
                BeadMass = s.BeadMass,
                InternalNodeMass = s.InternalNodeMass,
                StartupPulse = s.StartupPulse,
                StartupPulseTime = s.StartupPulseTime
            };

            return spec;
        }
    }
}
