using _Scripts.Gameplay.Configs;
using UnityEngine;

namespace _Scripts.Gameplay.Interfaces
{
    public interface IWorldGrid
    {
        int Columns { get; }
        int Rows { get; }
        Vector3 CellSizeWorld { get; }
        Vector3 ToWorld(GridCoord coord);
        Vector3 ToWorldCenter(GridCoord coord);
    }
}