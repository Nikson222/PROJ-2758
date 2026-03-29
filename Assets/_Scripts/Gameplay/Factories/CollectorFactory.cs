using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;
using Zenject;
using _Scripts.Gameplay.Services;

namespace _Scripts.Gameplay.Factories
{
    public sealed class CollectorFactory
    {
        private readonly ColorCuttingPrefabs _prefabs;
        private readonly DiContainer _container;
        private readonly BeadColorsConfig _colors;
        private readonly LevelGoalsService _goals;

        public CollectorFactory(ColorCuttingPrefabs prefabs, DiContainer container, BeadColorsConfig colors, LevelGoalsService goals)
        {
            _prefabs = prefabs;
            _container = container;
            _colors = colors;
            _goals = goals;
        }

        public ICollectorView Create(Transform parent, CollectorSpec spec)
        {
            GameObject prefab = spec.Type == CollectorType.MovingCart
                ? _prefabs.MovingCollectorPrefab
                : _prefabs.StaticCollectorPrefab;

            GameObject go = _container.InstantiatePrefab(prefab, parent);
            if (spec.Scale > 0f && Mathf.Abs(spec.Scale - 1f) > 0.0001f)
            {
                go.transform.localScale = Vector3.one * spec.Scale;
            }
            ICollectorView view = go.GetComponent<ICollectorView>();

            Color color = _colors != null ? _colors.GetColor(spec.ColorType) : Color.white;
            view.SetCollectorColor(color);
            view.SetColorType(spec.ColorType);
            view.SetTarget(spec.TargetCount);

            if (spec.Type == CollectorType.MovingCart && spec.PathWorld != null && spec.PathWorld.Count > 1)
            {
                view.InitializeMoving(spec.PathWorld, spec.MoveSpeed);
            }
            else if (spec.PathWorld != null && spec.PathWorld.Count > 0)
            {
                view.InitializeStatic(spec.PathWorld[0]);
            }

            _goals.RegisterCollector(view);

            return view;
        }
    }
}
