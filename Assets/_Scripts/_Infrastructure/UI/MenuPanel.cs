using _Scripts._Infrastructure.Configs;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using _Scripts._Infrastructure.SceneManagement;
using _Scripts._Infrastructure.Services;
using _Scripts._Infrastructure.UI.Base;

namespace _Scripts._Infrastructure.UI
{
    public sealed class MenuPanel : AnimatedPanel
    {
        [SerializeField] private Button _playNextButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;
        [SerializeField] private Button _gameCenterButton;

        private AudioService _audioService;
        private UIPanelService _uiPanelService;
        private SceneLoader _sceneLoader;
        private LevelProgressService _levelProgress;

        [Inject]
        public void Construct(
            SceneLoader sceneLoader,
            AudioService audioService,
            UIPanelService uiPanelService,
            LevelProgressService levelProgress)
        {
            _sceneLoader = sceneLoader;
            _audioService = audioService;
            _uiPanelService = uiPanelService;
            _levelProgress = levelProgress;
        }

        private void OnEnable()
        {
            _audioService.PlayMusic();

            _gameCenterButton.onClick.AddListener(OnClickGameCenter);
            _playNextButton.onClick.AddListener(OnClickPlayNextLevel);
            _settingsButton.onClick.AddListener(OnClickSettings);
            _exitButton.onClick.AddListener(OnClickExit);
        }

        private void OnDisable()
        {
            _gameCenterButton.onClick.RemoveAllListeners();
            _playNextButton.onClick.RemoveAllListeners();
            _settingsButton.onClick.RemoveAllListeners();
            _exitButton.onClick.RemoveAllListeners();
        }

        private void OnClickGameCenter()
        {
            KTGameCenter.SharedCenter().ShowAchievements();
        }

        private void OnClickPlayNextLevel()
        {
            _audioService.StopMusic();
            _audioService.PlaySound(SoundType.ButtonClick);

            string sceneName = _levelProgress.GetLevelSceneName();
            _sceneLoader.Load(sceneName, () => _audioService.PlayMusic());
        }

        private void OnClickSettings()
        {
            _audioService.PlaySound(SoundType.ButtonClick);
            Close(() => _uiPanelService.Open(PanelType.Settings));
        }

        private void OnClickExit()
        {
            Application.Quit();
        }
    }
}
