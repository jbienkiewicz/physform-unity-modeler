using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Editor.Tools
{
    /// <summary>
    /// Tool for placing doors and windows on walls.
    /// Supports position validation, overlap detection, and various opening presets.
    /// </summary>
    public class OpeningTool
    {
        private PhysFormModelerWindow _window;
        
        // State
        private PhysFormWall _hoveredWall;
        private Vector3 _hoverPoint;
        private float _positionAlongWall;
        private bool _isValidPlacement;
        private string _invalidReason;
        
        // Opening settings
        private OpeningType _openingType = OpeningType.Door;
        private OpeningStyle _openingStyle = OpeningStyle.Single;
        private float _width = 0.9f;
        private float _height = 2.1f;
        private float _heightFromFloor = 0f;
        private SwingDirection _swingDirection = SwingDirection.Left;
        
        // Presets
        private OpeningPreset _selectedPreset = OpeningPreset.InteriorDoor;
        
        // Colors
        private readonly Color _validColor = new Color(0.2f, 1f, 0.4f, 0.8f);
        private readonly Color _invalidColor = new Color(1f, 0.3f, 0.2f, 0.8f);
        private readonly Color _hoverColor = new Color(1f, 0.9f, 0.3f, 0.5f);
        
        // Measurement style
        private GUIStyle _labelStyle;
        
        public enum OpeningPreset
        {
            InteriorDoor,
            ExteriorDoor,
            DoubleDoor,
            FrenchDoor,
            StandardWindow,
            PictureWindow,
            CasementWindow,
            SlidingWindow,
            Custom
        }
        
        public OpeningTool(PhysFormModelerWindow window)
        {
            _window = window;
            ApplyPreset(_selectedPreset);
        }
        
        public void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;
            
            // Find wall under cursor
            _hoveredWall = FindWallUnderCursor(e.mousePosition, out _hoverPoint);
            
            if (_hoveredWall != null)
            {
                // Calculate position along wall
                Vector3 wallDir = _hoveredWall.Direction;
                Vector3 toPoint = _hoverPoint - _hoveredWall.StartPoint;
                _positionAlongWall = Vector3.Dot(toPoint, wallDir);
                
                // Apply grid snap
                if (_window.Settings.SnapToGrid)
                {
                    _positionAlongWall = Mathf.Round(_positionAlongWall / _window.Settings.GridSize) * _window.Settings.GridSize;
                }
                
                // Clamp to wall bounds
                float halfWidth = _width / 2f;
                _positionAlongWall = Mathf.Clamp(_positionAlongWall, halfWidth, _hoveredWall.Length - halfWidth);
                
                // Validate placement
                ValidatePlacement();
            }
            
            // Handle input
            HandleInput(e);
            
            // Draw preview
            DrawPreview(sceneView);
            
            sceneView.Repaint();
        }
        
        private void HandleInput(Event e)
        {
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0 && !e.alt)
                    {
                        if (_hoveredWall != null && _isValidPlacement)
                        {
                            CreateOpening();
                            e.Use();
                        }
                        else if (_hoveredWall == null)
                        {
                            Debug.LogWarning("[PhysForm] Click on a wall to place an opening");
                        }
                    }
                    break;
                    
                case EventType.KeyDown:
                    if (e.keyCode == KeyCode.Escape)
                    {
                        Cancel();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.Tab)
                    {
                        // Cycle through presets
                        _selectedPreset = (OpeningPreset)(((int)_selectedPreset + 1) % System.Enum.GetValues(typeof(OpeningPreset)).Length);
                        ApplyPreset(_selectedPreset);
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.R)
                    {
                        // Flip swing direction
                        _swingDirection = _swingDirection == SwingDirection.Left ? SwingDirection.Right : SwingDirection.Left;
                        e.Use();
                    }
                    break;
                    
                case EventType.ScrollWheel:
                    // Adjust position with scroll
                    if (_hoveredWall != null && e.shift)
                    {
                        _positionAlongWall += e.delta.y * 0.05f;
                        _positionAlongWall = Mathf.Clamp(_positionAlongWall, _width / 2f, _hoveredWall.Length - _width / 2f);
                        e.Use();
                    }
                    break;
            }
        }
        
        private void DrawPreview(SceneView sceneView)
        {
            // Highlight all walls
            var walls = Object.FindObjectsByType<PhysFormWall>(FindObjectsSortMode.None);
            foreach (var wall in walls)
            {
                if (wall == _hoveredWall) continue;
                
                // Draw subtle wall highlight
                Handles.color = new Color(0.5f, 0.5f, 0.5f, 0.2f);
                Handles.DrawLine(wall.StartPoint, wall.EndPoint);
            }
            
            if (_hoveredWall == null)
            {
                // Show instruction at cursor
                Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
                Plane ground = new Plane(Vector3.up, Vector3.zero);
                if (ground.Raycast(ray, out float dist))
                {
                    Vector3 point = ray.GetPoint(dist);
                    Handles.Label(point + Vector3.up * 0.5f, "Click on a wall to place opening", GetLabelStyle());
                }
                return;
            }
            
            // Highlight hovered wall
            Handles.color = _hoverColor;
            DrawWallHighlight(_hoveredWall);
            
            // Calculate opening position
            Vector3 wallDir = _hoveredWall.Direction;
            Vector3 wallNormal = _hoveredWall.Normal;
            Vector3 openingCenter = _hoveredWall.StartPoint + wallDir * _positionAlongWall + 
                                    Vector3.up * (_heightFromFloor + _height / 2f);
            
            // Draw opening preview
            Handles.color = _isValidPlacement ? _validColor : _invalidColor;
            
            // Draw opening rectangle
            Vector3 halfWidthVec = wallDir * (_width / 2f);
            Vector3 halfHeightVec = Vector3.up * (_height / 2f);
            
            Vector3 bl = openingCenter - halfWidthVec - halfHeightVec;
            Vector3 br = openingCenter + halfWidthVec - halfHeightVec;
            Vector3 tr = openingCenter + halfWidthVec + halfHeightVec;
            Vector3 tl = openingCenter - halfWidthVec + halfHeightVec;
            
            Handles.DrawLine(bl, br);
            Handles.DrawLine(br, tr);
            Handles.DrawLine(tr, tl);
            Handles.DrawLine(tl, bl);
            
            // Draw filled preview
            Color fillColor = _isValidPlacement ? _validColor : _invalidColor;
            fillColor.a = 0.2f;
            Handles.color = fillColor;
            Handles.DrawAAConvexPolygon(bl, br, tr, tl);
            
            // Draw door swing arc for doors
            if (_openingType == OpeningType.Door && _openingStyle != OpeningStyle.Sliding)
            {
                DrawSwingArc(openingCenter, wallDir, wallNormal);
            }
            
            // Draw labels
            Vector3 labelPos = openingCenter + wallNormal * 0.5f + Vector3.up * 0.3f;
            
            string label = $"{_openingType}: {_width:F2}m × {_height:F2}m";
            if (!_isValidPlacement)
            {
                label += $"\n{_invalidReason}";
            }
            Handles.Label(labelPos, label, GetLabelStyle());
            
            // Draw position indicator
            Handles.color = _isValidPlacement ? _validColor : _invalidColor;
            Handles.DrawSolidDisc(openingCenter - Vector3.up * (_height / 2f), Vector3.up, 0.05f);
        }
        
        private void DrawWallHighlight(PhysFormWall wall)
        {
            Vector3 start = wall.StartPoint;
            Vector3 end = wall.EndPoint;
            Vector3 up = Vector3.up * wall.Height;
            
            Handles.DrawLine(start, end);
            Handles.DrawLine(start + up, end + up);
            Handles.DrawLine(start, start + up);
            Handles.DrawLine(end, end + up);
        }
        
        private void DrawSwingArc(Vector3 center, Vector3 wallDir, Vector3 wallNormal)
        {
            float swingRadius = _width * 0.9f;
            Vector3 hingePos = center - Vector3.up * (_height / 2f);
            
            if (_swingDirection == SwingDirection.Left)
            {
                hingePos -= wallDir * (_width / 2f);
            }
            else
            {
                hingePos += wallDir * (_width / 2f);
            }
            
            // Draw arc
            Handles.color = new Color(_validColor.r, _validColor.g, _validColor.b, 0.3f);
            
            int segments = 16;
            Vector3 prevPos = hingePos + wallNormal * swingRadius;
            
            for (int i = 1; i <= segments; i++)
            {
                float angle = (90f / segments) * i * Mathf.Deg2Rad;
                float x = Mathf.Cos(angle) * swingRadius;
                float z = Mathf.Sin(angle) * swingRadius;
                
                Vector3 pos = hingePos + wallNormal * x;
                float sign = _swingDirection == SwingDirection.Left ? -1f : 1f;
                pos += wallDir * z * sign;
                
                Handles.DrawLine(prevPos, pos);
                prevPos = pos;
            }
            
            // Draw hinge
            Handles.color = _validColor;
            Handles.DrawSolidDisc(hingePos, Vector3.up, 0.04f);
        }
        
        private void ValidatePlacement()
        {
            _isValidPlacement = true;
            _invalidReason = "";
            
            if (_hoveredWall == null)
            {
                _isValidPlacement = false;
                _invalidReason = "No wall selected";
                return;
            }
            
            float halfWidth = _width / 2f;
            
            // Check horizontal bounds
            if (_positionAlongWall - halfWidth < 0.05f)
            {
                _isValidPlacement = false;
                _invalidReason = "Too close to wall start";
                return;
            }
            
            if (_positionAlongWall + halfWidth > _hoveredWall.Length - 0.05f)
            {
                _isValidPlacement = false;
                _invalidReason = "Too close to wall end";
                return;
            }
            
            // Check vertical bounds
            if (_heightFromFloor < 0)
            {
                _isValidPlacement = false;
                _invalidReason = "Below floor level";
                return;
            }
            
            if (_heightFromFloor + _height > _hoveredWall.Height - 0.05f)
            {
                _isValidPlacement = false;
                _invalidReason = "Exceeds wall height";
                return;
            }
            
            // Check for overlaps with existing openings
            foreach (var existing in _hoveredWall.Openings)
            {
                if (existing == null) continue;
                
                // Check horizontal overlap
                float newLeft = _positionAlongWall - halfWidth;
                float newRight = _positionAlongWall + halfWidth;
                float existLeft = existing.PositionAlongWall - existing.Width / 2f;
                float existRight = existing.PositionAlongWall + existing.Width / 2f;
                
                bool hOverlap = newLeft < existRight && newRight > existLeft;
                
                // Check vertical overlap
                float newBottom = _heightFromFloor;
                float newTop = newBottom + _height;
                float existBottom = existing.HeightFromFloor;
                float existTop = existBottom + existing.Height;
                
                bool vOverlap = newBottom < existTop && newTop > existBottom;
                
                if (hOverlap && vOverlap)
                {
                    _isValidPlacement = false;
                    _invalidReason = "Overlaps existing opening";
                    return;
                }
            }
        }
        
        private PhysFormWall FindWallUnderCursor(Vector2 mousePosition, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            
            PhysFormWall closestWall = null;
            float closestDist = float.MaxValue;
            
            var walls = Object.FindObjectsByType<PhysFormWall>(FindObjectsSortMode.None);
            
            foreach (var wall in walls)
            {
                // Raycast against wall plane
                Vector3 wallCenter = (wall.StartPoint + wall.EndPoint) / 2f + Vector3.up * (wall.Height / 2f);
                Vector3 wallNormal = wall.Normal;
                
                Plane wallPlane = new Plane(wallNormal, wallCenter);
                
                if (wallPlane.Raycast(ray, out float dist))
                {
                    Vector3 point = ray.GetPoint(dist);
                    
                    // Check if point is within wall bounds
                    Vector3 toPoint = point - wall.StartPoint;
                    float alongWall = Vector3.Dot(toPoint, wall.Direction);
                    float verticalPos = point.y;
                    
                    // Check thickness (distance from wall plane)
                    float thicknessDist = Mathf.Abs(Vector3.Dot(toPoint, wallNormal));
                    
                    if (alongWall >= 0 && alongWall <= wall.Length &&
                        verticalPos >= 0 && verticalPos <= wall.Height &&
                        thicknessDist < wall.Thickness / 2f + 0.5f) // Some tolerance
                    {
                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            closestWall = wall;
                            hitPoint = point;
                        }
                    }
                }
            }
            
            return closestWall;
        }
        
        private void CreateOpening()
        {
            if (_hoveredWall == null || !_isValidPlacement)
            {
                Debug.LogWarning("[PhysForm] Cannot create opening: invalid placement");
                return;
            }
            
            // Find or create container
            Transform container = FindOpeningContainer();
            
            // Create opening object
            GameObject openingObj = new GameObject($"{_openingType}_{System.Guid.NewGuid().ToString().Substring(0, 8)}");
            openingObj.transform.SetParent(container);
            
            // Add component
            var opening = openingObj.AddComponent<PhysFormOpening>();
            
            // Configure using serialized properties
            var so = new SerializedObject(opening);
            
            so.FindProperty("openingId").stringValue = System.Guid.NewGuid().ToString();
            so.FindProperty("openingType").enumValueIndex = (int)_openingType;
            so.FindProperty("openingStyle").enumValueIndex = (int)_openingStyle;
            so.FindProperty("positionAlongWall").floatValue = _positionAlongWall;
            so.FindProperty("heightFromFloor").floatValue = _heightFromFloor;
            so.FindProperty("width").floatValue = _width;
            so.FindProperty("height").floatValue = _height;
            so.FindProperty("swingDirection").enumValueIndex = (int)_swingDirection;
            
            so.ApplyModifiedPropertiesWithoutUndo();
            
            // Add to wall
            if (!_hoveredWall.AddOpening(opening))
            {
                Debug.LogError("[PhysForm] Failed to add opening to wall");
                Object.DestroyImmediate(openingObj);
                return;
            }
            
            // Update transform
            opening.UpdateTransform();
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(openingObj, $"Create {_openingType}");
            
            // Select the new opening
            Selection.activeGameObject = openingObj;
            
            Debug.Log($"[PhysForm] Created {_openingType}: {_width:F2}m × {_height:F2}m");
        }
        
        private Transform FindOpeningContainer()
        {
            var building = Object.FindFirstObjectByType<PhysFormBuilding>();
            if (building != null)
            {
                var openings = building.transform.Find("Openings");
                if (openings != null) return openings;
                
                var container = new GameObject("Openings");
                container.transform.SetParent(building.transform);
                return container.transform;
            }
            
            var existingContainer = GameObject.Find("PhysForm Openings");
            if (existingContainer != null) return existingContainer.transform;
            
            var newContainer = new GameObject("PhysForm Openings");
            Undo.RegisterCreatedObjectUndo(newContainer, "Create Opening Container");
            return newContainer.transform;
        }
        
        private GUIStyle GetLabelStyle()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    normal = { textColor = Color.white },
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }
            return _labelStyle;
        }
        
        private void ApplyPreset(OpeningPreset preset)
        {
            switch (preset)
            {
                case OpeningPreset.InteriorDoor:
                    _openingType = OpeningType.Door;
                    _openingStyle = OpeningStyle.Single;
                    _width = 0.9f;
                    _height = 2.1f;
                    _heightFromFloor = 0f;
                    break;
                    
                case OpeningPreset.ExteriorDoor:
                    _openingType = OpeningType.Door;
                    _openingStyle = OpeningStyle.Single;
                    _width = 0.9f;
                    _height = 2.1f;
                    _heightFromFloor = 0f;
                    break;
                    
                case OpeningPreset.DoubleDoor:
                    _openingType = OpeningType.Door;
                    _openingStyle = OpeningStyle.Double;
                    _width = 1.8f;
                    _height = 2.1f;
                    _heightFromFloor = 0f;
                    break;
                    
                case OpeningPreset.FrenchDoor:
                    _openingType = OpeningType.Door;
                    _openingStyle = OpeningStyle.French;
                    _width = 1.5f;
                    _height = 2.1f;
                    _heightFromFloor = 0f;
                    break;
                    
                case OpeningPreset.StandardWindow:
                    _openingType = OpeningType.Window;
                    _openingStyle = OpeningStyle.Double;
                    _width = 1.2f;
                    _height = 1.2f;
                    _heightFromFloor = 0.9f;
                    break;
                    
                case OpeningPreset.PictureWindow:
                    _openingType = OpeningType.Window;
                    _openingStyle = OpeningStyle.Fixed;
                    _width = 2.0f;
                    _height = 1.5f;
                    _heightFromFloor = 0.75f;
                    break;
                    
                case OpeningPreset.CasementWindow:
                    _openingType = OpeningType.Window;
                    _openingStyle = OpeningStyle.Casement;
                    _width = 0.8f;
                    _height = 1.2f;
                    _heightFromFloor = 0.9f;
                    break;
                    
                case OpeningPreset.SlidingWindow:
                    _openingType = OpeningType.Window;
                    _openingStyle = OpeningStyle.Sliding;
                    _width = 1.5f;
                    _height = 1.0f;
                    _heightFromFloor = 0.9f;
                    break;
                    
                case OpeningPreset.Custom:
                    // Keep current values
                    break;
            }
        }
        
        public void DrawToolUI()
        {
            EditorGUILayout.HelpBox(
                "Opening Placement Tool\n\n" +
                "• Click on a wall to place opening\n" +
                "• Tab to cycle presets\n" +
                "• R to flip door swing direction\n" +
                "• Shift+Scroll to adjust position\n" +
                "• Esc to cancel",
                MessageType.Info);
            
            GUILayout.Space(5);
            
            EditorGUI.BeginChangeCheck();
            _selectedPreset = (OpeningPreset)EditorGUILayout.EnumPopup("Preset", _selectedPreset);
            if (EditorGUI.EndChangeCheck())
            {
                ApplyPreset(_selectedPreset);
            }
            
            GUILayout.Space(5);
            
            _openingType = (OpeningType)EditorGUILayout.EnumPopup("Type", _openingType);
            _openingStyle = (OpeningStyle)EditorGUILayout.EnumPopup("Style", _openingStyle);
            
            GUILayout.Space(5);
            
            EditorGUI.BeginChangeCheck();
            _width = EditorGUILayout.FloatField("Width (m)", _width);
            _height = EditorGUILayout.FloatField("Height (m)", _height);
            _heightFromFloor = EditorGUILayout.FloatField("Height from Floor (m)", _heightFromFloor);
            
            if (_openingType == OpeningType.Door)
            {
                _swingDirection = (SwingDirection)EditorGUILayout.EnumPopup("Swing Direction", _swingDirection);
            }
            
            if (EditorGUI.EndChangeCheck())
            {
                _selectedPreset = OpeningPreset.Custom;
            }
            
            GUILayout.Space(5);
            
            // Status
            if (_hoveredWall != null)
            {
                EditorGUILayout.LabelField("Hovering Wall", _hoveredWall.name);
                EditorGUILayout.LabelField("Position", $"{_positionAlongWall:F2}m from start");
                
                if (!_isValidPlacement)
                {
                    EditorGUILayout.HelpBox(_invalidReason, MessageType.Warning);
                }
            }
        }
        
        public void Cancel()
        {
            _hoveredWall = null;
            SceneView.RepaintAll();
        }
        
        public void Cleanup()
        {
            Cancel();
        }
    }
}
