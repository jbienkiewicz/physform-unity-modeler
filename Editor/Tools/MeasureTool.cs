using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Editor.UI;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Dimension measurement tool for PhysForm modeler.
    /// Supports distance measurement, area calculation, and volume display.
    /// </summary>
    public class MeasureTool : EditorWindow
    {
        #region Fields
        
        private static MeasureTool instance;
        private static bool isActive;
        
        // Measurement state
        private MeasurementMode mode = MeasurementMode.Distance;
        private List<Vector3> measurementPoints = new List<Vector3>();
        private bool isMeasuring;
        private Vector3 currentPoint;
        
        // Results
        private float lastDistance;
        private float lastArea;
        private float lastVolume;
        private Vector3 lastDimensions;
        
        // Display settings
        private bool showUnitsMetric = true;
        private bool showInScene = true;
        private int decimalPlaces = 3;
        
        // Style caches
        private GUIStyle headerStyle;
        private GUIStyle resultStyle;
        private GUIStyle largeResultStyle;
        
        #endregion
        
        #region Measurement Modes
        
        public enum MeasurementMode
        {
            Distance,   // Point-to-point distance
            Area,       // Polygon area
            Volume,     // Box volume (3 points)
            Angle,      // Angle between lines
            Perimeter   // Total path length
        }
        
        #endregion
        
        #region Window Management
        
        [MenuItem("PhysForm/Tools/Measure Tool", false, 120)]
        public static void ShowWindow()
        {
            instance = GetWindow<MeasureTool>("Measure");
            instance.minSize = new Vector2(280, 320);
            instance.Show();
            ActivateTool();
        }
        
        public static void ActivateTool()
        {
            isActive = true;
            SceneView.duringSceneGui += OnSceneGUI;
            StatusBarIntegration.ActivateTool("Measure");
            StatusBarIntegration.StartMeasuring();
        }
        
        public static void DeactivateTool()
        {
            isActive = false;
            SceneView.duringSceneGui -= OnSceneGUI;
            StatusBarIntegration.EndDrawing();
        }
        
        #endregion
        
        #region Unity Callbacks
        
        private void OnEnable()
        {
            instance = this;
            ActivateTool();
        }
        
        private void OnDisable()
        {
            DeactivateTool();
        }
        
        private void OnGUI()
        {
            InitStyles();
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // Header
            GUILayout.Label("Measurement Tool", headerStyle);
            EditorGUILayout.Space();
            
            // Mode selection
            DrawModeSelector();
            
            EditorGUILayout.Space();
            
            // Results
            DrawResults();
            
            EditorGUILayout.Space();
            
            // Settings
            DrawSettings();
            
            EditorGUILayout.Space();
            
            // Instructions
            DrawInstructions();
            
            EditorGUILayout.Space();
            
            // Actions
            DrawActions();
            
            EditorGUILayout.EndVertical();
        }
        
        #endregion
        
        #region Drawing
        
        private void InitStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 14,
                    alignment = TextAnchor.MiddleCenter
                };
            }
            
            if (resultStyle == null)
            {
                resultStyle = new GUIStyle(EditorStyles.label)
                {
                    fontSize = 12,
                    richText = true
                };
            }
            
            if (largeResultStyle == null)
            {
                largeResultStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter
                };
            }
        }
        
        private void DrawModeSelector()
        {
            EditorGUILayout.LabelField("Mode", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            
            if (DrawModeButton("Distance", MeasurementMode.Distance, "Point-to-point"))
                mode = MeasurementMode.Distance;
            
            if (DrawModeButton("Area", MeasurementMode.Area, "Polygon area"))
                mode = MeasurementMode.Area;
            
            if (DrawModeButton("Volume", MeasurementMode.Volume, "Box volume"))
                mode = MeasurementMode.Volume;
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            
            if (DrawModeButton("Angle", MeasurementMode.Angle, "Angle between lines"))
                mode = MeasurementMode.Angle;
            
            if (DrawModeButton("Perimeter", MeasurementMode.Perimeter, "Path length"))
                mode = MeasurementMode.Perimeter;
            
            GUILayout.FlexibleSpace();
            
            EditorGUILayout.EndHorizontal();
        }
        
        private bool DrawModeButton(string label, MeasurementMode buttonMode, string tooltip)
        {
            bool isSelected = mode == buttonMode;
            GUI.backgroundColor = isSelected ? new Color(0.3f, 0.6f, 0.9f) : Color.white;
            bool clicked = GUILayout.Button(new GUIContent(label, tooltip), GUILayout.Height(25));
            GUI.backgroundColor = Color.white;
            return clicked;
        }
        
        private void DrawResults()
        {
            EditorGUILayout.LabelField("Results", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            if (measurementPoints.Count == 0)
            {
                EditorGUILayout.LabelField("Click in scene to start measuring", resultStyle);
            }
            else
            {
                switch (mode)
                {
                    case MeasurementMode.Distance:
                        DrawDistanceResult();
                        break;
                    case MeasurementMode.Area:
                        DrawAreaResult();
                        break;
                    case MeasurementMode.Volume:
                        DrawVolumeResult();
                        break;
                    case MeasurementMode.Angle:
                        DrawAngleResult();
                        break;
                    case MeasurementMode.Perimeter:
                        DrawPerimeterResult();
                        break;
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawDistanceResult()
        {
            if (measurementPoints.Count >= 2)
            {
                string unitSuffix = showUnitsMetric ? "m" : "ft";
                float displayValue = showUnitsMetric ? lastDistance : lastDistance * 3.28084f;
                
                GUILayout.Label($"{displayValue.ToString($"F{decimalPlaces}")} {unitSuffix}", largeResultStyle);
                
                EditorGUILayout.Space(5);
                
                // Show components
                Vector3 delta = measurementPoints[1] - measurementPoints[0];
                EditorGUILayout.LabelField($"ΔX: {FormatLength(Mathf.Abs(delta.x))}", resultStyle);
                EditorGUILayout.LabelField($"ΔY: {FormatLength(Mathf.Abs(delta.y))}", resultStyle);
                EditorGUILayout.LabelField($"ΔZ: {FormatLength(Mathf.Abs(delta.z))}", resultStyle);
            }
            else
            {
                GUILayout.Label($"Points: {measurementPoints.Count}/2", resultStyle);
            }
        }
        
        private void DrawAreaResult()
        {
            if (measurementPoints.Count >= 3)
            {
                string unitSuffix = showUnitsMetric ? "m²" : "ft²";
                float displayValue = showUnitsMetric ? lastArea : lastArea * 10.7639f;
                
                GUILayout.Label($"{displayValue.ToString($"F{decimalPlaces}")} {unitSuffix}", largeResultStyle);
                
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField($"Vertices: {measurementPoints.Count}", resultStyle);
            }
            else
            {
                GUILayout.Label($"Points: {measurementPoints.Count}/3+", resultStyle);
            }
        }
        
        private void DrawVolumeResult()
        {
            if (measurementPoints.Count >= 3)
            {
                string unitSuffix = showUnitsMetric ? "m³" : "ft³";
                float displayValue = showUnitsMetric ? lastVolume : lastVolume * 35.3147f;
                
                GUILayout.Label($"{displayValue.ToString($"F{decimalPlaces}")} {unitSuffix}", largeResultStyle);
                
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField($"Dimensions:", resultStyle);
                EditorGUILayout.LabelField($"  L: {FormatLength(lastDimensions.x)}", resultStyle);
                EditorGUILayout.LabelField($"  W: {FormatLength(lastDimensions.z)}", resultStyle);
                EditorGUILayout.LabelField($"  H: {FormatLength(lastDimensions.y)}", resultStyle);
            }
            else
            {
                GUILayout.Label($"Points: {measurementPoints.Count}/3", resultStyle);
                EditorGUILayout.LabelField("Define: corner, length, width", resultStyle);
            }
        }
        
        private void DrawAngleResult()
        {
            if (measurementPoints.Count >= 3)
            {
                float angle = CalculateAngle();
                GUILayout.Label($"{angle:F1}°", largeResultStyle);
            }
            else
            {
                GUILayout.Label($"Points: {measurementPoints.Count}/3", resultStyle);
                EditorGUILayout.LabelField("Define: vertex, point A, point B", resultStyle);
            }
        }
        
        private void DrawPerimeterResult()
        {
            float perimeter = CalculatePerimeter();
            string unitSuffix = showUnitsMetric ? "m" : "ft";
            float displayValue = showUnitsMetric ? perimeter : perimeter * 3.28084f;
            
            GUILayout.Label($"{displayValue.ToString($"F{decimalPlaces}")} {unitSuffix}", largeResultStyle);
            
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField($"Segments: {measurementPoints.Count}", resultStyle);
        }
        
        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            showUnitsMetric = GUILayout.Toggle(showUnitsMetric, "Metric", EditorStyles.miniButtonLeft);
            showUnitsMetric = !GUILayout.Toggle(!showUnitsMetric, "Imperial", EditorStyles.miniButtonRight);
            EditorGUILayout.EndHorizontal();
            
            showInScene = EditorGUILayout.Toggle("Show in Scene", showInScene);
            decimalPlaces = EditorGUILayout.IntSlider("Decimal Places", decimalPlaces, 1, 6);
        }
        
        private void DrawInstructions()
        {
            string instructions = mode switch
            {
                MeasurementMode.Distance => "Click two points to measure distance.\nHold Shift for horizontal-only.",
                MeasurementMode.Area => "Click points to define polygon.\nDouble-click to close.",
                MeasurementMode.Volume => "Click: corner → length → width.\nHeight measured vertically.",
                MeasurementMode.Angle => "Click: vertex → point A → point B.",
                MeasurementMode.Perimeter => "Click points to add segments.\nDouble-click to finish.",
                _ => ""
            };
            
            EditorGUILayout.HelpBox(instructions, MessageType.Info);
        }
        
        private void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Clear", GUILayout.Height(25)))
            {
                ClearMeasurement();
            }
            
            GUI.enabled = measurementPoints.Count >= 2;
            if (GUILayout.Button("Copy", GUILayout.Height(25)))
            {
                CopyResultToClipboard();
            }
            GUI.enabled = true;
            
            EditorGUILayout.EndHorizontal();
        }
        
        #endregion
        
        #region Scene GUI
        
        private static void OnSceneGUI(SceneView sceneView)
        {
            if (!isActive || instance == null) return;
            
            Event e = Event.current;
            
            // Handle input
            instance.HandleInput(e, sceneView);
            
            // Draw measurement visualization
            instance.DrawMeasurementVisualization();
            
            // Draw current cursor
            instance.DrawCursor(sceneView);
        }
        
        private void HandleInput(Event e, SceneView sceneView)
        {
            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                // Get click position
                Vector3 clickPos = GetClickPosition(e, sceneView);
                
                // Snap to grid if enabled
                if (StatusBar.SnapToGrid)
                {
                    clickPos = StatusBar.SnapPosition(clickPos);
                }
                
                // Handle double-click
                if (e.clickCount == 2)
                {
                    FinishMeasurement();
                }
                else
                {
                    AddMeasurementPoint(clickPos);
                }
                
                e.Use();
                Repaint();
            }
            
            // ESC to clear
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                ClearMeasurement();
                e.Use();
            }
            
            // Update current point for preview
            if (e.type == EventType.MouseMove)
            {
                currentPoint = GetClickPosition(e, sceneView);
                if (StatusBar.SnapToGrid)
                {
                    currentPoint = StatusBar.SnapPosition(currentPoint);
                }
                StatusBar.SetCursorPosition(currentPoint);
                sceneView.Repaint();
            }
        }
        
        private Vector3 GetClickPosition(Event e, SceneView sceneView)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            
            // Try to hit existing geometry first
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
            {
                return hit.point;
            }
            
            // Default to ground plane
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (groundPlane.Raycast(ray, out float distance))
            {
                return ray.GetPoint(distance);
            }
            
            return ray.GetPoint(10f);
        }
        
        private void AddMeasurementPoint(Vector3 point)
        {
            measurementPoints.Add(point);
            isMeasuring = true;
            
            // Calculate results based on mode
            UpdateResults();
            
            // Check if measurement is complete
            int requiredPoints = GetRequiredPointCount();
            if (measurementPoints.Count >= requiredPoints && mode != MeasurementMode.Area && mode != MeasurementMode.Perimeter)
            {
                FinishMeasurement();
            }
            
            StatusBarIntegration.ShowHint($"Point {measurementPoints.Count} added");
        }
        
        private void FinishMeasurement()
        {
            isMeasuring = false;
            UpdateResults();
            
            string result = GetResultString();
            StatusBarIntegration.ShowHint($"Measurement: {result}");
        }
        
        private void ClearMeasurement()
        {
            measurementPoints.Clear();
            isMeasuring = false;
            lastDistance = 0;
            lastArea = 0;
            lastVolume = 0;
            lastDimensions = Vector3.zero;
            
            StatusBarIntegration.ShowHint("Measurement cleared");
            SceneView.RepaintAll();
        }
        
        private int GetRequiredPointCount()
        {
            return mode switch
            {
                MeasurementMode.Distance => 2,
                MeasurementMode.Area => 3,  // Minimum, can continue
                MeasurementMode.Volume => 3,
                MeasurementMode.Angle => 3,
                MeasurementMode.Perimeter => 2,  // Minimum, can continue
                _ => 2
            };
        }
        
        #endregion
        
        #region Visualization
        
        private void DrawMeasurementVisualization()
        {
            if (!showInScene || measurementPoints.Count == 0) return;
            
            Handles.color = new Color(0.2f, 0.8f, 1f);
            
            // Draw points
            foreach (var point in measurementPoints)
            {
                Handles.SphereHandleCap(0, point, Quaternion.identity, 0.1f, EventType.Repaint);
            }
            
            // Draw lines based on mode
            switch (mode)
            {
                case MeasurementMode.Distance:
                    DrawDistanceVisualization();
                    break;
                case MeasurementMode.Area:
                    DrawAreaVisualization();
                    break;
                case MeasurementMode.Volume:
                    DrawVolumeVisualization();
                    break;
                case MeasurementMode.Angle:
                    DrawAngleVisualization();
                    break;
                case MeasurementMode.Perimeter:
                    DrawPerimeterVisualization();
                    break;
            }
            
            // Draw preview line to current cursor
            if (isMeasuring && measurementPoints.Count > 0)
            {
                Handles.color = new Color(0.2f, 0.8f, 1f, 0.5f);
                Handles.DrawDottedLine(measurementPoints[measurementPoints.Count - 1], currentPoint, 3f);
            }
        }
        
        private void DrawDistanceVisualization()
        {
            if (measurementPoints.Count >= 2)
            {
                Handles.DrawLine(measurementPoints[0], measurementPoints[1]);
                
                // Draw dimension text
                Vector3 midpoint = (measurementPoints[0] + measurementPoints[1]) / 2;
                Handles.Label(midpoint + Vector3.up * 0.2f, FormatLength(lastDistance));
            }
        }
        
        private void DrawAreaVisualization()
        {
            if (measurementPoints.Count >= 3)
            {
                // Draw polygon outline
                for (int i = 0; i < measurementPoints.Count; i++)
                {
                    int next = (i + 1) % measurementPoints.Count;
                    Handles.DrawLine(measurementPoints[i], measurementPoints[next]);
                }
                
                // Draw filled area
                Handles.color = new Color(0.2f, 0.8f, 1f, 0.2f);
                Vector3[] verts = measurementPoints.ToArray();
                Handles.DrawAAConvexPolygon(verts);
                
                // Draw area text at centroid
                Vector3 centroid = CalculateCentroid();
                Handles.Label(centroid + Vector3.up * 0.2f, FormatArea(lastArea));
            }
        }
        
        private void DrawVolumeVisualization()
        {
            if (measurementPoints.Count >= 3)
            {
                Vector3 corner = measurementPoints[0];
                Vector3 lengthPoint = measurementPoints[1];
                Vector3 widthPoint = measurementPoints[2];
                
                Vector3 lengthDir = (lengthPoint - corner).normalized;
                Vector3 widthDir = (widthPoint - lengthPoint).normalized;
                
                float length = Vector3.Distance(corner, lengthPoint);
                float width = Vector3.Distance(lengthPoint, widthPoint);
                float height = lastDimensions.y;
                
                // Draw base rectangle
                Vector3[] baseVerts = new Vector3[]
                {
                    corner,
                    corner + lengthDir * length,
                    corner + lengthDir * length + widthDir * width,
                    corner + widthDir * width
                };
                
                Handles.color = new Color(0.2f, 0.8f, 1f, 0.3f);
                Handles.DrawAAConvexPolygon(baseVerts);
                
                // Draw box edges
                Handles.color = new Color(0.2f, 0.8f, 1f);
                for (int i = 0; i < 4; i++)
                {
                    Handles.DrawLine(baseVerts[i], baseVerts[(i + 1) % 4]);
                    Handles.DrawLine(baseVerts[i], baseVerts[i] + Vector3.up * height);
                }
                
                // Draw volume text
                Vector3 center = corner + lengthDir * length / 2 + widthDir * width / 2 + Vector3.up * height / 2;
                Handles.Label(center, FormatVolume(lastVolume));
            }
        }
        
        private void DrawAngleVisualization()
        {
            if (measurementPoints.Count >= 3)
            {
                Vector3 vertex = measurementPoints[0];
                Vector3 pointA = measurementPoints[1];
                Vector3 pointB = measurementPoints[2];
                
                Handles.DrawLine(vertex, pointA);
                Handles.DrawLine(vertex, pointB);
                
                // Draw arc
                float angle = CalculateAngle();
                Vector3 dirA = (pointA - vertex).normalized;
                Vector3 dirB = (pointB - vertex).normalized;
                
                Handles.color = new Color(1f, 0.8f, 0.2f, 0.5f);
                float arcRadius = Mathf.Min(Vector3.Distance(vertex, pointA), Vector3.Distance(vertex, pointB)) * 0.3f;
                
                Handles.DrawWireArc(vertex, Vector3.up, dirA, angle, arcRadius);
                
                // Draw angle text
                Vector3 arcMid = vertex + (dirA + dirB).normalized * arcRadius * 1.2f;
                Handles.Label(arcMid, $"{angle:F1}°");
            }
        }
        
        private void DrawPerimeterVisualization()
        {
            if (measurementPoints.Count >= 2)
            {
                for (int i = 0; i < measurementPoints.Count - 1; i++)
                {
                    Handles.DrawLine(measurementPoints[i], measurementPoints[i + 1]);
                }
                
                // Draw total at last point
                Handles.Label(measurementPoints[measurementPoints.Count - 1] + Vector3.up * 0.3f,
                    FormatLength(CalculatePerimeter()));
            }
        }
        
        private void DrawCursor(SceneView sceneView)
        {
            Handles.color = new Color(1f, 1f, 0.2f);
            Handles.DrawWireDisc(currentPoint, Vector3.up, 0.15f);
            Handles.DrawLine(currentPoint + Vector3.forward * 0.2f, currentPoint - Vector3.forward * 0.2f);
            Handles.DrawLine(currentPoint + Vector3.right * 0.2f, currentPoint - Vector3.right * 0.2f);
        }
        
        #endregion
        
        #region Calculations
        
        private void UpdateResults()
        {
            switch (mode)
            {
                case MeasurementMode.Distance:
                    if (measurementPoints.Count >= 2)
                    {
                        lastDistance = Vector3.Distance(measurementPoints[0], measurementPoints[1]);
                    }
                    break;
                    
                case MeasurementMode.Area:
                    if (measurementPoints.Count >= 3)
                    {
                        lastArea = CalculatePolygonArea();
                    }
                    break;
                    
                case MeasurementMode.Volume:
                    if (measurementPoints.Count >= 3)
                    {
                        CalculateVolumeFromPoints();
                    }
                    break;
            }
        }
        
        private float CalculatePolygonArea()
        {
            // Shoelace formula for 2D area (using X-Z plane)
            float area = 0;
            int n = measurementPoints.Count;
            
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += measurementPoints[i].x * measurementPoints[j].z;
                area -= measurementPoints[j].x * measurementPoints[i].z;
            }
            
            return Mathf.Abs(area) / 2f;
        }
        
        private void CalculateVolumeFromPoints()
        {
            if (measurementPoints.Count < 3) return;
            
            Vector3 corner = measurementPoints[0];
            Vector3 lengthPoint = measurementPoints[1];
            Vector3 widthPoint = measurementPoints[2];
            
            float length = Vector3.Distance(corner, lengthPoint);
            float width = Vector3.Distance(lengthPoint, widthPoint);
            float height = 2.7f;  // Default wall height, or get from UI
            
            lastDimensions = new Vector3(length, height, width);
            lastVolume = length * width * height;
        }
        
        private float CalculateAngle()
        {
            if (measurementPoints.Count < 3) return 0;
            
            Vector3 vertex = measurementPoints[0];
            Vector3 dirA = (measurementPoints[1] - vertex).normalized;
            Vector3 dirB = (measurementPoints[2] - vertex).normalized;
            
            return Vector3.Angle(dirA, dirB);
        }
        
        private float CalculatePerimeter()
        {
            float total = 0;
            for (int i = 0; i < measurementPoints.Count - 1; i++)
            {
                total += Vector3.Distance(measurementPoints[i], measurementPoints[i + 1]);
            }
            return total;
        }
        
        private Vector3 CalculateCentroid()
        {
            if (measurementPoints.Count == 0) return Vector3.zero;
            
            Vector3 sum = Vector3.zero;
            foreach (var point in measurementPoints)
            {
                sum += point;
            }
            return sum / measurementPoints.Count;
        }
        
        #endregion
        
        #region Formatting
        
        private string FormatLength(float meters)
        {
            if (showUnitsMetric)
            {
                return $"{meters.ToString($"F{decimalPlaces}")} m";
            }
            else
            {
                float feet = meters * 3.28084f;
                return $"{feet.ToString($"F{decimalPlaces}")} ft";
            }
        }
        
        private string FormatArea(float sqMeters)
        {
            if (showUnitsMetric)
            {
                return $"{sqMeters.ToString($"F{decimalPlaces}")} m²";
            }
            else
            {
                float sqFeet = sqMeters * 10.7639f;
                return $"{sqFeet.ToString($"F{decimalPlaces}")} ft²";
            }
        }
        
        private string FormatVolume(float cuMeters)
        {
            if (showUnitsMetric)
            {
                return $"{cuMeters.ToString($"F{decimalPlaces}")} m³";
            }
            else
            {
                float cuFeet = cuMeters * 35.3147f;
                return $"{cuFeet.ToString($"F{decimalPlaces}")} ft³";
            }
        }
        
        private string GetResultString()
        {
            return mode switch
            {
                MeasurementMode.Distance => FormatLength(lastDistance),
                MeasurementMode.Area => FormatArea(lastArea),
                MeasurementMode.Volume => FormatVolume(lastVolume),
                MeasurementMode.Angle => $"{CalculateAngle():F1}°",
                MeasurementMode.Perimeter => FormatLength(CalculatePerimeter()),
                _ => ""
            };
        }
        
        private void CopyResultToClipboard()
        {
            string result = GetResultString();
            EditorGUIUtility.systemCopyBuffer = result;
            StatusBarIntegration.ShowHint($"Copied: {result}");
        }
        
        #endregion
    }
}
