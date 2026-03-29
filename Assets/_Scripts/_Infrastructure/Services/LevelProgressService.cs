using System;
using _Scripts._Infrastructure.Constants;
using _Scripts._Infrastructure.Data;
using _Scripts.Gameplay.Configs;
using Core.Infrastructure.SaveLoad;
using UnityEngine;

namespace _Scripts._Infrastructure.Services
{
    public sealed class LevelProgressService : ISavable
    {
        private readonly LevelCatalogConfig _catalog;
        private int _currentIndex;
        private int _lastUnlockedIndex;

        public int CurrentIndex => _currentIndex;
        public int LastUnlockedIndex => _lastUnlockedIndex;
        public int LevelsCount => _catalog != null && _catalog.Levels != null ? _catalog.Levels.Length : 0;

        public string SavePath => SavePathConstants.LevelProgressPath;
        public Type DataType => typeof(LevelProgressData);

        public LevelProgressService(LevelCatalogConfig catalog)
        {
            _catalog = catalog;
            if (LevelsCount == 0)
            {
                _currentIndex = 0;
                _lastUnlockedIndex = 0;
            }
        }

        public LevelGridConfig GetCurrentLevelConfig()
        {
            if (_catalog == null || _catalog.Levels == null || _catalog.Levels.Length == 0)
            {
                return null;
            }

            int idx = Mathf.Clamp(_currentIndex, 0, _catalog.Levels.Length - 1);
            return _catalog.Levels[idx];
        }

        public string GetLevelSceneName()
        {
            if (_catalog == null || string.IsNullOrEmpty(_catalog.LevelSceneName))
            {
                return "LevelScene";
            }

            return _catalog.LevelSceneName;
        }

        public bool CanPlayNextLevel()
        {
            if (LevelsCount == 0)
            {
                return false;
            }

            return _lastUnlockedIndex + 1 < LevelsCount;
        }

        public void MoveToNextLevel()
        {
            if (LevelsCount == 0)
            {
                return;
            }

            int next = Mathf.Clamp(_currentIndex + 1, 0, LevelsCount - 1);
            _currentIndex = next;
            if (_currentIndex > _lastUnlockedIndex)
            {
                _lastUnlockedIndex = _currentIndex;
            }
        }

        public void SetCurrentLevel(int index)
        {
            if (LevelsCount == 0)
            {
                _currentIndex = 0;
                _lastUnlockedIndex = 0;
                return;
            }

            _currentIndex = Mathf.Clamp(index, 0, LevelsCount - 1);
            if (_currentIndex > _lastUnlockedIndex)
            {
                _lastUnlockedIndex = _currentIndex;
            }
        }

        public void RestartCurrent()
        {
        }

        public object GetData()
        {
            return new LevelProgressData(_currentIndex, _lastUnlockedIndex);
        }

        public void SetData(object data)
        {
            LevelProgressData d = data as LevelProgressData;
            if (d == null)
            {
                return;
            }

            _currentIndex = d.CurrentIndex;
            _lastUnlockedIndex = d.LastUnlockedIndex;

            if (LevelsCount > 0)
            {
                _currentIndex = Mathf.Clamp(_currentIndex, 0, LevelsCount - 1);
                _lastUnlockedIndex = Mathf.Clamp(_lastUnlockedIndex, 0, LevelsCount - 1);
            }
        }

        public void SetInitialData()
        {
            _currentIndex = 0;
            _lastUnlockedIndex = 0;
        }
    }
}
