using System;
using UnityEngine;

namespace PhysForm.BuildingModeler.Data
{
    /// <summary>
    /// Defines a single material with comprehensive physics properties.
    /// Properties follow ASHRAE and ITU-R standards where applicable.
    /// </summary>
    [Serializable]
    public class MaterialDefinition
    {
        [Header("Identification")]
        [Tooltip("Unique identifier for this material")]
        public string id;
        
        [Tooltip("Display name shown in the UI")]
        public string displayName;
        
        [Tooltip("Material category for organization")]
        public MaterialCategory category;
        
        [TextArea(2, 4)]
        [Tooltip("Description of the material and its typical uses")]
        public string description;
        
        [Header("Physical Properties")]
        [Tooltip("Material density in kg/m³")]
        [Range(1f, 25000f)]
        public float density = 1000f;
        
        [Tooltip("Static friction coefficient (μs)")]
        [Range(0f, 2f)]
        public float frictionStatic = 0.5f;
        
        [Tooltip("Dynamic/kinetic friction coefficient (μk)")]
        [Range(0f, 2f)]
        public float frictionDynamic = 0.4f;
        
        [Header("RF Properties (ITU-R P.2040)")]
        [Tooltip("RF penetration loss in dB at 1 GHz")]
        [Range(0f, 100f)]
        public float rfPenetrationLoss = 10f;
        
        [Tooltip("RF reflection loss in dB at 1 GHz")]
        [Range(0f, 50f)]
        public float rfReflectionLoss = 5f;
        
        [Header("Thermal Properties (ASHRAE)")]
        [Tooltip("Thermal conductivity in W/(m·K)")]
        [Range(0.01f, 500f)]
        public float thermalConductivity = 1f;
        
        [Tooltip("Specific heat capacity in J/(kg·K)")]
        [Range(100f, 5000f)]
        public float thermalCapacity = 1000f;
        
        [Header("Acoustic Properties")]
        [Tooltip("Sound absorption coefficient (0-1, frequency-averaged)")]
        [Range(0f, 1f)]
        public float acousticAbsorption = 0.1f;
        
        [Tooltip("Sound transmission loss in dB (STC equivalent)")]
        [Range(0f, 80f)]
        public float acousticTransmissionLoss = 30f;
        
        [Header("Safety & Structural")]
        [Tooltip("Fire resistance rating in hours")]
        [Range(0f, 4f)]
        public float fireRating = 1f;
        
        [Tooltip("Structural load capacity in kN/m²")]
        [Range(0f, 10000f)]
        public float structuralLoadCapacity = 100f;
        
        [Header("Visual")]
        [Tooltip("Default color for this material in the editor")]
        public Color editorColor = Color.gray;
        
        [Tooltip("Unity material to use for rendering (optional)")]
        public Material renderMaterial;
        
        /// <summary>
        /// Creates a deep copy of this material definition.
        /// </summary>
        public MaterialDefinition Clone()
        {
            return new MaterialDefinition
            {
                id = this.id,
                displayName = this.displayName,
                category = this.category,
                description = this.description,
                density = this.density,
                frictionStatic = this.frictionStatic,
                frictionDynamic = this.frictionDynamic,
                rfPenetrationLoss = this.rfPenetrationLoss,
                rfReflectionLoss = this.rfReflectionLoss,
                thermalConductivity = this.thermalConductivity,
                thermalCapacity = this.thermalCapacity,
                acousticAbsorption = this.acousticAbsorption,
                acousticTransmissionLoss = this.acousticTransmissionLoss,
                fireRating = this.fireRating,
                structuralLoadCapacity = this.structuralLoadCapacity,
                editorColor = this.editorColor,
                renderMaterial = this.renderMaterial
            };
        }
        
        /// <summary>
        /// Calculates the R-value (thermal resistance) for a given thickness.
        /// </summary>
        /// <param name="thicknessMeters">Material thickness in meters</param>
        /// <returns>R-value in m²·K/W</returns>
        public float CalculateRValue(float thicknessMeters)
        {
            if (thermalConductivity <= 0) return float.MaxValue;
            return thicknessMeters / thermalConductivity;
        }
        
        /// <summary>
        /// Calculates RF loss at a specific frequency using ITU-R P.2040 model.
        /// </summary>
        /// <param name="frequencyGHz">Frequency in GHz</param>
        /// <returns>Estimated penetration loss in dB</returns>
        public float CalculateRfLossAtFrequency(float frequencyGHz)
        {
            // Simplified frequency scaling based on ITU-R P.2040
            // Loss typically increases with frequency
            float frequencyFactor = Mathf.Sqrt(frequencyGHz);
            return rfPenetrationLoss * frequencyFactor;
        }
        
        /// <summary>
        /// Gets a summary of all physics properties as a formatted string.
        /// </summary>
        public string GetPropertySummary()
        {
            return $"Density: {density:F0} kg/m³\n" +
                   $"Friction: {frictionStatic:F2} (static), {frictionDynamic:F2} (dynamic)\n" +
                   $"RF Loss: {rfPenetrationLoss:F1} dB penetration, {rfReflectionLoss:F1} dB reflection\n" +
                   $"Thermal: {thermalConductivity:F2} W/(m·K), {thermalCapacity:F0} J/(kg·K)\n" +
                   $"Acoustic: {acousticAbsorption:F2} absorption, {acousticTransmissionLoss:F0} dB TL\n" +
                   $"Fire Rating: {fireRating:F1} hours\n" +
                   $"Load Capacity: {structuralLoadCapacity:F0} kN/m²";
        }
    }
    
    /// <summary>
    /// Categories for organizing materials in the library.
    /// </summary>
    public enum MaterialCategory
    {
        Concrete,
        Masonry,
        Wood,
        Metal,
        Glass,
        Insulation,
        Drywall,
        Flooring,
        Roofing,
        Composite,
        Natural,
        Plastic,
        Fabric,
        Custom
    }
}
