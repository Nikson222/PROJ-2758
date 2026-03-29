using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "ColorCuttingPrefabs", menuName = "ColorCutting/Prefabs")]
    public sealed class ColorCuttingPrefabs : ScriptableObject
    {
        public GameObject RopeViewPrefab;
        public GameObject BeadViewPrefab;
        public GameObject AnchorBeadPrefab;
        public GameObject StaticCollectorPrefab;
        public GameObject MovingCollectorPrefab;
    }
}