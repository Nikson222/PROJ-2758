using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using UnityEngine;

namespace _Scripts.Gameplay.Interfaces
{
    public interface ICollectorView
    {
        void SetCollectorColor(Color c);
        void SetColorType(BeadColorType type);
        BeadColorType GetColorType();
        void SetTarget(int target);
        void InitializeStatic(Vector3 position);
        void InitializeMoving(IReadOnlyList<Vector3> path, float speed);
        void NotifyBeadCollected();
        int GetCollected();
        int GetTarget();
        bool IsComplete();
    }
}
