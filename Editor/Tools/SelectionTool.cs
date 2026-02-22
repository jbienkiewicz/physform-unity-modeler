using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Selection tool for clicking and manipulating building elements.
    /// </summary>
    public class SelectionTool
    {
        private PhysFormModelerWindow modeler;
        
        // Selection state
        private List<GameObject> selectedObjects = new List<GameObject>();
        private GameObject hoveredObject;
        
        // Multi-select
        private bool isMultiSelecting;
        private Vector2 multiSelectStart;
        private Rect multiSelectRect;
        
        // Colors
        private static readonly Color HoverColor = new Color(1f, 0.8f, 0.2f, 0.3f);
        private static readonly Color SelectionColor = new Color(0.2f, 0.6f, 1f, 0.5f);
        private static readonly Color MultiSelectColor = new Color(0.2f, 0.8f, 0.4f, 0.2f);
        
        public IReadOnlyList<GameObject> SelectedObjects => selectedObjects;
        public GameObject HoveredObject => hoveredObject;
        
        public SelectionTool(PhysFormModelerWindow modeler)
        {
            this.modeler = modeler;
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Update hover
            UpdateHover(e);
            
            // Handle input
            HandleInput(e);
            
            // Draw visualizations
            DrawHover();
            DrawSelection();
            DrawMultiSelect();
            
            sceneView.Repaint();
        }
        
        private void UpdateHover(Event e)
        {
            if (isMultiSelecting) return;
            
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            
            // Find PhysForm components under mouse
            hoveredObject = null;
            float closestDist = float.MaxValue;
            
            // Check walls
            foreach (var wall in Object.FindObjectsOfType<PhysFormWall>())
            {
                if (wall.TryGetComponent<Collider>(out var collider))
                {
                    if (collider.Raycast(ray, out RaycastHit hit, 1000f))
                    {
                        if (hit.distance < closestDist)
                        {
                            closestDist = hit.distance;
                            hoveredObject = wall.gameObject;
                        }
                    }
                }
                else if (wall.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var bounds = mf.sharedMesh.bounds;
                    bounds = TransformBounds(bounds, wall.transform);
                    
                    if (bounds.IntersectRay(ray, out float dist) && dist < closestDist)
                    {
                        closestDist = dist;
                        hoveredObject = wall.gameObject;
                    }
                }
            }
            
            // Check floors
            foreach (var floor in Object.FindObjectsOfType<PhysFormFloor>())
            {
                if (floor.TryGetComponent<Collider>(out var collider))
                {
                    if (collider.Raycast(ray, out RaycastHit hit, 1000f))
                    {
                        if (hit.distance < closestDist)
                        {
                            closestDist = hit.distance;
                            hoveredObject = floor.gameObject;
                        }
                    }
                }
            }
            
            // Check rooms
            foreach (var room in Object.FindObjectsOfType<PhysFormRoom>())
            {
                if (room.TryGetComponent<Collider>(out var collider))
                {
                    if (collider.Raycast(ray, out RaycastHit hit, 1000f))
                    {
                        if (hit.distance < closestDist)
                        {
                            closestDist = hit.distance;
                            hoveredObject = room.gameObject;
                        }
                    }
                }
            }
            
            // Check stairs
            foreach (var stair in Object.FindObjectsOfType<PhysFormStair>())
            {
                if (stair.TryGetComponent<Collider>(out var collider))
                {
                    if (collider.Raycast(ray, out RaycastHit hit, 1000f))
                    {
                        if (hit.distance < closestDist)
                        {
                            closestDist = hit.distance;
                            hoveredObject = stair.gameObject;
                        }
                    }
                }
            }
        }
        
        private void HandleInput(Event e)
        {
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0)
                    {
                        if (e.shift || e.control)
                        {
                            // Start multi-select
                            isMultiSelecting = true;
                            multiSelectStart = e.mousePosition;
                            multiSelectRect = new Rect(multiSelectStart, Vector2.zero);
                        }
                        else if (hoveredObject != null)
                        {
                            // Single select
                            if (e.alt)
                            {
                                // Add to selection
                                if (!selectedObjects.Contains(hoveredObject))
                                {
                                    selectedObjects.Add(hoveredObject);
                                }
                                else
                                {
                                    selectedObjects.Remove(hoveredObject);
                                }
                            }
                            else
                            {
                                // Replace selection
                                selectedObjects.Clear();
                                selectedObjects.Add(hoveredObject);
                            }
                            
                            UpdateUnitySelection();
                            e.Use();
                        }
                        else
                        {
                            // Click on empty - clear selection
                            selectedObjects.Clear();
                            UpdateUnitySelection();
                        }
                    }
                    break;
                    
                case EventType.MouseDrag:
                    if (isMultiSelecting)
                    {
                        multiSelectRect = RectFromPoints(multiSelectStart, e.mousePosition);
                        e.Use();
                    }
                    break;
                    
                case EventType.MouseUp:
                    if (isMultiSelecting && e.button == 0)
                    {
                        FinishMultiSelect();
                        isMultiSelecting = false;
                        e.Use();
                    }
                    break;
                    
                case EventType.KeyDown:
                    switch (e.keyCode)
                    {
                        case KeyCode.Delete:
                        case KeyCode.Backspace:
                            DeleteSelected();
                            e.Use();
                            break;
                            
                        case KeyCode.A:
                            if (e.control)
                            {
                                SelectAll();
                                e.Use();
                            }
                            break;
                            
                        case KeyCode.D:
                            if (e.control)
                            {
                                DuplicateSelected();
                                e.Use();
                            }
                            break;
                    }
                    break;
            }
        }
        
        private void DrawHover()
        {
            if (hoveredObject == null || selectedObjects.Contains(hoveredObject)) return;
            
            if (hoveredObject.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                var bounds = mf.sharedMesh.bounds;
                bounds = TransformBounds(bounds, hoveredObject.transform);
                
                Handles.color = HoverColor;
                Handles.DrawWireCube(bounds.center, bounds.size);
            }
        }
        
        private void DrawSelection()
        {
            Handles.color = SelectionColor;
            
            foreach (var obj in selectedObjects)
            {
                if (obj == null) continue;
                
                if (obj.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var bounds = mf.sharedMesh.bounds;
                    bounds = TransformBounds(bounds, obj.transform);
                    
                    Handles.DrawWireCube(bounds.center, bounds.size);
                    
                    // Draw selection handles
                    Handles.color = Color.white;
                    float size = HandleUtility.GetHandleSize(bounds.center) * 0.1f;
                    Handles.DotHandleCap(0, bounds.center, Quaternion.identity, size, EventType.Repaint);
                }
            }
        }
        
        private void DrawMultiSelect()
        {
            if (!isMultiSelecting) return;
            
            Handles.BeginGUI();
            
            Color fill = MultiSelectColor;
            fill.a = 0.1f;
            
            EditorGUI.DrawRect(multiSelectRect, fill);
            
            // Draw border
            Handles.color = MultiSelectColor;
            var corners = new Vector3[]
            {
                new Vector3(multiSelectRect.xMin, multiSelectRect.yMin, 0),
                new Vector3(multiSelectRect.xMax, multiSelectRect.yMin, 0),
                new Vector3(multiSelectRect.xMax, multiSelectRect.yMax, 0),
                new Vector3(multiSelectRect.xMin, multiSelectRect.yMax, 0),
                new Vector3(multiSelectRect.xMin, multiSelectRect.yMin, 0)
            };
            Handles.DrawAAPolyLine(2f, corners);
            
            Handles.EndGUI();
        }
        
        private void FinishMultiSelect()
        {
            // Find all objects within selection rectangle
            selectedObjects.Clear();
            
            var camera = SceneView.lastActiveSceneView.camera;
            
            foreach (var wall in Object.FindObjectsOfType<PhysFormWall>())
            {
                if (IsInSelectionRect(wall.transform.position, camera))
                {
                    selectedObjects.Add(wall.gameObject);
                }
            }
            
            foreach (var floor in Object.FindObjectsOfType<PhysFormFloor>())
            {
                if (IsInSelectionRect(floor.transform.position, camera))
                {
                    selectedObjects.Add(floor.gameObject);
                }
            }
            
            foreach (var room in Object.FindObjectsOfType<PhysFormRoom>())
            {
                if (IsInSelectionRect(room.transform.position, camera))
                {
                    selectedObjects.Add(room.gameObject);
                }
            }
            
            foreach (var stair in Object.FindObjectsOfType<PhysFormStair>())
            {
                if (IsInSelectionRect(stair.transform.position, camera))
                {
                    selectedObjects.Add(stair.gameObject);
                }
            }
            
            UpdateUnitySelection();
        }
        
        private bool IsInSelectionRect(Vector3 worldPos, Camera camera)
        {
            Vector3 screenPos = camera.WorldToScreenPoint(worldPos);
            screenPos.y = camera.pixelHeight - screenPos.y;
            
            return multiSelectRect.Contains(new Vector2(screenPos.x, screenPos.y));
        }
        
        private void UpdateUnitySelection()
        {
            Selection.objects = selectedObjects.ToArray();
        }
        
        private void DeleteSelected()
        {
            if (selectedObjects.Count == 0) return;
            
            Undo.RecordObjects(selectedObjects.ToArray(), "Delete Selected");
            
            foreach (var obj in selectedObjects)
            {
                if (obj != null)
                {
                    Undo.DestroyObjectImmediate(obj);
                }
            }
            
            selectedObjects.Clear();
            UpdateUnitySelection();
        }
        
        private void SelectAll()
        {
            selectedObjects.Clear();
            
            foreach (var wall in Object.FindObjectsOfType<PhysFormWall>())
                selectedObjects.Add(wall.gameObject);
            
            foreach (var floor in Object.FindObjectsOfType<PhysFormFloor>())
                selectedObjects.Add(floor.gameObject);
            
            foreach (var room in Object.FindObjectsOfType<PhysFormRoom>())
                selectedObjects.Add(room.gameObject);
            
            foreach (var stair in Object.FindObjectsOfType<PhysFormStair>())
                selectedObjects.Add(stair.gameObject);
            
            UpdateUnitySelection();
        }
        
        private void DuplicateSelected()
        {
            if (selectedObjects.Count == 0) return;
            
            var newSelection = new List<GameObject>();
            
            foreach (var obj in selectedObjects)
            {
                if (obj != null)
                {
                    var duplicate = Object.Instantiate(obj);
                    duplicate.name = obj.name + " (Copy)";
                    duplicate.transform.position += Vector3.right * 1f;
                    
                    Undo.RegisterCreatedObjectUndo(duplicate, "Duplicate");
                    newSelection.Add(duplicate);
                }
            }
            
            selectedObjects = newSelection;
            UpdateUnitySelection();
        }
        
        private Bounds TransformBounds(Bounds localBounds, Transform transform)
        {
            var center = transform.TransformPoint(localBounds.center);
            var extents = localBounds.extents;
            
            var axisX = transform.TransformVector(Vector3.right * extents.x);
            var axisY = transform.TransformVector(Vector3.up * extents.y);
            var axisZ = transform.TransformVector(Vector3.forward * extents.z);
            
            var worldExtents = new Vector3(
                Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
                Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
                Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)
            );
            
            return new Bounds(center, worldExtents * 2);
        }
        
        private Rect RectFromPoints(Vector2 a, Vector2 b)
        {
            return new Rect(
                Mathf.Min(a.x, b.x),
                Mathf.Min(a.y, b.y),
                Mathf.Abs(b.x - a.x),
                Mathf.Abs(b.y - a.y)
            );
        }
        
        /// <summary>
        /// Draws tool UI in the modeler window.
        /// </summary>
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Click to select elements.\n" +
                "• Alt+Click - Add/remove from selection\n" +
                "• Shift+Drag - Rectangle select\n" +
                "• Ctrl+A - Select all\n" +
                "• Ctrl+D - Duplicate\n" +
                "• Delete - Delete selected",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField($"Selected: {selectedObjects.Count} objects");
            
            if (selectedObjects.Count > 0)
            {
                EditorGUILayout.Space();
                
                // Show breakdown by type
                int walls = 0, floors = 0, rooms = 0, stairs = 0, other = 0;
                
                foreach (var obj in selectedObjects)
                {
                    if (obj == null) continue;
                    
                    if (obj.GetComponent<PhysFormWall>()) walls++;
                    else if (obj.GetComponent<PhysFormFloor>()) floors++;
                    else if (obj.GetComponent<PhysFormRoom>()) rooms++;
                    else if (obj.GetComponent<PhysFormStair>()) stairs++;
                    else other++;
                }
                
                if (walls > 0) EditorGUILayout.LabelField($"  Walls: {walls}");
                if (floors > 0) EditorGUILayout.LabelField($"  Floors: {floors}");
                if (rooms > 0) EditorGUILayout.LabelField($"  Rooms: {rooms}");
                if (stairs > 0) EditorGUILayout.LabelField($"  Stairs: {stairs}");
                if (other > 0) EditorGUILayout.LabelField($"  Other: {other}");
                
                EditorGUILayout.Space();
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Duplicate"))
                {
                    DuplicateSelected();
                }
                if (GUILayout.Button("Delete"))
                {
                    DeleteSelected();
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        
        public void Cleanup()
        {
            selectedObjects.Clear();
        }
    }
}
