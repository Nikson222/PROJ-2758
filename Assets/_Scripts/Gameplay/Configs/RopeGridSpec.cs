using System;

namespace _Scripts.Gameplay.Configs
{
    [Serializable]
    public class RopeGridSpec
    {
        public AnchorMode Mode = AnchorMode.TwoAnchors;
        public GridCoord Left;
        public GridCoord Right;
        public int BeadCount = 8;
        public float SegmentRestLengthCells = 1f;
        public float BeadSpacingCells = 1f;
        public BeadColorType BeadColorType = BeadColorType.None;
    }
}