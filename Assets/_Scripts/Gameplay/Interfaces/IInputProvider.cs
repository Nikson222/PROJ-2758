using System;
using UnityEngine;

namespace _Scripts.Gameplay.Interfaces
{
    public interface IInputProvider
    {
        event Action<Vector3, Vector3> Swipe;

        event Action<Vector3> SwipeStarted;
        event Action<Vector3> SwipeUpdated;
        event Action SwipeEnded;

        void Enable(bool isOn);
    }
}