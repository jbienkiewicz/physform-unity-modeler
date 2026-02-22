using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// Hierarchical tree view panel for building structure.
    /// Shows Building → Floors → Rooms/Stairs with selection sync.
    /// </summary>
    public class HierarchyPanel : EditorWindow
    {
        #region Fields
        
        private PhysFormBuilding targetBuilding;
        private BuildingTreeView treeView;
        private TreeViewState treeViewState;
        private SearchField searchField;
        private string searchString = "";
        
        private Vector2 scrollPosition;
        private float lastRefreshTime;
        private const float REFRESH_INTERVAL = 0.5f;
        
        #endregion
        
        #region Window Management
        
        [MenuItem("PhysForm/Hierarchy Panel", false, 50)]
        public static void ShowWindow()
        {
            var window = GetWindow<HierarchyPanel>("Building Hierarchy");
            window.minSize = new Vector2(250, 300);
            window.Show();
        }
        
        public static HierarchyPanel GetOrCreatePanel()
        {
            return GetWindow<HierarchyPanel>("Building Hierarchy", false);
        }
        
        #endregion
        
        #region Unity Callbacks
        
        private void OnEnable()
        {
            treeViewState = new TreeViewState();
            searchField = new SearchField();
            
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            
            FindTargetBuilding();
            RefreshTreeView();
        }
        
        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
        }
        
        private void OnGUI()
        {
            DrawToolbar();
            
            if (targetBuilding == null)
            {
                DrawNoBuildingMessage();
                return;
            }
            
            // Auto-refresh periodically
            if (Time.realtimeSinceStartup - lastRefreshTime > REFRESH_INTERVAL)
            {
                RefreshTreeView();
                lastRefreshTime = Time.realtimeSinceStartup;
            }
            
            DrawTreeView();
        }
        
        #endregion
        
        #region Drawing
        
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            
            // Building selector
            EditorGUI.BeginChangeCheck();
            targetBuilding = EditorGUILayout.ObjectField(targetBuilding, typeof(PhysFormBuilding), 
                true, GUILayout.Width(150)) as PhysFormBuilding;
            if (EditorGUI.EndChangeCheck())
            {
                RefreshTreeView();
            }
            
            // Find building button
            if (GUILayout.Button("Find", EditorStyles.toolbarButton, GUILayout.Width(40)))
            {
                FindTargetBuilding();
            }
            
            GUILayout.FlexibleSpace();
            
            // Search field
            EditorGUI.BeginChangeCheck();
            searchString = searchField.OnToolbarGUI(searchString, GUILayout.Width(150));
            if (EditorGUI.EndChangeCheck() && treeView != null)
            {
                treeView.searchString = searchString;
            }
            
            // Refresh button
            if (GUILayout.Button(EditorGUIUtility.IconContent("Refresh"), 
                EditorStyles.toolbarButton, GUILayout.Width(28)))
            {
                RefreshTreeView();
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawNoBuildingMessage()
        {
            EditorGUILayout.Space(20);
            EditorGUILayout.HelpBox(
                "No PhysFormBuilding found in scene.\n\n" +
                "Create one using PhysForm → Create Building, or assign one above.",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            if (GUILayout.Button("Create New Building"))
            {
                CreateNewBuilding();
            }
        }
        
        private void DrawTreeView()
        {
            if (treeView == null) return;
            
            Rect treeViewRect = GUILayoutUtility.GetRect(0, position.width, 
                0, position.height - EditorGUIUtility.singleLineHeight - 10);
            treeView.OnGUI(treeViewRect);
        }
        
        #endregion
        
        #region Tree View Management
        
        private void FindTargetBuilding()
        {
            if (targetBuilding != null) return;
            
            // Try to find from selection first
            if (Selection.activeGameObject != null)
            {
                targetBuilding = Selection.activeGameObject.GetComponentInParent<PhysFormBuilding>();
            }
            
            // Otherwise find any in scene
            if (targetBuilding == null)
            {
                targetBuilding = FindObjectOfType<PhysFormBuilding>();
            }
            
            if (targetBuilding != null)
            {
                RefreshTreeView();
            }
        }
        
        private void RefreshTreeView()
        {
            if (targetBuilding == null)
            {
                treeView = null;
                return;
            }
            
            var items = BuildTreeItems();
            treeView = new BuildingTreeView(treeViewState, items);
            treeView.searchString = searchString;
            treeView.onSelectionChanged = OnTreeSelectionChanged;
            treeView.onContextMenu = ShowContextMenu;
            
            // Expand first level by default
            treeView.ExpandAll();
            
            Repaint();
        }
        
        private List<TreeViewItem> BuildTreeItems()
        {
            var items = new List<TreeViewItem>();
            int id = 1;
            
            // Root: Building
            var buildingItem = new BuildingTreeViewItem(id++, 0, targetBuilding.BuildingName, targetBuilding.gameObject)
            {
                icon = EditorGUIUtility.IconContent("BuildSettings.Standalone").image as Texture2D
            };
            items.Add(buildingItem);
            
            // Get floors
            var floors = targetBuilding.GetFloorLevels();
            
            foreach (var level in floors)
            {
                var floorItem = new BuildingTreeViewItem(id++, 1, $"Floor {level}", null)
                {
                    icon = EditorGUIUtility.IconContent("HorizontalSplit").image as Texture2D,
                    floorLevel = level
                };
                items.Add(floorItem);
                
                // Rooms on this floor
                var rooms = targetBuilding.GetRoomsOnFloor(level);
                foreach (var room in rooms)
                {
                    var roomItem = new BuildingTreeViewItem(id++, 2, GetRoomDisplayName(room), room.gameObject)
                    {
                        icon = EditorGUIUtility.IconContent("Grid.FillTool").image as Texture2D,
                        elementType = ElementType.Room
                    };
                    items.Add(roomItem);
                    
                    // Walls in room
                    // Note: would need Room component to track walls
                }
                
                // Walls on this floor
                var walls = targetBuilding.GetWallsOnFloor(level);
                if (walls.Length > 0)
                {
                    var wallsFolder = new BuildingTreeViewItem(id++, 2, $"Walls ({walls.Length})", null)
                    {
                        icon = EditorGUIUtility.IconContent("Grid.BoxTool").image as Texture2D
                    };
                    items.Add(wallsFolder);
                    
                    foreach (var wall in walls)
                    {
                        var wallItem = new BuildingTreeViewItem(id++, 3, GetWallDisplayName(wall), wall.gameObject)
                        {
                            icon = EditorGUIUtility.IconContent("Grid.BoxTool").image as Texture2D,
                            elementType = ElementType.Wall
                        };
                        items.Add(wallItem);
                        
                        // Openings
                        var openings = wall.GetOpenings();
                        foreach (var opening in openings)
                        {
                            string openingName = opening.Type == OpeningType.Door ? "Door" : "Window";
                            var openingItem = new BuildingTreeViewItem(id++, 4, openingName, opening.gameObject)
                            {
                                icon = GetOpeningIcon(opening.Type),
                                elementType = opening.Type == OpeningType.Door ? ElementType.Door : ElementType.Window
                            };
                            items.Add(openingItem);
                        }
                    }
                }
                
                // Floors (slabs) on this level
                var floorSlabs = targetBuilding.GetFloorsOnFloor(level);
                if (floorSlabs.Length > 0)
                {
                    var floorsFolder = new BuildingTreeViewItem(id++, 2, $"Floor Slabs ({floorSlabs.Length})", null)
                    {
                        icon = EditorGUIUtility.IconContent("HorizontalSplit").image as Texture2D
                    };
                    items.Add(floorsFolder);
                    
                    foreach (var slab in floorSlabs)
                    {
                        var slabItem = new BuildingTreeViewItem(id++, 3, GetFloorDisplayName(slab), slab.gameObject)
                        {
                            icon = EditorGUIUtility.IconContent("HorizontalSplit").image as Texture2D,
                            elementType = ElementType.Floor
                        };
                        items.Add(slabItem);
                    }
                }
            }
            
            // Stairs (not tied to specific floor)
            var stairs = targetBuilding.GetStairs();
            if (stairs.Length > 0)
            {
                var stairsFolder = new BuildingTreeViewItem(id++, 1, $"Stairs ({stairs.Length})", null)
                {
                    icon = EditorGUIUtility.IconContent("UpArrow").image as Texture2D
                };
                items.Add(stairsFolder);
                
                foreach (var stair in stairs)
                {
                    var stairItem = new BuildingTreeViewItem(id++, 2, GetStairDisplayName(stair), stair.gameObject)
                    {
                        icon = EditorGUIUtility.IconContent("UpArrow").image as Texture2D,
                        elementType = ElementType.Stair
                    };
                    items.Add(stairItem);
                }
            }
            
            return items;
        }
        
        #endregion
        
        #region Display Names
        
        private string GetRoomDisplayName(Room room)
        {
            string typeName = room.roomType.ToString();
            if (!string.IsNullOrEmpty(room.customName))
            {
                return $"{room.customName} ({typeName})";
            }
            return $"{typeName} ({room.area:F1}m²)";
        }
        
        private string GetWallDisplayName(PhysFormWall wall)
        {
            return $"Wall ({wall.Length:F2}m × {wall.Height:F2}m)";
        }
        
        private string GetFloorDisplayName(PhysFormFloor floor)
        {
            if (floor.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                var bounds = mf.sharedMesh.bounds;
                return $"Floor ({bounds.size.x:F1}m × {bounds.size.z:F1}m)";
            }
            return "Floor";
        }
        
        private string GetStairDisplayName(PhysFormStair stair)
        {
            return $"{stair.stairData.type} Stair ({stair.stairData.numSteps} steps)";
        }
        
        private Texture2D GetOpeningIcon(OpeningType type)
        {
            return type == OpeningType.Door
                ? EditorGUIUtility.IconContent("d_GridBrush Icon").image as Texture2D
                : EditorGUIUtility.IconContent("View Icon").image as Texture2D;
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnSelectionChanged()
        {
            // Sync tree selection with Unity selection
            if (treeView == null || Selection.activeGameObject == null) return;
            
            // Find and select the item in tree
            var selectedItem = FindItemByGameObject(Selection.activeGameObject);
            if (selectedItem != null)
            {
                treeView.SetSelection(new[] { selectedItem.id }, TreeViewSelectionOptions.RevealAndFrame);
            }
        }
        
        private void OnHierarchyChanged()
        {
            // Schedule refresh on next frame to avoid conflicts
            EditorApplication.delayCall += RefreshTreeView;
        }
        
        private void OnTreeSelectionChanged(IList<int> selectedIds)
        {
            if (selectedIds.Count == 0) return;
            
            var selectedObjects = new List<GameObject>();
            
            foreach (var id in selectedIds)
            {
                var item = FindItemById(id);
                if (item?.targetObject != null)
                {
                    selectedObjects.Add(item.targetObject);
                }
            }
            
            if (selectedObjects.Count > 0)
            {
                Selection.objects = selectedObjects.ToArray();
            }
        }
        
        #endregion
        
        #region Context Menu
        
        private void ShowContextMenu(BuildingTreeViewItem item)
        {
            var menu = new GenericMenu();
            
            if (item.targetObject != null)
            {
                menu.AddItem(new GUIContent("Select in Hierarchy"), false, 
                    () => Selection.activeGameObject = item.targetObject);
                menu.AddItem(new GUIContent("Frame in Scene"), false,
                    () => SceneView.FrameLastActiveSceneView());
                menu.AddSeparator("");
            }
            
            // Add element options
            switch (item.elementType)
            {
                case ElementType.None:
                    if (item.floorLevel >= 0)
                    {
                        menu.AddItem(new GUIContent("Add Room"), false, () => AddRoom(item.floorLevel));
                        menu.AddItem(new GUIContent("Add Wall"), false, () => AddWall(item.floorLevel));
                    }
                    else if (item.depth == 0)  // Building
                    {
                        menu.AddItem(new GUIContent("Add Floor"), false, AddFloor);
                        menu.AddItem(new GUIContent("Add Stair"), false, AddStair);
                    }
                    break;
                    
                case ElementType.Wall:
                    menu.AddItem(new GUIContent("Add Door"), false, () => AddOpening(item, OpeningType.Door));
                    menu.AddItem(new GUIContent("Add Window"), false, () => AddOpening(item, OpeningType.Window));
                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Delete Wall"), false, () => DeleteElement(item));
                    break;
                    
                case ElementType.Room:
                case ElementType.Floor:
                case ElementType.Stair:
                case ElementType.Door:
                case ElementType.Window:
                    menu.AddItem(new GUIContent($"Delete {item.elementType}"), false, () => DeleteElement(item));
                    break;
            }
            
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Refresh Tree"), false, RefreshTreeView);
            
            menu.ShowAsContext();
        }
        
        #endregion
        
        #region Actions
        
        private void CreateNewBuilding()
        {
            var buildingGO = new GameObject("PhysForm Building");
            targetBuilding = buildingGO.AddComponent<PhysFormBuilding>();
            Selection.activeGameObject = buildingGO;
            RefreshTreeView();
        }
        
        private void AddFloor()
        {
            if (targetBuilding == null) return;
            
            // Calculate next floor level
            var floors = targetBuilding.GetFloorLevels();
            int nextLevel = floors.Length > 0 ? floors.Max() + 1 : 0;
            
            // Create floor slab
            var floorGO = new GameObject($"Floor_{nextLevel}");
            floorGO.transform.SetParent(targetBuilding.transform);
            floorGO.transform.localPosition = new Vector3(0, nextLevel * 3f, 0);  // 3m floor height
            
            var floor = floorGO.AddComponent<PhysFormFloor>();
            floor.FloorLevel = nextLevel;
            
            Selection.activeGameObject = floorGO;
            RefreshTreeView();
        }
        
        private void AddRoom(int floorLevel)
        {
            if (targetBuilding == null) return;
            
            var roomGO = new GameObject($"Room_Floor{floorLevel}");
            roomGO.transform.SetParent(targetBuilding.transform);
            roomGO.transform.localPosition = new Vector3(0, floorLevel * 3f, 0);
            
            var room = roomGO.AddComponent<Room>();
            room.floorLevel = floorLevel;
            
            Selection.activeGameObject = roomGO;
            RefreshTreeView();
        }
        
        private void AddWall(int floorLevel)
        {
            if (targetBuilding == null) return;
            
            var wallGO = new GameObject($"Wall_Floor{floorLevel}");
            wallGO.transform.SetParent(targetBuilding.transform);
            wallGO.transform.localPosition = new Vector3(0, floorLevel * 3f, 0);
            
            var wall = wallGO.AddComponent<PhysFormWall>();
            wall.FloorLevel = floorLevel;
            wall.Height = 2.7f;  // Default wall height
            
            Selection.activeGameObject = wallGO;
            RefreshTreeView();
        }
        
        private void AddStair()
        {
            if (targetBuilding == null) return;
            
            var stairGO = new GameObject("Stair");
            stairGO.transform.SetParent(targetBuilding.transform);
            
            var stair = stairGO.AddComponent<PhysFormStair>();
            
            Selection.activeGameObject = stairGO;
            RefreshTreeView();
        }
        
        private void AddOpening(BuildingTreeViewItem wallItem, OpeningType type)
        {
            if (wallItem?.targetObject == null) return;
            
            var wall = wallItem.targetObject.GetComponent<PhysFormWall>();
            if (wall == null) return;
            
            string name = type == OpeningType.Door ? "Door" : "Window";
            var openingGO = new GameObject(name);
            openingGO.transform.SetParent(wall.transform);
            openingGO.transform.localPosition = Vector3.zero;
            
            var opening = openingGO.AddComponent<PhysFormOpening>();
            opening.Type = type;
            opening.Width = type == OpeningType.Door ? 0.9f : 1.2f;
            opening.Height = type == OpeningType.Door ? 2.1f : 1.2f;
            opening.SillHeight = type == OpeningType.Door ? 0f : 0.9f;
            
            Selection.activeGameObject = openingGO;
            RefreshTreeView();
        }
        
        private void DeleteElement(BuildingTreeViewItem item)
        {
            if (item?.targetObject == null) return;
            
            if (EditorUtility.DisplayDialog("Delete Element",
                $"Delete {item.displayName}?", "Delete", "Cancel"))
            {
                Undo.DestroyObjectImmediate(item.targetObject);
                RefreshTreeView();
            }
        }
        
        #endregion
        
        #region Item Lookup
        
        private BuildingTreeViewItem FindItemById(int id)
        {
            if (treeView == null) return null;
            return treeView.GetRows().FirstOrDefault(r => r.id == id) as BuildingTreeViewItem;
        }
        
        private BuildingTreeViewItem FindItemByGameObject(GameObject go)
        {
            if (treeView == null) return null;
            return treeView.GetRows()
                .OfType<BuildingTreeViewItem>()
                .FirstOrDefault(item => item.targetObject == go);
        }
        
        #endregion
    }
    
    #region Tree View Item
    
    /// <summary>
    /// Element type for tree view items.
    /// </summary>
    public enum ElementType
    {
        None,
        Room,
        Wall,
        Floor,
        Stair,
        Door,
        Window
    }
    
    /// <summary>
    /// Custom tree view item for building elements.
    /// </summary>
    public class BuildingTreeViewItem : TreeViewItem
    {
        public GameObject targetObject;
        public ElementType elementType = ElementType.None;
        public int floorLevel = -1;
        
        public BuildingTreeViewItem(int id, int depth, string displayName, GameObject target)
            : base(id, depth, displayName)
        {
            this.targetObject = target;
        }
    }
    
    #endregion
    
    #region Building Tree View
    
    /// <summary>
    /// IMGUI TreeView implementation for building hierarchy.
    /// </summary>
    public class BuildingTreeView : TreeView
    {
        private List<TreeViewItem> allItems;
        
        public Action<IList<int>> onSelectionChanged;
        public Action<BuildingTreeViewItem> onContextMenu;
        
        public BuildingTreeView(TreeViewState state, List<TreeViewItem> items) : base(state)
        {
            allItems = items;
            Reload();
        }
        
        protected override TreeViewItem BuildRoot()
        {
            var root = new TreeViewItem(0, -1, "Root");
            
            // Build tree structure
            SetupParentsAndChildrenFromDepths(root, allItems);
            
            return root;
        }
        
        protected override void SelectionChanged(IList<int> selectedIds)
        {
            base.SelectionChanged(selectedIds);
            onSelectionChanged?.Invoke(selectedIds);
        }
        
        protected override void ContextClickedItem(int id)
        {
            var item = FindItem(id, rootItem) as BuildingTreeViewItem;
            if (item != null)
            {
                onContextMenu?.Invoke(item);
            }
        }
        
        protected override void DoubleClickedItem(int id)
        {
            var item = FindItem(id, rootItem) as BuildingTreeViewItem;
            if (item?.targetObject != null)
            {
                Selection.activeGameObject = item.targetObject;
                SceneView.FrameLastActiveSceneView();
            }
        }
        
        protected override void RowGUI(RowGUIArgs args)
        {
            var item = args.item as BuildingTreeViewItem;
            
            // Draw icon
            if (item?.icon != null)
            {
                Rect iconRect = args.rowRect;
                iconRect.x += GetContentIndent(item);
                iconRect.width = 16;
                GUI.DrawTexture(iconRect, item.icon, ScaleMode.ScaleToFit);
            }
            
            // Draw label
            Rect labelRect = args.rowRect;
            labelRect.x += GetContentIndent(item) + 18;
            
            // Color based on element type
            var style = new GUIStyle(EditorStyles.label);
            if (item != null)
            {
                switch (item.elementType)
                {
                    case ElementType.Room:
                        style.normal.textColor = new Color(0.4f, 0.7f, 0.4f);
                        break;
                    case ElementType.Wall:
                        style.normal.textColor = new Color(0.7f, 0.7f, 0.5f);
                        break;
                    case ElementType.Door:
                    case ElementType.Window:
                        style.normal.textColor = new Color(0.5f, 0.6f, 0.8f);
                        break;
                    case ElementType.Stair:
                        style.normal.textColor = new Color(0.8f, 0.6f, 0.5f);
                        break;
                }
            }
            
            GUI.Label(labelRect, args.label, style);
        }
        
        protected override bool CanMultiSelect(TreeViewItem item) => true;
        
        protected override bool CanRename(TreeViewItem item) => false;
        
        protected override bool CanStartDrag(CanStartDragArgs args) => false;
    }
    
    #endregion
}
