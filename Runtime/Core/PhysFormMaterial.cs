using System;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Complete material definition with physics properties.
    /// Sourced from ITU-R P.2040-1 (RF), ASHRAE 2021 (Thermal), ASTM (Acoustic).
    /// </summary>
    [CreateAssetMenu(fileName = "NewPhysFormMaterial", menuName = "PhysForm/Material")]
    public class PhysFormMaterialAsset : ScriptableObject
    {
        [Header("Identification")]
        [Tooltip("Unique material identifier (e.g., 'concrete_normal')")]
        public string materialId;
        
        [Tooltip("Display name shown in UI")]
        public string displayName;
        
        [Tooltip("Material category for organization")]
        public MaterialCategory category;
        
        [TextArea(2, 4)]
        [Tooltip("Description and typical uses")]
        public string description;
        
        [Tooltip("Source notes (standards, references)")]
        public string sourceNotes;
        
        [Header("Visual")]
        [Tooltip("Editor display color")]
        public Color editorColor = Color.gray;
        
        [Tooltip("Typical thickness in meters")]
        public float typicalThickness = 0.1f;
        
        [Header("Physics Properties")]
        public PhysicsProperties physics = new PhysicsProperties();
        
        /// <summary>Creates a runtime material data instance.</summary>
        public MaterialData ToMaterialData()
        {
            return new MaterialData
            {
                id = materialId,
                displayName = displayName,
                category = category,
                description = description,
                sourceNotes = sourceNotes,
                editorColor = editorColor,
                typicalThickness = typicalThickness,
                physics = physics.Clone()
            };
        }
    }
    
    /// <summary>
    /// Runtime material data (non-ScriptableObject).
    /// </summary>
    [Serializable]
    public class MaterialData
    {
        public string id;
        public string displayName;
        public MaterialCategory category;
        public string description;
        public string sourceNotes;
        public Color editorColor;
        public float typicalThickness;
        public PhysicsProperties physics;
        
        public MaterialData()
        {
            physics = new PhysicsProperties();
        }
        
        public MaterialData Clone()
        {
            return new MaterialData
            {
                id = this.id,
                displayName = this.displayName,
                category = this.category,
                description = this.description,
                sourceNotes = this.sourceNotes,
                editorColor = this.editorColor,
                typicalThickness = this.typicalThickness,
                physics = this.physics.Clone()
            };
        }
    }
    
    /// <summary>
    /// Material categories matching Isaac Sim reference.
    /// </summary>
    public enum MaterialCategory
    {
        Masonry,
        Metal,
        Glass,
        Wood,
        Gypsum,
        Insulation,
        Ceiling,
        Flooring,
        Roofing,
        Door,
        Special
    }
}
