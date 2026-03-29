using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Factories;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Refs;
using UnityEngine;
using Zenject;
using System.Collections.Generic;
using _Scripts.Gameplay.Services;
using _Scripts.Gameplay.Views;
using _Scripts._Infrastructure.Services;

namespace _Scripts.Gameplay.Services
{
    public sealed class LevelSpawner : IInitializable
    {
        private readonly LevelGridConfig _level;
        private readonly RopeViewFactory _factory;
        private readonly ILevelViewRegistry _registry;
        private readonly IColorCuttingRefs _refs;
        private readonly BeadColorsConfig _beadColors;
        private readonly CollectorFactory _collectorFactory;
        private readonly GridCollectorMappingService _collectorMap;
        private readonly IWorldGrid _grid;
        private readonly LevelGoalsService _goalsService;
        private readonly LevelHubView _hub;
        private readonly LevelCompletionService _completion;

        public LevelSpawner(
            LevelGridConfig level,
            RopeViewFactory factory,
            ILevelViewRegistry registry,
            IColorCuttingRefs refs,
            BeadColorsConfig beadColors,
            CollectorFactory collectorFactory,
            GridCollectorMappingService collectorMap,
            IWorldGrid grid,
            LevelGoalsService goalsService,
            LevelHubView hub,
            LevelCompletionService completion)
        {
            _level = level;
            _factory = factory;
            _registry = registry;
            _refs = refs;
            _beadColors = beadColors;
            _collectorFactory = collectorFactory;
            _collectorMap = collectorMap;
            _grid = grid;
            _goalsService = goalsService;
            _hub = hub;
            _completion = completion;
        }

        public void Initialize()
        {
            if (_completion != null)
            {
                _completion.BeginLevel();
            }

            _registry.Clear();
            _goalsService.InitializeFromConfig(_level);

            Transform root = _refs.RopesRoot;
            int count = _level.Ropes.Count;

            for (int i = 0; i < count; i++)
            {
                RopeGridSpec rope = _level.Ropes[i];
                IRopeView view = _factory.Create(root, rope.BeadCount, rope.Mode);
                Color color = _beadColors != null ? _beadColors.GetColor(rope.BeadColorType) : Color.white;
                view.SetBeadColor(color);
                _registry.Add(view);
            }

            if (_level.Collectors != null)
            {
                float cellW = _grid.CellSizeWorld.x;
                for (int c = 0; c < _level.Collectors.Count; c++)
                {
                    CollectorGridSpec gspec = _level.Collectors[c];
                    CollectorSpec worldSpec = _collectorMap.ToWorldSpec(gspec, cellW);
                    _collectorFactory.Create(root, worldSpec);
                }
            }

            if (_hub != null)
            {
                _hub.Construct(_goalsService, _beadColors);
                _hub.InitializeSlotsFromGoals();
                _hub.RefreshAll();
            }
        }
    }
}
