using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// UI component for browsing and selecting materials from the library.
    /// </summary>
    public class MaterialPicker
    {
        private PhysFormModelerWindow _window;
        
        // Search and filter state
        private string _searchQuery = "";
        private MaterialCategory? _filterCategory = null;
        private Vector2 _scrollPosition;
        
        // Layout
        private const float ITEM_HEIGHT = 60f;
        private const float COLOR_SWATCH_SIZE = 40f;
        
        // Cached search results
        private List<MaterialDefinition> _filteredMaterials = new List<MaterialDefinition>();
        private bool _needsRefresh = true;
        
        public MaterialPicker(PhysFormModelerWindow window)
        {
            _window = window;
        }
        
        /// <summary>
        /// Draws the material picker and returns the selected material.
        /// </summary>
        public MaterialDefinition DrawPicker(MaterialDefinition currentSelection)
        {
            var library = _window.MaterialLibrary;
            if (library == null)
            {
                EditorGUILayout.HelpBox("No material library loaded.", MessageType.Warning);
                return currentSelection;
            }
            
            MaterialDefinition result = currentSelection;
            
            // Search bar
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(EditorGUIUtility.IconContent("d_Search Icon"), GUILayout.Width(20), GUILayout.Height(18));
            _searchQuery = EditorGUILayout.TextField(_searchQuery);
            if (GUILayout.Button("✕", GUILayout.Width(20)))
            {
                _searchQuery = "";
                GUI.FocusControl(null);
            }
            EditorGUILayout.EndHorizontal();
            
            if (EditorGUI.EndChangeCheck())
            {
                _needsRefresh = true;
            }
            
            // Category filter
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            
            // "All" button
            if (DrawFilterButton("All", !_filterCategory.HasValue))
            {
                _filterCategory = null;
            }
            
            // Category buttons
            foreach (var category in library.GetAvailableCategories())
            {
                if (DrawFilterButton(category.ToString(), _filterCategory == category))
                {
                    _filterCategory = category;
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            if (EditorGUI.EndChangeCheck())
            {
                _needsRefresh = true;
            }
            
            GUILayout.Space(5);
            
            // Refresh filtered list
            if (_needsRefresh)
            {
                RefreshFilteredMaterials(library);
            }
            
            // Material count
            EditorGUILayout.LabelField($"Showing {_filteredMaterials.Count} materials", EditorStyles.centeredGreyMiniLabel);
            
            // Material list
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(300));
            
            foreach (var material in _filteredMaterials)
            {
                bool isSelected = currentSelection != null && currentSelection.id == material.id;
                
                if (DrawMaterialItem(material, isSelected))
                {
                    result = material;
                }
            }
            
            EditorGUILayout.EndScrollView();
            
            // Selected material details
            if (result != null)
            {
                GUILayout.Space(10);
                DrawMaterialDetails(result);
            }
            
            return result;
        }
        
        private void RefreshFilteredMaterials(PhysFormMaterialLibrary library)
        {
            _filteredMaterials.Clear();
            
            IEnumerable<MaterialDefinition> source;
            
            if (_filterCategory.HasValue)
            {
                source = library.GetMaterialsByCategory(_filterCategory.Value);
            }
            else
            {
                source = library.Materials;
            }
            
            if (string.IsNullOrWhiteSpace(_searchQuery))
            {
                _filteredMaterials.AddRange(source);
            }
            else
            {
                string query = _searchQuery.ToLowerInvariant();
                foreach (var mat in source)
                {
                    if (mat.displayName.ToLowerInvariant().Contains(query) ||
                        mat.id.ToLowerInvariant().Contains(query) ||
                        mat.description.ToLowerInvariant().Contains(query))
                    {
                        _filteredMaterials.Add(mat);
                    }
                }
            }
            
            _needsRefresh = false;
        }
        
        private bool DrawFilterButton(string label, bool isActive)
        {
            var oldColor = GUI.backgroundColor;
            if (isActive)
            {
                GUI.backgroundColor = new Color(0.6f, 0.8f, 1f);
            }
            
            bool clicked = GUILayout.Button(label, EditorStyles.miniButton, GUILayout.ExpandWidth(false));
            
            GUI.backgroundColor = oldColor;
            return clicked;
        }
        
        private bool DrawMaterialItem(MaterialDefinition material, bool isSelected)
        {
            var oldColor = GUI.backgroundColor;
            if (isSelected)
            {
                GUI.backgroundColor = new Color(0.4f, 0.7f, 1f);
            }
            
            EditorGUILayout.BeginHorizontal("box", GUILayout.Height(ITEM_HEIGHT));
            
            // Color swatch
            Rect swatchRect = GUILayoutUtility.GetRect(COLOR_SWATCH_SIZE, COLOR_SWATCH_SIZE, 
                GUILayout.Width(COLOR_SWATCH_SIZE), GUILayout.Height(COLOR_SWATCH_SIZE));
            EditorGUI.DrawRect(swatchRect, material.editorColor);
            
            // Border
            Handles.color = Color.black;
            Handles.DrawLines(new Vector3[]
            {
                new Vector3(swatchRect.xMin, swatchRect.yMin, 0),
                new Vector3(swatchRect.xMax, swatchRect.yMin, 0),
                new Vector3(swatchRect.xMax, swatchRect.yMin, 0),
                new Vector3(swatchRect.xMax, swatchRect.yMax, 0),
                new Vector3(swatchRect.xMax, swatchRect.yMax, 0),
                new Vector3(swatchRect.xMin, swatchRect.yMax, 0),
                new Vector3(swatchRect.xMin, swatchRect.yMax, 0),
                new Vector3(swatchRect.xMin, swatchRect.yMin, 0),
            });
            
            GUILayout.Space(10);
            
            // Material info
            EditorGUILayout.BeginVertical();
            GUILayout.Label(material.displayName, EditorStyles.boldLabel);
            GUILayout.Label(material.category.ToString(), EditorStyles.miniLabel);
            GUILayout.Label($"ρ: {material.density:F0} kg/m³  |  k: {material.thermalConductivity:F2} W/m·K", 
                EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            
            GUILayout.FlexibleSpace();
            
            // Select button
            bool clicked = GUILayout.Button(isSelected ? "✓" : "Select", 
                GUILayout.Width(60), GUILayout.Height(25));
            
            EditorGUILayout.EndHorizontal();
            
            GUI.backgroundColor = oldColor;
            
            return clicked;
        }
        
        private void DrawMaterialDetails(MaterialDefinition material)
        {
            EditorGUILayout.BeginVertical("box");
            
            EditorGUILayout.LabelField("Selected Material", EditorStyles.boldLabel);
            
            GUILayout.Space(5);
            
            EditorGUILayout.BeginHorizontal();
            
            // Color swatch
            Rect swatchRect = GUILayoutUtility.GetRect(30, 30, GUILayout.Width(30), GUILayout.Height(30));
            EditorGUI.DrawRect(swatchRect, material.editorColor);
            
            GUILayout.Space(10);
            
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(material.displayName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(material.category.ToString());
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.EndHorizontal();
            
            GUILayout.Space(5);
            
            if (!string.IsNullOrEmpty(material.description))
            {
                EditorGUILayout.LabelField(material.description, EditorStyles.wordWrappedMiniLabel);
                GUILayout.Space(5);
            }
            
            // Properties grid
            EditorGUILayout.BeginVertical("box");
            
            DrawPropertyRow("Density", $"{material.density:F0} kg/m³");
            DrawPropertyRow("Friction (static/dynamic)", $"{material.frictionStatic:F2} / {material.frictionDynamic:F2}");
            DrawPropertyRow("Thermal Conductivity", $"{material.thermalConductivity:F3} W/(m·K)");
            DrawPropertyRow("Thermal Capacity", $"{material.thermalCapacity:F0} J/(kg·K)");
            DrawPropertyRow("RF Penetration Loss", $"{material.rfPenetrationLoss:F1} dB");
            DrawPropertyRow("RF Reflection Loss", $"{material.rfReflectionLoss:F1} dB");
            DrawPropertyRow("Acoustic Absorption", $"{material.acousticAbsorption:F2}");
            DrawPropertyRow("Acoustic TL", $"{material.acousticTransmissionLoss:F0} dB");
            DrawPropertyRow("Fire Rating", $"{material.fireRating:F1} hours");
            DrawPropertyRow("Load Capacity", $"{material.structuralLoadCapacity:F0} kN/m²");
            
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawPropertyRow(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(150));
            EditorGUILayout.LabelField(value, EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();
        }
    }
}
