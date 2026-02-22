using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PhysForm.BuildingModeler.Data
{
    /// <summary>
    /// ScriptableObject containing a library of physics-labeled materials.
    /// Provides lookup, search, and filtering functionality.
    /// </summary>
    [CreateAssetMenu(fileName = "PhysFormMaterials", menuName = "PhysForm/Material Library", order = 1)]
    public class PhysFormMaterialLibrary : ScriptableObject
    {
        [SerializeField]
        private List<MaterialDefinition> materials = new List<MaterialDefinition>();
        
        private Dictionary<string, MaterialDefinition> _materialLookup;
        private Dictionary<MaterialCategory, List<MaterialDefinition>> _categoryLookup;
        
        /// <summary>
        /// Gets all materials in the library.
        /// </summary>
        public IReadOnlyList<MaterialDefinition> Materials => materials.AsReadOnly();
        
        /// <summary>
        /// Gets the number of materials in the library.
        /// </summary>
        public int Count => materials.Count;
        
        private void OnEnable()
        {
            RebuildLookupTables();
        }
        
        /// <summary>
        /// Rebuilds internal lookup tables. Call after modifying the materials list.
        /// </summary>
        public void RebuildLookupTables()
        {
            _materialLookup = new Dictionary<string, MaterialDefinition>();
            _categoryLookup = new Dictionary<MaterialCategory, List<MaterialDefinition>>();
            
            foreach (var material in materials)
            {
                if (material == null || string.IsNullOrEmpty(material.id)) continue;
                
                _materialLookup[material.id] = material;
                
                if (!_categoryLookup.ContainsKey(material.category))
                {
                    _categoryLookup[material.category] = new List<MaterialDefinition>();
                }
                _categoryLookup[material.category].Add(material);
            }
        }
        
        /// <summary>
        /// Gets a material by its unique ID.
        /// </summary>
        public MaterialDefinition GetMaterial(string id)
        {
            if (_materialLookup == null) RebuildLookupTables();
            return _materialLookup.TryGetValue(id, out var material) ? material : null;
        }
        
        /// <summary>
        /// Gets all materials in a specific category.
        /// </summary>
        public IReadOnlyList<MaterialDefinition> GetMaterialsByCategory(MaterialCategory category)
        {
            if (_categoryLookup == null) RebuildLookupTables();
            return _categoryLookup.TryGetValue(category, out var list) 
                ? list.AsReadOnly() 
                : new List<MaterialDefinition>().AsReadOnly();
        }
        
        /// <summary>
        /// Gets all available categories that have materials.
        /// </summary>
        public IEnumerable<MaterialCategory> GetAvailableCategories()
        {
            if (_categoryLookup == null) RebuildLookupTables();
            return _categoryLookup.Keys.OrderBy(c => c.ToString());
        }
        
        /// <summary>
        /// Searches for materials by name or description.
        /// </summary>
        public IEnumerable<MaterialDefinition> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return materials;
            
            query = query.ToLowerInvariant();
            return materials.Where(m => 
                m.displayName.ToLowerInvariant().Contains(query) ||
                m.description.ToLowerInvariant().Contains(query) ||
                m.id.ToLowerInvariant().Contains(query));
        }
        
        /// <summary>
        /// Adds a new material to the library.
        /// </summary>
        public bool AddMaterial(MaterialDefinition material)
        {
            if (material == null || string.IsNullOrEmpty(material.id))
            {
                Debug.LogError("[PhysForm] Cannot add material: null or missing ID");
                return false;
            }
            
            if (_materialLookup != null && _materialLookup.ContainsKey(material.id))
            {
                Debug.LogError($"[PhysForm] Material with ID '{material.id}' already exists");
                return false;
            }
            
            materials.Add(material);
            RebuildLookupTables();
            return true;
        }
        
        /// <summary>
        /// Removes a material from the library.
        /// </summary>
        public bool RemoveMaterial(string id)
        {
            var material = GetMaterial(id);
            if (material == null) return false;
            
            materials.Remove(material);
            RebuildLookupTables();
            return true;
        }
        
        /// <summary>
        /// Creates the default material library with 45+ materials.
        /// </summary>
        public void CreateDefaultMaterials()
        {
            materials.Clear();
            
            // === CONCRETE ===
            AddMaterialDef("concrete_normal", "Normal Concrete", MaterialCategory.Concrete,
                "Standard structural concrete (f'c = 25 MPa)",
                2400, 0.6f, 0.5f, 23, 8, 1.7f, 880, 0.02f, 55, 2, 2500,
                new Color(0.6f, 0.6f, 0.6f));
                
            AddMaterialDef("concrete_lightweight", "Lightweight Concrete", MaterialCategory.Concrete,
                "Lightweight aggregate concrete for reduced structural load",
                1800, 0.55f, 0.45f, 18, 6, 0.8f, 920, 0.05f, 45, 1.5f, 1500,
                new Color(0.7f, 0.7f, 0.7f));
                
            AddMaterialDef("concrete_reinforced", "Reinforced Concrete", MaterialCategory.Concrete,
                "Steel-reinforced concrete for structural applications",
                2500, 0.65f, 0.55f, 28, 10, 1.8f, 880, 0.02f, 58, 3, 5000,
                new Color(0.55f, 0.55f, 0.55f));
                
            AddMaterialDef("concrete_precast", "Precast Concrete Panel", MaterialCategory.Concrete,
                "Factory-manufactured concrete panels",
                2350, 0.6f, 0.5f, 25, 9, 1.65f, 880, 0.03f, 52, 2, 3000,
                new Color(0.62f, 0.62f, 0.62f));
            
            // === MASONRY ===
            AddMaterialDef("brick_common", "Common Brick", MaterialCategory.Masonry,
                "Standard clay brick for walls",
                1920, 0.7f, 0.6f, 18, 6, 0.8f, 840, 0.03f, 45, 2, 2000,
                new Color(0.7f, 0.3f, 0.2f));
                
            AddMaterialDef("brick_engineering", "Engineering Brick", MaterialCategory.Masonry,
                "High-strength, low-porosity engineering brick",
                2200, 0.75f, 0.65f, 22, 7, 1.0f, 840, 0.02f, 50, 2.5f, 3500,
                new Color(0.5f, 0.25f, 0.15f));
                
            AddMaterialDef("cmu_hollow", "Hollow CMU Block", MaterialCategory.Masonry,
                "Hollow concrete masonry unit",
                1400, 0.6f, 0.5f, 15, 5, 0.7f, 880, 0.08f, 40, 2, 1200,
                new Color(0.65f, 0.65f, 0.65f));
                
            AddMaterialDef("cmu_filled", "Grouted CMU Block", MaterialCategory.Masonry,
                "Grouted concrete masonry unit with rebar",
                2100, 0.65f, 0.55f, 22, 8, 1.2f, 880, 0.04f, 52, 2.5f, 2800,
                new Color(0.6f, 0.6f, 0.6f));
                
            AddMaterialDef("stone_granite", "Granite", MaterialCategory.Masonry,
                "Natural granite stone",
                2700, 0.7f, 0.55f, 30, 12, 2.9f, 790, 0.01f, 60, 4, 8000,
                new Color(0.5f, 0.5f, 0.52f));
                
            AddMaterialDef("stone_limestone", "Limestone", MaterialCategory.Masonry,
                "Natural limestone",
                2500, 0.65f, 0.5f, 25, 10, 1.5f, 900, 0.02f, 55, 3, 4000,
                new Color(0.85f, 0.82f, 0.75f));
            
            // === WOOD ===
            AddMaterialDef("wood_softwood", "Softwood (Pine/Fir)", MaterialCategory.Wood,
                "Structural softwood lumber",
                550, 0.5f, 0.4f, 6, 3, 0.13f, 1600, 0.10f, 25, 0.5f, 800,
                new Color(0.85f, 0.7f, 0.5f));
                
            AddMaterialDef("wood_hardwood", "Hardwood (Oak)", MaterialCategory.Wood,
                "Dense hardwood lumber",
                750, 0.55f, 0.45f, 8, 4, 0.17f, 1700, 0.08f, 30, 0.75f, 1200,
                new Color(0.6f, 0.45f, 0.3f));
                
            AddMaterialDef("wood_plywood", "Plywood", MaterialCategory.Wood,
                "Engineered plywood panels",
                600, 0.45f, 0.35f, 5, 2, 0.12f, 1500, 0.12f, 22, 0.25f, 600,
                new Color(0.82f, 0.68f, 0.48f));
                
            AddMaterialDef("wood_osb", "OSB (Oriented Strand Board)", MaterialCategory.Wood,
                "Engineered wood panel",
                650, 0.5f, 0.4f, 5, 2, 0.13f, 1500, 0.15f, 20, 0.25f, 500,
                new Color(0.75f, 0.6f, 0.4f));
                
            AddMaterialDef("wood_mdf", "MDF (Medium Density Fiberboard)", MaterialCategory.Wood,
                "Engineered wood composite",
                750, 0.4f, 0.3f, 6, 3, 0.14f, 1700, 0.08f, 28, 0.25f, 400,
                new Color(0.7f, 0.58f, 0.42f));
                
            AddMaterialDef("wood_lvl", "LVL (Laminated Veneer Lumber)", MaterialCategory.Wood,
                "Engineered structural lumber",
                700, 0.5f, 0.4f, 7, 3, 0.15f, 1600, 0.09f, 26, 0.5f, 1500,
                new Color(0.78f, 0.62f, 0.44f));
                
            AddMaterialDef("wood_clt", "CLT (Cross-Laminated Timber)", MaterialCategory.Wood,
                "Mass timber panel product",
                480, 0.55f, 0.45f, 10, 4, 0.12f, 1600, 0.06f, 35, 1.5f, 2000,
                new Color(0.8f, 0.65f, 0.45f));
            
            // === METAL ===
            AddMaterialDef("steel_structural", "Structural Steel", MaterialCategory.Metal,
                "Hot-rolled structural steel sections",
                7850, 0.6f, 0.45f, 50, 15, 50f, 450, 0.01f, 45, 3, 25000,
                new Color(0.5f, 0.52f, 0.55f));
                
            AddMaterialDef("steel_stainless", "Stainless Steel", MaterialCategory.Metal,
                "Austenitic stainless steel (304/316)",
                8000, 0.55f, 0.4f, 55, 18, 16f, 500, 0.01f, 48, 3, 20000,
                new Color(0.75f, 0.77f, 0.8f));
                
            AddMaterialDef("steel_galvanized", "Galvanized Steel Sheet", MaterialCategory.Metal,
                "Zinc-coated steel sheet",
                7850, 0.5f, 0.35f, 45, 14, 45f, 450, 0.02f, 42, 2, 8000,
                new Color(0.7f, 0.72f, 0.75f));
                
            AddMaterialDef("aluminum", "Aluminum", MaterialCategory.Metal,
                "Aluminum alloy (6061-T6)",
                2700, 0.45f, 0.35f, 35, 12, 167f, 900, 0.02f, 35, 0, 3000,
                new Color(0.8f, 0.82f, 0.85f));
                
            AddMaterialDef("copper", "Copper", MaterialCategory.Metal,
                "Pure copper sheet",
                8960, 0.5f, 0.4f, 40, 10, 385f, 385, 0.01f, 40, 0, 2000,
                new Color(0.85f, 0.55f, 0.4f));
            
            // === GLASS ===
            AddMaterialDef("glass_float", "Float Glass (Clear)", MaterialCategory.Glass,
                "Standard clear float glass",
                2500, 0.4f, 0.25f, 2, 8, 1.0f, 840, 0.03f, 28, 0.25f, 100,
                new Color(0.85f, 0.92f, 0.95f, 0.5f));
                
            AddMaterialDef("glass_tempered", "Tempered Glass", MaterialCategory.Glass,
                "Heat-strengthened safety glass",
                2500, 0.4f, 0.25f, 2, 8, 1.0f, 840, 0.03f, 30, 0.5f, 150,
                new Color(0.82f, 0.9f, 0.93f, 0.5f));
                
            AddMaterialDef("glass_laminated", "Laminated Glass", MaterialCategory.Glass,
                "PVB interlayer laminated safety glass",
                2500, 0.45f, 0.3f, 3, 7, 0.9f, 840, 0.04f, 35, 0.5f, 120,
                new Color(0.8f, 0.88f, 0.92f, 0.5f));
                
            AddMaterialDef("glass_igu", "Insulated Glass Unit (Double)", MaterialCategory.Glass,
                "Double-pane insulated glazing unit",
                2500, 0.4f, 0.25f, 4, 6, 0.5f, 840, 0.04f, 32, 0.25f, 80,
                new Color(0.78f, 0.86f, 0.9f, 0.5f));
                
            AddMaterialDef("glass_low_e", "Low-E Glass", MaterialCategory.Glass,
                "Low-emissivity coated glass",
                2500, 0.4f, 0.25f, 3, 10, 0.4f, 840, 0.03f, 30, 0.25f, 100,
                new Color(0.75f, 0.85f, 0.9f, 0.5f));
            
            // === INSULATION ===
            AddMaterialDef("insul_fiberglass", "Fiberglass Batt", MaterialCategory.Insulation,
                "Standard fiberglass batt insulation (R-13)",
                12, 0.3f, 0.25f, 1, 0.5f, 0.04f, 840, 0.90f, 8, 0, 0,
                new Color(1f, 0.9f, 0.8f));
                
            AddMaterialDef("insul_mineral_wool", "Mineral Wool", MaterialCategory.Insulation,
                "Mineral wool/rock wool insulation",
                100, 0.35f, 0.3f, 2, 1, 0.038f, 840, 0.85f, 12, 2, 0,
                new Color(0.6f, 0.58f, 0.5f));
                
            AddMaterialDef("insul_xps", "XPS Foam Board", MaterialCategory.Insulation,
                "Extruded polystyrene rigid insulation",
                35, 0.4f, 0.35f, 1.5f, 0.5f, 0.029f, 1400, 0.05f, 5, 0, 50,
                new Color(0.7f, 0.85f, 0.95f));
                
            AddMaterialDef("insul_eps", "EPS Foam Board", MaterialCategory.Insulation,
                "Expanded polystyrene rigid insulation",
                25, 0.35f, 0.3f, 1, 0.5f, 0.038f, 1400, 0.08f, 4, 0, 30,
                new Color(0.95f, 0.95f, 0.95f));
                
            AddMaterialDef("insul_polyiso", "Polyisocyanurate Board", MaterialCategory.Insulation,
                "Polyiso rigid foam insulation",
                32, 0.35f, 0.3f, 1.5f, 0.5f, 0.022f, 1400, 0.05f, 6, 0.5f, 40,
                new Color(0.95f, 0.9f, 0.7f));
                
            AddMaterialDef("insul_spray_foam", "Spray Foam (Closed Cell)", MaterialCategory.Insulation,
                "Closed-cell spray polyurethane foam",
                40, 0.45f, 0.4f, 2, 1, 0.024f, 1400, 0.08f, 10, 0, 60,
                new Color(0.95f, 0.95f, 0.85f));
                
            AddMaterialDef("insul_cellulose", "Cellulose Insulation", MaterialCategory.Insulation,
                "Blown-in cellulose fiber insulation",
                50, 0.3f, 0.25f, 1, 0.5f, 0.04f, 1400, 0.75f, 10, 0.25f, 0,
                new Color(0.6f, 0.55f, 0.45f));
            
            // === DRYWALL ===
            AddMaterialDef("drywall_standard", "Standard Drywall (1/2\")", MaterialCategory.Drywall,
                "Standard gypsum wallboard",
                800, 0.35f, 0.3f, 4, 2, 0.16f, 1090, 0.05f, 33, 0.5f, 50,
                new Color(0.95f, 0.93f, 0.9f));
                
            AddMaterialDef("drywall_firerated", "Type X Drywall (5/8\")", MaterialCategory.Drywall,
                "Fire-rated gypsum wallboard",
                850, 0.35f, 0.3f, 5, 2, 0.17f, 1090, 0.04f, 35, 1, 60,
                new Color(0.93f, 0.91f, 0.88f));
                
            AddMaterialDef("drywall_moisture", "Moisture-Resistant Drywall", MaterialCategory.Drywall,
                "Green board for wet areas",
                820, 0.38f, 0.32f, 4, 2, 0.16f, 1090, 0.05f, 34, 0.5f, 55,
                new Color(0.8f, 0.9f, 0.8f));
                
            AddMaterialDef("plaster", "Plaster", MaterialCategory.Drywall,
                "Traditional lime/gypsum plaster",
                1600, 0.4f, 0.35f, 8, 4, 0.5f, 840, 0.03f, 40, 1, 100,
                new Color(0.92f, 0.9f, 0.85f));
            
            // === FLOORING ===
            AddMaterialDef("floor_tile_ceramic", "Ceramic Tile", MaterialCategory.Flooring,
                "Standard ceramic floor tile",
                2000, 0.6f, 0.4f, 12, 5, 1.0f, 840, 0.01f, 42, 1, 500,
                new Color(0.9f, 0.85f, 0.8f));
                
            AddMaterialDef("floor_tile_porcelain", "Porcelain Tile", MaterialCategory.Flooring,
                "Dense porcelain floor tile",
                2400, 0.5f, 0.35f, 15, 6, 1.3f, 840, 0.01f, 45, 1.5f, 800,
                new Color(0.88f, 0.88f, 0.9f));
                
            AddMaterialDef("floor_hardwood", "Hardwood Flooring", MaterialCategory.Flooring,
                "Solid hardwood floor",
                700, 0.5f, 0.4f, 5, 2, 0.15f, 1700, 0.08f, 22, 0.25f, 400,
                new Color(0.65f, 0.5f, 0.35f));
                
            AddMaterialDef("floor_vinyl", "Vinyl Flooring (LVP)", MaterialCategory.Flooring,
                "Luxury vinyl plank flooring",
                1400, 0.45f, 0.35f, 3, 1, 0.17f, 1000, 0.05f, 18, 0, 200,
                new Color(0.7f, 0.6f, 0.5f));
                
            AddMaterialDef("floor_carpet", "Carpet (with pad)", MaterialCategory.Flooring,
                "Carpet with foam padding",
                200, 0.65f, 0.55f, 1, 0.5f, 0.06f, 1300, 0.40f, 25, 0, 50,
                new Color(0.5f, 0.45f, 0.4f));
            
            // === ROOFING ===
            AddMaterialDef("roof_asphalt_shingle", "Asphalt Shingles", MaterialCategory.Roofing,
                "Standard asphalt composition shingles",
                1100, 0.6f, 0.5f, 5, 2, 0.5f, 1000, 0.05f, 20, 0.25f, 100,
                new Color(0.3f, 0.3f, 0.32f));
                
            AddMaterialDef("roof_metal", "Metal Roofing (Standing Seam)", MaterialCategory.Roofing,
                "Steel or aluminum standing seam roof",
                7850, 0.5f, 0.35f, 45, 12, 45f, 450, 0.02f, 35, 0, 500,
                new Color(0.6f, 0.62f, 0.65f));
                
            AddMaterialDef("roof_tpo", "TPO Membrane", MaterialCategory.Roofing,
                "Thermoplastic polyolefin roofing membrane",
                900, 0.45f, 0.35f, 2, 1, 0.2f, 1800, 0.03f, 15, 0, 200,
                new Color(0.95f, 0.95f, 0.95f));
                
            AddMaterialDef("roof_clay_tile", "Clay Roof Tile", MaterialCategory.Roofing,
                "Traditional clay roofing tiles",
                1900, 0.55f, 0.45f, 12, 5, 0.85f, 840, 0.04f, 35, 1, 800,
                new Color(0.75f, 0.4f, 0.3f));
            
            // === COMPOSITE ===
            AddMaterialDef("composite_sip", "SIP (Structural Insulated Panel)", MaterialCategory.Composite,
                "OSB-faced EPS/polyiso core panel",
                100, 0.45f, 0.35f, 4, 2, 0.035f, 1200, 0.10f, 30, 1, 400,
                new Color(0.8f, 0.7f, 0.55f));
                
            AddMaterialDef("composite_icf", "ICF (Insulated Concrete Form)", MaterialCategory.Composite,
                "EPS forms with concrete core",
                1200, 0.55f, 0.45f, 20, 8, 0.1f, 950, 0.06f, 50, 3, 2000,
                new Color(0.7f, 0.7f, 0.72f));
            
            // === NATURAL ===
            AddMaterialDef("earth_rammed", "Rammed Earth", MaterialCategory.Natural,
                "Compressed earth wall",
                1800, 0.7f, 0.6f, 15, 6, 0.8f, 900, 0.04f, 45, 2, 1000,
                new Color(0.65f, 0.5f, 0.4f));
                
            AddMaterialDef("adobe", "Adobe Brick", MaterialCategory.Natural,
                "Sun-dried mud brick",
                1550, 0.65f, 0.55f, 10, 4, 0.6f, 900, 0.06f, 38, 1, 600,
                new Color(0.7f, 0.55f, 0.4f));
            
            // === PLASTIC ===
            AddMaterialDef("acrylic_sheet", "Acrylic Sheet", MaterialCategory.Plastic,
                "PMMA acrylic glazing",
                1190, 0.4f, 0.3f, 1.5f, 3, 0.2f, 1500, 0.04f, 25, 0, 100,
                new Color(0.9f, 0.92f, 0.95f, 0.6f));
                
            AddMaterialDef("polycarbonate", "Polycarbonate Sheet", MaterialCategory.Plastic,
                "Impact-resistant glazing",
                1200, 0.45f, 0.35f, 2, 4, 0.2f, 1200, 0.05f, 28, 0, 150,
                new Color(0.88f, 0.9f, 0.93f, 0.6f));
            
            // === FABRIC ===
            AddMaterialDef("fabric_acoustic", "Acoustic Fabric Panel", MaterialCategory.Fabric,
                "Fabric-wrapped acoustic absorption panel",
                300, 0.5f, 0.45f, 1, 0.5f, 0.05f, 1300, 0.80f, 15, 0.25f, 10,
                new Color(0.4f, 0.4f, 0.5f));
            
            RebuildLookupTables();
        }
        
        private void AddMaterialDef(string id, string name, MaterialCategory category, string desc,
            float density, float frictionS, float frictionD, float rfPen, float rfRef,
            float thermalK, float thermalC, float acousticAbs, float acousticTL,
            float fireRating, float loadCap, Color color)
        {
            materials.Add(new MaterialDefinition
            {
                id = id,
                displayName = name,
                category = category,
                description = desc,
                density = density,
                frictionStatic = frictionS,
                frictionDynamic = frictionD,
                rfPenetrationLoss = rfPen,
                rfReflectionLoss = rfRef,
                thermalConductivity = thermalK,
                thermalCapacity = thermalC,
                acousticAbsorption = acousticAbs,
                acousticTransmissionLoss = acousticTL,
                fireRating = fireRating,
                structuralLoadCapacity = loadCap,
                editorColor = color
            });
        }
    }
}
