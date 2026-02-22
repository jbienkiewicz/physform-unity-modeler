using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Tool for drawing walls in the Scene view.
    /// Supports click-to-place start/end points, preview, grid snap, and orthogonal mode.
    /// </summary>
    public class WallDrawingTool
    {
        private PhysFormModelerWindow _window;
        
        // Drawing state
        private bool _isDrawing = false;
        private Vector3 _startPoint;
        private Vector3 _endPoint;
        private Vector3 _previewEnd;
        
        // Chain mode
        private bool _chainMode = true;
        private Vector3? _lastEndPoint = null;
        
        // Preview colors
        private readonly Color _previewColor = new Color(0.2f, 0.8f, 1f, 0.8f);
        private readonly Color _validColor = new Color(0.2f, 1f, 0.4f, 0.8f);
        private readonly Color _invalidColor = new Color(1f, 0.3f, 0.2f, 0.8f);
        
        // Measurement display
        private GUIStyle _measurementStyle;
        
        public WallDrawingTool(PhysFormModelerWindow window)
        {
            _window = window;
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Get mouse position on ground plane
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            
            if (!groundPlane.Raycast(ray, out float distance))
                return;
            
            Vector3 mouseWorld = ray.GetPoint(distance);
            
            // Apply grid snap
            if (_window.Settings.SnapToGrid)
            {
                mouseWorld = SnapToGrid(mouseWorld, _window.Settings.GridSize);
            }
            
            // Apply orthogonal constraint
            if (_isDrawing && _window.Settings.OrthogonalMode)
            {
                mouseWorld = ApplyOrthogonal(_startPoint, mouseWorld);
            }
            
            _previewEnd = mouseWorld;
            
            // Handle input
            HandleInput(e, mouseWorld);
            
            // Draw preview
            DrawPreview(sceneView);
            
            // Request repaint
            sceneView.Repaint();
        }
        
        private void HandleInput(Event e, Vector3 mouseWorld)
        {
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0 && !e.alt)
                    {
                        if (!_isDrawing)
                        {
                            // Start drawing
                            _startPoint = _lastEndPoint ?? mouseWorld;
                            _isDrawing = true;
                            e.Use();
                        }
                        else
                        {
                            // Finish wall
                            _endPoint = mouseWorld;
                            CreateWall();
                            
                            if (_chainMode)
                            {
                                _lastEndPoint = _endPoint;
                                _startPoint = _endPoint;
                            }
                            else
                            {
                                _isDrawing = false;
                                _lastEndPoint = null;
                            }
                            e.Use();
                        }
                    }
                    else if (e.button == 1)
                    {
                        // Cancel or end chain
                        if (_isDrawing)
                        {
                            _isDrawing = false;
                            _lastEndPoint = null;
                            e.Use();
                        }
                    }
                    break;
                    
                case EventType.KeyDown:
                    if (e.keyCode == KeyCode.Escape)
                    {
                        Cancel();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                    {
                        // End chain mode
                        _isDrawing = false;
                        _lastEndPoint = null;
                        e.Use();
                    }
                    break;
            }
        }
        
        private void DrawPreview(SceneView sceneView)
        {
            // Draw start point indicator
            if (_lastEndPoint.HasValue && !_isDrawing)
            {
                Handles.color = _validColor;
                Handles.DrawSolidDisc(_lastEndPoint.Value, Vector3.up, 0.1f);
                Handles.Label(_lastEndPoint.Value + Vector3.up * 0.3f, "Click to continue\nRight-click to end", GetMeasurementStyle());
            }
            
            if (!_isDrawing) return;
            
            float wallHeight = _window.Settings.WallHeight;
            float wallThickness = _window.Settings.WallThickness;
            
            Vector3 start = _startPoint;
            Vector3 end = _previewEnd;
            Vector3 up = Vector3.up * wallHeight;
            
            // Calculate wall direction and normal
            Vector3 dir = (end - start).normalized;
            Vector3 normal = Vector3.Cross(dir, Vector3.up).normalized;
            Vector3 halfThick = normal * (wallThickness / 2f);
            
            float length = Vector3.Distance(start, end);
            
            // Determine if valid
            bool isValid = length >= 0.1f;
            Handles.color = isValid ? _previewColor : _invalidColor;
            
            // Draw wall outline
            Vector3[] frontBottom = { start - halfThick, end - halfThick };
            Vector3[] frontTop = { start - halfThick + up, end - halfThick + up };
            Vector3[] backBottom = { start + halfThick, end + halfThick };
            Vector3[] backTop = { start + halfThick + up, end + halfThick + up };
            
            // Front face
            Handles.DrawLine(frontBottom[0], frontBottom[1]);
            Handles.DrawLine(frontTop[0], frontTop[1]);
            Handles.DrawLine(frontBottom[0], frontTop[0]);
            Handles.DrawLine(frontBottom[1], frontTop[1]);
            
            // Back face
            Handles.DrawLine(backBottom[0], backBottom[1]);
            Handles.DrawLine(backTop[0], backTop[1]);
            Handles.DrawLine(backBottom[0], backTop[0]);
            Handles.DrawLine(backBottom[1], backTop[1]);
            
            // Connecting lines
            Handles.DrawLine(frontBottom[0], backBottom[0]);
            Handles.DrawLine(frontBottom[1], backBottom[1]);
            Handles.DrawLine(frontTop[0], backTop[0]);
            Handles.DrawLine(frontTop[1], backTop[1]);
            
            // Draw filled preview with transparency
            Color fillColor = Handles.color;
            fillColor.a = 0.2f;
            Handles.color = fillColor;
            
            Handles.DrawAAConvexPolygon(
                frontBottom[0], frontBottom[1], frontTop[1], frontTop[0]);
            
            // Draw measurement
            if (_window.Settings.ShowMeasurements && length > 0.01f)
            {
                DrawMeasurement(start, end, length);
            }
            
            // Draw start/end indicators
            Handles.color = _validColor;
            Handles.DrawSolidDisc(start, Vector3.up, 0.08f);
            
            Handles.color = isValid ? _validColor : _invalidColor;
            Handles.DrawSolidDisc(end, Vector3.up, 0.08f);
        }
        
        private void DrawMeasurement(Vector3 start, Vector3 end, float length)
        {
            Vector3 midPoint = (start + end) / 2f;
            Vector3 dir = (end - start).normalized;
            Vector3 offset = Vector3.Cross(dir, Vector3.up) * 0.3f;
            
            string text = $"{length:F2}m";
            
            Handles.Label(midPoint + offset + Vector3.up * 0.2f, text, GetMeasurementStyle());
            
            // Draw measurement lines
            Handles.color = Color.white;
            Handles.DrawLine(start + offset * 0.8f, start + offset * 1.2f);
            Handles.DrawLine(end + offset * 0.8f, end + offset * 1.2f);
            Handles.DrawDottedLine(start + offset, end + offset, 2f);
        }
        
        private GUIStyle GetMeasurementStyle()
        {
            if (_measurementStyle == null)
            {
                _measurementStyle = new GUIStyle(GUI.skin.label)
                {
                    normal = { textColor = Color.white },
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }
            return _measurementStyle;
        }
        
        private Vector3 SnapToGrid(Vector3 point, float gridSize)
        {
            return new Vector3(
                Mathf.Round(point.x / gridSize) * gridSize,
                point.y,
                Mathf.Round(point.z / gridSize) * gridSize
            );
        }
        
        private Vector3 ApplyOrthogonal(Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            
            // Determine dominant axis
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.z))
            {
                // Horizontal (X-axis) wall
                return new Vector3(end.x, start.y, start.z);
            }
            else
            {
                // Vertical (Z-axis) wall
                return new Vector3(start.x, start.y, end.z);
            }
        }
        
        private void CreateWall()
        {
            float length = Vector3.Distance(_startPoint, _endPoint);
            if (length < 0.1f)
            {
                Debug.LogWarning("[PhysForm] Wall too short, minimum length is 0.1m");
                return;
            }
            
            // Find or create container
            Transform container = FindWallContainer();
            
            // Create wall object
            GameObject wallObj = new GameObject($"Wall_{System.Guid.NewGuid().ToString().Substring(0, 8)}");
            wallObj.transform.SetParent(container);
            wallObj.transform.position = Vector3.zero;
            
            // Add components
            var wall = wallObj.AddComponent<PhysFormWall>();
            var material = wallObj.AddComponent<PhysFormMaterial>();
            var meshFilter = wallObj.AddComponent<MeshFilter>();
            var meshRenderer = wallObj.AddComponent<MeshRenderer>();
            var meshCollider = wallObj.AddComponent<MeshCollider>();
            
            // Configure wall
            wall.SetGeometry(_startPoint, _endPoint, _window.Settings.WallHeight, _window.Settings.WallThickness);
            
            // Apply material
            if (_window.MaterialLibrary != null && _window.SelectedMaterial != null)
            {
                material.SetMaterial(_window.MaterialLibrary, _window.SelectedMaterial.id);
                
                // Create default Unity material with color
                var unityMat = new Material(Shader.Find("Standard"));
                unityMat.color = _window.SelectedMaterial.editorColor;
                meshRenderer.sharedMaterial = unityMat;
            }
            else
            {
                var defaultMat = new Material(Shader.Find("Standard"));
                defaultMat.color = Color.gray;
                meshRenderer.sharedMaterial = defaultMat;
            }
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(wallObj, "Create Wall");
            
            // Select the new wall
            Selection.activeGameObject = wallObj;
            
            Debug.Log($"[PhysForm] Created wall: {length:F2}m long, {_window.Settings.WallHeight:F2}m high");
        }
        
        private Transform FindWallContainer()
        {
            // Look for existing building
            var building = Object.FindFirstObjectByType<PhysFormBuilding>();
            if (building != null)
            {
                var walls = building.transform.Find("Walls");
                if (walls != null) return walls;
                
                // Create walls container
                var container = new GameObject("Walls");
                container.transform.SetParent(building.transform);
                return container.transform;
            }
            
            // No building, create standalone container
            var existingContainer = GameObject.Find("PhysForm Walls");
            if (existingContainer != null) return existingContainer.transform;
            
            var newContainer = new GameObject("PhysForm Walls");
            Undo.RegisterCreatedObjectUndo(newContainer, "Create Wall Container");
            return newContainer.transform;
        }
        
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Wall Drawing Tool\n\n" +
                "• Click to set start point\n" +
                "• Click again to place wall\n" +
                "• Chain mode continues from last endpoint\n" +
                "• Press Enter to end chain\n" +
                "• Right-click or Esc to cancel",
                MessageType.Info);
            
            GUILayout.Space(5);
            
            _chainMode = EditorGUILayout.Toggle("Chain Mode", _chainMode);
            
            if (_isDrawing)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Status", "Drawing wall...", EditorStyles.boldLabel);
                
                float previewLength = Vector3.Distance(_startPoint, _previewEnd);
                EditorGUILayout.LabelField("Length", $"{previewLength:F2}m");
            }
            else if (_lastEndPoint.HasValue && _chainMode)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Status", "Continue chain or press Enter", EditorStyles.boldLabel);
            }
            
            GUILayout.Space(10);
            
            if (GUILayout.Button("Reset"))
            {
                Cancel();
            }
        }
        
        public void Cancel()
        {
            _isDrawing = false;
            _lastEndPoint = null;
            SceneView.RepaintAll();
        }
        
        public void Cleanup()
        {
            Cancel();
        }
    }
}
