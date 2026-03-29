using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Models;
using UnityEngine;

namespace _Scripts.Gameplay.Services
{
    public sealed class RopeCollisionService
    {
        private readonly PhysicsConfig _physics;
        private static Collider2D[] _overlapBuf = new Collider2D[16];

        public RopeCollisionService(PhysicsConfig physics)
        {
            _physics = physics;
        }

        public bool Resolve(RopeModel model, RopeSpec spec, float dt)
        {
            if (model == null || model.Nodes == null || model.Nodes.Count == 0)
                return false;

            float baseR = Mathf.Max(0.001f, _physics.BeadRadius);
            float dynR = Mathf.Max(0.001f, 0.45f * Mathf.Max(spec.BeadSpacing, spec.SegmentRestLength));
            float r = Mathf.Max(baseR, dynR);
            int maskValue = _physics.RopeCollisionMask.value;
            LayerMask usedMask = maskValue != 0 ? _physics.RopeCollisionMask : (LayerMask)~0;
            float restitution = Mathf.Clamp01(_physics.CollisionRestitution);

            bool collided = false;

            const int iterations = 2;
            for (int it = 0; it < iterations; it++)
            {
                for (int i = 0; i < model.BeadNodeIndices.Count; i++)
                {
                    int nodeIdx = model.BeadNodeIndices[i];
                    if (nodeIdx < 0 || nodeIdx >= model.Nodes.Count)
                        continue;

                    Vector3 p = model.Nodes[nodeIdx];
                    Vector2 p2 = new Vector2(p.x, p.y);

                    int count;
                    while (true)
                    {
                        count = Physics2D.OverlapCircleNonAlloc(p2, r, _overlapBuf, usedMask);
                        if (count < _overlapBuf.Length)
                            break;
                        _overlapBuf = new Collider2D[_overlapBuf.Length * 2];
                    }

                    if (count == 0)
                        continue;

                    Vector2 totalCorr = Vector2.zero;
                    Vector2 lastNormal = Vector2.zero;

                    for (int c = 0; c < count; c++)
                    {
                        Collider2D col = _overlapBuf[c];
                        if (col == null || !col.enabled || col.isTrigger)
                            continue;

                        Vector2 closest = col.ClosestPoint(p2);
                        float dist = Vector2.Distance(p2, closest);

                        if (Mathf.Approximately(dist, 0f))
                        {
                            Vector2 n = (p2 - (Vector2)col.bounds.center);
                            if (n.sqrMagnitude < 1e-8f)
                                n = Vector2.up;
                            n.Normalize();
                            Vector2 corr = n * (r + 0.001f);
                            totalCorr += corr;
                            lastNormal = n;
                        }
                        else if (dist < r)
                        {
                            Vector2 n = (p2 - closest).normalized;
                            float pen = (r - dist) + 0.001f;
                            Vector2 corr = n * pen;
                            totalCorr += corr;
                            lastNormal = n;
                        }
                    }

                    if (totalCorr.sqrMagnitude > 0f)
                    {
                        collided = true;

                        Vector2 newPos2 = p2 + totalCorr;
                        model.Nodes[nodeIdx] = new Vector3(newPos2.x, newPos2.y, p.z);

                        if (nodeIdx < model.Velocities.Count)
                        {
                            Vector2 v = new Vector2(model.Velocities[nodeIdx].x, model.Velocities[nodeIdx].y);
                            if (lastNormal.sqrMagnitude > 0f)
                            {
                                Vector2 vRef = Vector2.Reflect(v, lastNormal) * restitution;
                                model.Velocities[nodeIdx] = new Vector3(vRef.x, vRef.y, model.Velocities[nodeIdx].z);
                            }
                            else
                            {
                                model.Velocities[nodeIdx] *= 0.5f;
                            }
                        }

                        if (nodeIdx < model.Prev.Count)
                        {
                            model.Prev[nodeIdx] = model.Nodes[nodeIdx];
                        }
                    }
                }
            }

            return collided;
        }
    }
}
