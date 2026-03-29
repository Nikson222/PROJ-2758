using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;

namespace _Scripts.Gameplay.Views
{
    public static class RopeDetachHelper
    {
        public struct DetachedSegment
        {
            public int Start;
            public int End;
            public LineRenderer Line;
            public List<Joint2D> Joints;
        }

        public static void DetachSegmentAsGroup(
            int beadStart,
            int beadEndInclusive,
            bool includeLeftAnchor,
            bool includeRightAnchor,
            IBeadView[] beads,
            IBeadView anchorLeft,
            IBeadView anchorRight,
            IReadOnlyList<int> beadNodeIndices,
            List<Vector3> nodeVelocities,
            bool[] detachedFlags,
            List<DetachedSegment> detachedSegments)
        {
            List<Vector2> beadVelocities = BuildBeadVelocitiesFromNodes(
                beadNodeIndices,
                nodeVelocities,
                beads != null ? beads.Length : 0);

            DetachSegmentAsGroupWithExplicitVelocities(
                beadStart,
                beadEndInclusive,
                includeLeftAnchor,
                includeRightAnchor,
                beads,
                anchorLeft,
                anchorRight,
                beadVelocities,
                detachedFlags,
                detachedSegments);
        }

        public static void DetachSegmentAsGroupWithExplicitVelocities(
            int beadStart,
            int beadEndInclusive,
            bool includeLeftAnchor,
            bool includeRightAnchor,
            IBeadView[] beads,
            IBeadView anchorLeft,
            IBeadView anchorRight,
            IReadOnlyList<Vector2> beadVelocities,
            bool[] detachedFlags,
            List<DetachedSegment> detachedSegments)
        {
            if (beads == null || beads.Length == 0)
            {
                return;
            }

            if (includeLeftAnchor && anchorLeft != null)
            {
                Vector2 vLeft = Vector2.zero;
                if (beadVelocities != null && beadVelocities.Count > 0)
                {
                    vLeft = beadVelocities[0];
                }

                ApplyAnchorDetach(anchorLeft, vLeft);
            }

            if (includeRightAnchor && anchorRight != null)
            {
                Vector2 vRight = Vector2.zero;
                if (beadVelocities != null && beadVelocities.Count > 0)
                {
                    vRight = beadVelocities[beadVelocities.Count - 1];
                }

                ApplyAnchorDetach(anchorRight, vRight);
            }

            int start = Mathf.Clamp(beadStart, 0, beads.Length - 1);
            int end = Mathf.Clamp(beadEndInclusive, 0, beads.Length - 1);

            if (start > end)
            {
                return;
            }

            List<Rigidbody2D> rigidbodies = new List<Rigidbody2D>();
            List<Collider2D[]> rigidbodyColliders = new List<Collider2D[]>();

            CollectAndDetachBeadsWithExplicitVelocities(
                beads,
                beadVelocities,
                detachedFlags,
                start,
                end,
                rigidbodies,
                rigidbodyColliders);

            RestoreCollisionsInsideSegment(rigidbodyColliders);
            RestoreCollisionsBetweenAll(rigidbodyColliders);

            List<Joint2D> joints = CreateHingeJoints(rigidbodies);

            DetachedSegment seg = new DetachedSegment
            {
                Start = start,
                End = end,
                Line = null,
                Joints = joints
            };

            detachedSegments.Add(seg);

            Physics2D.SyncTransforms();
        }

        private static List<Vector2> BuildBeadVelocitiesFromNodes(
            IReadOnlyList<int> beadNodeIndices,
            List<Vector3> nodeVelocities,
            int beadCount)
        {
            List<Vector2> result = new List<Vector2>(beadCount);

            for (int i = 0; i < beadCount; i++)
            {
                Vector2 v = GetBeadVelocity(beadNodeIndices, nodeVelocities, i);
                result.Add(v);
            }

            return result;
        }

        private static void ApplyAnchorDetach(IBeadView anchor, Vector2 velocity)
        {
            anchor.DetachAsRigidbody();

            MonoBehaviour mono = anchor as MonoBehaviour;
            if (mono == null)
            {
                return;
            }

            Rigidbody2D rb = mono.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                return;
            }

            rb.linearVelocity = velocity;
        }

        private static void CollectAndDetachBeadsWithExplicitVelocities(
            IBeadView[] beads,
            IReadOnlyList<Vector2> beadVelocities,
            bool[] detachedFlags,
            int start,
            int end,
            List<Rigidbody2D> rigidbodies,
            List<Collider2D[]> rigidbodyColliders)
        {
            for (int i = start; i <= end; i++)
            {
                Vector2 beadVelocity = Vector2.zero;

                if (beadVelocities != null && i >= 0 && i < beadVelocities.Count)
                {
                    beadVelocity = beadVelocities[i];
                }

                beads[i].DetachAsRigidbody();

                if (detachedFlags != null && i >= 0 && i < detachedFlags.Length)
                {
                    detachedFlags[i] = true;
                }

                MonoBehaviour mb = beads[i] as MonoBehaviour;
                if (mb == null)
                {
                    continue;
                }

                Rigidbody2D rb = mb.GetComponent<Rigidbody2D>();
                if (rb == null)
                {
                    continue;
                }

                rb.linearVelocity = beadVelocity;

                Collider2D[] cols = rb.GetComponentsInChildren<Collider2D>(true);

                for (int c = 0; c < cols.Length; c++)
                {
                    Collider2D col = cols[c];
                    if (col == null)
                    {
                        continue;
                    }

                    col.enabled = true;
                    col.isTrigger = false;
                }

                rigidbodies.Add(rb);
                rigidbodyColliders.Add(cols);
            }
        }

        private static Vector2 GetBeadVelocity(
            IReadOnlyList<int> beadNodeIndices,
            List<Vector3> nodeVelocities,
            int beadIndex)
        {
            if (beadNodeIndices == null || nodeVelocities == null)
            {
                return Vector2.zero;
            }

            if (beadIndex < 0 || beadIndex >= beadNodeIndices.Count)
            {
                return Vector2.zero;
            }

            int nodeIndex = beadNodeIndices[beadIndex];
            if (nodeIndex < 0 || nodeIndex >= nodeVelocities.Count)
            {
                return Vector2.zero;
            }

            Vector3 v3 = nodeVelocities[nodeIndex];
            return new Vector2(v3.x, v3.y);
        }

        private static void RestoreCollisionsInsideSegment(List<Collider2D[]> colliders)
        {
            for (int i = 0; i < colliders.Count - 1; i++)
            {
                Collider2D[] aCols = colliders[i];
                Collider2D[] bCols = colliders[i + 1];

                if (aCols == null || bCols == null)
                {
                    continue;
                }

                for (int a = 0; a < aCols.Length; a++)
                {
                    Collider2D ca = aCols[a];
                    if (ca == null)
                    {
                        continue;
                    }

                    for (int b = 0; b < bCols.Length; b++)
                    {
                        Collider2D cb = bCols[b];
                        if (cb == null)
                        {
                            continue;
                        }

                        Physics2D.IgnoreCollision(ca, cb, false);
                    }
                }
            }
        }

        private static void RestoreCollisionsBetweenAll(List<Collider2D[]> colliders)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                Collider2D[] aCols = colliders[i];
                if (aCols == null)
                {
                    continue;
                }

                for (int j = i + 1; j < colliders.Count; j++)
                {
                    Collider2D[] bCols = colliders[j];
                    if (bCols == null)
                    {
                        continue;
                    }

                    for (int a = 0; a < aCols.Length; a++)
                    {
                        Collider2D ca = aCols[a];
                        if (ca == null)
                        {
                            continue;
                        }

                        for (int b = 0; b < bCols.Length; b++)
                        {
                            Collider2D cb = bCols[b];
                            if (cb == null)
                            {
                                continue;
                            }

                            Physics2D.IgnoreCollision(ca, cb, false);
                        }
                    }
                }
            }
        }

        private static List<Joint2D> CreateHingeJoints(List<Rigidbody2D> rigidbodies)
        {
            List<Joint2D> joints = new List<Joint2D>();

            for (int i = 0; i < rigidbodies.Count - 1; i++)
            {
                Rigidbody2D a = rigidbodies[i];
                Rigidbody2D b = rigidbodies[i + 1];

                if (a == null || b == null)
                {
                    continue;
                }

                HingeJoint2D j = a.gameObject.AddComponent<HingeJoint2D>();
                j.autoConfigureConnectedAnchor = true;
                j.connectedBody = b;
                j.useLimits = false;
                j.enableCollision = true;

                joints.Add(j);
            }

            return joints;
        }

        public static void CreateDetachedSegmentLine(
            int beadStart,
            int beadEndInclusive,
            IBeadView[] beads,
            RopeVisualConfig visual,
            LineRenderer baseLine,
            Transform parent,
            List<DetachedSegment> detachedSegments)
        {
            if (beads == null || beads.Length == 0)
            {
                return;
            }

            int maxIndex = beads.Length - 1;
            int start = Mathf.Clamp(beadStart, 0, maxIndex);
            int end = Mathf.Clamp(beadEndInclusive, 0, maxIndex);

            if (start > end)
            {
                return;
            }

            GameObject go = new GameObject("DetachedSegmentLine");
            go.transform.SetParent(parent, false);

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.widthMultiplier = ResolveLineWidth(visual, baseLine);

            ConfigureLineRendererVisual(lr, visual, baseLine);

            for (int i = 0; i < detachedSegments.Count; i++)
            {
                DetachedSegment seg = detachedSegments[i];
                if (seg.Start == start && seg.End == end)
                {
                    seg.Line = lr;
                    detachedSegments[i] = seg;
                    return;
                }
            }

            DetachedSegment newSeg = new DetachedSegment
            {
                Start = start,
                End = end,
                Line = lr,
                Joints = new List<Joint2D>()
            };

            detachedSegments.Add(newSeg);
        }

        private static float ResolveLineWidth(RopeVisualConfig visual, LineRenderer baseLine)
        {
            if (visual != null)
            {
                return visual.LineWidth;
            }

            if (baseLine != null)
            {
                return baseLine.widthMultiplier;
            }

            return 0.03f;
        }

        private static void ConfigureLineRendererVisual(LineRenderer lr, RopeVisualConfig visual, LineRenderer baseLine)
        {
            if (visual != null)
            {
                if (!string.IsNullOrEmpty(visual.SortingLayer))
                {
                    lr.sortingLayerName = visual.SortingLayer;
                }

                lr.sortingOrder = visual.SortingOrder + 1;

                if (visual.LineMaterial != null)
                {
                    lr.material = visual.LineMaterial;
                }

                return;
            }

            if (baseLine == null)
            {
                return;
            }

            lr.sortingLayerID = baseLine.sortingLayerID;
            lr.sortingOrder = baseLine.sortingOrder + 1;
            lr.material = baseLine.material;
        }

        public static void UpdateDetachedSegmentLines(
            IBeadView[] beads,
            List<DetachedSegment> detachedSegments)
        {
            if (beads == null || detachedSegments == null || detachedSegments.Count == 0)
            {
                return;
            }

            for (int s = 0; s < detachedSegments.Count; s++)
            {
                DetachedSegment seg = detachedSegments[s];

                if (seg.Line == null)
                {
                    continue;
                }

                int count = Mathf.Max(0, seg.End - seg.Start + 1);
                if (count == 0)
                {
                    seg.Line.positionCount = 0;
                    detachedSegments[s] = seg;
                    continue;
                }

                seg.Line.positionCount = count;

                int j = 0;
                for (int i = seg.Start; i <= seg.End; i++)
                {
                    MonoBehaviour mb = beads[i] as MonoBehaviour;
                    Vector3 pos = mb != null ? mb.transform.position : Vector3.zero;
                    seg.Line.SetPosition(j, pos);
                    j++;
                }

                detachedSegments[s] = seg;
            }
        }

        public static void CullDetachedSegmentsOutsideCamera(
            IBeadView[] beads,
            List<DetachedSegment> detachedSegments,
            Camera cam,
            float margin = 0f)
        {
            if (beads == null || detachedSegments == null || cam == null || detachedSegments.Count == 0)
            {
                return;
            }

            float minX, maxX, minY, maxY;
            if (cam.orthographic)
            {
                float height = cam.orthographicSize * 2f;
                float width = height * cam.aspect;
                Vector3 cpos = cam.transform.position;
                minX = cpos.x - width / 2f - margin;
                maxX = cpos.x + width / 2f + margin;
                minY = cpos.y - height / 2f - margin;
                maxY = cpos.y + height / 2f + margin;
            }
            else
            {
                Vector3 cpos = cam.transform.position;
                minX = cpos.x - 10000f;
                maxX = cpos.x + 10000f;
                minY = cpos.y - 10000f;
                maxY = cpos.y + 10000f;
            }

            for (int s = detachedSegments.Count - 1; s >= 0; s--)
            {
                DetachedSegment seg = detachedSegments[s];

                bool allOutside = true;
                for (int i = seg.Start; i <= seg.End; i++)
                {
                    if (i < 0 || i >= beads.Length)
                    {
                        continue;
                    }

                    MonoBehaviour mb = beads[i] as MonoBehaviour;
                    if (mb == null)
                    {
                        continue;
                    }

                    Vector3 p = mb.transform.position;
                    bool outside = p.x < minX || p.x > maxX || p.y < minY || p.y > maxY;
                    if (!outside)
                    {
                        allOutside = false;
                        break;
                    }
                }

                if (!allOutside)
                {
                    continue;
                }

                if (seg.Joints != null)
                {
                    for (int j = 0; j < seg.Joints.Count; j++)
                    {
                        Joint2D joint = seg.Joints[j];
                        if (joint != null)
                        {
                            Object.Destroy(joint);
                        }
                    }
                }

                if (seg.Line != null)
                {
                    Object.Destroy(seg.Line.gameObject);
                }

                for (int i = seg.Start; i <= seg.End; i++)
                {
                    if (i < 0 || i >= beads.Length)
                    {
                        continue;
                    }

                    MonoBehaviour mb = beads[i] as MonoBehaviour;
                    if (mb != null)
                    {
                        Object.Destroy(mb.gameObject);
                    }

                    beads[i] = null;
                }

                detachedSegments.RemoveAt(s);
            }

            Physics2D.SyncTransforms();
        }
    }
}
