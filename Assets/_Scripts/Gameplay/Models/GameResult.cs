using System;

namespace _Scripts.Gameplay.Models
{
    [Serializable]
    public readonly struct GameResult
    {
        public readonly bool IsWin;
        public readonly int Score;
        public readonly int CollectedBeads;

        public GameResult(bool isWin, int score, int collectedBeads)
        {
            IsWin = isWin;
            Score = score;
            CollectedBeads = collectedBeads;
        }
    }
}