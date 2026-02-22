using System;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Editor.Tools;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// Editor status bar for PhysForm modeler.
    /// Shows current tool, selection info, coordinates, and mode indicators.
    /// </summary>
    public class StatusBar : EditorWindow
    {
        #region Fields
        
        private static StatusBar instance;
        
        // Status information
        private string currentTool = "Select";
        private string selectionInfo = "";
        private Vector3 cursorPosition;
        private string modeIndicator = "Ready";
        private MessageType messageType = MessageType.None;
        private string statusMessage = "";
        private float statusMessageTime;
        private const float STATUS_MESSAGE_DURATION = 3f;
        
        // Grid settings
        private bool showGrid = true;
        private float gridSize = 0.125f;  // PhysForm standard
        private bool snapToGrid = true;
        
        // Style caches
        private GUIStyle toolButtonStyle;
        private GUIStyle statusLabelStyle;
        private GUIStyle coordLabelStyle;
        
        #endregion
        
        #region Window Management
        
        [MenuItem("PhysForm/Status Bar", false, 51)]
        public static void ShowWindow()
        {
            instance = GetWindow<StatusBar>("Status");
            instance.minSize = new Vector2(500, 32);
            instance.maxSize = new Vector2(4000, 32);
            instance.Show();
        }
        
        public static StatusBar Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = GetWindow<StatusBar>("Status", false);
                }
                return instance;
            }
        }
        
        #endregion
        
        #region Public API
        
        /// <summary>
        /// Sets the current tool name.
        /// </summary>
        public static void SetTool(string toolName)
        {
            if (Instance != null)
            {
                Instance.currentTool = toolName;
                Instance.Repaint();
            }
        }
        
        /// <summary>
        /// Sets the selection info text.
        /// </summary>
        public static void SetSelectionInfo(string info)
        {
            if (Instance != null)
            {
                Instance.selectionInfo = info;
                Instance.Repaint();
            }
        }
        
        /// <summary>
        /// Updates the cursor position display.
        /// </summary>
        public static void SetCursorPosition(Vector3 position)
        {
            if (Instance != null)
            {
                Instance.cursorPosition = position;
                Instance.Repaint();
            }
        }
        
        /// <summary>
        /// Sets the mode indicator text.
        /// </summary>
        public static void SetMode(string mode)
        {
            if (Instance != null)
            {
                Instance.modeIndicator = mode;
                Instance.Repaint();
            }
        }
        
        /// <summary>
        /// Shows a temporary status message.
        /// </summary>
        public static void ShowMessage(string message, MessageType type = MessageType.Info)
        {
            if (Instance != null)
            {
                Instance.statusMessage = message;
                Instance.messageType = type;
                Instance.statusMessageTime = Time.realtimeSinceStartup;
                Instance.Repaint();
            }
        }
        
        /// <summary>
        /// Gets the current grid size.
        /// </summary>
        public static float GridSize => Instance?.gridSize ?? 0.125f;
        
        /// <summary>
        /// Gets whether snap to grid is enabled.
        /// </summary>
        public static bool SnapToGrid => Instance?.snapToGrid ?? true;
        
        /// <summary>
        /// Snaps a position to the grid.
        /// </summary>
        public static Vector3 SnapPosition(Vector3 position)
        {
            if (!SnapToGrid) return position;
            
            float grid = GridSize;
            return new Vector3(
                Mathf.Round(position.x / grid) * grid,
                Mathf.Round(position.y / grid) * grid,
                Mathf.Round(position.z / grid) * grid
            );
        }
        
        #endregion
        
        #region Unity Callbacks
        
        private void OnEnable()
        {
            instance = this;
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += OnSelectionChanged;
            UpdateSelectionInfo();
        }
        
        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            Selection.selectionChanged -= OnSelectionChanged;
        }
        
        private void OnGUI()
        {
            InitStyles();
            
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            
            DrawToolIndicator();
            DrawSeparator();
            DrawModeIndicator();
            DrawSeparator();
            DrawSelectionInfo();
            
            GUILayout.FlexibleSpace();
            
            DrawStatusMessage();
            DrawCoordinates();
            DrawSeparator();
            DrawGridControls();
            
            EditorGUILayout.EndHorizontal();
        }
        
        #endregion
        
        #region Drawing
        
        private void InitStyles()
        {
            if (toolButtonStyle == null)
            {
                toolButtonStyle = new GUIStyle(EditorStyles.toolbarButton)
                {
                    fontStyle = FontStyle.Bold,
                    fixedWidth = 80
                };
            }
            
            if (statusLabelStyle == null)
            {
                statusLabelStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 11
                };
            }
            
            if (coordLabelStyle == null)
            {
                coordLabelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontSize = 10,
                    normal = { textColor = new Color(0.6f, 0.6f, 0.6f) }
                };
            }
        }
        
        private void DrawToolIndicator()
        {
            // Tool icon based on current tool
            Texture2D icon = GetToolIcon(currentTool);
            
            GUILayout.Label(new GUIContent(currentTool, icon), toolButtonStyle, GUILayout.Width(100));
        }
        
        private void DrawModeIndicator()
        {
            // Mode with color indicator
            Color modeColor = GetModeColor(modeIndicator);
            var style = new GUIStyle(statusLabelStyle);
            style.normal.textColor = modeColor;
            
            GUILayout.Label(modeIndicator, style, GUILayout.Width(80));
        }
        
        private void DrawSelectionInfo()
        {
            if (!string.IsNullOrEmpty(selectionInfo))
            {
                GUILayout.Label(selectionInfo, statusLabelStyle, GUILayout.Width(200));
            }
        }
        
        private void DrawStatusMessage()
        {
            // Show temporary message if recent
            if (!string.IsNullOrEmpty(statusMessage) &&
                Time.realtimeSinceStartup - statusMessageTime < STATUS_MESSAGE_DURATION)
            {
                Color color = messageType switch
                {
                    MessageType.Warning => new Color(1f, 0.8f, 0.2f),
                    MessageType.Error => new Color(1f, 0.4f, 0.4f),
                    MessageType.Info => new Color(0.4f, 0.8f, 1f),
                    _ => Color.white
                };
                
                var style = new GUIStyle(statusLabelStyle);
                style.normal.textColor = color;
                
                GUILayout.Label(statusMessage, style, GUILayout.MinWidth(150));
            }
        }
        
        private void DrawCoordinates()
        {
            string coords = $"X:{cursorPosition.x:F3} Y:{cursorPosition.y:F3} Z:{cursorPosition.z:F3}";
            GUILayout.Label(coords, coordLabelStyle, GUILayout.Width(180));
        }
        
        private void DrawGridControls()
        {
            // Grid toggle
            showGrid = GUILayout.Toggle(showGrid, "Grid", EditorStyles.toolbarButton, GUILayout.Width(40));
            
            // Grid size
            EditorGUI.BeginChangeCheck();
            gridSize = EditorGUILayout.FloatField(gridSize, GUILayout.Width(45));
            if (EditorGUI.EndChangeCheck())
            {
                gridSize = Mathf.Max(0.001f, gridSize);
                SceneView.RepaintAll();
            }
            
            GUILayout.Label("m", GUILayout.Width(15));
            
            // Snap toggle
            snapToGrid = GUILayout.Toggle(snapToGrid, "Snap", EditorStyles.toolbarButton, GUILayout.Width(40));
        }
        
        private void DrawSeparator()
        {
            GUILayout.Label("|", EditorStyles.miniLabel, GUILayout.Width(10));
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnSceneGUI(SceneView sceneView)
        {
            // Update cursor position from mouse
            Event e = Event.current;
            if (e != null)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
                
                if (groundPlane.Raycast(ray, out float distance))
                {
                    Vector3 hitPoint = ray.GetPoint(distance);
                    if (snapToGrid)
                    {
                        hitPoint = SnapPosition(hitPoint);
                    }
                    cursorPosition = hitPoint;
                }
            }
            
            // Draw grid if enabled
            if (showGrid)
            {
                DrawGrid(sceneView);
            }
            
            Repaint();
        }
        
        private void OnSelectionChanged()
        {
            UpdateSelectionInfo();
            Repaint();
        }
        
        private void UpdateSelectionInfo()
        {
            var selection = Selection.gameObjects;
            
            if (selection == null || selection.Length == 0)
            {
                selectionInfo = "Nothing selected";
                return;
            }
            
            if (selection.Length == 1)
            {
                var go = selection[0];
                
                // Determine element type
                if (go.TryGetComponent<PhysFormBuilding>(out var building))
                {
                    selectionInfo = $"Building: {building.BuildingName}";
                }
                else if (go.TryGetComponent<PhysFormWall>(out var wall))
                {
                    selectionInfo = $"Wall: {wall.Length:F2}m × {wall.Height:F2}m";
                }
                else if (go.TryGetComponent<PhysFormFloor>(out var floor))
                {
                    selectionInfo = $"Floor (Level {floor.FloorLevel})";
                }
                else if (go.TryGetComponent<PhysFormOpening>(out var opening))
                {
                    string type = opening.Type == OpeningType.Door ? "Door" : "Window";
                    selectionInfo = $"{type}: {opening.Width:F2}m × {opening.Height:F2}m";
                }
                else if (go.TryGetComponent<PhysFormStair>(out var stair))
                {
                    selectionInfo = $"Stair: {stair.stairData.numSteps} steps";
                }
                else if (go.TryGetComponent<Room>(out var room))
                {
                    selectionInfo = $"Room: {room.roomType} ({room.area:F1}m²)";
                }
                else
                {
                    selectionInfo = go.name;
                }
            }
            else
            {
                selectionInfo = $"{selection.Length} objects selected";
            }
        }
        
        #endregion
        
        #region Grid Drawing
        
        private void DrawGrid(SceneView sceneView)
        {
            // Calculate visible grid bounds based on camera
            var cam = sceneView.camera;
            Vector3 center = cam.transform.position;
            center.y = 0;
            
            float viewSize = Mathf.Max(20f, cam.orthographicSize * 2);
            int gridLines = Mathf.CeilToInt(viewSize / gridSize);
            gridLines = Mathf.Min(gridLines, 200);  // Limit for performance
            
            Handles.color = new Color(0.5f, 0.5f, 0.5f, 0.2f);
            
            float halfSize = gridLines * gridSize / 2;
            Vector3 gridCenter = SnapPosition(center);
            
            // Draw grid lines
            for (int i = -gridLines / 2; i <= gridLines / 2; i++)
            {
                float offset = i * gridSize;
                
                // X lines
                Vector3 startX = gridCenter + new Vector3(-halfSize, 0, offset);
                Vector3 endX = gridCenter + new Vector3(halfSize, 0, offset);
                Handles.DrawLine(startX, endX);
                
                // Z lines
                Vector3 startZ = gridCenter + new Vector3(offset, 0, -halfSize);
                Vector3 endZ = gridCenter + new Vector3(offset, 0, halfSize);
                Handles.DrawLine(startZ, endZ);
            }
            
            // Draw origin lines
            Handles.color = new Color(0.8f, 0.2f, 0.2f, 0.5f);  // X axis
            Handles.DrawLine(new Vector3(-halfSize, 0, 0), new Vector3(halfSize, 0, 0));
            
            Handles.color = new Color(0.2f, 0.2f, 0.8f, 0.5f);  // Z axis
            Handles.DrawLine(new Vector3(0, 0, -halfSize), new Vector3(0, 0, halfSize));
        }
        
        #endregion
        
        #region Helpers
        
        private Texture2D GetToolIcon(string toolName)
        {
            return toolName.ToLowerInvariant() switch
            {
                "select" => EditorGUIUtility.IconContent("d_SceneViewTools").image as Texture2D,
                "draw" or "wall" => EditorGUIUtility.IconContent("Grid.BoxTool").image as Texture2D,
                "room" => EditorGUIUtility.IconContent("Grid.FillTool").image as Texture2D,
                "stair" => EditorGUIUtility.IconContent("UpArrow").image as Texture2D,
                "opening" => EditorGUIUtility.IconContent("View Icon").image as Texture2D,
                "measure" => EditorGUIUtility.IconContent("ViewOptions").image as Texture2D,
                "floor" => EditorGUIUtility.IconContent("HorizontalSplit").image as Texture2D,
                _ => EditorGUIUtility.IconContent("d_Tool Icon").image as Texture2D
            };
        }
        
        private Color GetModeColor(string mode)
        {
            return mode.ToLowerInvariant() switch
            {
                "drawing" => new Color(0.2f, 0.8f, 0.2f),
                "editing" => new Color(0.8f, 0.8f, 0.2f),
                "measuring" => new Color(0.2f, 0.6f, 0.8f),
                "ready" => new Color(0.6f, 0.6f, 0.6f),
                "error" => new Color(0.8f, 0.2f, 0.2f),
                _ => Color.white
            };
        }
        
        #endregion
    }
    
    /// <summary>
    /// Status bar integration for PhysForm tools.
    /// Add to tool classes for automatic status updates.
    /// </summary>
    public static class StatusBarIntegration
    {
        /// <summary>
        /// Reports tool activation to status bar.
        /// </summary>
        public static void ActivateTool(string toolName)
        {
            StatusBar.SetTool(toolName);
            StatusBar.SetMode("Ready");
        }
        
        /// <summary>
        /// Reports drawing mode start.
        /// </summary>
        public static void StartDrawing()
        {
            StatusBar.SetMode("Drawing");
        }
        
        /// <summary>
        /// Reports drawing mode end.
        /// </summary>
        public static void EndDrawing()
        {
            StatusBar.SetMode("Ready");
        }
        
        /// <summary>
        /// Reports edit mode.
        /// </summary>
        public static void StartEditing()
        {
            StatusBar.SetMode("Editing");
        }
        
        /// <summary>
        /// Reports measurement mode.
        /// </summary>
        public static void StartMeasuring()
        {
            StatusBar.SetMode("Measuring");
        }
        
        /// <summary>
        /// Reports a hint/tip to the user.
        /// </summary>
        public static void ShowHint(string hint)
        {
            StatusBar.ShowMessage(hint, MessageType.Info);
        }
        
        /// <summary>
        /// Reports a warning.
        /// </summary>
        public static void ShowWarning(string warning)
        {
            StatusBar.ShowMessage(warning, MessageType.Warning);
        }
        
        /// <summary>
        /// Reports an error.
        /// </summary>
        public static void ShowError(string error)
        {
            StatusBar.ShowMessage(error, MessageType.Error);
            StatusBar.SetMode("Error");
        }
    }
}
