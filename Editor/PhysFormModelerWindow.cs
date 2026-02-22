using System;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Data;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Editor.Tools;
using PhysForm.BuildingModeler.Editor.UI;

namespace PhysForm.BuildingModeler.Editor
{
    /// <summary>
    /// Main editor window for the PhysForm Building Modeler.
    /// Provides access to all building design tools and property editing.
    /// </summary>
    public class PhysFormModelerWindow : EditorWindow
    {
        // Tool modes
        public enum ToolMode
        {
            Select,
            DrawWall,
            DrawFloor,
            PlaceOpening,
            PlaceFurniture
        }
        
        // Current state
        private static PhysFormModelerWindow _instance;
        private ToolMode _currentTool = ToolMode.Select;
        private PhysFormMaterialLibrary _materialLibrary;
        private MaterialDefinition _selectedMaterial;
        
        // Tool instances
        private WallDrawingTool _wallTool;
        private FloorPlacementTool _floorTool;
        private OpeningTool _openingTool;
        
        // UI panels
        private ToolbarPanel _toolbarPanel;
        private PropertiesPanel _propertiesPanel;
        private MaterialPicker _materialPicker;
        
        // Settings
        private PhysFormSettings _settings;
        
        // Scroll positions
        private Vector2 _mainScrollPosition;
        private Vector2 _propertiesScrollPosition;
        
        // Layout
        private float _leftPanelWidth = 250f;
        private float _rightPanelWidth = 280f;
        private bool _showMaterialPicker = false;
        
        // Selected objects
        private GameObject _selectedObject;
        
        // Styles
        private GUIStyle _headerStyle;
        private GUIStyle _toolButtonStyle;
        private GUIStyle _sectionStyle;
        private bool _stylesInitialized;
        
        // Public accessors
        public static PhysFormModelerWindow Instance => _instance;
        public ToolMode CurrentTool => _currentTool;
        public PhysFormMaterialLibrary MaterialLibrary => _materialLibrary;
        public MaterialDefinition SelectedMaterial => _selectedMaterial;
        public PhysFormSettings Settings => _settings;
        
        [MenuItem("PhysForm/Building Modeler", false, 100)]
        public static void ShowWindow()
        {
            var window = GetWindow<PhysFormModelerWindow>();
            window.titleContent = new GUIContent("PhysForm Modeler", EditorGUIUtility.IconContent("d_BuildSettings.SelectedIcon").image);
            window.minSize = new Vector2(800, 600);
            window.Show();
        }
        
        [MenuItem("PhysForm/Create Material Library", false, 200)]
        public static void CreateMaterialLibrary()
        {
            var library = CreateInstance<PhysFormMaterialLibrary>();
            library.CreateDefaultMaterials();
            
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Material Library",
                "PhysFormMaterials",
                "asset",
                "Choose a location for the material library");
            
            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.CreateAsset(library, path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = library;
                
                Debug.Log($"[PhysForm] Created material library with {library.Count} materials at {path}");
            }
        }
        
        private void OnEnable()
        {
            _instance = this;
            
            // Load or create settings
            LoadSettings();
            
            // Try to load default material library
            LoadMaterialLibrary();
            
            // Initialize tools
            InitializeTools();
            
            // Subscribe to scene GUI
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += OnSelectionChanged;
            
            // Force repaint when scene changes
            Undo.undoRedoPerformed += Repaint;
        }
        
        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            Selection.selectionChanged -= OnSelectionChanged;
            Undo.undoRedoPerformed -= Repaint;
            
            // Cleanup tools
            _wallTool?.Cleanup();
            _floorTool?.Cleanup();
            _openingTool?.Cleanup();
            
            if (_instance == this)
            {
                _instance = null;
            }
        }
        
        private void LoadSettings()
        {
            _settings = new PhysFormSettings();
            
            // Load from EditorPrefs
            _settings.GridSize = EditorPrefs.GetFloat("PhysForm.GridSize", 0.1f);
            _settings.WallHeight = EditorPrefs.GetFloat("PhysForm.WallHeight", 2.7f);
            _settings.WallThickness = EditorPrefs.GetFloat("PhysForm.WallThickness", 0.15f);
            _settings.FloorThickness = EditorPrefs.GetFloat("PhysForm.FloorThickness", 0.2f);
            _settings.SnapToGrid = EditorPrefs.GetBool("PhysForm.SnapToGrid", true);
            _settings.OrthogonalMode = EditorPrefs.GetBool("PhysForm.OrthogonalMode", true);
            _settings.ShowMeasurements = EditorPrefs.GetBool("PhysForm.ShowMeasurements", true);
        }
        
        private void SaveSettings()
        {
            EditorPrefs.SetFloat("PhysForm.GridSize", _settings.GridSize);
            EditorPrefs.SetFloat("PhysForm.WallHeight", _settings.WallHeight);
            EditorPrefs.SetFloat("PhysForm.WallThickness", _settings.WallThickness);
            EditorPrefs.SetFloat("PhysForm.FloorThickness", _settings.FloorThickness);
            EditorPrefs.SetBool("PhysForm.SnapToGrid", _settings.SnapToGrid);
            EditorPrefs.SetBool("PhysForm.OrthogonalMode", _settings.OrthogonalMode);
            EditorPrefs.SetBool("PhysForm.ShowMeasurements", _settings.ShowMeasurements);
        }
        
        private void LoadMaterialLibrary()
        {
            // Try to load from Resources first
            _materialLibrary = Resources.Load<PhysFormMaterialLibrary>("PhysFormMaterials");
            
            // If not found, search project
            if (_materialLibrary == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:PhysFormMaterialLibrary");
                if (guids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    _materialLibrary = AssetDatabase.LoadAssetAtPath<PhysFormMaterialLibrary>(path);
                }
            }
            
            // Set default material
            if (_materialLibrary != null && _materialLibrary.Count > 0)
            {
                _selectedMaterial = _materialLibrary.GetMaterial("concrete_normal") ?? _materialLibrary.Materials[0];
            }
        }
        
        private void InitializeTools()
        {
            _wallTool = new WallDrawingTool(this);
            _floorTool = new FloorPlacementTool(this);
            _openingTool = new OpeningTool(this);
            
            _toolbarPanel = new ToolbarPanel(this);
            _propertiesPanel = new PropertiesPanel(this);
            _materialPicker = new MaterialPicker(this);
        }
        
        private void InitializeStyles()
        {
            if (_stylesInitialized) return;
            
            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(5, 5, 8, 8)
            };
            
            _toolButtonStyle = new GUIStyle(EditorStyles.miniButton)
            {
                fixedHeight = 40,
                fixedWidth = 60,
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                imagePosition = ImagePosition.ImageAbove
            };
            
            _sectionStyle = new GUIStyle("box")
            {
                padding = new RectOffset(10, 10, 10, 10),
                margin = new RectOffset(5, 5, 5, 5)
            };
            
            _stylesInitialized = true;
        }
        
        private void OnGUI()
        {
            InitializeStyles();
            
            EditorGUILayout.BeginHorizontal();
            
            // Left panel - Tools & Settings
            DrawLeftPanel();
            
            // Center - Info/Preview
            DrawCenterPanel();
            
            // Right panel - Properties
            DrawRightPanel();
            
            EditorGUILayout.EndHorizontal();
            
            // Handle keyboard shortcuts
            HandleKeyboardShortcuts();
        }
        
        private void DrawLeftPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(_leftPanelWidth));
            
            // Header
            GUILayout.Label("PhysForm Building Modeler", _headerStyle);
            GUILayout.Space(5);
            
            _mainScrollPosition = EditorGUILayout.BeginScrollView(_mainScrollPosition);
            
            // Tools section
            EditorGUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Tools", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (DrawToolButton("Select", ToolMode.Select, "d_RectTool"))
            {
                SetTool(ToolMode.Select);
            }
            if (DrawToolButton("Wall", ToolMode.DrawWall, "d_Grid.MoveTool"))
            {
                SetTool(ToolMode.DrawWall);
            }
            if (DrawToolButton("Floor", ToolMode.DrawFloor, "d_RectTransform Icon"))
            {
                SetTool(ToolMode.DrawFloor);
            }
            if (DrawToolButton("Opening", ToolMode.PlaceOpening, "d_ViewToolOrbit"))
            {
                SetTool(ToolMode.PlaceOpening);
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            // Settings section
            EditorGUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Settings", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            
            _settings.SnapToGrid = EditorGUILayout.Toggle("Snap to Grid", _settings.SnapToGrid);
            _settings.GridSize = EditorGUILayout.FloatField("Grid Size (m)", _settings.GridSize);
            _settings.OrthogonalMode = EditorGUILayout.Toggle("Orthogonal Mode", _settings.OrthogonalMode);
            _settings.ShowMeasurements = EditorGUILayout.Toggle("Show Measurements", _settings.ShowMeasurements);
            
            GUILayout.Space(5);
            GUILayout.Label("Default Dimensions", EditorStyles.miniLabel);
            _settings.WallHeight = EditorGUILayout.FloatField("Wall Height (m)", _settings.WallHeight);
            _settings.WallThickness = EditorGUILayout.FloatField("Wall Thickness (m)", _settings.WallThickness);
            _settings.FloorThickness = EditorGUILayout.FloatField("Floor Thickness (m)", _settings.FloorThickness);
            
            if (EditorGUI.EndChangeCheck())
            {
                SaveSettings();
                SceneView.RepaintAll();
            }
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            // Material Library section
            EditorGUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Material Library", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            _materialLibrary = (PhysFormMaterialLibrary)EditorGUILayout.ObjectField(
                _materialLibrary, typeof(PhysFormMaterialLibrary), false);
            if (EditorGUI.EndChangeCheck() && _materialLibrary != null)
            {
                if (_materialLibrary.Count > 0)
                {
                    _selectedMaterial = _materialLibrary.Materials[0];
                }
            }
            
            if (_materialLibrary == null)
            {
                EditorGUILayout.HelpBox("No material library loaded. Create one using PhysForm > Create Material Library", MessageType.Warning);
                
                if (GUILayout.Button("Create Material Library"))
                {
                    CreateMaterialLibrary();
                }
            }
            else
            {
                GUILayout.Label($"Materials: {_materialLibrary.Count}", EditorStyles.miniLabel);
                
                if (_selectedMaterial != null)
                {
                    GUILayout.Space(5);
                    EditorGUILayout.BeginHorizontal();
                    
                    // Color preview
                    Rect colorRect = GUILayoutUtility.GetRect(20, 20, GUILayout.Width(20));
                    EditorGUI.DrawRect(colorRect, _selectedMaterial.editorColor);
                    
                    GUILayout.Label(_selectedMaterial.displayName, EditorStyles.boldLabel);
                    EditorGUILayout.EndHorizontal();
                }
                
                if (GUILayout.Button("Select Material..."))
                {
                    _showMaterialPicker = true;
                }
            }
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            // Actions section
            EditorGUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Actions", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Create Building Container"))
            {
                CreateBuildingContainer();
            }
            
            GUILayout.Space(5);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Export FBX"))
            {
                Export.PhysFormExporter.ExportSelectedToFBX();
            }
            if (GUILayout.Button("Export glTF"))
            {
                Export.PhysFormExporter.ExportSelectedToGLTF();
            }
            EditorGUILayout.EndHorizontal();
            
            if (GUILayout.Button("Create Prefab"))
            {
                Export.PhysFormExporter.CreatePrefab();
            }
            
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }
        
        private void DrawCenterPanel()
        {
            EditorGUILayout.BeginVertical();
            
            // Material picker overlay
            if (_showMaterialPicker)
            {
                DrawMaterialPickerOverlay();
            }
            else
            {
                // Tool-specific info
                DrawToolInfo();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawRightPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(_rightPanelWidth));
            
            GUILayout.Label("Properties", _headerStyle);
            
            _propertiesScrollPosition = EditorGUILayout.BeginScrollView(_propertiesScrollPosition);
            
            if (_selectedObject != null)
            {
                _propertiesPanel.DrawProperties(_selectedObject);
            }
            else
            {
                EditorGUILayout.HelpBox("Select a PhysForm element to view its properties.", MessageType.Info);
            }
            
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }
        
        private void DrawToolInfo()
        {
            EditorGUILayout.BeginVertical(_sectionStyle);
            
            switch (_currentTool)
            {
                case ToolMode.Select:
                    GUILayout.Label("Select Tool", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox(
                        "Click on elements in the Scene view to select them.\n\n" +
                        "Keyboard Shortcuts:\n" +
                        "• W - Wall Tool\n" +
                        "• F - Floor Tool\n" +
                        "• O - Opening Tool\n" +
                        "• Esc - Cancel / Select Tool",
                        MessageType.Info);
                    break;
                    
                case ToolMode.DrawWall:
                    GUILayout.Label("Wall Drawing Tool", EditorStyles.boldLabel);
                    _wallTool.DrawToolUI();
                    break;
                    
                case ToolMode.DrawFloor:
                    GUILayout.Label("Floor Placement Tool", EditorStyles.boldLabel);
                    _floorTool.DrawToolUI();
                    break;
                    
                case ToolMode.PlaceOpening:
                    GUILayout.Label("Opening Placement Tool", EditorStyles.boldLabel);
                    _openingTool.DrawToolUI();
                    break;
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawMaterialPickerOverlay()
        {
            EditorGUILayout.BeginVertical(_sectionStyle);
            
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Select Material", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("✕", GUILayout.Width(25)))
            {
                _showMaterialPicker = false;
            }
            EditorGUILayout.EndHorizontal();
            
            GUILayout.Space(5);
            
            var newMaterial = _materialPicker.DrawPicker(_selectedMaterial);
            if (newMaterial != _selectedMaterial)
            {
                _selectedMaterial = newMaterial;
                _showMaterialPicker = false;
                Repaint();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private bool DrawToolButton(string label, ToolMode mode, string iconName)
        {
            bool isSelected = _currentTool == mode;
            
            var content = new GUIContent(label);
            var icon = EditorGUIUtility.IconContent(iconName);
            if (icon != null && icon.image != null)
            {
                content.image = icon.image;
            }
            
            var oldColor = GUI.backgroundColor;
            if (isSelected)
            {
                GUI.backgroundColor = new Color(0.6f, 0.8f, 1f);
            }
            
            bool clicked = GUILayout.Button(content, _toolButtonStyle);
            
            GUI.backgroundColor = oldColor;
            
            return clicked;
        }
        
        public void SetTool(ToolMode mode)
        {
            if (_currentTool == mode) return;
            
            // Cleanup previous tool
            switch (_currentTool)
            {
                case ToolMode.DrawWall:
                    _wallTool?.Cancel();
                    break;
                case ToolMode.DrawFloor:
                    _floorTool?.Cancel();
                    break;
                case ToolMode.PlaceOpening:
                    _openingTool?.Cancel();
                    break;
            }
            
            _currentTool = mode;
            SceneView.RepaintAll();
            Repaint();
        }
        
        public void SetSelectedMaterial(MaterialDefinition material)
        {
            _selectedMaterial = material;
            Repaint();
        }
        
        private void OnSceneGUI(SceneView sceneView)
        {
            // Draw grid
            if (_settings.SnapToGrid)
            {
                DrawGrid(sceneView);
            }
            
            // Dispatch to current tool
            switch (_currentTool)
            {
                case ToolMode.DrawWall:
                    _wallTool?.OnSceneGUI(sceneView);
                    break;
                case ToolMode.DrawFloor:
                    _floorTool?.OnSceneGUI(sceneView);
                    break;
                case ToolMode.PlaceOpening:
                    _openingTool?.OnSceneGUI(sceneView);
                    break;
            }
            
            // Consume mouse events when using tools
            if (_currentTool != ToolMode.Select)
            {
                int controlId = GUIUtility.GetControlID(FocusType.Passive);
                HandleUtility.AddDefaultControl(controlId);
            }
        }
        
        private void DrawGrid(SceneView sceneView)
        {
            float gridSize = _settings.GridSize;
            float extent = 50f;
            
            Handles.color = new Color(0.5f, 0.5f, 0.5f, 0.15f);
            
            for (float x = -extent; x <= extent; x += gridSize)
            {
                Handles.DrawLine(new Vector3(x, 0, -extent), new Vector3(x, 0, extent));
            }
            
            for (float z = -extent; z <= extent; z += gridSize)
            {
                Handles.DrawLine(new Vector3(-extent, 0, z), new Vector3(extent, 0, z));
            }
        }
        
        private void OnSelectionChanged()
        {
            _selectedObject = Selection.activeGameObject;
            Repaint();
        }
        
        private void HandleKeyboardShortcuts()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            
            switch (e.keyCode)
            {
                case KeyCode.W:
                    if (!e.control && !e.shift)
                    {
                        SetTool(ToolMode.DrawWall);
                        e.Use();
                    }
                    break;
                    
                case KeyCode.F:
                    if (!e.control && !e.shift)
                    {
                        SetTool(ToolMode.DrawFloor);
                        e.Use();
                    }
                    break;
                    
                case KeyCode.O:
                    if (!e.control && !e.shift)
                    {
                        SetTool(ToolMode.PlaceOpening);
                        e.Use();
                    }
                    break;
                    
                case KeyCode.Escape:
                    SetTool(ToolMode.Select);
                    _showMaterialPicker = false;
                    e.Use();
                    break;
            }
        }
        
        private void CreateBuildingContainer()
        {
            var container = new GameObject("PhysForm Building");
            container.AddComponent<PhysFormBuilding>();
            
            // Create sub-containers
            new GameObject("Walls").transform.SetParent(container.transform);
            new GameObject("Floors").transform.SetParent(container.transform);
            new GameObject("Openings").transform.SetParent(container.transform);
            
            Undo.RegisterCreatedObjectUndo(container, "Create Building Container");
            Selection.activeGameObject = container;
            
            Debug.Log("[PhysForm] Created building container");
        }
    }
    
    /// <summary>
    /// Settings for the PhysForm modeler.
    /// </summary>
    [Serializable]
    public class PhysFormSettings
    {
        public float GridSize = 0.1f;
        public float WallHeight = 2.7f;
        public float WallThickness = 0.15f;
        public float FloorThickness = 0.2f;
        public bool SnapToGrid = true;
        public bool OrthogonalMode = true;
        public bool ShowMeasurements = true;
    }
    
    /// <summary>
    /// Component to mark a GameObject as a PhysForm building root.
    /// </summary>
    [AddComponentMenu("PhysForm/Building")]
    public class PhysFormBuilding : MonoBehaviour
    {
        public string buildingName = "Untitled Building";
        public string buildingId;
        public Vector2 geoLocation;
        public float elevation;
        
        private void Reset()
        {
            buildingId = System.Guid.NewGuid().ToString();
        }
        
        public PhysFormWall[] GetWalls()
        {
            return GetComponentsInChildren<PhysFormWall>();
        }
        
        public PhysFormFloor[] GetFloors()
        {
            return GetComponentsInChildren<PhysFormFloor>();
        }
        
        public PhysFormOpening[] GetOpenings()
        {
            return GetComponentsInChildren<PhysFormOpening>();
        }
    }
}
