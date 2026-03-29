using System;
using _Scripts._Infrastructure;
using _Scripts._Infrastructure.Services;
using _Scripts.Game.Services;
using _Scripts._Infrastructure.UI.Base;

namespace _Scripts.Gameplay.Services
{
    public sealed class LevelCompletionService
    {
        private readonly ScoreCounter _scoreCounter;
        private readonly LevelProgressService _progress;
        private readonly PlayerProfile _playerProfile;
        private readonly UIPanelService _uiPanelService;
        private readonly AudioService _audioService;

        private bool _isCompleted;

        public event Action<bool> OnLevelCompleted;

        public bool IsCompleted => _isCompleted;

        public LevelCompletionService(
            ScoreCounter scoreCounter,
            LevelProgressService progress,
            PlayerProfile playerProfile,
            UIPanelService uiPanelService,
            AudioService audioService)
        {
            _scoreCounter = scoreCounter;
            _progress = progress;
            _playerProfile = playerProfile;
            _uiPanelService = uiPanelService;
            _audioService = audioService;
        }

        public void BeginLevel()
        {
            _isCompleted = false;
            _scoreCounter.Reset();
        }

        public void CompleteWin()
        {
            if (_isCompleted)
                return;

            _isCompleted = true;

            _audioService.StopMusic();
            _audioService.PlaySound(_Scripts._Infrastructure.Configs.SoundType.GameOver);

            _playerProfile.AddCurrency(_scoreCounter.Score);
            _playerProfile.SetMaxScore(_scoreCounter.Score);
            // Раньше здесь был _progress.MoveToNextLevel();
            // Не переключаем уровень автоматически — ждём нажатия кнопки "Next" в GameOverPanel.

            _uiPanelService.Open(PanelType.GameOver);

            OnLevelCompleted?.Invoke(true);
        }

        public void CompleteLose()
        {
            if (_isCompleted)
                return;

            _isCompleted = true;

            _audioService.StopMusic();
            _audioService.PlaySound(_Scripts._Infrastructure.Configs.SoundType.GameOver);

            _uiPanelService.Open(PanelType.GameOver);

            OnLevelCompleted?.Invoke(false);
        }
    }
}
