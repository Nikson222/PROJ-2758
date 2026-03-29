using UnityEngine;
using UnityEngine.UI;
using Zenject;
using _Scripts._Infrastructure.SceneManagement;
using _Scripts._Infrastructure.Services;
using _Scripts._Infrastructure.Configs;
using _Scripts._Infrastructure.UI.Base;
using _Scripts.Gameplay.Services;

namespace _Scripts._Infrastructure.UI
{
    public sealed class GameOverPanel : AnimatedPanel
    {
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Text _resultText;
        [SerializeField] private Text _scoreText;

        private AudioService _audioService;
        private SceneLoader _sceneLoader;
        private LevelCompletionService _completionService;
        private LevelProgressService _progressService;
        private LevelFailService _failService;
        private DiContainer _container;

        [Inject]
        public void Construct(
            AudioService audioService,
            SceneLoader sceneLoader,
            LevelCompletionService completionService,
            LevelProgressService progressService,
            DiContainer container)
        {
            _audioService = audioService;
            _sceneLoader = sceneLoader;
            _completionService = completionService;
            _progressService = progressService;
            _container = container;

            if (_container.HasBinding<LevelFailService>())
                _failService = _container.Resolve<LevelFailService>();

            _completionService.OnLevelCompleted += OnLevelComplete;
        }

        private void OnEnable()
        {
            _restartButton.onClick.AddListener(OnClickRestart);
            _nextButton.onClick.AddListener(OnClickNext);
            _menuButton.onClick.AddListener(OnClickMenu);
        }

        private void OnDisable()
        {
            _restartButton.onClick.RemoveListener(OnClickRestart);
            _nextButton.onClick.RemoveListener(OnClickNext);
            _menuButton.onClick.RemoveListener(OnClickMenu);
        }

        private void OnDestroy()
        {
            if (_completionService != null)
                _completionService.OnLevelCompleted -= OnLevelComplete;
        }

        private void OnLevelComplete(bool isWin)
        {
            if (this == null)
                return;

            int levelsCount = _progressService.LevelsCount;
            int currentIndex = _progressService.CurrentIndex;

            string beadsLine;
            if (_failService != null)
            {
                int initial = _failService.InitialBeads;
                int remaining = _failService.RemainingBeads;
                int collected = Mathf.Max(0, initial - remaining);
                beadsLine = initial > 0 ? ($"{collected}/{initial} • {remaining} left") : "-";
            }
            else
            {
                beadsLine = "-";
            }

            string levelLine = levelsCount > 0 ? $"Level {currentIndex + 1}/{levelsCount}" : string.Empty;

            if (_scoreText != null)
            {
                _scoreText.text = string.IsNullOrEmpty(levelLine) ? beadsLine : (levelLine + "\n" + beadsLine);
            }
            if (_resultText != null)
            {
                _resultText.text = isWin ? "Victory!" : "Lose!";
            }

            bool hasNext = currentIndex + 1 < levelsCount;
            if (_nextButton != null)
                _nextButton.gameObject.SetActive(isWin && hasNext);

            if (_restartButton != null)
                _restartButton.gameObject.SetActive(true);

            if (this != null && gameObject != null && gameObject.activeInHierarchy)
            {
                Open();
            }
        }

        private void OnClickRestart()
        {
            _audioService.PlaySound(SoundType.ButtonClick);
            string sceneName = _progressService.GetLevelSceneName();
            _sceneLoader.Load(sceneName, () => _audioService.PlayMusic());
        }

        private void OnClickNext()
        {
            _audioService.PlaySound(SoundType.ButtonClick);
            _progressService.MoveToNextLevel();
            string sceneName = _progressService.GetLevelSceneName();
            _sceneLoader.Load(sceneName, () => _audioService.PlayMusic());
        }

        private void OnClickMenu()
        {
            _audioService.PlaySound(SoundType.ButtonClick);
            _sceneLoader.Load("WhiteMenu", () => _audioService.PlayMusic());
        }
    }
}
