using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Interfaces;
using UnityEngine;
using Zenject;

namespace _Scripts.Gameplay.Views
{
    public sealed class WorldGridView : MonoBehaviour, IWorldGrid, IInitializable
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private GridLayoutConfig _editorLayout;

        private GridLayoutConfig _layout;
        private Rect _worldRect;
        private Vector3 _cellSize;
        private int _cols;
        private int _rows;
        private int _lastScrW;
        private int _lastScrH;
        private float _lastOrtho;
        private float _lastZ;
        private bool _initialized;

        [Inject]
        public void Construct(GridLayoutConfig layout)
        {
            _layout = layout != null ? layout : _editorLayout;
        }

        public void Initialize()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            if (_camera != null && _camera.orthographic)
            {
                _camera.orthographicSize = _layout.OrthographicSize;
            }
            _initialized = _camera != null && _layout != null;
            if (_initialized)
            {
                Recalculate();
            }
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                return;
            }
            bool sizeChanged = _lastScrW != UnityEngine.Screen.width || _lastScrH != UnityEngine.Screen.height;
            bool camChanged = !Mathf.Approximately(_lastOrtho, _camera.orthographicSize) || !Mathf.Approximately(_lastZ, _layout.TargetZ);
            if (sizeChanged || camChanged)
            {
                Recalculate();
            }
        }

        private void Recalculate()
        {
            _lastScrW = UnityEngine.Screen.width;
            _lastScrH = UnityEngine.Screen.height;
            _lastOrtho = _camera.orthographicSize;
            _lastZ = _layout.TargetZ;

            float worldH = 2f * _camera.orthographicSize;
            float worldW = worldH * _camera.aspect;

            float padL = _layout.PaddingLeft * worldW;
            float padR = _layout.PaddingRight * worldW;
            float padT = _layout.PaddingTop * worldH;
            float padB = _layout.PaddingBottom * worldH;

            Vector3 camPos = _camera.transform.position;
            float xMin = camPos.x - worldW * 0.5f + padL;
            float xMax = camPos.x + worldW * 0.5f - padR;
            float yMin = camPos.y - worldH * 0.5f + padB;
            float yMax = camPos.y + worldH * 0.5f - padT;

            _worldRect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);

            if (_layout.ScaleMode == GridScaleMode.FixedCells)
            {
                _cols = Mathf.Max(1, _layout.Columns);
                _rows = Mathf.Max(1, _layout.Rows);
                _cellSize = new Vector3(_worldRect.width / _cols, _worldRect.height / _rows, 0f);
            }
            else
            {
                float cw = Mathf.Max(0.01f, _layout.CellWidthWorld);
                float ch = Mathf.Max(0.01f, _layout.CellHeightWorld);
                _cols = Mathf.Max(_layout.MinColumns, Mathf.FloorToInt(_worldRect.width / cw));
                _rows = Mathf.Max(_layout.MinRows, Mathf.FloorToInt(_worldRect.height / ch));
                _cellSize = new Vector3(_worldRect.width / _cols, _worldRect.height / _rows, 0f);
            }
        }

        public int Columns => _cols;
        public int Rows => _rows;
        public Vector3 CellSizeWorld => _cellSize;

        private void ToIndex(GridCoord c, out int ix, out int iy)
        {
            if (_layout.CenteredCoordinates)
            {
                float offX = (_cols - 1) * 0.5f;
                float offY = (_rows - 1) * 0.5f;
                ix = Mathf.FloorToInt(c.X + offX);
                iy = Mathf.FloorToInt(c.Y + offY);
            }
            else
            {
                ix = c.X;
                iy = c.Y;
            }
        }

        public Vector3 ToWorld(GridCoord c)
        {
            if (!_initialized)
            {
                Initialize();
            }
            if (_layout.CenteredCoordinates)
            {
                float offX = (_cols - 1) * 0.5f;
                float offY = (_rows - 1) * 0.5f;
                float px = _worldRect.xMin + (c.X + offX) * _cellSize.x;
                float py = _worldRect.yMin + (c.Y + offY) * _cellSize.y;
                return new Vector3(px, py, _layout.TargetZ);
            }
            ToIndex(c, out int ix, out int iy);
            float pxN = _worldRect.xMin + ix * _cellSize.x;
            float pyN = _worldRect.yMin + iy * _cellSize.y;
            return new Vector3(pxN, pyN, _layout.TargetZ);
        }

        public Vector3 ToWorldCenter(GridCoord c)
        {
            if (!_initialized)
            {
                Initialize();
            }
            if (_layout.CenteredCoordinates)
            {
                float offX = (_cols - 1) * 0.5f;
                float offY = (_rows - 1) * 0.5f;
                float px = _worldRect.xMin + (c.X + offX + 0.5f) * _cellSize.x;
                float py = _worldRect.yMin + (c.Y + offY + 0.5f) * _cellSize.y;
                return new Vector3(px, py, _layout.TargetZ);
            }
            ToIndex(c, out int ix, out int iy);
            float pxN = _worldRect.xMin + (ix + 0.5f) * _cellSize.x;
            float pyN = _worldRect.yMin + (iy + 0.5f) * _cellSize.y;
            return new Vector3(pxN, pyN, _layout.TargetZ);
        }
    }
}
