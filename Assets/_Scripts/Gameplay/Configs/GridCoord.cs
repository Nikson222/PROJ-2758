using System;

namespace _Scripts.Gameplay.Configs
{
    [Serializable]
    public struct GridCoord
    {
        public int X;
        public int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}