using UnityEngine;
using Zenject;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Controllers;
using _Scripts.Gameplay.Factories;
using _Scripts.Gameplay.Interfaces;
using _Scripts.Gameplay.Refs;
using _Scripts.Gameplay.Services;
using _Scripts.Gameplay.Views;
using _Scripts._Infrastructure.Services;

namespace _Scripts.Gameplay.Installers
{
    public sealed class LevelGridAutoInstaller : MonoInstaller
    {
        [Header("Configs (fallbacks if progress service has no level)")]
        [SerializeField] private LevelGridConfig _level;
        [SerializeField] private GridLayoutConfig _gridLayout;
        [SerializeField] private PhysicsConfig _physics;
        [SerializeField] private ColorCuttingPrefabs _prefabs;
        [SerializeField] private RopeVisualConfig _visual;

        [Header("Scene references")]
        [SerializeField] private WorldGridView _gridView;
        [SerializeField] private MonoBehaviour _inputView;  
        [SerializeField] private ColorCuttingRefs _refs;
        [SerializeField] private SwipeTrailView _swipeTrailView;

        public override void InstallBindings()
        {
            BindConfigs();
            BindSceneReferences();
            BindServicesAndGameplay();
        }


        private void BindConfigs()
        {
            LevelGridConfig levelConfig = ResolveLevelConfigFromProgress();
            if (levelConfig == null)
                levelConfig = _level;

            if (levelConfig != null)
            {
                Container
                    .Bind<LevelGridConfig>()
                    .FromInstance(levelConfig)
                    .AsSingle();

                if (levelConfig.SharedPhysics != null)
                {
                    Container
                        .Bind<RopePhysicsConfig>()
                        .FromInstance(levelConfig.SharedPhysics)
                        .AsSingle();
                }

                if (levelConfig.BeadColors != null)
                {
                    Container
                        .Bind<BeadColorsConfig>()
                        .FromInstance(levelConfig.BeadColors)
                        .AsSingle();
                }
            }

            if (_gridLayout != null)
            {
                Container
                    .Bind<GridLayoutConfig>()
                    .FromInstance(_gridLayout)
                    .AsSingle();
            }

            if (_physics != null)
            {
                Container
                    .Bind<PhysicsConfig>()
                    .FromInstance(_physics)
                    .AsSingle();
            }

            if (_prefabs != null)
            {
                Container
                    .Bind<ColorCuttingPrefabs>()
                    .FromInstance(_prefabs)
                    .AsSingle();
            }

            if (_visual != null)
            {
                Container
                    .Bind<RopeVisualConfig>()
                    .FromInstance(_visual)
                    .AsSingle();
            }
        }

        private LevelGridConfig ResolveLevelConfigFromProgress()
        {
            if (!Container.HasBinding<LevelProgressService>())
                return null;

            LevelProgressService progress = Container.Resolve<LevelProgressService>();
            if (progress == null)
                return null;

            return progress.GetCurrentLevelConfig();
        }


        private void BindSceneReferences()
        {
            if (_gridView != null)
            {
                Container
                    .BindInterfacesTo<WorldGridView>()
                    .FromInstance(_gridView)
                    .AsSingle();
            }

            if (_inputView != null)
            {
                Container
                    .Bind<IInputProvider>()
                    .FromInstance((IInputProvider)_inputView)
                    .AsSingle();
            }

            if (_refs != null)
            {
                Container
                    .Bind<IColorCuttingRefs>()
                    .FromInstance(_refs)
                    .AsSingle();
            }

            if (_swipeTrailView != null)
            {
                Container
                    .BindInterfacesTo<SwipeTrailView>()
                    .FromInstance(_swipeTrailView)
                    .AsSingle();
            }
        }


        private void BindServicesAndGameplay()
        {
            Container.Bind<ILevelViewRegistry>().To<LevelViewRegistry>().AsSingle();

            Container.Bind<RopeViewFactory>().AsSingle();
            Container.Bind<RopeFactory>().AsSingle();
            Container.Bind<GridRopeMappingService>().AsSingle();
            Container.Bind<RopeSimulationService>().AsSingle();

            Container.Bind<CollectorFactory>().AsSingle();
            Container.Bind<GridCollectorMappingService>().AsSingle();
            Container.Bind<RopeCollisionService>().AsSingle();

            Container.Bind<LevelGoalsService>().AsSingle();

            Container.Bind<LevelFailService>().AsSingle();

            if (_refs != null && _refs.LevelHub != null)
            {
                Container
                    .Bind<LevelHubView>()
                    .FromInstance(_refs.LevelHub)
                    .AsSingle();
            }
            else
            {
                LevelHubView hub = Object.FindFirstObjectByType<LevelHubView>(FindObjectsInactive.Include);
                if (hub != null)
                {
                    Container
                        .Bind<LevelHubView>()
                        .FromInstance(hub)
                        .AsSingle();
                }
            }

            Container.BindInterfacesAndSelfTo<LevelSpawner>().AsSingle();
            Container.BindInterfacesAndSelfTo<LevelGridController>().AsSingle();
        }
    }
}