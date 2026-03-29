using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;

namespace _Scripts.Gameplay.Services
{
    public sealed class LevelGoalsService
    {
        private readonly Dictionary<BeadColorType, int> _targets = new();
        private readonly Dictionary<BeadColorType, int> _collected = new();

        public IReadOnlyDictionary<BeadColorType, int> Targets => _targets;
        public IReadOnlyDictionary<BeadColorType, int> Collected => _collected;

        public void InitializeFromConfig(LevelGridConfig level)
        {
            _targets.Clear();
            _collected.Clear();

            if (level.Goals != null && level.Goals.Count > 0)
            {
                for (int i = 0; i < level.Goals.Count; i++)
                {
                    LevelGridConfig.LevelGoal g = level.Goals[i];
                    if (g.Type == BeadColorType.None || g.Count <= 0)
                    {
                        continue;
                    }

                    _targets[g.Type] = g.Count;
                    _collected[g.Type] = 0;
                }

                return;
            }

            if (level.Collectors != null)
            {
                for (int i = 0; i < level.Collectors.Count; i++)
                {
                    CollectorGridSpec cg = level.Collectors[i];
                    if (cg.ColorType == BeadColorType.None || cg.TargetCount <= 0)
                    {
                        continue;
                    }

                    if (!_targets.ContainsKey(cg.ColorType))
                    {
                        _targets[cg.ColorType] = 0;
                        _collected[cg.ColorType] = 0;
                    }

                    _targets[cg.ColorType] += cg.TargetCount;
                }
            }
        }

        public void RegisterCollector(ICollectorView view)
        {
            BeadColorType type = view.GetColorType();
            if (type == BeadColorType.None)
            {
                return;
            }

            if (!_targets.ContainsKey(type))
            {
                _targets[type] = view.GetTarget();
                _collected[type] = view.GetCollected();
            }
        }

        public void NotifyCollected(BeadColorType type, int delta = 1)
        {
            if (type == BeadColorType.None)
            {
                return;
            }

            if (!_collected.ContainsKey(type))
            {
                _collected[type] = 0;
            }

            _collected[type] += delta;
        }

        public int GetCollected(BeadColorType type)
        {
            return _collected.TryGetValue(type, out int v) ? v : 0;
        }

        public int GetTarget(BeadColorType type)
        {
            return _targets.TryGetValue(type, out int v) ? v : 0;
        }
    }
}
