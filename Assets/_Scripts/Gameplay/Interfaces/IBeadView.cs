using System;
using UnityEngine;

namespace _Scripts.Gameplay.Interfaces
{
    public interface IBeadView
    {
        event Action TouchedFloor;
        void SetPosition(Vector3 pos);
        void DetachAsRigidbody();
        void EnableColliders(bool asTrigger);
    }
}