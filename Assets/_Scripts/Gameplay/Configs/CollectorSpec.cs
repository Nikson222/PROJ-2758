using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    public sealed class CollectorSpec
    {
        public CollectorType Type = CollectorType.StaticBin;
        public BeadColorType ColorType = BeadColorType.None;
        public int TargetCount = 0;
        public float MoveSpeed = 0f;
        public List<Vector3> PathWorld = new List<Vector3>();
        public float Scale = 1f;
    }
}
