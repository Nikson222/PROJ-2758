using System.Collections.Generic;
using _Scripts._Infrastructure.Configs;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Services;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using _Scripts._Infrastructure.SceneManagement;
using _Scripts._Infrastructure.Services;

namespace _Scripts.Gameplay.Views
{
    public sealed class LevelHubView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class ColorSlot
        {
            public BeadColorType Type; // можно оставить для совместимости, но не используется
            public GameObject Root;
            public Image Icon;
            public Text Counter;
        }

        [Header("Single total slot (use first element)")]
        public List<ColorSlot> Slots = new List<ColorSlot>();

        [Header("Controls")]
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private string _levelSceneName = "LevelScene";
        [SerializeField] private string _menuSceneName = "MenuScene";

        private LevelGoalsService _goalsService;
        private BeadColorsConfig _colors;
        private AudioService _audioService;
        private SceneLoader _sceneLoader;
        private LevelCompletionService _completionService;

        // Общий слот
        private ColorSlot _totalSlot;

        [Inject]
        public void Inject(AudioService audioService, SceneLoader sceneLoader, LevelCompletionService completionService)
        {
            _audioService = audioService;
            _sceneLoader = sceneLoader;
            _completionService = completionService;

            if (_completionService != null)
                _completionService.OnLevelCompleted += OnLevelCompleted;
        }

        public void Construct(LevelGoalsService goals, BeadColorsConfig colors)
        {
            _goalsService = goals;
            _colors = colors;
        }

        private void Awake()
        {
            _totalSlot = (Slots != null && Slots.Count > 0) ? Slots[0] : null;
            // Выключаем остальные, если вдруг настроены в сцене
            for (int i = 1; i < Slots.Count; i++)
            {
                ColorSlot s = Slots[i];
                if (s?.Root != null)
                    s.Root.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_restartButton != null)
                _restartButton.onClick.AddListener(OnRestartClicked);

            if (_menuButton != null)
                _menuButton.onClick.AddListener(OnMenuClicked);
        }

        private void OnDisable()
        {
            if (_restartButton != null)
                _restartButton.onClick.RemoveListener(OnRestartClicked);

            if (_menuButton != null)
                _menuButton.onClick.RemoveListener(OnMenuClicked);
        }

        private void OnDestroy()
        {
            if (_completionService != null)
                _completionService.OnLevelCompleted -= OnLevelCompleted;
        }

        public void InitializeSlotsFromGoals()
        {
            if (_goalsService == null)
                return;

            if (_totalSlot != null && _totalSlot.Root != null)
                _totalSlot.Root.SetActive(true);

            // Выбор цвета иконки (берём первый цвет или делаем нейтральным)
            if (_totalSlot != null && _totalSlot.Icon != null && _colors != null)
            {
                bool colorSet = false;
                foreach (var kv in _goalsService.Targets)
                {
                    _totalSlot.Icon.color = _colors.GetColor(kv.Key);
                    colorSet = true;
                    break;
                }
                if (!colorSet)
                {
                    _totalSlot.Icon.color = Color.white; // нет целей
                }
            }

            UpdateTotal();
        }

        // Сохранено для совместимости с существующими вызовами
        public void UpdateSlot(BeadColorType type)
        {
            UpdateTotal();
        }

        public void RefreshAll()
        {
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            if (_totalSlot == null || _totalSlot.Counter == null)
                return;
            if (_goalsService == null || _goalsService.Targets.Count == 0)
            {
                _totalSlot.Counter.text = "0/0";
                return;
            }

            int totalTarget = 0;
            int totalCollected = 0;
            foreach (var kv in _goalsService.Targets)
            {
                totalTarget += kv.Value;
                totalCollected += _goalsService.GetCollected(kv.Key);
            }
            _totalSlot.Counter.text = totalCollected + "/" + totalTarget;
        }

        private void OnRestartClicked()
        {
            if (_audioService != null)
            {
                _audioService.PlaySound(SoundType.ButtonClick);
                // Мгновенно остановить без fade, чтобы не было коллизии с запуском новой музыки
                _audioService.StopMusic(false);
            }

            if (_sceneLoader != null)
                _sceneLoader.Load(_levelSceneName, () =>
                {
                    // Прямо запускаем музыку после загрузки сцены
                    _audioService?.PlayMusic();
                    // Если появится доп. логика в OnLevelLoaded, можно вызвать её здесь
                    // OnLevelLoaded();
                });
        }

        private void OnMenuClicked()
        {
            if (_audioService != null)
            {
                _audioService.PlaySound(SoundType.ButtonClick);
                _audioService.StopMusic();
            }

            if (_sceneLoader != null)
                _sceneLoader.Load(_menuSceneName, OnMenuLoaded);
        }

        private void OnLevelLoaded()
        {
            if (_audioService != null)
                _audioService.PlayMusic();
        }

        private void OnMenuLoaded()
        {
            if (_audioService != null)
                _audioService.PlayMusic();
        }

        private void OnLevelCompleted(bool isWin)
        {
            gameObject.SetActive(false);
        }
    }
}
