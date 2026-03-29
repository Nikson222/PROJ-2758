using System;
using System.Collections.Generic;
using _Scripts._Infrastructure.Configs;
using _Scripts._Infrastructure.Services;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Factories;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Models;
using _Scripts.Gameplay.Services;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Controllers
{
    public sealed class LevelGridController : IInitializable, ITickable, IDisposable
    {
        private readonly LevelGridConfig _level;
        private readonly GridRopeMappingService _map;
        private readonly RopeSimulationService _sim;
        private readonly RopeFactory _factory;
        private readonly RopeViewFactory _viewFactory;
        private readonly IInputProvider _input;
        private readonly ILevelViewRegistry _registry;
        private readonly RopeCollisionService _collision;
        private readonly LevelFailService _fail;
        private readonly LevelCompletionService _completion;
        private readonly LevelGoalsService _goals;
        private readonly AudioService _audio;

        private IRopeView[] _ropeViews;
        private readonly List<RopeModel> _models = new List<RopeModel>();
        private readonly List<RopeSpec> _worldSpecs = new List<RopeSpec>();

        private float _accum;
        private const float Step = 1f / 120f;

        public LevelGridController(
            LevelGridConfig level,
            GridRopeMappingService map,
            RopeSimulationService sim,
            RopeFactory factory,
            RopeViewFactory viewFactory,
            IInputProvider input,
            ILevelViewRegistry registry,
            RopeCollisionService collision,
            LevelFailService fail,
            LevelCompletionService completion,
            LevelGoalsService goals,
            AudioService audio)
        {
            _level = level;
            _map = map;
            _sim = sim;
            _factory = factory;
            _viewFactory = viewFactory;
            _input = input;
            _registry = registry;
            _collision = collision;
            _fail = fail;
            _completion = completion;
            _goals = goals;
            _audio = audio;
        }

        public void Initialize()
        {
            _input.Enable(true);
            _input.Swipe += OnSwipe;

            _ropeViews = _registry.GetAll();
            _worldSpecs.Clear();
            _models.Clear();

            for (int i = 0; i < _level.Ropes.Count; i++)
            {
                RopeSpec spec = _map.ToWorldSpec(_level.Ropes[i]);
                _worldSpecs.Add(spec);

                RopeModel model = new RopeModel();
                _factory.Init(model, spec);
                _models.Add(model);

                _ropeViews[i].ConfigureBeadNodeIndices(model.BeadNodeIndices);
                _ropeViews[i].SetNodePositions(model.Nodes);
                _ropeViews[i].SetNodePositions(model.Nodes);
            }
        }

        public void Tick()
        {
            _accum += Time.deltaTime;

            while (_accum >= Step)
            {
                for (int i = 0; i < _models.Count; i++)
                {
                    _sim.Step(_models[i], _worldSpecs[i], Step);
                }

                _accum -= Step;
            }

            for (int i = 0; i < _models.Count; i++)
            {
                bool collided = _collision.Resolve(_models[i], _worldSpecs[i], Time.deltaTime);

                if (collided && _worldSpecs[i].Mode == AnchorMode.Free)
                {
                    ConvertFreeRopeToUnityChain(i);
                    break;
                }
            }

            for (int i = 0; i < _models.Count; i++)
            {
                _ropeViews[i].SetNodePositions(_models[i].Nodes);
            }

            CullFreeRopesOutsideCamera(Camera.main);
            TryCompleteLoseIfNoBeadsAndGoalsNotMet();
        }

        private void CullFreeRopesOutsideCamera(Camera cam)
        {
            if (cam == null)
            {
                return;
            }

            List<int> toRemove = new List<int>();

            for (int i = 0; i < _models.Count; i++)
            {
                if (_worldSpecs[i].Mode != AnchorMode.Free)
                {
                    continue;
                }

                RopeModel model = _models[i];
                if (model.Nodes == null || model.Nodes.Count == 0)
                {
                    toRemove.Add(i);
                    continue;
                }

                if (!IsAllNodesOutsideCamera(cam, model.Nodes))
                {
                    continue;
                }

                toRemove.Add(i);
            }

            if (toRemove.Count == 0)
            {
                return;
            }

            for (int k = toRemove.Count - 1; k >= 0; k--)
            {
                int idx = toRemove[k];
                IRopeView view = _ropeViews[idx];
                if (view != null)
                {
                    view.DestroySelf();
                }

                _models.RemoveAt(idx);
                _worldSpecs.RemoveAt(idx);
                _registry.RemoveAt(idx);
            }

            _ropeViews = _registry.GetAll();
        }

        private bool IsAllNodesOutsideCamera(Camera cam, IReadOnlyList<Vector3> nodes)
        {
            if (nodes == null || nodes.Count == 0)
            {
                return true;
            }

            float minX;
            float maxX;
            float minY;
            float maxY;
            if (cam.orthographic)
            {
                float height = cam.orthographicSize * 2f;
                float width = height * cam.aspect;
                Vector3 cpos = cam.transform.position;
                minX = cpos.x - width / 2f;
                maxX = cpos.x + width / 2f;
                minY = cpos.y - height / 2f;
                maxY = cpos.y + height / 2f;
            }
            else
            {
                Vector3 cpos = cam.transform.position;
                float range = 100f;
                minX = cpos.x - range;
                maxX = cpos.x + range;
                minY = cpos.y - range;
                maxY = cpos.y + range;
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                Vector3 p = nodes[i];
                bool outside = p.x < minX || p.x > maxX || p.y < minY || p.y > maxY;
                if (!outside)
                {
                    return false;
                }
            }

            return true;
        }

        public void Dispose()
        {
            _input.Swipe -= OnSwipe;
        }

        private void OnSwipe(Vector3 a, Vector3 b)
        {
            for (int r = 0; r < _models.Count; r++)
            {
                RopeModel model = _models[r];

                int segIndex;
                Vector3 cutPoint;

                if (!TryFindCutOnNodes(model, a, b, out segIndex, out cutPoint))
                {
                    continue;
                }

                _audio.PlaySound(SoundType.RopeCut);
                SplitIntoTwoRopesAtNodeCut(r, segIndex, cutPoint, _worldSpecs[r]);
                break;
            }
        }

        private static bool TryFindCutOnNodes(RopeModel rope, Vector3 a, Vector3 b, out int segIndex, out Vector3 p)
        {
            segIndex = -1;
            p = Vector3.zero;

            int n = rope.Nodes.Count;
            if (n < 2)
            {
                return false;
            }

            Vector2 a2 = new Vector2(a.x, a.y);
            Vector2 b2 = new Vector2(b.x, b.y);

            for (int i = 0; i < n - 1; i++)
            {
                Vector3 c = rope.Nodes[i];
                Vector3 d = rope.Nodes[i + 1];

                Vector2 c2 = new Vector2(c.x, c.y);
                Vector2 d2 = new Vector2(d.x, d.y);

                float den = (d2.y - c2.y) * (b2.x - a2.x) - (d2.x - c2.x) * (b2.y - a2.y);
                if (Mathf.Abs(den) < 1e-6f)
                {
                    continue;
                }

                float ua = ((d2.x - c2.x) * (a2.y - c2.y) - (d2.y - c2.y) * (a2.x - c2.x)) / den;
                float ub = ((b2.x - a2.x) * (a2.y - c2.y) - (b2.y - a2.y) * (a2.x - c2.x)) / den;

                if (ua < 0f || ua > 1f || ub < 0f || ub > 1f)
                {
                    continue;
                }

                Vector2 ip = a2 + ua * (b2 - a2);
                p = new Vector3(ip.x, ip.y, c.z);
                segIndex = i;
                return true;
            }

            return false;
        }

        private void SplitIntoTwoRopesAtNodeCut(int ropeIndex, int segIndex, Vector3 cutPoint, RopeSpec originalSpec)
        {
            RopeModel oldModel = _models[ropeIndex];
            IRopeView oldView = _ropeViews[ropeIndex];

            int beadCount = oldModel.BeadNodeIndices.Count;

            if (originalSpec.Mode == AnchorMode.OneAnchor)
            {
                SplitOneAnchorRope(ropeIndex, segIndex, cutPoint, originalSpec, oldModel, oldView, beadCount);
                return;
            }

            SplitTwoAnchorsRope(ropeIndex, segIndex, cutPoint, originalSpec, oldModel, oldView);
        }

        private void SplitOneAnchorRope(
            int ropeIndex,
            int segIndex,
            Vector3 cutPoint,
            RopeSpec spec,
            RopeModel oldModel,
            IRopeView oldView,
            int beadCount)
        {
            int beadStartToDetach = -1;

            for (int j = 0; j < beadCount; j++)
            {
                if (oldModel.BeadNodeIndices[j] > segIndex)
                {
                    beadStartToDetach = j;
                    break;
                }
            }

            if (beadStartToDetach >= 0)
            {
                RopeSpec freeSpec = CloneSpec(spec);
                freeSpec.Mode = AnchorMode.Free;

                RopeModel freeModel = BuildFreeSegmentModel(oldModel, freeSpec, segIndex, cutPoint, beadStartToDetach);

                Transform parent = ((MonoBehaviour)oldView).transform.parent;
                IRopeView freeView = _viewFactory.Create(parent, freeSpec.BeadCount, AnchorMode.OneAnchor);
                freeView.RemoveLeftAnchor();
                freeView.RemoveRightAnchor();

                freeView.SetBeadColor(oldView.GetBeadColor());
                freeView.ConfigureBeadNodeIndices(freeModel.BeadNodeIndices);
                freeView.SetNodePositions(freeModel.Nodes);
                freeView.EnableBeadColliders(false);

                _models.Insert(ropeIndex + 1, freeModel);
                _worldSpecs.Insert(ropeIndex + 1, freeSpec);
                _registry.InsertAt(ropeIndex + 1, freeView);

                oldView.RemoveBeadsFrom(beadStartToDetach);

                _ropeViews = _registry.GetAll();
            }

            TrimLeftOneAnchorRope(oldModel, spec, segIndex, cutPoint);

            spec.BeadCount = oldModel.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, oldModel);
            _worldSpecs[ropeIndex] = spec;

            oldView.ConfigureBeadNodeIndices(oldModel.BeadNodeIndices);
            oldView.SetNodePositions(oldModel.Nodes);
        }

        private static RopeModel BuildFreeSegmentModel(
            RopeModel source,
            RopeSpec spec,
            int segIndex,
            Vector3 cutPoint,
            int beadStartIndex)
        {
            RopeModel model = new RopeModel();

            int nodeCount = source.Nodes.Count;
            int firstTailNodeIndex = Mathf.Min(segIndex + 1, nodeCount - 1);

            Vector3 v0 = Vector3.zero;
            if (segIndex >= 0 && segIndex + 1 < source.Velocities.Count)
            {
                v0 = 0.5f * (source.Velocities[segIndex] + source.Velocities[segIndex + 1]);
            }

            model.Nodes.Add(cutPoint);
            model.Prev.Add(cutPoint);
            model.Masses.Add(spec.InternalNodeMass);
            model.Velocities.Add(v0);

            for (int i = firstTailNodeIndex; i < nodeCount; i++)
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

            for (int i = beadStartIndex; i < source.BeadNodeIndices.Count; i++)
            {
                int srcNodeIndex = source.BeadNodeIndices[i];

                if (srcNodeIndex < firstTailNodeIndex)
                {
                    continue;
                }

                int localIndex = 1 + (srcNodeIndex - firstTailNodeIndex);
                if (localIndex >= 0 && localIndex < model.Nodes.Count)
                {
                    model.BeadNodeIndices.Add(localIndex);
                }
            }

            spec.BeadCount = model.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(spec, model);
            ResetDetachedSegment(model);

            return model;
        }

        private static void TrimLeftOneAnchorRope(
            RopeModel model,
            RopeSpec spec,
            int segIndex,
            Vector3 cutPoint)
        {
            int nodeCount = model.Nodes.Count;

            int removeStart = Mathf.Min(nodeCount, segIndex + 1);
            int removeCount = Mathf.Max(0, nodeCount - removeStart);

            if (removeCount > 0)
            {
                model.Nodes.RemoveRange(removeStart, removeCount);
                model.Prev.RemoveRange(removeStart, removeCount);

                if (model.Masses.Count >= removeStart + removeCount)
                {
                    model.Masses.RemoveRange(removeStart, removeCount);
                }

                if (model.Velocities.Count >= removeStart + removeCount)
                {
                    model.Velocities.RemoveRange(removeStart, removeCount);
                }
            }

            model.Nodes.Add(cutPoint);
            model.Prev.Add(cutPoint);
            model.Masses.Add(spec.InternalNodeMass);
            model.Velocities.Add(Vector3.zero);

            model.BeadNodeIndices.Clear();

            for (int i = 0; i < model.Nodes.Count; i++)
            {
                bool hasMass = i < model.Masses.Count;
                bool isBeadMass = hasMass && Mathf.Approximately(model.Masses[i], spec.BeadMass);

                if (i != 0 && isBeadMass)
                {
                    model.BeadNodeIndices.Add(i);
                }
            }
        }

        private void SplitTwoAnchorsRope(
            int ropeIndex,
            int segIndex,
            Vector3 cutPoint,
            RopeSpec originalSpec,
            RopeModel oldModel,
            IRopeView oldView)
        {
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

            RopeModel leftModel = new RopeModel();
            leftModel.SetSingleAnchor(leftSpec.LeftAnchor);

            for (int i = 0; i <= segIndex; i++)
            {
                CopyNodeWithMass(oldModel, leftModel, i);
            }

            leftModel.Nodes.Add(cutPoint);
            leftModel.Prev.Add(cutPoint);
            leftModel.Masses.Add(leftSpec.InternalNodeMass);
            leftModel.Velocities.Add(Vector3.zero);

            RebuildBeadIndicesFromMass(leftModel, leftSpec.BeadMass);
            leftSpec.BeadCount = leftModel.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(leftSpec, leftModel);

            RopeModel rightModel = new RopeModel();
            rightModel.SetSingleAnchor(rightSpec.LeftAnchor);

            int lastIndex = oldModel.Nodes.Count - 1;

            CopyNodeWithMass(oldModel, rightModel, lastIndex);

            for (int i = lastIndex - 1; i >= segIndex + 1; i--)
            {
                CopyNodeWithMass(oldModel, rightModel, i);
            }

            rightModel.Nodes.Add(cutPoint);
            rightModel.Prev.Add(cutPoint);
            rightModel.Masses.Add(rightSpec.InternalNodeMass);
            rightModel.Velocities.Add(Vector3.zero);

            RebuildBeadIndicesFromMass(rightModel, rightSpec.BeadMass);
            rightSpec.BeadCount = rightModel.BeadNodeIndices.Count;
            RopeFactory.RecalculateRestLengthsFromBeads(rightSpec, rightModel);

            Color beadColor = oldView.GetBeadColor();

            IRopeView leftView = _viewFactory.Create(parent, leftSpec.BeadCount, AnchorMode.OneAnchor);
            IRopeView rightView = _viewFactory.Create(parent, rightSpec.BeadCount, AnchorMode.OneAnchor);

            leftView.RemoveLeftAnchor();
            leftView.ReplaceLeftAnchor(leftAnchorView);

            rightView.RemoveLeftAnchor();
            rightView.ReplaceLeftAnchor(rightAnchorView);

            leftView.SetBeadColor(beadColor);
            rightView.SetBeadColor(beadColor);

            oldView.DestroySelf();

            _models[ropeIndex] = leftModel;
            _worldSpecs[ropeIndex] = leftSpec;

            _models.Insert(ropeIndex + 1, rightModel);
            _worldSpecs.Insert(ropeIndex + 1, rightSpec);

            List<IRopeView> views = new List<IRopeView>(_registry.GetAll());
            views.RemoveAt(ropeIndex);
            views.Insert(ropeIndex, leftView);
            views.Insert(ropeIndex + 1, rightView);

            _registry.Clear();
            for (int i = 0; i < views.Count; i++)
            {
                _registry.Add(views[i]);
            }

            _ropeViews = _registry.GetAll();

            leftView.ConfigureBeadNodeIndices(leftModel.BeadNodeIndices);
            rightView.ConfigureBeadNodeIndices(rightModel.BeadNodeIndices);

            leftView.SetNodePositions(leftModel.Nodes);
            rightView.SetNodePositions(rightModel.Nodes);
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

        private static void CopyNodeWithMass(RopeModel source, RopeModel target, int index)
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

        private static void RebuildBeadIndicesFromMass(RopeModel model, float beadMass)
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

        private static void ResetDetachedSegment(RopeModel model)
        {
            int nodeCount = model.Nodes.Count;

            for (int i = 0; i < nodeCount; i++)
            {
                model.Prev[i] = model.Nodes[i];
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

        private void ConvertFreeRopeToUnityChain(int index)
        {
            RopeModel model = _models[index];
            IRopeView view = _ropeViews[index];

            view.EnableBeadColliders(false);

            IReadOnlyList<IBeadView> beadViews = view.GetBeads();
            if (beadViews == null || beadViews.Count == 0)
            {
                return;
            }

            for (int i = 0; i < beadViews.Count; i++)
            {
                IBeadView bead = beadViews[i];
                if (bead == null)
                {
                    continue;
                }

                MonoBehaviour mb = bead as MonoBehaviour;
                if (mb == null || mb.gameObject == null)
                {
                    continue;
                }

                bead.DetachAsRigidbody();

                Rigidbody2D rb = mb.GetComponent<Rigidbody2D>();
                if (rb == null)
                {
                    continue;
                }

                int nodeIdx = i < model.BeadNodeIndices.Count ? model.BeadNodeIndices[i] : -1;
                if (nodeIdx >= 0 && nodeIdx < model.Velocities.Count)
                {
                    Vector3 v3 = model.Velocities[nodeIdx];
                    rb.linearVelocity = new Vector2(v3.x, v3.y);
                }
            }

            view.DestroySelf();
            _models.RemoveAt(index);
            _worldSpecs.RemoveAt(index);
            _registry.RemoveAt(index);

            _ropeViews = _registry.GetAll();
        }

        public void DisableRopeSimulationAtBead(IRopeView view, int beadLocalIndex)
        {
            if (view == null)
            {
                return;
            }

            int idx = Array.IndexOf(_ropeViews, view);
            if (idx < 0)
            {
                return;
            }

            _models.RemoveAt(idx);
            _worldSpecs.RemoveAt(idx);
            _registry.RemoveAt(idx);
            _ropeViews = _registry.GetAll();

            view.DestroySelf();
        }

        public void ConvertRopeToChain(IRopeView view)
        {
            if (view == null)
            {
                return;
            }

            int idx = Array.IndexOf(_ropeViews, view);
            if (idx < 0)
            {
                return;
            }

            ConvertFreeRopeToUnityChain(idx);
        }

        private void TryCompleteLoseIfNoBeadsAndGoalsNotMet()
        {
            if (_completion == null || _fail == null || _goals == null)
            {
                return;
            }

            if (_completion.IsCompleted)
            {
                return;
            }

            if (_fail.ActiveBeads > 0)
            {
                return;
            }

            if (AreGoalsCompleted())
            {
                return;
            }

            _completion.CompleteLose();
        }

        private bool AreGoalsCompleted()
        {
            if (_goals.Targets == null)
            {
                return false;
            }

            foreach (KeyValuePair<BeadColorType, int> kv in _goals.Targets)
            {
                BeadColorType type = kv.Key;
                int target = kv.Value;
                int got = _goals.GetCollected(type);
                if (got < target)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
