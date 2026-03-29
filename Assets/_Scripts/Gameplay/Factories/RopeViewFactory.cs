using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Factories
{
    public sealed class RopeViewFactory
    {
        private readonly ColorCuttingPrefabs _prefabs;
        private readonly DiContainer _container;

        public RopeViewFactory(ColorCuttingPrefabs prefabs, DiContainer container)
        {
            _prefabs = prefabs;
            _container = container;
        }

        public IRopeView Create(Transform parent, int internalBeadCount, AnchorMode mode)
        {
            GameObject ropeGo = _container.InstantiatePrefab(_prefabs.RopeViewPrefab, parent);
            IRopeView ropeView = ropeGo.GetComponent<IRopeView>();

            IBeadView[] beads = CreateInternalBeads(ropeGo.transform, internalBeadCount);
            ropeView.ConfigureBeads(beads);

            IBeadView leftAnchor;
            IBeadView rightAnchor;

            CreateAnchors(ropeGo.transform, mode, out leftAnchor, out rightAnchor);

            ropeView.ConfigureAnchorBeads(leftAnchor, rightAnchor);

            return ropeView;
        }

        private IBeadView[] CreateInternalBeads(Transform parent, int count)
        {
            IBeadView[] beads = new IBeadView[count];

            for (int i = 0; i < count; i++)
            {
                GameObject beadGo = _container.InstantiatePrefab(_prefabs.BeadViewPrefab, parent);
                beads[i] = beadGo.GetComponent<IBeadView>();
            }

            return beads;
        }

        private void CreateAnchors(Transform parent, AnchorMode mode, out IBeadView leftAnchor, out IBeadView rightAnchor)
        {
            leftAnchor = CreateAnchorBead(parent);

            rightAnchor = null;
            if (mode == AnchorMode.TwoAnchors)
            {
                rightAnchor = CreateAnchorBead(parent);
            }
        }

        private IBeadView CreateAnchorBead(Transform parent)
        {
            GameObject prefab = _prefabs.AnchorBeadPrefab != null
                ? _prefabs.AnchorBeadPrefab
                : _prefabs.BeadViewPrefab;

            GameObject anchorGo = _container.InstantiatePrefab(prefab, parent);
            IBeadView beadView = anchorGo.GetComponent<IBeadView>();

            return beadView;
        }
    }
}
