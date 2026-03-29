#if UNITY_EDITOR
using _Scripts.Gameplay.Configs;
using _Scripts.Gameplay.Views;
using UnityEditor;
using UnityEngine;

namespace _Scripts.Gameplay.Editor
{
    public sealed class GridPainterWindow : EditorWindow
    {
        private const float PlaneEpsilon = 1e-6f;
        private const float BeadHandleSize = 0.06f;
        private const float RopePreviewAlpha = 0.8f;

        private LevelGridConfig _level;
        private WorldGridView _gridView;
        private int _selectedIndex = -1;
        private bool _pickLeft;
        private bool _pickRight;
        private bool _overlayEnabled;
        private bool _previewRopes = true;
        private bool _previewBeads = true;

        [MenuItem("Tools/ColorCutting/Grid Painter")]
        public static void Open()
        {
            GridPainterWindow w = GetWindow<GridPainterWindow>("Grid Painter");
            w.minSize = new Vector2(420f, 360f);
            w.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        private void OnGUI()
        {
            DrawLevelAndGridSelectors();

            using (new EditorGUI.DisabledScope(_level == null || _gridView == null))
            {
                DrawOverlayOptions();
                DrawAddRopeButton();
                DrawRopeList();
                DrawSaveButton();
            }
        }

        private void DrawLevelAndGridSelectors()
        {
            _level = (LevelGridConfig)EditorGUILayout.ObjectField("LevelGridConfig", _level, typeof(LevelGridConfig), false);
            _gridView = (WorldGridView)EditorGUILayout.ObjectField("WorldGridView", _gridView, typeof(WorldGridView), true);

            if (_level != null)
            {
                _level.SharedPhysics = (RopePhysicsConfig)EditorGUILayout.ObjectField(
                    "Shared Physics",
                    _level.SharedPhysics,
                    typeof(RopePhysicsConfig),
                    false);
            }
        }

        private void DrawOverlayOptions()
        {
            _overlayEnabled = EditorGUILayout.ToggleLeft("Enable Scene Overlay", _overlayEnabled);
            EditorGUILayout.BeginHorizontal();
            _previewRopes = EditorGUILayout.ToggleLeft("Preview Ropes", _previewRopes);
            _previewBeads = EditorGUILayout.ToggleLeft("Preview Beads", _previewBeads);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawAddRopeButton()
        {
            if (!GUILayout.Button("Add Rope"))
            {
                return;
            }

            Undo.RecordObject(_level, "Add Rope");
            _level.Ropes.Add(new RopeGridSpec());
            EditorUtility.SetDirty(_level);
            _selectedIndex = _level.Ropes.Count - 1;
        }

        private void DrawRopeList()
        {
            if (_level == null)
            {
                return;
            }

            for (int i = 0; i < _level.Ropes.Count; i++)
            {
                if (!DrawSingleRopeBlock(i))
                {
                    break;
                }
            }
        }

        private bool DrawSingleRopeBlock(int index)
        {
            RopeGridSpec rope = _level.Ropes[index];

            EditorGUILayout.BeginVertical("box");

            bool removed = DrawRopeHeader(index);
            if (removed)
            {
                EditorGUILayout.EndVertical();
                return false;
            }

            DrawRopeBody(ref rope);

            _level.Ropes[index] = rope;

            EditorGUILayout.EndVertical();
            return true;
        }

        private bool DrawRopeHeader(int index)
        {
            EditorGUILayout.BeginHorizontal();

            bool selected = GUILayout.Toggle(_selectedIndex == index, $"Rope {index}", "Button");
            if (selected)
            {
                _selectedIndex = index;
            }

            bool removeClicked = GUILayout.Button("Remove", GUILayout.Width(80f));
            if (removeClicked)
            {
                RemoveRopeAt(index);
                EditorGUILayout.EndHorizontal();
                return true;
            }

            EditorGUILayout.EndHorizontal();
            return false;
        }

        private void RemoveRopeAt(int index)
        {
            Undo.RecordObject(_level, "Remove Rope");
            _level.Ropes.RemoveAt(index);

            if (_selectedIndex >= _level.Ropes.Count)
            {
                _selectedIndex = _level.Ropes.Count - 1;
            }

            EditorUtility.SetDirty(_level);
        }

        private void DrawRopeBody(ref RopeGridSpec rope)
        {
            rope.Mode = (AnchorMode)EditorGUILayout.EnumPopup("Mode", rope.Mode);
            rope.BeadCount = Mathf.Max(1, EditorGUILayout.IntField("Bead Count", rope.BeadCount));
            rope.SegmentRestLengthCells = Mathf.Max(0.01f, EditorGUILayout.FloatField("Segment Rest (cells)", rope.SegmentRestLengthCells));
            rope.BeadSpacingCells = Mathf.Max(0.01f, EditorGUILayout.FloatField("Bead Spacing (cells)", rope.BeadSpacingCells));
            rope.BeadColorType = (BeadColorType)EditorGUILayout.EnumPopup("Bead Color", rope.BeadColorType);


            DrawAnchors(ref rope);
            DrawAnchorPickButtons();
        }

        private void DrawAnchors(ref RopeGridSpec rope)
        {
            EditorGUILayout.LabelField("Anchors (Grid)");
            rope.Left.X = EditorGUILayout.IntField("Left X", rope.Left.X);
            rope.Left.Y = EditorGUILayout.IntField("Left Y", rope.Left.Y);

            if (rope.Mode != AnchorMode.TwoAnchors)
            {
                return;
            }

            rope.Right.X = EditorGUILayout.IntField("Right X", rope.Right.X);
            rope.Right.Y = EditorGUILayout.IntField("Right Y", rope.Right.Y);
        }

        private void DrawAnchorPickButtons()
        {
            EditorGUILayout.BeginHorizontal();

            bool pickLeftPressed = GUILayout.Toggle(_pickLeft, "Pick Left In Scene", "Button");
            if (pickLeftPressed)
            {
                _pickLeft = true;
                _pickRight = false;
            }

            RopeGridSpec selectedRope = GetSelectedRopeOrDefault();
            using (new EditorGUI.DisabledScope(selectedRope.Mode != AnchorMode.TwoAnchors))
            {
                bool pickRightPressed = GUILayout.Toggle(_pickRight, "Pick Right In Scene", "Button");
                if (pickRightPressed)
                {
                    _pickRight = true;
                    _pickLeft = false;
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private RopeGridSpec GetSelectedRopeOrDefault()
        {
            if (_level == null || _selectedIndex < 0 || _selectedIndex >= _level.Ropes.Count)
            {
                return new RopeGridSpec();
            }

            return _level.Ropes[_selectedIndex];
        }

        private void DrawSaveButton()
        {
            if (!GUILayout.Button("Save Asset"))
            {
                return;
            }

            EditorUtility.SetDirty(_level);
            AssetDatabase.SaveAssets();
        }

        private void OnSceneGUI(SceneView sv)
        {
            if (!_overlayEnabled || _level == null || _gridView == null)
            {
                return;
            }

            if (!TryEnsureGridReady(_gridView, _level.GridLayout))
            {
                return;
            }

            Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
            DrawGrid(_gridView);

            if (_previewRopes || _previewBeads)
            {
                DrawRopesPreview();
            }

            HandleAnchorPicking(sv);
        }

        private void DrawRopesPreview()
        {
            int count = _level.Ropes.Count;

            for (int i = 0; i < count; i++)
            {
                RopeGridSpec r = _level.Ropes[i];
                DrawSingleRopePreview(r);
            }
        }

        private void DrawSingleRopePreview(RopeGridSpec rope)
        {
            Vector3 left = _gridView.ToWorldCenter(rope.Left);
            Vector3 right = left;

            if (rope.Mode == AnchorMode.TwoAnchors)
            {
                right = _gridView.ToWorldCenter(rope.Right);
            }
            else
            {
                Vector3 cellSize = _gridView.CellSizeWorld;
                float heightWorld = rope.BeadSpacingCells * cellSize.y * rope.BeadCount;
                right = left + Vector3.down * heightWorld;
            }

            if (_previewRopes)
            {
                Color ropeColor = _level.BeadColors.GetColor(rope.BeadColorType);
                Handles.color = ropeColor;
                Handles.DrawAAPolyLine(3f, left, right);
            }

            if (!_previewBeads)
            {
                return;
            }

            DrawBeadPreview(rope, left, right);
        }

        private void DrawBeadPreview(RopeGridSpec rope, Vector3 left, Vector3 right)
        {
            int beads = Mathf.Max(1, rope.BeadCount);
            int baseNodeCount = rope.Mode == AnchorMode.TwoAnchors ? beads + 2 : beads + 1;

            Vector3 dir = baseNodeCount > 1 ? (right - left) : Vector3.down;
            Vector3[] basePositions = BuildBasePositions(baseNodeCount, left, dir);

            Handles.color = _level.BeadColors.GetColor(rope.BeadColorType);

            if (rope.Mode == AnchorMode.TwoAnchors)
            {
                for (int i = 1; i <= beads; i++)
                {
                    Vector3 p = basePositions[i];
                    Handles.SphereHandleCap(0, p, Quaternion.identity, BeadHandleSize, EventType.Repaint);
                }
            }
            else
            {
                for (int i = 1; i <= beads; i++)
                {
                    float t = baseNodeCount > 1 ? (float)i / (baseNodeCount - 1) : 0f;
                    Vector3 p = left + dir.normalized * (dir.magnitude * t);
                    Handles.SphereHandleCap(0, p, Quaternion.identity, BeadHandleSize, EventType.Repaint);
                }
            }
        }

        private static Vector3[] BuildBasePositions(int count, Vector3 start, Vector3 dir)
        {
            Vector3[] result = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0f;
                result[i] = start + dir * t;
            }

            return result;
        }

        private void HandleAnchorPicking(SceneView sv)
        {
            Event e = Event.current;
            if (e == null)
            {
                return;
            }

            bool picking = (_pickLeft || _pickRight) &&
                           _selectedIndex >= 0 &&
                           _selectedIndex < _level.Ropes.Count;

            if (!picking)
            {
                return;
            }

            if (e.type != EventType.MouseDown || e.button != 0 || e.alt)
            {
                return;
            }

            Vector3 world = MouseToWorldOnPlane(e.mousePosition, sv, _level.GridLayout.TargetZ);
            GridCoord cell = ClosestCell(_gridView, world);

            RopeGridSpec rope = _level.Ropes[_selectedIndex];

            if (_pickLeft)
            {
                rope.Left = cell;
            }
            else if (_pickRight)
            {
                rope.Right = cell;
            }

            _level.Ropes[_selectedIndex] = rope;

            _pickLeft = false;
            _pickRight = false;

            EditorUtility.SetDirty(_level);
            Repaint();
            e.Use();
        }

        private static bool TryEnsureGridReady(WorldGridView grid, GridLayoutConfig layout)
        {
            if (grid == null)
            {
                return false;
            }

            Camera camera = grid.GetComponent<Camera>() ?? Camera.main;
            if (grid.GetComponent<Camera>() == null && Camera.main == null)
            {
                return false;
            }

            SerializedObject so = new SerializedObject(grid);
            if (layout != null && so.FindProperty("_editorLayout") != null)
            {
                so.FindProperty("_editorLayout").objectReferenceValue = layout;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject ser = new SerializedObject(grid);
            if (ser.FindProperty("_camera") != null)
            {
                ser.FindProperty("_camera").objectReferenceValue = Camera.main;
                ser.ApplyModifiedPropertiesWithoutUndo();
            }

            grid.SendMessage("OnEnable", null, SendMessageOptions.DontRequireReceiver);
            return true;
        }

        private static void DrawGrid(WorldGridView grid)
        {
            int cols = grid.Columns;
            int rows = grid.Rows;
            Vector3 cell = grid.CellSizeWorld;
            Vector3 origin = grid.ToWorld(new GridCoord(0, 0));

            Handles.color = new Color(1f, 1f, 1f, 0.2f);

            for (int x = 0; x <= cols; x++)
            {
                Vector3 a = origin + new Vector3(cell.x * x, 0f, 0f);
                Vector3 b = a + new Vector3(0f, cell.y * rows, 0f);
                Handles.DrawLine(a, b);
            }

            for (int y = 0; y <= rows; y++)
            {
                Vector3 a = origin + new Vector3(0f, cell.y * y, 0f);
                Vector3 b = a + new Vector3(cell.x * cols, 0f, 0f);
                Handles.DrawLine(a, b);
            }
        }

        private static GridCoord ClosestCell(WorldGridView grid, Vector3 world)
        {
            int cols = grid.Columns;
            int rows = grid.Rows;

            float best = float.MaxValue;
            GridCoord bestCoord = new GridCoord(0, 0);

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    GridCoord c = new GridCoord(x, y);
                    Vector3 center = grid.ToWorldCenter(c);
                    float d = (center - world).sqrMagnitude;

                    if (d >= best)
                    {
                        continue;
                    }

                    best = d;
                    bestCoord = c;
                }
            }

            return bestCoord;
        }

        private static Vector3 MouseToWorldOnPlane(Vector2 mouse, SceneView sv, float targetZ)
        {
            Ray r = HandleUtility.GUIPointToWorldRay(mouse);
            float denom = Mathf.Abs(r.direction.z);
            float t = denom < PlaneEpsilon ? 0f : (targetZ - r.origin.z) / r.direction.z;
            return r.origin + r.direction * t;
        }
    }
}
#endif
