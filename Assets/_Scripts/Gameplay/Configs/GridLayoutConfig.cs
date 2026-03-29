using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "GridLayoutConfig", menuName = "ColorCutting/Grid Layout")]
    public sealed class GridLayoutConfig : ScriptableObject
    {
        public GridScaleMode ScaleMode = GridScaleMode.FixedCells;
        public int Columns = 6;
        public int Rows = 12;
        public float CellWidthWorld = 0.4f;
        public float CellHeightWorld = 0.4f;
        public int MinColumns = 3;
        public int MinRows = 6;
        [Range(0, 0.45f)] public float PaddingLeft = 0.05f;
        [Range(0, 0.45f)] public float PaddingRight = 0.05f;
        [Range(0, 0.45f)] public float PaddingTop = 0.08f;
        [Range(0, 0.45f)] public float PaddingBottom = 0.12f;
        public float TargetZ = 0f;
        public float OrthographicSize = 5f;
        public bool CenteredCoordinates = true;
    }
}