using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Complete material library with 45+ physics-labeled materials.
    /// Sources: ITU-R P.2040-1 (2021), ASHRAE Handbook 2021, ASTM C423/E413.
    /// 
    /// All RF properties at 2.4/5/28 GHz per ITU-R.
    /// Thermal properties per ASHRAE Fundamentals Chapter 26.
    /// Acoustic NRC per ASTM C423, STC per ASTM E413.
    /// </summary>
    [CreateAssetMenu(fileName = "MaterialLibrary", menuName = "PhysForm/Material Library")]
    public class MaterialLibrary : ScriptableObject
    {
        [SerializeField]
        private List<MaterialData> materials = new List<MaterialData>();
        
        private Dictionary<string, MaterialData> _lookup;
        
        public IReadOnlyList<MaterialData> Materials => materials;
        public int Count => materials.Count;
        
        private void OnEnable()
        {
            RebuildLookup();
        }
        
        private void RebuildLookup()
        {
            _lookup = new Dictionary<string, MaterialData>();
            foreach (var mat in materials)
            {
                if (!string.IsNullOrEmpty(mat.id))
                {
                    _lookup[mat.id] = mat;
                }
            }
        }
        
        /// <summary>Gets a material by ID.</summary>
        public MaterialData GetMaterial(string id)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(id, out var mat) ? mat : null;
        }
        
        /// <summary>Gets all materials in a category.</summary>
        public IEnumerable<MaterialData> GetByCategory(MaterialCategory category)
        {
            return materials.Where(m => m.category == category);
        }
        
        /// <summary>Searches materials by name or description.</summary>
        public IEnumerable<MaterialData> Search(string query)
        {
            var q = query.ToLower();
            return materials.Where(m => 
                m.id.ToLower().Contains(q) || 
                m.displayName.ToLower().Contains(q) ||
                m.description.ToLower().Contains(q));
        }
        
        /// <summary>Gets all category names in use.</summary>
        public IEnumerable<MaterialCategory> GetCategories()
        {
            return materials.Select(m => m.category).Distinct();
        }
        
        /// <summary>
        /// Initializes the library with all default materials.
        /// Call this to populate a new library.
        /// </summary>
        public void InitializeDefaults()
        {
            materials.Clear();
            
            // =====================================================================
            // MASONRY MATERIALS
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "concrete_normal",
                displayName = "Concrete (Normal Weight)",
                category = MaterialCategory.Masonry,
                description = "Normal weight concrete, 2400 kg/m³, typical structural mix",
                sourceNotes = "ITU-R P.2040-1 (2021), ASHRAE Fundamentals 2021",
                editorColor = new Color(0.65f, 0.65f, 0.65f),
                typicalThickness = 0.150f,
                physics = new PhysicsProperties(
                    rfPermittivity: 5.31f,
                    rfConductivity: 0.0326f,
                    rfPenetrationLoss2_4GHz: 10.0f,
                    rfPenetrationLoss5GHz: 14.0f,
                    rfPenetrationLoss28GHz: 35.0f,
                    thermalConductivity: 1.95f,
                    thermalRValue: 0.0f,
                    specificHeat: 880.0f,
                    acousticAbsorption: 0.02f,
                    soundTransmissionClass: 44,
                    density: 2400.0f,
                    frictionStatic: 0.65f,
                    frictionDynamic: 0.55f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "concrete_lightweight",
                displayName = "Concrete (Lightweight)",
                category = MaterialCategory.Masonry,
                description = "Lightweight aggregate concrete, 1600 kg/m³",
                editorColor = new Color(0.70f, 0.70f, 0.68f),
                typicalThickness = 0.150f,
                physics = new PhysicsProperties(
                    rfPermittivity: 4.5f,
                    rfConductivity: 0.025f,
                    rfPenetrationLoss2_4GHz: 7.0f,
                    rfPenetrationLoss5GHz: 10.0f,
                    rfPenetrationLoss28GHz: 25.0f,
                    thermalConductivity: 0.53f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 38,
                    density: 1600.0f,
                    frictionStatic: 0.60f,
                    frictionDynamic: 0.50f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "brick_common",
                displayName = "Brick (Common)",
                category = MaterialCategory.Masonry,
                description = "Common clay brick, standard modular size",
                editorColor = new Color(0.72f, 0.35f, 0.25f),
                typicalThickness = 0.100f,
                physics = new PhysicsProperties(
                    rfPermittivity: 3.75f,
                    rfConductivity: 0.038f,
                    rfPenetrationLoss2_4GHz: 5.0f,
                    rfPenetrationLoss5GHz: 7.0f,
                    rfPenetrationLoss28GHz: 20.0f,
                    thermalConductivity: 0.72f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.03f,
                    soundTransmissionClass: 45,
                    density: 1920.0f,
                    frictionStatic: 0.60f,
                    frictionDynamic: 0.50f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "brick_face",
                displayName = "Brick (Face)",
                category = MaterialCategory.Masonry,
                description = "Face brick, higher density and strength",
                editorColor = new Color(0.65f, 0.30f, 0.20f),
                typicalThickness = 0.100f,
                physics = new PhysicsProperties(
                    rfPermittivity: 3.91f,
                    rfConductivity: 0.040f,
                    rfPenetrationLoss2_4GHz: 5.5f,
                    rfPenetrationLoss5GHz: 7.5f,
                    rfPenetrationLoss28GHz: 22.0f,
                    thermalConductivity: 1.31f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.02f,
                    soundTransmissionClass: 48,
                    density: 2080.0f,
                    frictionStatic: 0.55f,
                    frictionDynamic: 0.45f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "cmu_hollow",
                displayName = "CMU (Hollow)",
                category = MaterialCategory.Masonry,
                description = "Hollow concrete masonry unit, 8 inch standard",
                editorColor = new Color(0.60f, 0.60f, 0.60f),
                typicalThickness = 0.200f,
                physics = new PhysicsProperties(
                    rfPermittivity: 4.0f,
                    rfConductivity: 0.020f,
                    rfPenetrationLoss2_4GHz: 4.0f,
                    rfPenetrationLoss5GHz: 6.0f,
                    rfPenetrationLoss28GHz: 15.0f,
                    thermalConductivity: 0.85f,
                    thermalRValue: 0.0f,
                    specificHeat: 880.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 40,
                    density: 1040.0f,
                    frictionStatic: 0.65f,
                    frictionDynamic: 0.55f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "cmu_filled",
                displayName = "CMU (Grout-Filled)",
                category = MaterialCategory.Masonry,
                description = "Grout-filled concrete masonry unit",
                editorColor = new Color(0.58f, 0.58f, 0.58f),
                typicalThickness = 0.200f,
                physics = new PhysicsProperties(
                    rfPermittivity: 5.0f,
                    rfConductivity: 0.030f,
                    rfPenetrationLoss2_4GHz: 8.0f,
                    rfPenetrationLoss5GHz: 11.0f,
                    rfPenetrationLoss28GHz: 28.0f,
                    thermalConductivity: 1.45f,
                    thermalRValue: 0.0f,
                    specificHeat: 880.0f,
                    acousticAbsorption: 0.03f,
                    soundTransmissionClass: 52,
                    density: 2000.0f,
                    frictionStatic: 0.65f,
                    frictionDynamic: 0.55f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "stone_granite",
                displayName = "Granite",
                category = MaterialCategory.Masonry,
                description = "Natural granite stone",
                editorColor = new Color(0.50f, 0.48f, 0.52f),
                typicalThickness = 0.030f,
                physics = new PhysicsProperties(
                    rfPermittivity: 7.0f,
                    rfConductivity: 0.001f,
                    rfPenetrationLoss2_4GHz: 8.0f,
                    rfPenetrationLoss5GHz: 12.0f,
                    rfPenetrationLoss28GHz: 30.0f,
                    thermalConductivity: 2.79f,
                    thermalRValue: 0.0f,
                    specificHeat: 790.0f,
                    acousticAbsorption: 0.01f,
                    soundTransmissionClass: 55,
                    density: 2650.0f,
                    frictionStatic: 0.70f,
                    frictionDynamic: 0.60f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "stone_limestone",
                displayName = "Limestone",
                category = MaterialCategory.Masonry,
                description = "Natural limestone",
                editorColor = new Color(0.85f, 0.82f, 0.75f),
                typicalThickness = 0.100f,
                physics = new PhysicsProperties(
                    rfPermittivity: 7.5f,
                    rfConductivity: 0.002f,
                    rfPenetrationLoss2_4GHz: 7.0f,
                    rfPenetrationLoss5GHz: 10.0f,
                    rfPenetrationLoss28GHz: 26.0f,
                    thermalConductivity: 1.26f,
                    thermalRValue: 0.0f,
                    specificHeat: 900.0f,
                    acousticAbsorption: 0.02f,
                    soundTransmissionClass: 50,
                    density: 2300.0f,
                    frictionStatic: 0.60f,
                    frictionDynamic: 0.50f
                )
            });
            
            // =====================================================================
            // METAL MATERIALS
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "steel_structural",
                displayName = "Steel (Structural)",
                category = MaterialCategory.Metal,
                description = "Structural carbon steel, A36 equivalent",
                editorColor = new Color(0.45f, 0.47f, 0.50f),
                typicalThickness = 0.010f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 6.99e6f,
                    rfPenetrationLoss2_4GHz: 40.0f,
                    rfPenetrationLoss5GHz: 45.0f,
                    rfPenetrationLoss28GHz: 60.0f,
                    thermalConductivity: 50.0f,
                    thermalRValue: 0.0f,
                    specificHeat: 480.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 50,
                    density: 7850.0f,
                    frictionStatic: 0.74f,
                    frictionDynamic: 0.57f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "steel_stainless",
                displayName = "Steel (Stainless 304)",
                category = MaterialCategory.Metal,
                description = "Stainless steel 304 grade",
                editorColor = new Color(0.75f, 0.77f, 0.80f),
                typicalThickness = 0.003f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 1.45e6f,
                    rfPenetrationLoss2_4GHz: 40.0f,
                    rfPenetrationLoss5GHz: 45.0f,
                    rfPenetrationLoss28GHz: 60.0f,
                    thermalConductivity: 16.2f,
                    thermalRValue: 0.0f,
                    specificHeat: 500.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 48,
                    density: 8000.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "aluminum",
                displayName = "Aluminum",
                category = MaterialCategory.Metal,
                description = "Aluminum alloy 6061-T6",
                editorColor = new Color(0.85f, 0.87f, 0.90f),
                typicalThickness = 0.003f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 3.77e7f,
                    rfPenetrationLoss2_4GHz: 42.0f,
                    rfPenetrationLoss5GHz: 47.0f,
                    rfPenetrationLoss28GHz: 65.0f,
                    thermalConductivity: 205.0f,
                    thermalRValue: 0.0f,
                    specificHeat: 900.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 25,
                    density: 2700.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "copper",
                displayName = "Copper",
                category = MaterialCategory.Metal,
                description = "Pure copper C11000",
                editorColor = new Color(0.85f, 0.55f, 0.40f),
                typicalThickness = 0.002f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 5.96e7f,
                    rfPenetrationLoss2_4GHz: 45.0f,
                    rfPenetrationLoss5GHz: 50.0f,
                    rfPenetrationLoss28GHz: 70.0f,
                    thermalConductivity: 401.0f,
                    thermalRValue: 0.0f,
                    specificHeat: 385.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 26,
                    density: 8940.0f,
                    frictionStatic: 0.53f,
                    frictionDynamic: 0.36f
                )
            });
            
            // =====================================================================
            // GLASS MATERIALS
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "glass_clear_single",
                displayName = "Glass (Clear Single Pane)",
                category = MaterialCategory.Glass,
                description = "Clear float glass, 6mm single pane",
                sourceNotes = "ITU-R P.2040-1: Glass",
                editorColor = new Color(0.85f, 0.92f, 0.95f),
                typicalThickness = 0.006f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.27f,
                    rfConductivity: 0.0043f,
                    rfPenetrationLoss2_4GHz: 2.0f,
                    rfPenetrationLoss5GHz: 3.0f,
                    rfPenetrationLoss28GHz: 8.0f,
                    thermalConductivity: 1.05f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.04f,
                    soundTransmissionClass: 27,
                    density: 2500.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.25f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "glass_clear_double",
                displayName = "Glass (Double Pane IGU)",
                category = MaterialCategory.Glass,
                description = "Double pane insulated glass unit (IGU)",
                editorColor = new Color(0.80f, 0.88f, 0.92f),
                typicalThickness = 0.024f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.27f,
                    rfConductivity: 0.0043f,
                    rfPenetrationLoss2_4GHz: 4.0f,
                    rfPenetrationLoss5GHz: 6.0f,
                    rfPenetrationLoss28GHz: 15.0f,
                    thermalConductivity: 0.11f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 32,
                    density: 2500.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.25f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "glass_low_e",
                displayName = "Glass (Low-E Coated)",
                category = MaterialCategory.Glass,
                description = "Double pane with low-emissivity coating",
                sourceNotes = "Low-E coatings significantly increase RF loss",
                editorColor = new Color(0.75f, 0.85f, 0.88f),
                typicalThickness = 0.024f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.27f,
                    rfConductivity: 0.10f,
                    rfPenetrationLoss2_4GHz: 6.0f,
                    rfPenetrationLoss5GHz: 10.0f,
                    rfPenetrationLoss28GHz: 25.0f,
                    thermalConductivity: 0.08f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 34,
                    density: 2500.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.25f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "glass_tempered",
                displayName = "Glass (Tempered)",
                category = MaterialCategory.Glass,
                description = "Tempered safety glass, 10mm",
                editorColor = new Color(0.82f, 0.90f, 0.93f),
                typicalThickness = 0.010f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.27f,
                    rfConductivity: 0.0043f,
                    rfPenetrationLoss2_4GHz: 2.5f,
                    rfPenetrationLoss5GHz: 3.5f,
                    rfPenetrationLoss28GHz: 9.0f,
                    thermalConductivity: 1.05f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.04f,
                    soundTransmissionClass: 28,
                    density: 2500.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.25f
                )
            });
            
            // =====================================================================
            // WOOD MATERIALS
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "wood_softwood",
                displayName = "Softwood (Pine/Fir)",
                category = MaterialCategory.Wood,
                description = "Softwood lumber (pine, fir, spruce), 12% MC",
                sourceNotes = "ITU-R P.2040-1: Wood",
                editorColor = new Color(0.85f, 0.70f, 0.50f),
                typicalThickness = 0.038f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.99f,
                    rfConductivity: 0.0047f,
                    rfPenetrationLoss2_4GHz: 2.5f,
                    rfPenetrationLoss5GHz: 4.0f,
                    rfPenetrationLoss28GHz: 10.0f,
                    thermalConductivity: 0.12f,
                    thermalRValue: 0.0f,
                    specificHeat: 1630.0f,
                    acousticAbsorption: 0.10f,
                    soundTransmissionClass: 25,
                    density: 510.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "wood_hardwood",
                displayName = "Hardwood (Oak/Maple)",
                category = MaterialCategory.Wood,
                description = "Hardwood lumber (oak, maple), 12% MC",
                editorColor = new Color(0.55f, 0.35f, 0.20f),
                typicalThickness = 0.019f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.10f,
                    rfConductivity: 0.0055f,
                    rfPenetrationLoss2_4GHz: 3.0f,
                    rfPenetrationLoss5GHz: 4.5f,
                    rfPenetrationLoss28GHz: 12.0f,
                    thermalConductivity: 0.16f,
                    thermalRValue: 0.0f,
                    specificHeat: 1380.0f,
                    acousticAbsorption: 0.08f,
                    soundTransmissionClass: 28,
                    density: 720.0f,
                    frictionStatic: 0.55f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "plywood",
                displayName = "Plywood",
                category = MaterialCategory.Wood,
                description = "Plywood sheathing, CDX grade",
                editorColor = new Color(0.80f, 0.65f, 0.45f),
                typicalThickness = 0.019f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.25f,
                    rfConductivity: 0.005f,
                    rfPenetrationLoss2_4GHz: 2.0f,
                    rfPenetrationLoss5GHz: 3.0f,
                    rfPenetrationLoss28GHz: 8.0f,
                    thermalConductivity: 0.12f,
                    thermalRValue: 0.0f,
                    specificHeat: 1220.0f,
                    acousticAbsorption: 0.15f,
                    soundTransmissionClass: 22,
                    density: 540.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "osb",
                displayName = "OSB (Oriented Strand Board)",
                category = MaterialCategory.Wood,
                description = "Oriented strand board sheathing",
                editorColor = new Color(0.75f, 0.60f, 0.40f),
                typicalThickness = 0.012f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.30f,
                    rfConductivity: 0.006f,
                    rfPenetrationLoss2_4GHz: 2.2f,
                    rfPenetrationLoss5GHz: 3.2f,
                    rfPenetrationLoss28GHz: 9.0f,
                    thermalConductivity: 0.13f,
                    thermalRValue: 0.0f,
                    specificHeat: 1300.0f,
                    acousticAbsorption: 0.12f,
                    soundTransmissionClass: 20,
                    density: 640.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "mdf",
                displayName = "MDF (Medium Density Fiberboard)",
                category = MaterialCategory.Wood,
                description = "Medium density fiberboard",
                editorColor = new Color(0.70f, 0.58f, 0.42f),
                typicalThickness = 0.019f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.50f,
                    rfConductivity: 0.007f,
                    rfPenetrationLoss2_4GHz: 2.5f,
                    rfPenetrationLoss5GHz: 3.5f,
                    rfPenetrationLoss28GHz: 10.0f,
                    thermalConductivity: 0.10f,
                    thermalRValue: 0.0f,
                    specificHeat: 1700.0f,
                    acousticAbsorption: 0.10f,
                    soundTransmissionClass: 24,
                    density: 750.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.30f
                )
            });
            
            // =====================================================================
            // GYPSUM / DRYWALL
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "gypsum_regular",
                displayName = "Gypsum Board (Regular 1/2\")",
                category = MaterialCategory.Gypsum,
                description = "Standard gypsum wallboard, 1/2 inch",
                sourceNotes = "ITU-R P.2040-1: Plasterboard",
                editorColor = new Color(0.95f, 0.93f, 0.90f),
                typicalThickness = 0.0127f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.94f,
                    rfConductivity: 0.0116f,
                    rfPenetrationLoss2_4GHz: 1.5f,
                    rfPenetrationLoss5GHz: 2.5f,
                    rfPenetrationLoss28GHz: 6.0f,
                    thermalConductivity: 0.16f,
                    thermalRValue: 0.0f,
                    specificHeat: 1090.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 28,
                    density: 800.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "gypsum_type_x",
                displayName = "Gypsum Board (Type X Fire-Rated)",
                category = MaterialCategory.Gypsum,
                description = "Fire-rated gypsum board, 5/8 inch Type X",
                editorColor = new Color(0.93f, 0.90f, 0.88f),
                typicalThickness = 0.0159f,
                physics = new PhysicsProperties(
                    rfPermittivity: 3.0f,
                    rfConductivity: 0.012f,
                    rfPenetrationLoss2_4GHz: 1.8f,
                    rfPenetrationLoss5GHz: 2.8f,
                    rfPenetrationLoss28GHz: 7.0f,
                    thermalConductivity: 0.17f,
                    thermalRValue: 0.0f,
                    specificHeat: 1090.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 30,
                    density: 880.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "gypsum_moisture_resistant",
                displayName = "Gypsum Board (Moisture Resistant)",
                category = MaterialCategory.Gypsum,
                description = "Moisture-resistant gypsum board (greenboard)",
                editorColor = new Color(0.75f, 0.85f, 0.75f),
                typicalThickness = 0.0127f,
                physics = new PhysicsProperties(
                    rfPermittivity: 3.1f,
                    rfConductivity: 0.013f,
                    rfPenetrationLoss2_4GHz: 1.6f,
                    rfPenetrationLoss5GHz: 2.6f,
                    rfPenetrationLoss28GHz: 6.5f,
                    thermalConductivity: 0.17f,
                    thermalRValue: 0.0f,
                    specificHeat: 1000.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 28,
                    density: 820.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            // =====================================================================
            // INSULATION
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "insulation_fiberglass_batt",
                displayName = "Fiberglass Batt Insulation",
                category = MaterialCategory.Insulation,
                description = "Fiberglass batt insulation, R-13",
                editorColor = new Color(0.95f, 0.85f, 0.80f),
                typicalThickness = 0.089f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.05f,
                    rfConductivity: 0.0001f,
                    rfPenetrationLoss2_4GHz: 0.2f,
                    rfPenetrationLoss5GHz: 0.3f,
                    rfPenetrationLoss28GHz: 1.0f,
                    thermalConductivity: 0.040f,
                    thermalRValue: 2.5f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.85f,
                    soundTransmissionClass: 0,
                    density: 12.0f,
                    frictionStatic: 0.80f,
                    frictionDynamic: 0.70f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "insulation_mineral_wool",
                displayName = "Mineral Wool Insulation",
                category = MaterialCategory.Insulation,
                description = "Mineral wool (rock wool) batt insulation",
                editorColor = new Color(0.45f, 0.50f, 0.45f),
                typicalThickness = 0.089f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.10f,
                    rfConductivity: 0.0002f,
                    rfPenetrationLoss2_4GHz: 0.3f,
                    rfPenetrationLoss5GHz: 0.5f,
                    rfPenetrationLoss28GHz: 1.5f,
                    thermalConductivity: 0.038f,
                    thermalRValue: 2.7f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.90f,
                    soundTransmissionClass: 0,
                    density: 48.0f,
                    frictionStatic: 0.75f,
                    frictionDynamic: 0.65f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "insulation_rigid_xps",
                displayName = "Rigid XPS Foam",
                category = MaterialCategory.Insulation,
                description = "Extruded polystyrene (XPS) rigid foam",
                editorColor = new Color(0.70f, 0.85f, 0.95f),
                typicalThickness = 0.050f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.03f,
                    rfConductivity: 0.00001f,
                    rfPenetrationLoss2_4GHz: 0.1f,
                    rfPenetrationLoss5GHz: 0.2f,
                    rfPenetrationLoss28GHz: 0.5f,
                    thermalConductivity: 0.029f,
                    thermalRValue: 3.5f,
                    specificHeat: 1500.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 0,
                    density: 32.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.30f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "insulation_rigid_eps",
                displayName = "Rigid EPS Foam",
                category = MaterialCategory.Insulation,
                description = "Expanded polystyrene (EPS) rigid foam",
                editorColor = new Color(0.98f, 0.98f, 0.98f),
                typicalThickness = 0.050f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.02f,
                    rfConductivity: 0.00001f,
                    rfPenetrationLoss2_4GHz: 0.1f,
                    rfPenetrationLoss5GHz: 0.15f,
                    rfPenetrationLoss28GHz: 0.4f,
                    thermalConductivity: 0.037f,
                    thermalRValue: 2.8f,
                    specificHeat: 1500.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 0,
                    density: 24.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.30f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "insulation_spray_foam_open",
                displayName = "Spray Foam (Open Cell)",
                category = MaterialCategory.Insulation,
                description = "Open-cell spray polyurethane foam",
                editorColor = new Color(0.95f, 0.92f, 0.85f),
                typicalThickness = 0.089f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.08f,
                    rfConductivity: 0.0001f,
                    rfPenetrationLoss2_4GHz: 0.2f,
                    rfPenetrationLoss5GHz: 0.3f,
                    rfPenetrationLoss28GHz: 0.8f,
                    thermalConductivity: 0.040f,
                    thermalRValue: 2.5f,
                    specificHeat: 1500.0f,
                    acousticAbsorption: 0.70f,
                    soundTransmissionClass: 0,
                    density: 8.0f,
                    frictionStatic: 0.60f,
                    frictionDynamic: 0.50f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "insulation_spray_foam_closed",
                displayName = "Spray Foam (Closed Cell)",
                category = MaterialCategory.Insulation,
                description = "Closed-cell spray polyurethane foam",
                editorColor = new Color(0.90f, 0.88f, 0.80f),
                typicalThickness = 0.050f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.10f,
                    rfConductivity: 0.0002f,
                    rfPenetrationLoss2_4GHz: 0.3f,
                    rfPenetrationLoss5GHz: 0.5f,
                    rfPenetrationLoss28GHz: 1.2f,
                    thermalConductivity: 0.022f,
                    thermalRValue: 4.5f,
                    specificHeat: 1500.0f,
                    acousticAbsorption: 0.20f,
                    soundTransmissionClass: 0,
                    density: 32.0f,
                    frictionStatic: 0.55f,
                    frictionDynamic: 0.45f
                )
            });
            
            // =====================================================================
            // CEILING
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "acoustic_ceiling_tile",
                displayName = "Acoustic Ceiling Tile",
                category = MaterialCategory.Ceiling,
                description = "Mineral fiber acoustic ceiling tile",
                editorColor = new Color(0.95f, 0.95f, 0.93f),
                typicalThickness = 0.016f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.50f,
                    rfConductivity: 0.001f,
                    rfPenetrationLoss2_4GHz: 0.5f,
                    rfPenetrationLoss5GHz: 0.8f,
                    rfPenetrationLoss28GHz: 2.0f,
                    thermalConductivity: 0.058f,
                    thermalRValue: 0.0f,
                    specificHeat: 1340.0f,
                    acousticAbsorption: 0.70f,
                    soundTransmissionClass: 20,
                    density: 290.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "metal_ceiling_panel",
                displayName = "Metal Ceiling Panel",
                category = MaterialCategory.Ceiling,
                description = "Aluminum ceiling panel, lay-in type",
                editorColor = new Color(0.90f, 0.90f, 0.92f),
                typicalThickness = 0.0006f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 3.0e7f,
                    rfPenetrationLoss2_4GHz: 30.0f,
                    rfPenetrationLoss5GHz: 35.0f,
                    rfPenetrationLoss28GHz: 50.0f,
                    thermalConductivity: 205.0f,
                    thermalRValue: 0.0f,
                    specificHeat: 900.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 15,
                    density: 2700.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            // =====================================================================
            // FLOORING
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "carpet_commercial",
                displayName = "Carpet (Commercial)",
                category = MaterialCategory.Flooring,
                description = "Commercial loop pile carpet with pad",
                editorColor = new Color(0.35f, 0.35f, 0.38f),
                typicalThickness = 0.010f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.30f,
                    rfConductivity: 0.0005f,
                    rfPenetrationLoss2_4GHz: 0.3f,
                    rfPenetrationLoss5GHz: 0.5f,
                    rfPenetrationLoss28GHz: 1.5f,
                    thermalConductivity: 0.06f,
                    thermalRValue: 0.0f,
                    specificHeat: 1300.0f,
                    acousticAbsorption: 0.35f,
                    soundTransmissionClass: 0,
                    density: 160.0f,
                    frictionStatic: 0.80f,
                    frictionDynamic: 0.60f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "carpet_residential",
                displayName = "Carpet (Residential)",
                category = MaterialCategory.Flooring,
                description = "Residential cut pile carpet with pad",
                editorColor = new Color(0.50f, 0.45f, 0.40f),
                typicalThickness = 0.015f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.25f,
                    rfConductivity: 0.0003f,
                    rfPenetrationLoss2_4GHz: 0.2f,
                    rfPenetrationLoss5GHz: 0.4f,
                    rfPenetrationLoss28GHz: 1.2f,
                    thermalConductivity: 0.05f,
                    thermalRValue: 0.0f,
                    specificHeat: 1300.0f,
                    acousticAbsorption: 0.45f,
                    soundTransmissionClass: 0,
                    density: 140.0f,
                    frictionStatic: 0.85f,
                    frictionDynamic: 0.65f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "vinyl_tile",
                displayName = "Vinyl Tile (LVT)",
                category = MaterialCategory.Flooring,
                description = "Luxury vinyl tile (LVT)",
                editorColor = new Color(0.70f, 0.65f, 0.60f),
                typicalThickness = 0.005f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.80f,
                    rfConductivity: 0.001f,
                    rfPenetrationLoss2_4GHz: 0.5f,
                    rfPenetrationLoss5GHz: 0.8f,
                    rfPenetrationLoss28GHz: 2.5f,
                    thermalConductivity: 0.25f,
                    thermalRValue: 0.0f,
                    specificHeat: 1000.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 0,
                    density: 1400.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "ceramic_tile",
                displayName = "Ceramic Tile",
                category = MaterialCategory.Flooring,
                description = "Ceramic floor tile",
                editorColor = new Color(0.90f, 0.88f, 0.85f),
                typicalThickness = 0.010f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.0f,
                    rfConductivity: 0.002f,
                    rfPenetrationLoss2_4GHz: 1.5f,
                    rfPenetrationLoss5GHz: 2.0f,
                    rfPenetrationLoss28GHz: 5.0f,
                    thermalConductivity: 1.30f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.02f,
                    soundTransmissionClass: 0,
                    density: 2000.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "hardwood_floor",
                displayName = "Hardwood Flooring",
                category = MaterialCategory.Flooring,
                description = "Solid hardwood flooring, oak",
                editorColor = new Color(0.60f, 0.40f, 0.25f),
                typicalThickness = 0.019f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.10f,
                    rfConductivity: 0.005f,
                    rfPenetrationLoss2_4GHz: 1.0f,
                    rfPenetrationLoss5GHz: 1.5f,
                    rfPenetrationLoss28GHz: 4.0f,
                    thermalConductivity: 0.16f,
                    thermalRValue: 0.0f,
                    specificHeat: 1380.0f,
                    acousticAbsorption: 0.08f,
                    soundTransmissionClass: 0,
                    density: 720.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.30f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "concrete_polished",
                displayName = "Concrete (Polished)",
                category = MaterialCategory.Flooring,
                description = "Polished concrete floor on slab",
                editorColor = new Color(0.60f, 0.60f, 0.62f),
                typicalThickness = 0.100f,
                physics = new PhysicsProperties(
                    rfPermittivity: 5.31f,
                    rfConductivity: 0.0326f,
                    rfPenetrationLoss2_4GHz: 8.0f,
                    rfPenetrationLoss5GHz: 12.0f,
                    rfPenetrationLoss28GHz: 30.0f,
                    thermalConductivity: 1.95f,
                    thermalRValue: 0.0f,
                    specificHeat: 880.0f,
                    acousticAbsorption: 0.02f,
                    soundTransmissionClass: 44,
                    density: 2400.0f,
                    frictionStatic: 0.55f,
                    frictionDynamic: 0.40f
                )
            });
            
            // =====================================================================
            // ROOFING
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "asphalt_shingle",
                displayName = "Asphalt Shingle",
                category = MaterialCategory.Roofing,
                description = "Asphalt composition shingle",
                editorColor = new Color(0.30f, 0.28f, 0.28f),
                typicalThickness = 0.005f,
                physics = new PhysicsProperties(
                    rfPermittivity: 3.0f,
                    rfConductivity: 0.001f,
                    rfPenetrationLoss2_4GHz: 2.0f,
                    rfPenetrationLoss5GHz: 3.0f,
                    rfPenetrationLoss28GHz: 8.0f,
                    thermalConductivity: 0.17f,
                    thermalRValue: 0.0f,
                    specificHeat: 1000.0f,
                    acousticAbsorption: 0.15f,
                    soundTransmissionClass: 20,
                    density: 1100.0f,
                    frictionStatic: 0.70f,
                    frictionDynamic: 0.55f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "metal_roofing",
                displayName = "Metal Roofing Panel",
                category = MaterialCategory.Roofing,
                description = "Steel standing seam roofing",
                editorColor = new Color(0.55f, 0.53f, 0.50f),
                typicalThickness = 0.0006f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 6.0e6f,
                    rfPenetrationLoss2_4GHz: 35.0f,
                    rfPenetrationLoss5GHz: 40.0f,
                    rfPenetrationLoss28GHz: 55.0f,
                    thermalConductivity: 50.0f,
                    thermalRValue: 0.0f,
                    specificHeat: 480.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 25,
                    density: 7850.0f,
                    frictionStatic: 0.45f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "membrane_tpo",
                displayName = "TPO Roofing Membrane",
                category = MaterialCategory.Roofing,
                description = "Thermoplastic polyolefin (TPO) roofing membrane",
                editorColor = new Color(0.95f, 0.95f, 0.95f),
                typicalThickness = 0.0015f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.30f,
                    rfConductivity: 0.0001f,
                    rfPenetrationLoss2_4GHz: 0.5f,
                    rfPenetrationLoss5GHz: 0.8f,
                    rfPenetrationLoss28GHz: 2.0f,
                    thermalConductivity: 0.17f,
                    thermalRValue: 0.0f,
                    specificHeat: 1800.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 15,
                    density: 1200.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.40f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "membrane_epdm",
                displayName = "EPDM Roofing Membrane",
                category = MaterialCategory.Roofing,
                description = "Ethylene propylene diene monomer (EPDM) roofing membrane",
                editorColor = new Color(0.15f, 0.15f, 0.15f),
                typicalThickness = 0.0015f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.50f,
                    rfConductivity: 0.0001f,
                    rfPenetrationLoss2_4GHz: 0.5f,
                    rfPenetrationLoss5GHz: 0.8f,
                    rfPenetrationLoss28GHz: 2.0f,
                    thermalConductivity: 0.25f,
                    thermalRValue: 0.0f,
                    specificHeat: 2010.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 15,
                    density: 1150.0f,
                    frictionStatic: 0.60f,
                    frictionDynamic: 0.50f
                )
            });
            
            // =====================================================================
            // DOORS
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "door_wood_solid",
                displayName = "Door (Solid Wood)",
                category = MaterialCategory.Door,
                description = "Solid core wood door, 1-3/4 inch",
                editorColor = new Color(0.50f, 0.35f, 0.22f),
                typicalThickness = 0.044f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.00f,
                    rfConductivity: 0.005f,
                    rfPenetrationLoss2_4GHz: 3.5f,
                    rfPenetrationLoss5GHz: 5.0f,
                    rfPenetrationLoss28GHz: 13.0f,
                    thermalConductivity: 0.14f,
                    thermalRValue: 0.0f,
                    specificHeat: 1630.0f,
                    acousticAbsorption: 0.10f,
                    soundTransmissionClass: 30,
                    density: 640.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "door_wood_hollow",
                displayName = "Door (Hollow Core)",
                category = MaterialCategory.Door,
                description = "Hollow core interior door",
                editorColor = new Color(0.75f, 0.65f, 0.55f),
                typicalThickness = 0.035f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.50f,
                    rfConductivity: 0.002f,
                    rfPenetrationLoss2_4GHz: 1.5f,
                    rfPenetrationLoss5GHz: 2.5f,
                    rfPenetrationLoss28GHz: 6.0f,
                    thermalConductivity: 0.08f,
                    thermalRValue: 0.0f,
                    specificHeat: 1200.0f,
                    acousticAbsorption: 0.08f,
                    soundTransmissionClass: 20,
                    density: 240.0f,
                    frictionStatic: 0.50f,
                    frictionDynamic: 0.35f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "door_metal",
                displayName = "Door (Metal)",
                category = MaterialCategory.Door,
                description = "Insulated steel door, 1-3/4 inch",
                editorColor = new Color(0.60f, 0.58f, 0.55f),
                typicalThickness = 0.044f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0f,
                    rfConductivity: 6.0e6f,
                    rfPenetrationLoss2_4GHz: 25.0f,
                    rfPenetrationLoss5GHz: 30.0f,
                    rfPenetrationLoss28GHz: 50.0f,
                    thermalConductivity: 0.60f,
                    thermalRValue: 0.0f,
                    specificHeat: 500.0f,
                    acousticAbsorption: 0.05f,
                    soundTransmissionClass: 35,
                    density: 1500.0f,
                    frictionStatic: 0.55f,
                    frictionDynamic: 0.45f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "door_glass",
                displayName = "Door (Glass)",
                category = MaterialCategory.Door,
                description = "Tempered glass door, 1/2 inch",
                editorColor = new Color(0.80f, 0.88f, 0.92f),
                typicalThickness = 0.012f,
                physics = new PhysicsProperties(
                    rfPermittivity: 6.27f,
                    rfConductivity: 0.0043f,
                    rfPenetrationLoss2_4GHz: 3.0f,
                    rfPenetrationLoss5GHz: 4.5f,
                    rfPenetrationLoss28GHz: 12.0f,
                    thermalConductivity: 1.05f,
                    thermalRValue: 0.0f,
                    specificHeat: 840.0f,
                    acousticAbsorption: 0.04f,
                    soundTransmissionClass: 25,
                    density: 2500.0f,
                    frictionStatic: 0.40f,
                    frictionDynamic: 0.25f
                )
            });
            
            // =====================================================================
            // SPECIAL
            // =====================================================================
            
            AddMaterial(new MaterialData
            {
                id = "air_gap",
                displayName = "Air Gap",
                category = MaterialCategory.Special,
                description = "Air gap / cavity (still air)",
                editorColor = new Color(0.95f, 0.98f, 1.00f),
                typicalThickness = 0.010f,
                physics = new PhysicsProperties(
                    rfPermittivity: 1.0006f,
                    rfConductivity: 0.0f,
                    rfPenetrationLoss2_4GHz: 0.0f,
                    rfPenetrationLoss5GHz: 0.0f,
                    rfPenetrationLoss28GHz: 0.0f,
                    thermalConductivity: 0.025f,
                    thermalRValue: 0.18f,
                    specificHeat: 1006.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 0,
                    density: 1.2f,
                    frictionStatic: 0.0f,
                    frictionDynamic: 0.0f
                )
            });
            
            AddMaterial(new MaterialData
            {
                id = "vapor_barrier",
                displayName = "Vapor Barrier (Polyethylene)",
                category = MaterialCategory.Special,
                description = "Polyethylene vapor barrier, 6 mil",
                editorColor = new Color(0.20f, 0.20f, 0.25f),
                typicalThickness = 0.00015f,
                physics = new PhysicsProperties(
                    rfPermittivity: 2.25f,
                    rfConductivity: 0.00001f,
                    rfPenetrationLoss2_4GHz: 0.05f,
                    rfPenetrationLoss5GHz: 0.1f,
                    rfPenetrationLoss28GHz: 0.3f,
                    thermalConductivity: 0.33f,
                    thermalRValue: 0.0f,
                    specificHeat: 2300.0f,
                    acousticAbsorption: 0.0f,
                    soundTransmissionClass: 0,
                    density: 920.0f,
                    frictionStatic: 0.35f,
                    frictionDynamic: 0.25f
                )
            });
            
            RebuildLookup();
            
            Debug.Log($"[PhysForm] Initialized material library with {materials.Count} materials");
        }
        
        private void AddMaterial(MaterialData material)
        {
            materials.Add(material);
        }
        
        /// <summary>Gets library statistics.</summary>
        public MaterialLibraryStats GetStats()
        {
            var stats = new MaterialLibraryStats
            {
                TotalMaterials = materials.Count,
                CategoryCounts = new Dictionary<MaterialCategory, int>()
            };
            
            foreach (var mat in materials)
            {
                if (!stats.CategoryCounts.ContainsKey(mat.category))
                    stats.CategoryCounts[mat.category] = 0;
                stats.CategoryCounts[mat.category]++;
            }
            
            return stats;
        }
    }
    
    /// <summary>Statistics about the material library.</summary>
    public struct MaterialLibraryStats
    {
        public int TotalMaterials;
        public Dictionary<MaterialCategory, int> CategoryCounts;
    }
}
