using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "RopeVisualConfig", menuName = "ColorCutting/Rope Visual")]
    public sealed class RopeVisualConfig : ScriptableObject
    {
        [Min(0.001f)] public float LineWidth = 0.03f;
        public string SortingLayer = "Default";
        public int SortingOrder = 0;
        public int BeadSortingBase = 10;
        public Material LineMaterial;
    }
}