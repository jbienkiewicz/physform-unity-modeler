using UnityEngine;
using PhysForm.BuildingModeler.Data;

namespace PhysForm.BuildingModeler.Components
{
    /// <summary>
    /// Component that stores physics material properties on a building element.
    /// This is the core component for attaching simulation-relevant data to geometry.
    /// </summary>
    [AddComponentMenu("PhysForm/Physics Material")]
    [DisallowMultipleComponent]
    public class PhysFormMaterial : MonoBehaviour
    {
        [Header("Material Reference")]
        [Tooltip("Reference to the material library")]
        [SerializeField] private PhysFormMaterialLibrary materialLibrary;
        
        [Tooltip("ID of the material in the library")]
        [SerializeField] private string materialId;
        
        [Header("Physics Properties (Runtime Copy)")]
        [SerializeField] private float density = 1000f;
        [SerializeField] private float frictionStatic = 0.5f;
        [SerializeField] private float frictionDynamic = 0.4f;
        [SerializeField] private float rfPenetrationLoss = 10f;
        [SerializeField] private float rfReflectionLoss = 5f;
        [SerializeField] private float thermalConductivity = 1f;
        [SerializeField] private float thermalCapacity = 1000f;
        [SerializeField] private float acousticAbsorption = 0.1f;
        [SerializeField] private float acousticTransmissionLoss = 30f;
        [SerializeField] private float fireRating = 1f;
        [SerializeField] private float structuralLoadCapacity = 100f;
        
        [Header("Custom Overrides")]
        [Tooltip("If true, local values override library values")]
        [SerializeField] private bool useCustomValues = false;
        
        // Public accessors for simulation systems
        public float Density => density;
        public float FrictionStatic => frictionStatic;
        public float FrictionDynamic => frictionDynamic;
        public float RfPenetrationLoss => rfPenetrationLoss;
        public float RfReflectionLoss => rfReflectionLoss;
        public float ThermalConductivity => thermalConductivity;
        public float ThermalCapacity => thermalCapacity;
        public float AcousticAbsorption => acousticAbsorption;
        public float AcousticTransmissionLoss => acousticTransmissionLoss;
        public float FireRating => fireRating;
        public float StructuralLoadCapacity => structuralLoadCapacity;
        
        public string MaterialId => materialId;
        public bool UseCustomValues => useCustomValues;
        public PhysFormMaterialLibrary Library => materialLibrary;
        
        /// <summary>
        /// Sets the material from a library definition.
        /// </summary>
        public void SetMaterial(PhysFormMaterialLibrary library, string id)
        {
            materialLibrary = library;
            materialId = id;
            useCustomValues = false;
            
            if (library != null)
            {
                var def = library.GetMaterial(id);
                if (def != null)
                {
                    ApplyMaterialDefinition(def);
                }
            }
        }
        
        /// <summary>
        /// Applies values from a material definition.
        /// </summary>
        public void ApplyMaterialDefinition(MaterialDefinition def)
        {
            if (def == null) return;
            
            density = def.density;
            frictionStatic = def.frictionStatic;
            frictionDynamic = def.frictionDynamic;
            rfPenetrationLoss = def.rfPenetrationLoss;
            rfReflectionLoss = def.rfReflectionLoss;
            thermalConductivity = def.thermalConductivity;
            thermalCapacity = def.thermalCapacity;
            acousticAbsorption = def.acousticAbsorption;
            acousticTransmissionLoss = def.acousticTransmissionLoss;
            fireRating = def.fireRating;
            structuralLoadCapacity = def.structuralLoadCapacity;
            
            // Apply visual material if available
            var renderer = GetComponent<Renderer>();
            if (renderer != null && def.renderMaterial != null)
            {
                renderer.sharedMaterial = def.renderMaterial;
            }
        }
        
        /// <summary>
        /// Refreshes properties from the library (if not using custom values).
        /// </summary>
        public void RefreshFromLibrary()
        {
            if (useCustomValues || materialLibrary == null) return;
            
            var def = materialLibrary.GetMaterial(materialId);
            if (def != null)
            {
                ApplyMaterialDefinition(def);
            }
        }
        
        /// <summary>
        /// Gets the current material definition from the library.
        /// </summary>
        public MaterialDefinition GetMaterialDefinition()
        {
            if (materialLibrary == null || string.IsNullOrEmpty(materialId))
                return null;
            return materialLibrary.GetMaterial(materialId);
        }
        
        /// <summary>
        /// Exports physics properties as a dictionary (for serialization).
        /// </summary>
        public System.Collections.Generic.Dictionary<string, float> ExportProperties()
        {
            return new System.Collections.Generic.Dictionary<string, float>
            {
                { "density", density },
                { "friction_static", frictionStatic },
                { "friction_dynamic", frictionDynamic },
                { "rf_penetration_loss", rfPenetrationLoss },
                { "rf_reflection_loss", rfReflectionLoss },
                { "thermal_conductivity", thermalConductivity },
                { "thermal_capacity", thermalCapacity },
                { "acoustic_absorption", acousticAbsorption },
                { "acoustic_transmission_loss", acousticTransmissionLoss },
                { "fire_rating", fireRating },
                { "structural_load_capacity", structuralLoadCapacity }
            };
        }
        
        /// <summary>
        /// Calculates mass based on density and attached collider volume.
        /// </summary>
        public float CalculateMass()
        {
            var collider = GetComponent<Collider>();
            if (collider == null) return 0f;
            
            float volume = 0f;
            
            if (collider is BoxCollider box)
            {
                volume = box.size.x * box.size.y * box.size.z;
            }
            else if (collider is MeshCollider mesh && mesh.sharedMesh != null)
            {
                volume = CalculateMeshVolume(mesh.sharedMesh);
            }
            
            return volume * density;
        }
        
        private float CalculateMeshVolume(Mesh mesh)
        {
            // Approximate using bounds
            var bounds = mesh.bounds;
            return bounds.size.x * bounds.size.y * bounds.size.z * 0.7f; // Rough approximation
        }
        
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!useCustomValues)
            {
                RefreshFromLibrary();
            }
        }
#endif
    }
}
