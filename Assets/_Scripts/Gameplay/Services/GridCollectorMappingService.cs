using System.Collections.Generic;
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;

namespace _Scripts.Gameplay.Services
{
    public sealed class GridCollectorMappingService
    {
        private readonly IWorldGrid _grid;

        public GridCollectorMappingService(IWorldGrid grid)
        {
            _grid = grid;
        }

        public CollectorSpec ToWorldSpec(CollectorGridSpec g, float cellWidthWorld)
        {
            var spec = new CollectorSpec();
            spec.Type = g.Type;
            spec.ColorType = g.ColorType;
            spec.TargetCount = g.TargetCount;
            spec.MoveSpeed = g.MoveSpeedCellsPerSec * cellWidthWorld;
            spec.PathWorld = new List<Vector3>();
            spec.Scale = g.Scale; // проброс масштаба

            if (g.Path != null)
            {
                for (int i = 0; i < g.Path.Count; i++)
                {
                    spec.PathWorld.Add(_grid.ToWorldCenter(g.Path[i]));
                }
            }

            return spec;
        }
    }
}
