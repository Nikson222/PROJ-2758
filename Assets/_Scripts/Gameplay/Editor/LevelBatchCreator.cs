#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using _Scripts.Gameplay.Configs;
using System.Collections.Generic;

namespace _Scripts.Gameplay.Editor
{
    public static class LevelBatchCreator
    {
        [MenuItem("ColorCutting/Create 10 Levels (Easy→Hard)")]
        public static void Create10()
        {
            string basePath = "Assets/Configs/Levels";
            if (!AssetDatabase.IsValidFolder("Assets/Configs"))
                AssetDatabase.CreateFolder("Assets", "Configs");
            if (!AssetDatabase.IsValidFolder(basePath))
                AssetDatabase.CreateFolder("Assets/Configs", "Levels");

            // Try find shared assets
            var grid = FindFirstAsset<GridLayoutConfig>();
            var physics = FindFirstAsset<RopePhysicsConfig>();
            var colors = FindFirstAsset<BeadColorsConfig>();

            for (int i = 1; i <= 10; i++)
            {
                var level = ScriptableObject.CreateInstance<LevelGridConfig>();
                level.GridLayout = grid;
                level.SharedPhysics = physics;
                level.BeadColors = colors;
                level.Ropes = new List<RopeGridSpec>();
                level.Collectors = new List<CollectorGridSpec>();
                level.Goals = new List<LevelGridConfig.LevelGoal>();

                // Difficulty ramp
                int ropes = Mathf.Clamp(1 + (i / 3), 1, 4); // 1..4 ropes
                int beadsBase = 6 + i; // 7..16 beads per rope
                float spacing = 1f; // cells

                // Colors cycling
                var colorTypes = (BeadColorType[])System.Enum.GetValues(typeof(BeadColorType));
                System.Array.Sort(colorTypes);

                for (int r = 0; r < ropes; r++)
                {
                    var spec = new RopeGridSpec();
                    spec.Mode = (i < 5) ? AnchorMode.TwoAnchors : AnchorMode.OneAnchor;
                    spec.BeadCount = beadsBase + r;
                    spec.BeadSpacingCells = spacing;
                    spec.SegmentRestLengthCells = 1f;
                    // spread anchors across grid
                    int colL = -2 + r; // for CenteredCoordinates
                    int colR = 2 + r;
                    int row = 4 + r;
                    spec.Left = new GridCoord(colL, row);
                    spec.Right = new GridCoord(colR, row);
                    // choose color cycling, skip None
                    BeadColorType chosen = BeadColorType.Red;
                    for (int c = 0; c < colorTypes.Length; c++)
                    {
                        if (colorTypes[c] == BeadColorType.None) continue;
                        if (((c + r + i) % 3) == 0) { chosen = colorTypes[c]; break; }
                    }
                    spec.BeadColorType = chosen;
                    level.Ropes.Add(spec);
                }

                // Collectors & goals
                int collectors = Mathf.Clamp(2 + (i / 2), 2, 6); // увеличил базу и верх
                int targetPerCollector = 3 + i; // немного скорректировал рост
                for (int c = 0; c < collectors; c++)
                {
                    var col = new CollectorGridSpec();
                    bool useMoving = i >= 3 && (c % 2 == 0 || i >= 7); // чаще используем движущиеся на более поздних уровнях
                    col.Type = useMoving ? CollectorType.MovingCart : CollectorType.StaticBin;
                    col.ColorType = PickGoalColor(level, c);
                    col.TargetCount = targetPerCollector + (c / 2); // небольшой разброс целей
                    col.MoveSpeedCellsPerSec = 0.8f + 0.2f * i + 0.1f * c; // скорость растёт и немного варьируется по индексу
                    col.Scale = 1f + 0.05f * i + 0.02f * c; // масштаб плавно увеличивается с уровнем и индексом
                    col.Path = new List<GridCoord>();
                    if (col.Type == CollectorType.MovingCart)
                    {
                        int y = -4 - (c % 2); // немного разные высоты
                        col.Path.Add(new GridCoord(-2 + c, y));
                        col.Path.Add(new GridCoord(2 + c, y));
                        if (i >= 8)
                        {
                            // добавляем третий точку на сложных уровнях
                            col.Path.Add(new GridCoord(0, y + 1));
                        }
                    }
                    level.Collectors.Add(col);

                    level.Goals.Add(new LevelGridConfig.LevelGoal
                    {
                        Type = col.ColorType,
                        Count = col.TargetCount
                    });
                }

                string assetPath = Path.Combine(basePath, $"Level_{i:00}.asset");
                AssetDatabase.CreateAsset(level, assetPath);
                EditorUtility.SetDirty(level);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Created 10 LevelGridConfig assets under Assets/Configs/Levels");
        }

        private static T FindFirstAsset<T>() where T : ScriptableObject
        {
            string filter = "t:" + typeof(T).Name;
            var guids = AssetDatabase.FindAssets(filter);
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<T>(path);
            }
            return null;
        }

        private static BeadColorType PickGoalColor(LevelGridConfig level, int index)
        {
            // pick from ropes colors if available, otherwise cycle basic colors
            if (level.Ropes != null && level.Ropes.Count > 0)
            {
                var spec = level.Ropes[index % level.Ropes.Count];
                if (spec.BeadColorType != BeadColorType.None)
                    return spec.BeadColorType;
            }
            // fallback
            BeadColorType[] basics = { BeadColorType.Red, BeadColorType.Green, BeadColorType.Blue, BeadColorType.Yellow };
            return basics[index % basics.Length];
        }
    }
}
#endif
