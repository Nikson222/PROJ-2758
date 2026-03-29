using UnityEngine;
using _Scripts.Gameplay.Views;

namespace _Scripts.Gameplay.Refs
{
    public sealed class ColorCuttingRefs : MonoBehaviour, IColorCuttingRefs
    {
        [SerializeField] private Transform _ropesRoot;
        [SerializeField] private Camera _camera;
        [SerializeField] private LevelHubView _levelHub;
        [SerializeField] private Transform _uiRoot;

        public Transform RopesRoot => _ropesRoot;
        public Camera Camera => _camera;
        public LevelHubView LevelHub => _levelHub;
        public Transform UiRoot => _uiRoot;
    }
}
