using UnityEngine;
using UnityEditor;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// Toolbar panel for quick tool access and common actions.
    /// </summary>
    public class ToolbarPanel
    {
        private PhysFormModelerWindow _window;
        
        public ToolbarPanel(PhysFormModelerWindow window)
        {
            _window = window;
        }
        
        public void Draw()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            
            // Tool buttons
            if (GUILayout.Button("Select", EditorStyles.toolbarButton))
            {
                _window.SetTool(PhysFormModelerWindow.ToolMode.Select);
            }
            
            if (GUILayout.Button("Wall", EditorStyles.toolbarButton))
            {
                _window.SetTool(PhysFormModelerWindow.ToolMode.DrawWall);
            }
            
            if (GUILayout.Button("Floor", EditorStyles.toolbarButton))
            {
                _window.SetTool(PhysFormModelerWindow.ToolMode.DrawFloor);
            }
            
            if (GUILayout.Button("Opening", EditorStyles.toolbarButton))
            {
                _window.SetTool(PhysFormModelerWindow.ToolMode.PlaceOpening);
            }
            
            GUILayout.FlexibleSpace();
            
            // Settings toggles
            _window.Settings.SnapToGrid = GUILayout.Toggle(
                _window.Settings.SnapToGrid, "Snap", EditorStyles.toolbarButton);
            
            _window.Settings.OrthogonalMode = GUILayout.Toggle(
                _window.Settings.OrthogonalMode, "Ortho", EditorStyles.toolbarButton);
            
            EditorGUILayout.EndHorizontal();
        }
    }
}
