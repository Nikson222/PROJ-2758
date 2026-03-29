using _Scripts.Gameplay.Configs;

namespace _Scripts.Gameplay.Services
{
    public sealed class LevelFailService
    {
        private readonly LevelGoalsService _goals;
        private readonly LevelCompletionService _completion;

        private int _initialBeads;
        private int _activeBeads;

        public LevelFailService(LevelGoalsService goals, LevelCompletionService completion)
        {
            _goals = goals;
            _completion = completion;
        }

        public int InitialBeads => _initialBeads;
        public int ActiveBeads => _activeBeads;
        public int RemainingBeads => _activeBeads;

        public void RegisterBead()
        {
            _activeBeads++;
            _initialBeads++;
        }

        public void UnregisterBead()
        {
            if (_activeBeads <= 0)
                return;

            _activeBeads--;

            if (_activeBeads <= 0 && !_completion.IsCompleted && !AreGoalsCompleted())
            {
                _completion.CompleteLose();
            }
        }

        private bool AreGoalsCompleted()
        {
            if (_goals == null || _goals.Targets == null)
                return false;

            foreach (var kv in _goals.Targets)
            {
                BeadColorType type = kv.Key;
                int collected = _goals.GetCollected(type);
                int target = _goals.GetTarget(type);

                if (collected < target)
                    return false;
            }

            return true;
        }
    }
}