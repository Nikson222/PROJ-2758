using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "LevelGridConfig", menuName = "ColorCutting/Level (Grid)")]
    public sealed class LevelGridConfig : ScriptableObject
    {
        public GridLayoutConfig GridLayout;
        public RopePhysicsConfig SharedPhysics;
        public BeadColorsConfig BeadColors;
        public List<RopeGridSpec> Ropes;
        public List<CollectorGridSpec> Collectors;

        [System.Serializable]
        public struct LevelGoal
        {
            public BeadColorType Type;
            public int Count;
        }

        [Header("Level Goals (optional)")]
        public List<LevelGoal> Goals;
    }
}