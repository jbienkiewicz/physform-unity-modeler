using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Tool for drawing room boundaries by clicking polygon vertices.
    /// </summary>
    public class RoomTool
    {
        private PhysFormModelerWindow modeler;
        
        // Drawing state
        private List<Vector3> currentPolygon = new List<Vector3>();
        private Vector3 previewPoint;
        private bool isDrawing;
        private bool previewValid;
        
        // Room settings
        private RoomType roomType = RoomType.Office;
        private string roomName = "New Room";
        private float roomHeight = 2.7f;
        private bool autoClosePolygon = true;
        private float closeThreshold = 0.5f;
        
        // Colors
        private static readonly Color PolygonColor = new Color(0.2f, 0.8f, 0.4f, 0.8f);
        private static readonly Color PreviewColor = new Color(0.2f, 0.8f, 0.4f, 0.4f);
        private static readonly Color CloseIndicatorColor = Color.yellow;
        
        public bool IsDrawing => isDrawing;
        
        public RoomTool(PhysFormModelerWindow modeler)
        {
            this.modeler = modeler;
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Get mouse position on ground plane
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            
            if (groundPlane.Raycast(ray, out float distance))
            {
                previewPoint = ray.GetPoint(distance);
                previewValid = true;
                
                // Snap to grid if enabled
                if (modeler.Settings.SnapToGrid)
                {
                    previewPoint = SnapToGrid(previewPoint, modeler.Settings.GridSize);
                }
            }
            else
            {
                previewValid = false;
            }
            
            // Handle input
            if (e.type == EventType.MouseDown && e.button == 0 && previewValid)
            {
                HandleClick(e);
            }
            else if (e.type == EventType.KeyDown)
            {
                HandleKeyDown(e);
            }
            
            // Draw visualization
            DrawCurrentPolygon();
            DrawPreview();
            DrawUI();
            
            // Keep focus
            if (isDrawing)
            {
                HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            }
            
            sceneView.Repaint();
        }
        
        private void HandleClick(Event e)
        {
            // Check if we should close the polygon
            if (currentPolygon.Count >= 3 && autoClosePolygon)
            {
                float distToFirst = Vector3.Distance(previewPoint, currentPolygon[0]);
                if (distToFirst < closeThreshold)
                {
                    FinishRoom();
                    e.Use();
                    return;
                }
            }
            
            // Add point to polygon
            currentPolygon.Add(previewPoint);
            isDrawing = true;
            e.Use();
        }
        
        private void HandleKeyDown(Event e)
        {
            switch (e.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (currentPolygon.Count >= 3)
                    {
                        FinishRoom();
                        e.Use();
                    }
                    break;
                    
                case KeyCode.Escape:
                    Cancel();
                    e.Use();
                    break;
                    
                case KeyCode.Backspace:
                case KeyCode.Delete:
                    if (currentPolygon.Count > 0)
                    {
                        currentPolygon.RemoveAt(currentPolygon.Count - 1);
                        if (currentPolygon.Count == 0)
                        {
                            isDrawing = false;
                        }
                        e.Use();
                    }
                    break;
            }
        }
        
        private void DrawCurrentPolygon()
        {
            if (currentPolygon.Count == 0) return;
            
            Handles.color = PolygonColor;
            
            // Draw edges
            for (int i = 0; i < currentPolygon.Count - 1; i++)
            {
                Handles.DrawLine(currentPolygon[i], currentPolygon[i + 1]);
                
                // Draw vertical lines to show height
                Handles.DrawLine(currentPolygon[i], currentPolygon[i] + Vector3.up * roomHeight);
            }
            
            // Draw last vertical
            var last = currentPolygon[currentPolygon.Count - 1];
            Handles.DrawLine(last, last + Vector3.up * roomHeight);
            
            // Draw vertices
            for (int i = 0; i < currentPolygon.Count; i++)
            {
                float size = HandleUtility.GetHandleSize(currentPolygon[i]) * 0.08f;
                Handles.color = i == 0 ? CloseIndicatorColor : PolygonColor;
                Handles.DotHandleCap(0, currentPolygon[i], Quaternion.identity, size, EventType.Repaint);
                
                // Draw vertex number
                Handles.Label(currentPolygon[i] + Vector3.up * 0.2f, $"P{i}");
            }
            
            // Draw closing edge hint when close to first point
            if (currentPolygon.Count >= 3 && previewValid)
            {
                float distToFirst = Vector3.Distance(previewPoint, currentPolygon[0]);
                if (distToFirst < closeThreshold * 2)
                {
                    Handles.color = new Color(1f, 1f, 0f, Mathf.Lerp(0.8f, 0.2f, distToFirst / (closeThreshold * 2)));
                    Handles.DrawDottedLine(last, currentPolygon[0], 4f);
                }
            }
        }
        
        private void DrawPreview()
        {
            if (!previewValid || currentPolygon.Count == 0) return;
            
            var last = currentPolygon[currentPolygon.Count - 1];
            
            // Draw line to preview point
            Handles.color = PreviewColor;
            Handles.DrawDottedLine(last, previewPoint, 4f);
            
            // Draw preview point
            float size = HandleUtility.GetHandleSize(previewPoint) * 0.06f;
            Handles.DotHandleCap(0, previewPoint, Quaternion.identity, size, EventType.Repaint);
            
            // Draw area preview if polygon would be valid
            if (currentPolygon.Count >= 2)
            {
                var tempPoly = new List<Vector3>(currentPolygon) { previewPoint };
                float area = CalculatePolygonArea(tempPoly);
                
                var centroid = CalculateCentroid(tempPoly);
                Handles.Label(centroid, $"{area:F1} m²");
            }
        }
        
        private void DrawUI()
        {
            // Draw instructions in scene view
            Handles.BeginGUI();
            
            var rect = new Rect(10, 10, 280, 100);
            GUI.Box(rect, GUIContent.none);
            
            GUILayout.BeginArea(new Rect(15, 15, 270, 90));
            GUILayout.Label("Room Tool", EditorStyles.boldLabel);
            
            if (currentPolygon.Count == 0)
            {
                GUILayout.Label("Click to place first corner");
            }
            else if (currentPolygon.Count < 3)
            {
                GUILayout.Label($"Click to add points ({currentPolygon.Count}/3 minimum)");
            }
            else
            {
                GUILayout.Label($"Points: {currentPolygon.Count}");
                GUILayout.Label("Click near start to close, or press Enter");
            }
            
            GUILayout.Label($"Area: {CalculatePolygonArea(currentPolygon):F1} m²");
            
            GUILayout.EndArea();
            
            Handles.EndGUI();
        }
        
        /// <summary>
        /// Draws the tool settings UI in the modeler window.
        /// </summary>
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Click in the Scene view to place room corners.\n" +
                "• Click near the start point to close the polygon\n" +
                "• Press Enter to finish with current points\n" +
                "• Press Backspace to remove last point\n" +
                "• Press Escape to cancel",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            roomName = EditorGUILayout.TextField("Room Name", roomName);
            roomType = (RoomType)EditorGUILayout.EnumPopup("Room Type", roomType);
            roomHeight = EditorGUILayout.FloatField("Height (m)", roomHeight);
            autoClosePolygon = EditorGUILayout.Toggle("Auto-Close Polygon", autoClosePolygon);
            
            if (autoClosePolygon)
            {
                closeThreshold = EditorGUILayout.Slider("Close Threshold (m)", closeThreshold, 0.1f, 1.0f);
            }
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField($"Current Points: {currentPolygon.Count}");
            
            if (currentPolygon.Count >= 3)
            {
                EditorGUILayout.LabelField($"Area: {CalculatePolygonArea(currentPolygon):F1} m²");
                
                EditorGUILayout.Space();
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Finish Room"))
                {
                    FinishRoom();
                }
                if (GUILayout.Button("Cancel"))
                {
                    Cancel();
                }
                EditorGUILayout.EndHorizontal();
            }
            else if (currentPolygon.Count > 0)
            {
                if (GUILayout.Button("Cancel"))
                {
                    Cancel();
                }
            }
        }
        
        private void FinishRoom()
        {
            if (currentPolygon.Count < 3)
            {
                Debug.LogWarning("[RoomTool] Need at least 3 points to create a room");
                return;
            }
            
            // Find or create building
            var building = FindOrCreateBuilding();
            
            // Create room GameObject
            var roomGO = new GameObject(roomName);
            var room = roomGO.AddComponent<PhysFormRoom>();
            
            // Configure room
            room.roomData.name = roomName;
            room.roomData.roomType = roomType;
            room.roomData.height = roomHeight;
            room.roomData.polygon = new List<Vector3>(currentPolygon);
            room.roomData.elevation = currentPolygon[0].y;
            
            // Parent to building
            roomGO.transform.SetParent(building.transform);
            
            // Add mesh visualization
            room.RegenerateMesh();
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(roomGO, "Create Room");
            
            // Select the new room
            Selection.activeGameObject = roomGO;
            
            Debug.Log($"[RoomTool] Created room '{roomName}' with {currentPolygon.Count} vertices, {CalculatePolygonArea(currentPolygon):F1} m²");
            
            // Reset state
            currentPolygon.Clear();
            isDrawing = false;
            
            // Increment name for next room
            roomName = IncrementName(roomName);
        }
        
        public void Cancel()
        {
            currentPolygon.Clear();
            isDrawing = false;
        }
        
        public void Cleanup()
        {
            Cancel();
        }
        
        private PhysFormBuilding FindOrCreateBuilding()
        {
            var building = Object.FindObjectOfType<PhysFormBuilding>();
            if (building == null)
            {
                var go = new GameObject("PhysForm Building");
                building = go.AddComponent<PhysFormBuilding>();
                Undo.RegisterCreatedObjectUndo(go, "Create Building");
            }
            return building;
        }
        
        private Vector3 SnapToGrid(Vector3 point, float gridSize)
        {
            return new Vector3(
                Mathf.Round(point.x / gridSize) * gridSize,
                point.y,
                Mathf.Round(point.z / gridSize) * gridSize
            );
        }
        
        private float CalculatePolygonArea(List<Vector3> polygon)
        {
            if (polygon.Count < 3) return 0f;
            
            float area = 0f;
            int n = polygon.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += polygon[i].x * polygon[j].z;
                area -= polygon[j].x * polygon[i].z;
            }
            return Mathf.Abs(area) / 2f;
        }
        
        private Vector3 CalculateCentroid(List<Vector3> polygon)
        {
            if (polygon.Count == 0) return Vector3.zero;
            
            float cx = 0, cy = 0, cz = 0;
            foreach (var p in polygon)
            {
                cx += p.x;
                cy += p.y;
                cz += p.z;
            }
            return new Vector3(cx / polygon.Count, cy / polygon.Count, cz / polygon.Count);
        }
        
        private string IncrementName(string name)
        {
            // Try to find trailing number
            int i = name.Length - 1;
            while (i >= 0 && char.IsDigit(name[i]))
            {
                i--;
            }
            
            if (i < name.Length - 1)
            {
                string prefix = name.Substring(0, i + 1);
                int num = int.Parse(name.Substring(i + 1));
                return prefix + (num + 1);
            }
            else
            {
                return name + " 2";
            }
        }
    }
}
