using System;
using _Scripts.Data;

namespace _Scripts._Infrastructure.Data
{
    [Serializable]
    public sealed class LevelProgressData : SaveData
    {
        public readonly int CurrentIndex;
        public readonly int LastUnlockedIndex;

        public LevelProgressData(int currentIndex, int lastUnlockedIndex)
        {
            CurrentIndex = currentIndex;
            LastUnlockedIndex = lastUnlockedIndex;
        }
    }
}