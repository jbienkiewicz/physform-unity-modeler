using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Tool for placing stairs between floors.
    /// </summary>
    public class StairTool
    {
        private PhysFormModelerWindow modeler;
        
        // Placement state
        private Vector3 placementPosition;
        private float placementRotation;
        private bool positionValid;
        private bool isPlacing;
        
        // Stair settings
        private StairType stairType = StairType.Straight;
        private StairMaterial stairMaterial = StairMaterial.Concrete;
        private int startFloor = 0;
        private int endFloor = 1;
        private float floorHeight = 3.0f;
        private float stairWidth = 1.0f;
        private bool turnLeft = true; // For L-shaped stairs
        
        // Preview
        private Stair previewStair;
        
        // Colors
        private static readonly Color ValidColor = new Color(0.2f, 0.6f, 1f, 0.6f);
        private static readonly Color InvalidColor = new Color(1f, 0.3f, 0.2f, 0.6f);
        
        public bool IsPlacing => isPlacing;
        
        public StairTool(PhysFormModelerWindow modeler)
        {
            this.modeler = modeler;
            UpdatePreviewStair();
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Get mouse position on ground plane
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, Vector3.up * (startFloor * floorHeight));
            
            if (groundPlane.Raycast(ray, out float distance))
            {
                placementPosition = ray.GetPoint(distance);
                positionValid = true;
                
                // Snap to grid if enabled
                if (modeler.Settings.SnapToGrid)
                {
                    placementPosition = SnapToGrid(placementPosition, modeler.Settings.GridSize);
                }
            }
            else
            {
                positionValid = false;
            }
            
            // Handle input
            if (e.type == EventType.MouseDown && e.button == 0 && positionValid)
            {
                PlaceStair();
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && e.control)
            {
                // Rotate with Ctrl+Scroll
                placementRotation += e.delta.y * 15f;
                placementRotation = Mathf.Repeat(placementRotation, 360f);
                UpdatePreviewStair();
                e.Use();
            }
            else if (e.type == EventType.KeyDown)
            {
                HandleKeyDown(e);
            }
            
            // Draw preview
            DrawPreview();
            DrawUI();
            
            // Keep focus
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            
            sceneView.Repaint();
        }
        
        private void HandleKeyDown(Event e)
        {
            switch (e.keyCode)
            {
                case KeyCode.R:
                    // Rotate 90 degrees
                    placementRotation += 90f;
                    placementRotation = Mathf.Repeat(placementRotation, 360f);
                    UpdatePreviewStair();
                    e.Use();
                    break;
                    
                case KeyCode.T:
                    // Toggle stair type
                    stairType = stairType == StairType.Straight ? StairType.LShaped : StairType.Straight;
                    UpdatePreviewStair();
                    e.Use();
                    break;
                    
                case KeyCode.M:
                    // Cycle material
                    stairMaterial = (StairMaterial)(((int)stairMaterial + 1) % 5);
                    UpdatePreviewStair();
                    e.Use();
                    break;
                    
                case KeyCode.Escape:
                    Cancel();
                    e.Use();
                    break;
            }
        }
        
        private void DrawPreview()
        {
            if (!positionValid || previewStair == null) return;
            
            // Update preview position
            previewStair.position = placementPosition;
            previewStair.rotation = placementRotation;
            
            Handles.color = ValidColor;
            
            // Draw step preview
            foreach (var (stepPos, _) in previewStair.GetStepPositions())
            {
                var adjustedPos = TransformPoint(stepPos, previewStair.position, previewStair.rotation);
                
                Handles.DrawWireCube(
                    adjustedPos + Vector3.up * previewStair.riserHeight / 2,
                    new Vector3(previewStair.width, previewStair.riserHeight, previewStair.treadDepth)
                );
            }
            
            // Draw bounding box
            var bounds = previewStair.BoundingBox();
            Handles.DrawWireCube(bounds.center, bounds.size);
            
            // Draw direction arrow
            float rad = previewStair.rotation * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
            
            Handles.color = Color.green;
            Handles.ArrowHandleCap(0, placementPosition, Quaternion.LookRotation(direction), 1f, EventType.Repaint);
            
            // Draw stats label
            Handles.Label(placementPosition + Vector3.up * (previewStair.TotalRise + 0.5f),
                $"{previewStair.stairType}\n" +
                $"Rise: {previewStair.TotalRise:F2}m\n" +
                $"Run: {previewStair.TotalRun:F2}m\n" +
                $"Steps: {previewStair.NumRisers}");
        }
        
        private Vector3 TransformPoint(Vector3 point, Vector3 origin, float rotationDegrees)
        {
            float rad = rotationDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            
            Vector3 local = point;
            return new Vector3(
                origin.x + local.x * cos - local.z * sin,
                origin.y + local.y,
                origin.z + local.x * sin + local.z * cos
            );
        }
        
        private void DrawUI()
        {
            Handles.BeginGUI();
            
            var rect = new Rect(10, 10, 280, 120);
            GUI.Box(rect, GUIContent.none);
            
            GUILayout.BeginArea(new Rect(15, 15, 270, 110));
            GUILayout.Label("Stair Tool", EditorStyles.boldLabel);
            GUILayout.Label($"Type: {stairType}");
            GUILayout.Label($"Material: {stairMaterial}");
            GUILayout.Label($"Floors: {startFloor} → {endFloor}");
            GUILayout.Label("Click to place, R to rotate, T to toggle type");
            GUILayout.EndArea();
            
            Handles.EndGUI();
        }
        
        /// <summary>
        /// Draws the tool settings UI in the modeler window.
        /// </summary>
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Click in the Scene view to place a stair.\n" +
                "• R - Rotate 90°\n" +
                "• T - Toggle stair type\n" +
                "• M - Cycle material\n" +
                "• Ctrl+Scroll - Fine rotation\n" +
                "• Escape - Cancel",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            EditorGUI.BeginChangeCheck();
            
            stairType = (StairType)EditorGUILayout.EnumPopup("Stair Type", stairType);
            stairMaterial = (StairMaterial)EditorGUILayout.EnumPopup("Material", stairMaterial);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Floor Connection", EditorStyles.boldLabel);
            
            startFloor = EditorGUILayout.IntField("Start Floor", startFloor);
            endFloor = EditorGUILayout.IntField("End Floor", endFloor);
            floorHeight = EditorGUILayout.FloatField("Floor Height (m)", floorHeight);
            
            if (endFloor <= startFloor)
            {
                EditorGUILayout.HelpBox("End floor must be higher than start floor", MessageType.Warning);
                endFloor = startFloor + 1;
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Dimensions", EditorStyles.boldLabel);
            
            stairWidth = EditorGUILayout.Slider("Width (m)", stairWidth, 0.9f, 3.0f);
            placementRotation = EditorGUILayout.Slider("Rotation (°)", placementRotation, 0f, 360f);
            
            if (stairType == StairType.LShaped)
            {
                turnLeft = EditorGUILayout.Toggle("Turn Left", turnLeft);
            }
            
            if (EditorGUI.EndChangeCheck())
            {
                UpdatePreviewStair();
            }
            
            EditorGUILayout.Space();
            
            // Preview info
            if (previewStair != null)
            {
                EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Risers: {previewStair.NumRisers}");
                EditorGUILayout.LabelField($"Rise: {previewStair.TotalRise:F2}m");
                EditorGUILayout.LabelField($"Run: {previewStair.TotalRun:F2}m");
                EditorGUILayout.LabelField($"Slope: {previewStair.SlopeAngle:F1}°");
                
                // Validation
                var errors = previewStair.Validate();
                if (errors.Count > 0)
                {
                    EditorGUILayout.Space();
                    foreach (var error in errors)
                    {
                        EditorGUILayout.HelpBox(error, MessageType.Warning);
                    }
                }
            }
        }
        
        private void UpdatePreviewStair()
        {
            float totalHeight = floorHeight * (endFloor - startFloor);
            
            if (stairType == StairType.Straight)
            {
                previewStair = Stair.CreateStraight(
                    startFloor, endFloor, floorHeight,
                    stairWidth, null, placementRotation, stairMaterial
                );
            }
            else if (stairType == StairType.LShaped)
            {
                previewStair = Stair.CreateLShaped(
                    startFloor, endFloor, floorHeight,
                    stairWidth, null, placementRotation, turnLeft, stairMaterial
                );
            }
            else
            {
                // Default to straight for other types
                previewStair = Stair.CreateStraight(
                    startFloor, endFloor, floorHeight,
                    stairWidth, null, placementRotation, stairMaterial
                );
                previewStair.stairType = stairType;
            }
        }
        
        private void PlaceStair()
        {
            if (previewStair == null || !positionValid) return;
            
            // Find or create building
            var building = FindOrCreateBuilding();
            
            // Create stair GameObject
            var stairGO = new GameObject($"Stair_{previewStair.stairType}_{startFloor}-{endFloor}");
            var stairComponent = stairGO.AddComponent<PhysFormStair>();
            
            // Copy stair data
            previewStair.position = placementPosition;
            previewStair.rotation = placementRotation;
            stairComponent.stairData = previewStair;
            
            // Add mesh components
            stairGO.AddComponent<MeshFilter>();
            stairGO.AddComponent<MeshRenderer>();
            stairComponent.RegenerateMesh();
            
            // Set default material
            var renderer = stairGO.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetDefaultMaterial(stairMaterial);
            
            // Parent to building
            Transform stairsParent = building.transform.Find("Stairs");
            if (stairsParent == null)
            {
                var go = new GameObject("Stairs");
                go.transform.SetParent(building.transform);
                stairsParent = go.transform;
            }
            stairGO.transform.SetParent(stairsParent);
            stairGO.transform.position = placementPosition;
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(stairGO, "Create Stair");
            
            // Select the new stair
            Selection.activeGameObject = stairGO;
            
            Debug.Log($"[StairTool] Created {previewStair.stairType} stair: {previewStair.NumRisers} risers, " +
                      $"{previewStair.TotalRise:F2}m rise");
            
            // Create fresh preview for next placement
            UpdatePreviewStair();
        }
        
        public void Cancel()
        {
            isPlacing = false;
            modeler.SetTool(PhysFormModelerWindow.ToolMode.Select);
        }
        
        public void Cleanup()
        {
            previewStair = null;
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
        
        private Material GetDefaultMaterial(StairMaterial mat)
        {
            // Try to load a default material
            string path = mat switch
            {
                StairMaterial.Concrete => "Materials/Concrete",
                StairMaterial.Wood => "Materials/Wood",
                StairMaterial.Steel => "Materials/Metal",
                _ => "Materials/Default"
            };
            
            var material = Resources.Load<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                material.color = mat switch
                {
                    StairMaterial.Concrete => new Color(0.6f, 0.6f, 0.6f),
                    StairMaterial.Wood => new Color(0.7f, 0.5f, 0.3f),
                    StairMaterial.Steel => new Color(0.5f, 0.55f, 0.6f),
                    _ => Color.gray
                };
            }
            
            return material;
        }
    }
}
