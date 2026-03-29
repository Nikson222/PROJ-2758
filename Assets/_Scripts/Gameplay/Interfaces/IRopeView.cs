using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Interfaces
{
    public interface IRopeView
    {
        void ConfigureBeads(IBeadView[] beads);
        void ConfigureAnchorBeads(IBeadView left, IBeadView right);
        void ConfigureBeadNodeIndices(IReadOnlyList<int> beadNodeIndices);

        void SetNodePositions(IReadOnlyList<Vector3> nodes);

        void RemoveLeftAnchor();
        void RemoveRightAnchor();
        IBeadView GetLeftAnchor();
        IBeadView GetRightAnchor();
        void ReplaceLeftAnchor(IBeadView bead);

        void DestroySelf();

        void SetBeadColor(Color color);
        Color GetBeadColor();

        void RemoveBeadsFrom(int beadStartIndex);
        void DetachBeadsFrom(int beadStartIndex);
        void DetachBeadsFrom(int beadStartIndex, IReadOnlyList<Vector2> initialVelocities);
        void EnableBeadColliders(bool asTrigger);

        IReadOnlyList<IBeadView> GetBeads(); 
    }
}