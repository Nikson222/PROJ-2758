using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "ColorCutting/Level Catalog")]
    public sealed class LevelCatalogConfig : ScriptableObject
    {
        public string LevelSceneName = "LevelScene";
        public LevelGridConfig[] Levels;
    }
}