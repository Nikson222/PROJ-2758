using System;
using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "BeadColorsConfig", menuName = "ColorCutting/Bead Colors")]
    public sealed class BeadColorsConfig : ScriptableObject
    {
        [Serializable]
        public struct BeadColorEntry
        {
            public BeadColorType Type;
            public Color Color;
        }

        [SerializeField] private BeadColorEntry[] _colors;

        public Color GetColor(BeadColorType type)
        {
            for (int i = 0; i < _colors.Length; i++)
            {
                if (_colors[i].Type == type)
                {
                    return _colors[i].Color;
                }
            }

            return Color.white;
        }
    }
}