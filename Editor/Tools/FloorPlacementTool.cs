using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Tool for placing floor/ceiling polygons in the Scene view.
    /// Supports polygon vertex placement, area calculation, and click-near-start to close.
    /// </summary>
    public class FloorPlacementTool
    {
        private PhysFormModelerWindow _window;
        
        // Drawing state
        private bool _isDrawing = false;
        private List<Vector2> _vertices = new List<Vector2>();
        private Vector3 _previewVertex;
        
        // Settings
        private float _elevation = 0f;
        private FloorType _floorType = FloorType.Floor;
        private int _storyLevel = 0;
        private float _closeThreshold = 0.3f; // Distance to close polygon
        
        // Preview colors
        private readonly Color _vertexColor = new Color(0.2f, 1f, 0.4f, 1f);
        private readonly Color _edgeColor = new Color(0.2f, 0.8f, 1f, 0.8f);
        private readonly Color _fillColor = new Color(0.2f, 0.8f, 1f, 0.2f);
        private readonly Color _closeIndicator = new Color(1f, 0.8f, 0.2f, 1f);
        
        // Measurement style
        private GUIStyle _measurementStyle;
        
        public FloorPlacementTool(PhysFormModelerWindow window)
        {
            _window = window;
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Get mouse position on ground plane at current elevation
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane floorPlane = new Plane(Vector3.up, new Vector3(0, _elevation, 0));
            
            if (!floorPlane.Raycast(ray, out float distance))
                return;
            
            Vector3 mouseWorld = ray.GetPoint(distance);
            
            // Apply grid snap
            if (_window.Settings.SnapToGrid)
            {
                mouseWorld = SnapToGrid(mouseWorld, _window.Settings.GridSize);
            }
            
            _previewVertex = mouseWorld;
            
            // Check if near start (to close polygon)
            bool nearStart = _vertices.Count >= 3 && 
                             Vector2.Distance(new Vector2(mouseWorld.x, mouseWorld.z), _vertices[0]) < _closeThreshold;
            
            // Handle input
            HandleInput(e, mouseWorld, nearStart);
            
            // Draw preview
            DrawPreview(sceneView, nearStart);
            
            // Request repaint
            sceneView.Repaint();
        }
        
        private void HandleInput(Event e, Vector3 mouseWorld, bool nearStart)
        {
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0 && !e.alt)
                    {
                        if (nearStart && _vertices.Count >= 3)
                        {
                            // Close polygon and create floor
                            CreateFloor();
                            _vertices.Clear();
                            _isDrawing = false;
                        }
                        else
                        {
                            // Add vertex
                            _vertices.Add(new Vector2(mouseWorld.x, mouseWorld.z));
                            _isDrawing = true;
                        }
                        e.Use();
                    }
                    else if (e.button == 1)
                    {
                        // Remove last vertex or cancel
                        if (_vertices.Count > 0)
                        {
                            _vertices.RemoveAt(_vertices.Count - 1);
                            if (_vertices.Count == 0)
                            {
                                _isDrawing = false;
                            }
                        }
                        e.Use();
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
                        // Force close if we have enough vertices
                        if (_vertices.Count >= 3)
                        {
                            CreateFloor();
                            _vertices.Clear();
                            _isDrawing = false;
                        }
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.Backspace || e.keyCode == KeyCode.Delete)
                    {
                        // Remove last vertex
                        if (_vertices.Count > 0)
                        {
                            _vertices.RemoveAt(_vertices.Count - 1);
                            if (_vertices.Count == 0)
                            {
                                _isDrawing = false;
                            }
                        }
                        e.Use();
                    }
                    break;
            }
        }
        
        private void DrawPreview(SceneView sceneView, bool nearStart)
        {
            if (_vertices.Count == 0)
            {
                // Draw instruction at cursor
                Handles.color = _vertexColor;
                Handles.DrawSolidDisc(_previewVertex, Vector3.up, 0.1f);
                Handles.Label(_previewVertex + Vector3.up * 0.3f + Vector3.right * 0.2f, 
                    "Click to place first vertex", GetMeasurementStyle());
                return;
            }
            
            // Draw existing vertices and edges
            Handles.color = _edgeColor;
            
            for (int i = 0; i < _vertices.Count; i++)
            {
                Vector3 v1 = new Vector3(_vertices[i].x, _elevation, _vertices[i].y);
                
                // Draw vertex disc
                Handles.color = _vertexColor;
                Handles.DrawSolidDisc(v1, Vector3.up, 0.08f);
                
                // Draw vertex label
                Handles.Label(v1 + Vector3.up * 0.15f, $"V{i + 1}", GetMeasurementStyle());
                
                // Draw edge to next vertex
                if (i < _vertices.Count - 1)
                {
                    Vector3 v2 = new Vector3(_vertices[i + 1].x, _elevation, _vertices[i + 1].y);
                    Handles.color = _edgeColor;
                    Handles.DrawLine(v1, v2);
                    
                    // Draw edge length
                    if (_window.Settings.ShowMeasurements)
                    {
                        DrawEdgeMeasurement(v1, v2);
                    }
                }
            }
            
            // Draw preview edge from last vertex to cursor
            Vector3 lastVertex = new Vector3(_vertices[_vertices.Count - 1].x, _elevation, _vertices[_vertices.Count - 1].y);
            
            if (nearStart)
            {
                // Snap to start point and indicate closing
                Handles.color = _closeIndicator;
                Vector3 startVertex = new Vector3(_vertices[0].x, _elevation, _vertices[0].y);
                Handles.DrawLine(lastVertex, startVertex);
                Handles.DrawSolidDisc(startVertex, Vector3.up, 0.15f);
                Handles.Label(startVertex + Vector3.up * 0.4f, "Click to close", GetMeasurementStyle());
            }
            else
            {
                Handles.color = new Color(_edgeColor.r, _edgeColor.g, _edgeColor.b, 0.5f);
                Handles.DrawDottedLine(lastVertex, _previewVertex, 4f);
                
                Handles.color = _vertexColor * 0.7f;
                Handles.DrawWireDisc(_previewVertex, Vector3.up, 0.08f);
                
                // Show preview edge length
                if (_window.Settings.ShowMeasurements)
                {
                    float previewLength = Vector3.Distance(lastVertex, _previewVertex);
                    Vector3 midPoint = (lastVertex + _previewVertex) / 2f;
                    Handles.Label(midPoint + Vector3.up * 0.15f, $"{previewLength:F2}m", GetMeasurementStyle());
                }
            }
            
            // Draw closing edge preview (from last to first)
            if (_vertices.Count >= 3)
            {
                Vector3 firstVertex = new Vector3(_vertices[0].x, _elevation, _vertices[0].y);
                Handles.color = new Color(_edgeColor.r, _edgeColor.g, _edgeColor.b, 0.3f);
                Handles.DrawDottedLine(lastVertex, firstVertex, 4f);
            }
            
            // Draw filled polygon preview
            if (_vertices.Count >= 3)
            {
                DrawFilledPolygon();
                
                // Draw area
                float area = CalculatePolygonArea();
                Vector2 centroid = CalculateCentroid();
                Vector3 centroid3D = new Vector3(centroid.x, _elevation + 0.1f, centroid.y);
                
                Handles.Label(centroid3D, $"Area: {area:F2} m²", GetMeasurementStyle());
            }
        }
        
        private void DrawFilledPolygon()
        {
            if (_vertices.Count < 3) return;
            
            // Simple fan triangulation for preview
            Vector3[] points = new Vector3[_vertices.Count];
            for (int i = 0; i < _vertices.Count; i++)
            {
                points[i] = new Vector3(_vertices[i].x, _elevation, _vertices[i].y);
            }
            
            Handles.color = _fillColor;
            Handles.DrawAAConvexPolygon(points);
        }
        
        private void DrawEdgeMeasurement(Vector3 start, Vector3 end)
        {
            float length = Vector3.Distance(start, end);
            Vector3 midPoint = (start + end) / 2f;
            Vector3 dir = (end - start).normalized;
            Vector3 offset = Vector3.Cross(dir, Vector3.up) * 0.15f;
            
            Handles.Label(midPoint + offset + Vector3.up * 0.1f, $"{length:F2}m", GetMeasurementStyle());
        }
        
        private GUIStyle GetMeasurementStyle()
        {
            if (_measurementStyle == null)
            {
                _measurementStyle = new GUIStyle(GUI.skin.label)
                {
                    normal = { textColor = Color.white },
                    fontSize = 11,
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
        
        private float CalculatePolygonArea()
        {
            if (_vertices.Count < 3) return 0f;
            
            float area = 0f;
            int j = _vertices.Count - 1;
            
            for (int i = 0; i < _vertices.Count; i++)
            {
                area += (_vertices[j].x + _vertices[i].x) * (_vertices[j].y - _vertices[i].y);
                j = i;
            }
            
            return Mathf.Abs(area / 2f);
        }
        
        private Vector2 CalculateCentroid()
        {
            if (_vertices.Count == 0) return Vector2.zero;
            
            Vector2 centroid = Vector2.zero;
            foreach (var v in _vertices)
            {
                centroid += v;
            }
            return centroid / _vertices.Count;
        }
        
        private void CreateFloor()
        {
            if (_vertices.Count < 3)
            {
                Debug.LogWarning("[PhysForm] Floor requires at least 3 vertices");
                return;
            }
            
            // Find or create container
            Transform container = FindFloorContainer();
            
            // Create floor object
            GameObject floorObj = new GameObject($"Floor_{System.Guid.NewGuid().ToString().Substring(0, 8)}");
            floorObj.transform.SetParent(container);
            floorObj.transform.position = Vector3.zero;
            
            // Add components
            var floor = floorObj.AddComponent<PhysFormFloor>();
            var material = floorObj.AddComponent<PhysFormMaterial>();
            var meshFilter = floorObj.AddComponent<MeshFilter>();
            var meshRenderer = floorObj.AddComponent<MeshRenderer>();
            var meshCollider = floorObj.AddComponent<MeshCollider>();
            
            // Configure floor using serialized properties
            var so = new SerializedObject(floor);
            
            var verticesProp = so.FindProperty("vertices");
            verticesProp.ClearArray();
            for (int i = 0; i < _vertices.Count; i++)
            {
                verticesProp.InsertArrayElementAtIndex(i);
                verticesProp.GetArrayElementAtIndex(i).vector2Value = _vertices[i];
            }
            
            so.FindProperty("elevation").floatValue = _elevation;
            so.FindProperty("thickness").floatValue = _window.Settings.FloorThickness;
            so.FindProperty("floorType").enumValueIndex = (int)_floorType;
            so.FindProperty("storyLevel").intValue = _storyLevel;
            so.FindProperty("floorId").stringValue = System.Guid.NewGuid().ToString();
            
            so.ApplyModifiedPropertiesWithoutUndo();
            
            // Regenerate mesh
            floor.RegenerateMesh();
            
            // Apply material
            if (_window.MaterialLibrary != null && _window.SelectedMaterial != null)
            {
                material.SetMaterial(_window.MaterialLibrary, _window.SelectedMaterial.id);
                
                var unityMat = new Material(Shader.Find("Standard"));
                unityMat.color = _window.SelectedMaterial.editorColor;
                meshRenderer.sharedMaterial = unityMat;
            }
            else
            {
                var defaultMat = new Material(Shader.Find("Standard"));
                defaultMat.color = new Color(0.7f, 0.7f, 0.7f);
                meshRenderer.sharedMaterial = defaultMat;
            }
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(floorObj, "Create Floor");
            
            // Select the new floor
            Selection.activeGameObject = floorObj;
            
            float area = CalculatePolygonArea();
            Debug.Log($"[PhysForm] Created {_floorType}: {area:F2}m² at elevation {_elevation:F2}m");
        }
        
        private Transform FindFloorContainer()
        {
            var building = Object.FindFirstObjectByType<PhysFormBuilding>();
            if (building != null)
            {
                var floors = building.transform.Find("Floors");
                if (floors != null) return floors;
                
                var container = new GameObject("Floors");
                container.transform.SetParent(building.transform);
                return container.transform;
            }
            
            var existingContainer = GameObject.Find("PhysForm Floors");
            if (existingContainer != null) return existingContainer.transform;
            
            var newContainer = new GameObject("PhysForm Floors");
            Undo.RegisterCreatedObjectUndo(newContainer, "Create Floor Container");
            return newContainer.transform;
        }
        
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Floor Placement Tool\n\n" +
                "• Click to place vertices\n" +
                "• Click near start point to close polygon\n" +
                "• Press Enter to force-close\n" +
                "• Right-click to remove last vertex\n" +
                "• Esc to cancel",
                MessageType.Info);
            
            GUILayout.Space(5);
            
            _elevation = EditorGUILayout.FloatField("Elevation (m)", _elevation);
            _floorType = (FloorType)EditorGUILayout.EnumPopup("Floor Type", _floorType);
            _storyLevel = EditorGUILayout.IntField("Story Level", _storyLevel);
            _closeThreshold = EditorGUILayout.Slider("Close Threshold", _closeThreshold, 0.1f, 1f);
            
            GUILayout.Space(5);
            
            if (_vertices.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Status", $"{_vertices.Count} vertices placed", EditorStyles.boldLabel);
                
                if (_vertices.Count >= 3)
                {
                    float area = CalculatePolygonArea();
                    EditorGUILayout.LabelField("Preview Area", $"{area:F2} m²");
                    float perimeter = CalculatePerimeter();
                    EditorGUILayout.LabelField("Perimeter", $"{perimeter:F2} m");
                }
            }
            
            GUILayout.Space(10);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Undo Vertex") && _vertices.Count > 0)
            {
                _vertices.RemoveAt(_vertices.Count - 1);
                if (_vertices.Count == 0) _isDrawing = false;
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Clear All"))
            {
                Cancel();
            }
            EditorGUILayout.EndHorizontal();
        }
        
        private float CalculatePerimeter()
        {
            if (_vertices.Count < 2) return 0f;
            
            float perimeter = 0f;
            for (int i = 0; i < _vertices.Count; i++)
            {
                int next = (i + 1) % _vertices.Count;
                perimeter += Vector2.Distance(_vertices[i], _vertices[next]);
            }
            return perimeter;
        }
        
        public void Cancel()
        {
            _vertices.Clear();
            _isDrawing = false;
            SceneView.RepaintAll();
        }
        
        public void Cleanup()
        {
            Cancel();
        }
    }
}
