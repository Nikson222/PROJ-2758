using System;
using System.Collections.Generic;

namespace _Scripts.Gameplay.Configs
{
    [Serializable]
    public sealed class CollectorGridSpec
    {
        public CollectorType Type = CollectorType.StaticBin;
        public BeadColorType ColorType = BeadColorType.None;
        public int TargetCount = 10;
        public float MoveSpeedCellsPerSec = 1.5f;
        public List<GridCoord> Path = new List<GridCoord>();
        public float Scale = 1f;
    }
}
