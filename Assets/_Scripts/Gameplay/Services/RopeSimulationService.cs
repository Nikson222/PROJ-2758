using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Models;
using UnityEngine;

namespace _Scripts.Gameplay.Services
{
    public sealed class RopeSimulationService
    {
        private const float Epsilon = 1e-6f;

        private static Vector3[] sOldPosBuffer;
        private static int sOldPosSize;

        public void Step(RopeModel rope, RopeSpec spec, float dt)
        {
            int count = rope.Nodes.Count;
            if (count < 2)
            {
                return;
            }

            int substeps = Mathf.Max(1, spec.Substeps);
            float subDt = dt / substeps;
            float inv60 = 1f / 60f;
            float dampingFactor = Mathf.Clamp01(spec.VelocityDamping);
            float timeNorm = Mathf.Pow(dampingFactor, subDt / inv60);

            float stretchK = Mathf.Clamp01(spec.StretchStiffness);
            float bendWeight = Mathf.Clamp01(spec.BendStiffness) * 0.25f;
            float k = Mathf.Max(0f, spec.SpringK);
            float c = Mathf.Max(0f, spec.LinkDamping);
            float g = spec.Gravity;
            float maxRatio = Mathf.Max(1.0f, spec.MaxStretchRatio);

            EnsureOldPosCapacity(count);

            float restTarget = Mathf.Max(1e-4f, spec.SegmentRestLength);
            float restCurrent = rope.SegmentRestLengthCurrent > 0f
                ? rope.SegmentRestLengthCurrent
                : restTarget;

            float smoothSpeed = 8f;
            float lerpFactor = 1f - Mathf.Exp(-smoothSpeed * dt);
            restCurrent = Mathf.Lerp(restCurrent, restTarget, lerpFactor);
            rope.SegmentRestLengthCurrent = restCurrent;

            float rest = restCurrent;

            for (int step = 0; step < substeps; step++)
            {
                for (int i = 0; i < count; i++)
                {
                    sOldPosBuffer[i] = rope.Nodes[i];
                }

                PinAnchors(rope, spec);

                float extraAcc = 0f;
                if (rope.StartupPulseRemaining > 0f && spec.StartupPulseTime > 0f)
                {
                    float tNorm = Mathf.Clamp01(rope.StartupPulseRemaining / Mathf.Max(Epsilon, spec.StartupPulseTime));
                    extraAcc = spec.StartupPulse * tNorm;
                }

                for (int i = 0; i < count; i++)
                {
                    bool pinned = IsPinned(spec, i, count);
                    if (pinned)
                    {
                        rope.Velocities[i] = Vector3.zero;
                        continue;
                    }

                    float mass = i < rope.Masses.Count ? rope.Masses[i] : 1f;
                    float invM = 1f / Mathf.Max(Epsilon, mass);
                    Vector3 acc = new Vector3(0f, -(g + extraAcc), 0f);
                    rope.Velocities[i] += acc * subDt;
                }

                for (int i = 0; i < count - 1; i++)
                {
                    int a = i;
                    int b = i + 1;

                    Vector3 pa = rope.Nodes[a];
                    Vector3 pb = rope.Nodes[b];
                    Vector3 d = pb - pa;
                    float dist = d.magnitude;
                    if (dist < Epsilon)
                    {
                        continue;
                    }

                    Vector3 dir = d / dist;
                    float stretch = dist - rest;

                    Vector3 vA = rope.Velocities[a];
                    Vector3 vB = rope.Velocities[b];
                    float relAlong = Vector3.Dot(vB - vA, dir);
                    float forceMag = (k * stretch) + (c * relAlong);
                    Vector3 f = dir * forceMag;

                    bool aPinned = IsPinned(spec, a, count);
                    bool bPinned = IsPinned(spec, b, count);

                    if (!aPinned)
                    {
                        float invMA = 1f / Mathf.Max(Epsilon, a < rope.Masses.Count ? rope.Masses[a] : 1f);
                        rope.Velocities[a] += f * invMA * subDt;
                    }

                    if (!bPinned)
                    {
                        float invMB = 1f / Mathf.Max(Epsilon, b < rope.Masses.Count ? rope.Masses[b] : 1f);
                        rope.Velocities[b] -= f * invMB * subDt;
                    }
                }

                if (bendWeight > 0f && count > 2)
                {
                    float kb = k * bendWeight;
                    float cb = c * bendWeight;

                    for (int i = 0; i < count - 2; i++)
                    {
                        int a = i;
                        int cIdx = i + 2;

                        Vector3 pa = rope.Nodes[a];
                        Vector3 pc = rope.Nodes[cIdx];
                        Vector3 d = pc - pa;
                        float dist = d.magnitude;
                        if (dist < Epsilon)
                        {
                            continue;
                        }

                        Vector3 dir = d / dist;
                        float target = rest * 2f;
                        float stretch = dist - target;

                        Vector3 vA = rope.Velocities[a];
                        Vector3 vC = rope.Velocities[cIdx];
                        float relAlong = Vector3.Dot(vC - vA, dir);
                        float forceMag = (kb * stretch) + (cb * relAlong);
                        Vector3 f = dir * forceMag;

                        bool aPinned = IsPinned(spec, a, count);
                        bool cPinnedLocal = IsPinned(spec, cIdx, count);

                        if (!aPinned)
                        {
                            float invMA = 1f / Mathf.Max(Epsilon, a < rope.Masses.Count ? rope.Masses[a] : 1f);
                            rope.Velocities[a] += f * invMA * subDt;
                        }

                        if (!cPinnedLocal)
                        {
                            float invMC = 1f / Mathf.Max(Epsilon, cIdx < rope.Masses.Count ? rope.Masses[cIdx] : 1f);
                            rope.Velocities[cIdx] -= f * invMC * subDt;
                        }
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    if (!IsPinned(spec, i, count))
                    {
                        rope.Velocities[i] *= timeNorm;
                    }
                    else
                    {
                        rope.Velocities[i] = Vector3.zero;
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    if (!IsPinned(spec, i, count))
                    {
                        rope.Nodes[i] += rope.Velocities[i] * subDt;
                    }
                }

                PinAnchors(rope, spec);

                int iters = Mathf.Max(0, spec.ConstraintIterations);
                float maxLen = rest * maxRatio;

                for (int it = 0; it < iters; it++)
                {
                    bool forward = (it & 1) == 0;

                    if (forward)
                    {
                        for (int i = 0; i < count - 1; i++)
                        {
                            SolveStretch(rope, spec, i, i + 1, rest, maxLen, stretchK);
                        }
                    }
                    else
                    {
                        for (int i = count - 2; i >= 0; i--)
                        {
                            SolveStretch(rope, spec, i, i + 1, rest, maxLen, stretchK);
                        }
                    }

                    PinAnchors(rope, spec);
                }

                for (int i = 0; i < count; i++)
                {
                    if (!IsPinned(spec, i, count))
                    {
                        Vector3 disp = rope.Nodes[i] - sOldPosBuffer[i];
                        rope.Velocities[i] = disp / Mathf.Max(Epsilon, subDt);
                    }
                    else
                    {
                        rope.Velocities[i] = Vector3.zero;
                    }

                    rope.Prev[i] = rope.Nodes[i];
                }

                if (rope.StartupPulseRemaining > 0f)
                {
                    rope.StartupPulseRemaining = Mathf.Max(0f, rope.StartupPulseRemaining - subDt);
                }
            }
        }

        private static void EnsureOldPosCapacity(int count)
        {
            if (sOldPosBuffer == null || sOldPosSize < count)
            {
                sOldPosBuffer = new Vector3[count];
                sOldPosSize = count;
            }
        }

        private static void SolveStretch(RopeModel rope, RopeSpec spec, int aIdx, int bIdx, float rest, float maxLen, float kPos)
        {
            Vector3 a = rope.Nodes[aIdx];
            Vector3 b = rope.Nodes[bIdx];
            Vector3 d = b - a;
            float dist = d.magnitude;
            if (dist < Epsilon)
            {
                return;
            }

            float target = dist > maxLen ? maxLen : rest;
            float kApply = dist > maxLen ? 1f : kPos;
            float diff = (dist - target) / dist;
            Vector3 corr = d * (kApply * diff);

            bool aPinned = IsPinned(spec, aIdx, rope.Nodes.Count);
            bool bPinned = IsPinned(spec, bIdx, rope.Nodes.Count);
            if (aPinned && bPinned)
            {
                return;
            }

            float mA = aIdx < rope.Masses.Count ? rope.Masses[aIdx] : 1f;
            float mB = bIdx < rope.Masses.Count ? rope.Masses[bIdx] : 1f;

            float wA = aPinned ? 0f : 1f / Mathf.Max(Epsilon, mA);
            float wB = bPinned ? 0f : 1f / Mathf.Max(Epsilon, mB);
            float wSum = wA + wB;
            if (wSum <= Epsilon)
            {
                return;
            }

            bool hard = dist > maxLen;
            float half = hard ? 1f : 0.5f;

            Vector3 corrA = corr * (wA / wSum) * half;
            Vector3 corrB = corr * (wB / wSum) * half;

            if (!aPinned)
            {
                rope.Nodes[aIdx] += corrA;
            }

            if (!bPinned)
            {
                rope.Nodes[bIdx] -= corrB;
            }
        }

        private static bool IsPinned(RopeSpec spec, int index, int count)
        {
            switch (spec.Mode)
            {
                case AnchorMode.OneAnchor:
                    return index == 0;
                case AnchorMode.TwoAnchors:
                    return index == 0 || index == count - 1;
                case AnchorMode.Free:
                default:
                    return false;
            }
        }

        private static void PinAnchors(RopeModel rope, RopeSpec spec)
        {
            int count = rope.Nodes.Count;
            if (count == 0)
            {
                return;
            }

            switch (spec.Mode)
            {
                case AnchorMode.TwoAnchors:
                    rope.Nodes[0] = rope.LeftAnchor;
                    rope.Prev[0] = rope.LeftAnchor;
                    rope.Velocities[0] = Vector3.zero;

                    rope.Nodes[count - 1] = rope.RightAnchor;
                    rope.Prev[count - 1] = rope.RightAnchor;
                    rope.Velocities[count - 1] = Vector3.zero;
                    break;

                case AnchorMode.OneAnchor:
                    rope.Nodes[0] = rope.LeftAnchor;
                    rope.Prev[0] = rope.LeftAnchor;
                    rope.Velocities[0] = Vector3.zero;
                    break;

                case AnchorMode.Free:
                default:
                    break;
            }
        }

        public static bool SegmentIntersects(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector2 a2 = new Vector2(a.x, a.y);
            Vector2 b2 = new Vector2(b.x, b.y);
            Vector2 c2 = new Vector2(c.x, c.y);
            Vector2 d2 = new Vector2(d.x, d.y);

            float den = (d2.y - c2.y) * (b2.x - a2.x) - (d2.x - c2.x) * (b2.y - a2.y);
            if (Mathf.Abs(den) < 1e-6f)
            {
                return false;
            }

            float ua = ((d2.x - c2.x) * (a2.y - c2.y) - (d2.y - c2.y) * (a2.x - c2.x)) / den;
            float ub = ((b2.x - a2.x) * (a2.y - c2.y) - (b2.y - a2.y) * (a2.x - c2.x)) / den;

            return ua >= 0f && ua <= 1f && ub >= 0f && ub <= 1f;
        }
    }
}
