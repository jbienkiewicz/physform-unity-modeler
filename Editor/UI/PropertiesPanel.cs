using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// Properties panel for inspecting and editing selected PhysForm elements.
    /// </summary>
    public class PropertiesPanel
    {
        private PhysFormModelerWindow _window;
        private UnityEditor.Editor _cachedEditor;
        private GameObject _lastSelectedObject;
        
        public PropertiesPanel(PhysFormModelerWindow window)
        {
            _window = window;
        }
        
        public void DrawProperties(GameObject selectedObject)
        {
            if (selectedObject == null)
            {
                EditorGUILayout.HelpBox("No object selected.", MessageType.Info);
                return;
            }
            
            // Check for PhysForm components
            var wall = selectedObject.GetComponent<PhysFormWall>();
            var floor = selectedObject.GetComponent<PhysFormFloor>();
            var opening = selectedObject.GetComponent<PhysFormOpening>();
            var material = selectedObject.GetComponent<PhysFormMaterial>();
            
            if (wall != null)
            {
                DrawWallProperties(wall);
            }
            else if (floor != null)
            {
                DrawFloorProperties(floor);
            }
            else if (opening != null)
            {
                DrawOpeningProperties(opening);
            }
            else
            {
                EditorGUILayout.HelpBox("Selected object is not a PhysForm element.", MessageType.Info);
                return;
            }
            
            GUILayout.Space(10);
            
            // Draw material properties if present
            if (material != null)
            {
                DrawMaterialProperties(material);
            }
        }
        
        private void DrawWallProperties(PhysFormWall wall)
        {
            EditorGUILayout.LabelField("Wall Properties", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical("box");
            
            var so = new SerializedObject(wall);
            so.Update();
            
            EditorGUILayout.PropertyField(so.FindProperty("startPoint"));
            EditorGUILayout.PropertyField(so.FindProperty("endPoint"));
            EditorGUILayout.PropertyField(so.FindProperty("height"));
            EditorGUILayout.PropertyField(so.FindProperty("thickness"));
            
            GUILayout.Space(5);
            EditorGUILayout.LabelField("Computed", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Length", $"{wall.Length:F2}m");
            EditorGUILayout.LabelField("Gross Area", $"{wall.GrossArea:F2}m²");
            EditorGUILayout.LabelField("Net Area", $"{wall.NetArea:F2}m²");
            EditorGUILayout.LabelField("Volume", $"{wall.Volume:F3}m³");
            
            if (so.ApplyModifiedProperties())
            {
                wall.RegenerateMesh();
            }
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            if (GUILayout.Button("Regenerate Mesh"))
            {
                wall.RegenerateMesh();
            }
        }
        
        private void DrawFloorProperties(PhysFormFloor floor)
        {
            EditorGUILayout.LabelField("Floor Properties", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical("box");
            
            var so = new SerializedObject(floor);
            so.Update();
            
            EditorGUILayout.PropertyField(so.FindProperty("elevation"));
            EditorGUILayout.PropertyField(so.FindProperty("thickness"));
            EditorGUILayout.PropertyField(so.FindProperty("floorType"));
            EditorGUILayout.PropertyField(so.FindProperty("vertices"), true);
            
            GUILayout.Space(5);
            EditorGUILayout.LabelField("Computed", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Gross Area", $"{floor.GrossArea:F2}m²");
            EditorGUILayout.LabelField("Net Area", $"{floor.NetArea:F2}m²");
            EditorGUILayout.LabelField("Perimeter", $"{floor.Perimeter:F2}m");
            
            if (so.ApplyModifiedProperties())
            {
                floor.RegenerateMesh();
            }
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            if (GUILayout.Button("Regenerate Mesh"))
            {
                floor.RegenerateMesh();
            }
        }
        
        private void DrawOpeningProperties(PhysFormOpening opening)
        {
            EditorGUILayout.LabelField("Opening Properties", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical("box");
            
            var so = new SerializedObject(opening);
            so.Update();
            
            EditorGUILayout.PropertyField(so.FindProperty("openingType"));
            EditorGUILayout.PropertyField(so.FindProperty("positionAlongWall"));
            EditorGUILayout.PropertyField(so.FindProperty("heightFromFloor"));
            EditorGUILayout.PropertyField(so.FindProperty("width"));
            EditorGUILayout.PropertyField(so.FindProperty("height"));
            
            GUILayout.Space(5);
            EditorGUILayout.PropertyField(so.FindProperty("frameWidth"));
            EditorGUILayout.PropertyField(so.FindProperty("frameDepth"));
            
            if (so.ApplyModifiedProperties())
            {
                opening.UpdateTransform();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawMaterialProperties(PhysFormMaterial material)
        {
            EditorGUILayout.LabelField("Physics Material", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical("box");
            
            var so = new SerializedObject(material);
            so.Update();
            
            EditorGUILayout.PropertyField(so.FindProperty("materialLibrary"));
            EditorGUILayout.PropertyField(so.FindProperty("materialId"));
            
            GUILayout.Space(5);
            EditorGUILayout.LabelField("Physics Properties", EditorStyles.miniLabel);
            
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.FloatField("Density (kg/m³)", material.Density);
            EditorGUILayout.FloatField("Static Friction", material.FrictionStatic);
            EditorGUILayout.FloatField("RF Penetration (dB)", material.RfPenetrationLoss);
            EditorGUILayout.FloatField("Thermal Conductivity", material.ThermalConductivity);
            EditorGUILayout.FloatField("Acoustic Absorption", material.AcousticAbsorption);
            EditorGUI.EndDisabledGroup();
            
            so.ApplyModifiedProperties();
            
            EditorGUILayout.EndVertical();
            
            GUILayout.Space(5);
            
            if (_window.MaterialLibrary != null)
            {
                if (GUILayout.Button("Change Material..."))
                {
                    // Could open material picker here
                }
            }
        }
    }
}
