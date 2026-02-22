using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// A single layer within a building assembly.
    /// </summary>
    [Serializable]
    public class AssemblyLayer
    {
        /// <summary>Material identifier from the material library.</summary>
        [Tooltip("Material name (must exist in library)")]
        public string materialId;
        
        /// <summary>Layer thickness in meters.</summary>
        [Tooltip("Layer thickness in meters")]
        [Range(0.0001f, 1.0f)]
        public float thickness;
        
        /// <summary>Optional description (e.g., "exterior face").</summary>
        [Tooltip("Optional description")]
        public string description;
        
        public AssemblyLayer() { }
        
        public AssemblyLayer(string materialId, float thickness, string description = "")
        {
            this.materialId = materialId;
            this.thickness = thickness;
            this.description = description;
        }
        
        /// <summary>
        /// Gets the physics properties for this layer's material.
        /// </summary>
        public PhysicsProperties GetPhysics()
        {
            return MaterialLibrary.GetMaterialPhysics(materialId) ?? PhysicsProperties.Concrete();
        }
        
        /// <summary>
        /// Calculates thermal R-value for this layer.
        /// </summary>
        public float CalculateRValue()
        {
            var physics = GetPhysics();
            if (physics.thermalConductivity <= 0) return 0f;
            return thickness / physics.thermalConductivity;
        }
        
        /// <summary>
        /// Calculates RF loss at 2.4 GHz, scaled by thickness.
        /// </summary>
        public float CalculateRfLoss2_4GHz()
        {
            var physics = GetPhysics();
            // Scale loss based on typical thickness
            float typicalThickness = 0.1f;  // 10cm reference
            return physics.rfPenetrationLoss2_4GHz * (thickness / typicalThickness);
        }
        
        /// <summary>
        /// Calculates RF loss at 5 GHz, scaled by thickness.
        /// </summary>
        public float CalculateRfLoss5GHz()
        {
            var physics = GetPhysics();
            float typicalThickness = 0.1f;
            return physics.rfPenetrationLoss5GHz * (thickness / typicalThickness);
        }
        
        /// <summary>
        /// Calculates RF loss at 28 GHz, scaled by thickness.
        /// </summary>
        public float CalculateRfLoss28GHz()
        {
            var physics = GetPhysics();
            float typicalThickness = 0.1f;
            return physics.rfPenetrationLoss28GHz * (thickness / typicalThickness);
        }
        
        /// <summary>
        /// Calculates mass per unit area (kg/m²).
        /// </summary>
        public float CalculateMassPerArea()
        {
            var physics = GetPhysics();
            return physics.density * thickness;
        }
        
        /// <summary>
        /// Converts to serializable dictionary.
        /// </summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["material"] = materialId,
                ["thickness"] = thickness,
                ["description"] = description
            };
        }
        
        /// <summary>
        /// Creates from dictionary.
        /// </summary>
        public static AssemblyLayer FromDict(Dictionary<string, object> data)
        {
            return new AssemblyLayer
            {
                materialId = data.TryGetValue("material", out var m) ? m.ToString() : "",
                thickness = data.TryGetValue("thickness", out var t) ? Convert.ToSingle(t) : 0.1f,
                description = data.TryGetValue("description", out var d) ? d.ToString() : ""
            };
        }
    }
    
    /// <summary>
    /// Assembly type enumeration.
    /// </summary>
    public enum AssemblyType
    {
        Wall,
        Floor,
        Ceiling,
        Roof
    }
    
    /// <summary>
    /// Multi-layer building assembly (wall, floor, ceiling, or roof).
    /// 
    /// Layers are ordered from exterior to interior (or top to bottom for floors).
    /// Provides composite property calculations for thermal, acoustic, and RF performance.
    /// </summary>
    [Serializable]
    public class MaterialAssembly
    {
        /// <summary>Unique identifier.</summary>
        public string name;
        
        /// <summary>Assembly type.</summary>
        public AssemblyType assemblyType;
        
        /// <summary>Human-readable display name.</summary>
        public string displayName;
        
        /// <summary>Layers from exterior to interior.</summary>
        public List<AssemblyLayer> layers = new List<AssemblyLayer>();
        
        /// <summary>Optional description.</summary>
        public string description;
        
        #region Constructors
        
        public MaterialAssembly() { }
        
        public MaterialAssembly(string name, AssemblyType type, string displayName, string description = "")
        {
            this.name = name;
            this.assemblyType = type;
            this.displayName = displayName;
            this.description = description;
        }
        
        #endregion
        
        #region Thickness Calculations
        
        /// <summary>
        /// Calculates total assembly thickness in meters.
        /// </summary>
        public float TotalThickness()
        {
            return layers.Sum(l => l.thickness);
        }
        
        /// <summary>
        /// Calculates total assembly thickness in inches.
        /// </summary>
        public float TotalThicknessInches()
        {
            return TotalThickness() / 0.0254f;
        }
        
        #endregion
        
        #region Thermal Calculations
        
        /// <summary>
        /// Calculates effective thermal R-value (m²·K/W).
        /// Sums R-values of all layers plus surface film resistances.
        /// </summary>
        public float EffectiveRValue()
        {
            // ASHRAE surface film resistances (m²·K/W)
            float rSurfaceExt, rSurfaceInt;
            
            switch (assemblyType)
            {
                case AssemblyType.Wall:
                    rSurfaceExt = 0.030f;  // 15 mph wind
                    rSurfaceInt = 0.120f;  // Still air
                    break;
                case AssemblyType.Ceiling:
                    rSurfaceExt = 0.044f;  // Heat flow down
                    rSurfaceInt = 0.160f;  // Heat flow up
                    break;
                case AssemblyType.Floor:
                    rSurfaceExt = 0.160f;  // Heat flow down
                    rSurfaceInt = 0.107f;  // Heat flow up
                    break;
                case AssemblyType.Roof:
                    rSurfaceExt = 0.030f;  // 15 mph wind
                    rSurfaceInt = 0.160f;  // Heat flow up
                    break;
                default:
                    rSurfaceExt = 0.030f;
                    rSurfaceInt = 0.120f;
                    break;
            }
            
            float rTotal = rSurfaceExt + rSurfaceInt;
            
            foreach (var layer in layers)
            {
                rTotal += layer.CalculateRValue();
            }
            
            return rTotal;
        }
        
        /// <summary>
        /// Calculates effective R-value in imperial units (ft²·°F·h/BTU).
        /// </summary>
        public float EffectiveRValueImperial()
        {
            return EffectiveRValue() * 5.678f;
        }
        
        /// <summary>
        /// Calculates effective U-value (W/(m²·K)).
        /// </summary>
        public float EffectiveUValue()
        {
            float r = EffectiveRValue();
            if (r <= 0) return float.MaxValue;
            return 1.0f / r;
        }
        
        /// <summary>
        /// Calculates thermal mass (heat capacity per unit area) in J/(m²·K).
        /// </summary>
        public float ThermalMass()
        {
            float mass = 0f;
            foreach (var layer in layers)
            {
                var physics = layer.GetPhysics();
                mass += physics.density * physics.specificHeat * layer.thickness;
            }
            return mass;
        }
        
        #endregion
        
        #region RF Calculations
        
        /// <summary>
        /// Calculates effective RF penetration loss at specified frequency.
        /// </summary>
        public float EffectiveRfLoss(float frequencyGHz = 2.4f)
        {
            float totalLoss = 0f;
            
            foreach (var layer in layers)
            {
                if (frequencyGHz <= 2.4f)
                {
                    totalLoss += layer.CalculateRfLoss2_4GHz() * (frequencyGHz / 2.4f);
                }
                else if (frequencyGHz <= 5.0f)
                {
                    float t = (frequencyGHz - 2.4f) / (5.0f - 2.4f);
                    totalLoss += Mathf.Lerp(layer.CalculateRfLoss2_4GHz(), layer.CalculateRfLoss5GHz(), t);
                }
                else if (frequencyGHz <= 28.0f)
                {
                    float t = (frequencyGHz - 5.0f) / (28.0f - 5.0f);
                    totalLoss += Mathf.Lerp(layer.CalculateRfLoss5GHz(), layer.CalculateRfLoss28GHz(), t);
                }
                else
                {
                    totalLoss += layer.CalculateRfLoss28GHz() * (frequencyGHz / 28.0f);
                }
            }
            
            return totalLoss;
        }
        
        /// <summary>Calculates RF loss at 2.4 GHz.</summary>
        public float EffectiveRfLoss2_4GHz() => layers.Sum(l => l.CalculateRfLoss2_4GHz());
        
        /// <summary>Calculates RF loss at 5 GHz.</summary>
        public float EffectiveRfLoss5GHz() => layers.Sum(l => l.CalculateRfLoss5GHz());
        
        /// <summary>Calculates RF loss at 28 GHz.</summary>
        public float EffectiveRfLoss28GHz() => layers.Sum(l => l.CalculateRfLoss28GHz());
        
        #endregion
        
        #region Acoustic Calculations
        
        /// <summary>
        /// Calculates total mass per unit area (kg/m²).
        /// </summary>
        public float MassPerArea()
        {
            return layers.Sum(l => l.CalculateMassPerArea());
        }
        
        /// <summary>
        /// Estimates effective Sound Transmission Class.
        /// Uses mass-law approximation with bonuses for air gaps and absorption.
        /// </summary>
        public int EffectiveSTC()
        {
            float mass = MassPerArea();
            if (mass <= 0) return 0;
            
            // Basic mass law: STC ≈ 20 * log10(mass) + 12
            float stcBase = 20f * Mathf.Log10(mass) + 12f;
            
            // Bonus for air gaps (decoupling)
            int airGapBonus = 0;
            foreach (var layer in layers)
            {
                if (layer.materialId == "air_gap" || layer.materialId == "air")
                {
                    airGapBonus += 6;  // Each air gap adds ~6 STC
                }
            }
            
            // Bonus for absorption
            int absorptionBonus = 0;
            foreach (var layer in layers)
            {
                var physics = layer.GetPhysics();
                if (physics.acousticAbsorption > 0.5f)
                {
                    absorptionBonus += 3;  // Absorptive layers help
                }
            }
            
            return Mathf.Min((int)(stcBase + airGapBonus + absorptionBonus), 65);
        }
        
        /// <summary>
        /// Gets Noise Reduction Coefficient of the interior-facing surface.
        /// </summary>
        public float EffectiveNRC()
        {
            if (layers.Count == 0) return 0f;
            
            // Interior face is last layer
            var interiorLayer = layers[layers.Count - 1];
            var physics = interiorLayer.GetPhysics();
            return physics.acousticAbsorption;
        }
        
        #endregion
        
        #region Effective Physics
        
        /// <summary>
        /// Calculates combined/effective physics properties for the assembly.
        /// </summary>
        public PhysicsProperties GetEffectivePhysics()
        {
            if (layers.Count == 0) return PhysicsProperties.Air();
            
            // Use thickness-weighted average for most properties
            float totalThickness = TotalThickness();
            if (totalThickness <= 0) return PhysicsProperties.Air();
            
            var effective = new PhysicsProperties();
            
            // Weighted averages
            float sumPermittivity = 0, sumConductivity = 0;
            float sumDensity = 0, sumSpecificHeat = 0;
            
            foreach (var layer in layers)
            {
                var physics = layer.GetPhysics();
                float weight = layer.thickness / totalThickness;
                
                sumPermittivity += physics.rfPermittivity * weight;
                sumConductivity += physics.rfConductivity * weight;
                sumDensity += physics.density * weight;
                sumSpecificHeat += physics.specificHeat * weight;
            }
            
            effective.rfPermittivity = sumPermittivity;
            effective.rfConductivity = sumConductivity;
            effective.rfPenetrationLoss2_4GHz = EffectiveRfLoss2_4GHz();
            effective.rfPenetrationLoss5GHz = EffectiveRfLoss5GHz();
            effective.rfPenetrationLoss28GHz = EffectiveRfLoss28GHz();
            effective.thermalConductivity = 1f / EffectiveRValue();  // Effective k
            effective.thermalRValue = EffectiveRValue();
            effective.specificHeat = sumSpecificHeat;
            effective.acousticAbsorption = EffectiveNRC();
            effective.soundTransmissionClass = EffectiveSTC();
            effective.density = sumDensity;
            
            // Use interior surface friction
            if (layers.Count > 0)
            {
                var interior = layers[layers.Count - 1].GetPhysics();
                effective.frictionStatic = interior.frictionStatic;
                effective.frictionDynamic = interior.frictionDynamic;
            }
            
            return effective;
        }
        
        #endregion
        
        #region Validation
        
        /// <summary>
        /// Validates assembly configuration.
        /// </summary>
        public (bool isValid, List<string> errors) Validate()
        {
            var errors = new List<string>();
            
            if (layers.Count == 0)
            {
                errors.Add("Assembly has no layers");
            }
            
            for (int i = 0; i < layers.Count; i++)
            {
                if (string.IsNullOrEmpty(layers[i].materialId))
                {
                    errors.Add($"Layer {i}: Material ID is empty");
                }
                if (layers[i].thickness <= 0)
                {
                    errors.Add($"Layer {i}: Invalid thickness {layers[i].thickness}");
                }
            }
            
            return (errors.Count == 0, errors);
        }
        
        #endregion
        
        #region Summary
        
        /// <summary>
        /// Gets a formatted summary of the assembly.
        /// </summary>
        public string GetSummary()
        {
            var sb = new System.Text.StringBuilder();
            
            sb.AppendLine($"{displayName} ({name})");
            sb.AppendLine($"Type: {assemblyType}");
            sb.AppendLine($"Total thickness: {TotalThickness() * 1000:F1} mm ({TotalThicknessInches():F2} in)");
            sb.AppendLine($"R-value: {EffectiveRValue():F3} m²·K/W (R-{EffectiveRValueImperial():F1})");
            sb.AppendLine($"U-value: {EffectiveUValue():F3} W/(m²·K)");
            sb.AppendLine($"RF loss @ 2.4 GHz: {EffectiveRfLoss2_4GHz():F1} dB");
            sb.AppendLine($"RF loss @ 5 GHz: {EffectiveRfLoss5GHz():F1} dB");
            sb.AppendLine($"RF loss @ 28 GHz: {EffectiveRfLoss28GHz():F1} dB");
            sb.AppendLine($"Mass: {MassPerArea():F1} kg/m²");
            sb.AppendLine($"Est. STC: {EffectiveSTC()}");
            sb.AppendLine();
            sb.AppendLine("Layers (exterior to interior):");
            
            for (int i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                sb.AppendLine($"  {i + 1}. {layer.materialId}: {layer.thickness * 1000:F1} mm");
            }
            
            return sb.ToString();
        }
        
        #endregion
        
        #region Serialization
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["name"] = name,
                ["assembly_type"] = assemblyType.ToString().ToLowerInvariant(),
                ["display_name"] = displayName,
                ["layers"] = layers.Select(l => l.ToDict()).ToList(),
                ["description"] = description
            };
        }
        
        public static MaterialAssembly FromDict(Dictionary<string, object> data)
        {
            var assembly = new MaterialAssembly
            {
                name = data.TryGetValue("name", out var n) ? n.ToString() : "",
                displayName = data.TryGetValue("display_name", out var dn) ? dn.ToString() : "",
                description = data.TryGetValue("description", out var d) ? d.ToString() : ""
            };
            
            if (data.TryGetValue("assembly_type", out var at))
            {
                assembly.assemblyType = at.ToString().ToLowerInvariant() switch
                {
                    "wall" => AssemblyType.Wall,
                    "floor" => AssemblyType.Floor,
                    "ceiling" => AssemblyType.Ceiling,
                    "roof" => AssemblyType.Roof,
                    _ => AssemblyType.Wall
                };
            }
            
            if (data.TryGetValue("layers", out var layersObj) && layersObj is List<object> layersList)
            {
                foreach (var layerData in layersList)
                {
                    if (layerData is Dictionary<string, object> ld)
                    {
                        assembly.layers.Add(AssemblyLayer.FromDict(ld));
                    }
                }
            }
            
            return assembly;
        }
        
        #endregion
    }
    
    /// <summary>
    /// Library of pre-defined building assemblies.
    /// Contains 37+ assembly types matching Isaac Sim reference.
    /// </summary>
    public static class AssemblyLibrary
    {
        private static Dictionary<string, MaterialAssembly> assemblies;
        
        /// <summary>
        /// Gets all registered assemblies.
        /// </summary>
        public static IReadOnlyDictionary<string, MaterialAssembly> Assemblies
        {
            get
            {
                EnsureInitialized();
                return assemblies;
            }
        }
        
        /// <summary>
        /// Gets an assembly by name.
        /// </summary>
        public static MaterialAssembly GetAssembly(string name)
        {
            EnsureInitialized();
            return assemblies.TryGetValue(name, out var assembly) ? assembly : null;
        }
        
        /// <summary>
        /// Lists assembly names by type.
        /// </summary>
        public static IEnumerable<string> ListAssemblies(AssemblyType? type = null)
        {
            EnsureInitialized();
            
            if (type == null)
            {
                return assemblies.Keys;
            }
            
            return assemblies.Where(a => a.Value.assemblyType == type.Value).Select(a => a.Key);
        }
        
        /// <summary>
        /// Registers a custom assembly.
        /// </summary>
        public static void RegisterAssembly(MaterialAssembly assembly)
        {
            EnsureInitialized();
            assemblies[assembly.name] = assembly;
        }
        
        private static void EnsureInitialized()
        {
            if (assemblies != null) return;
            
            assemblies = new Dictionary<string, MaterialAssembly>();
            
            // ===================================================================
            // WALL ASSEMBLIES
            // ===================================================================
            
            RegisterAssembly(new MaterialAssembly("wall_2x4_insulated", AssemblyType.Wall,
                "2x4 Insulated Stud Wall",
                "Standard 2x4 wood frame wall with R-13 fiberglass insulation")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Vapor barrier"),
                    new AssemblyLayer("insulation_fiberglass_batt", 0.089f, "R-13 fiberglass"),
                    new AssemblyLayer("osb", 0.012f, "Sheathing"),
                    new AssemblyLayer("air_gap", 0.025f, "Rain screen"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_2x6_insulated", AssemblyType.Wall,
                "2x6 Insulated Stud Wall",
                "2x6 wood frame wall with R-21 cavity + continuous insulation")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Vapor barrier"),
                    new AssemblyLayer("insulation_fiberglass_batt", 0.140f, "R-21 fiberglass"),
                    new AssemblyLayer("osb", 0.012f, "Sheathing"),
                    new AssemblyLayer("insulation_rigid_xps", 0.025f, "Continuous insulation"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_2x4_uninsulated", AssemblyType.Wall,
                "2x4 Uninsulated Stud Wall",
                "Interior partition wall without insulation")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("air_gap", 0.089f, "Stud cavity"),
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_cmu_insulated", AssemblyType.Wall,
                "CMU Wall with Interior Insulation",
                "8\" concrete masonry with interior rigid insulation")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("insulation_rigid_xps", 0.050f, "Rigid foam"),
                    new AssemblyLayer("cmu_hollow", 0.200f, "8\" CMU"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_cmu_uninsulated", AssemblyType.Wall,
                "CMU Wall Uninsulated",
                "8\" concrete masonry unit wall")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("cmu_hollow", 0.200f, "8\" CMU"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_concrete_cast", AssemblyType.Wall,
                "Cast-in-Place Concrete Wall",
                "8\" poured concrete wall")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("concrete_normal", 0.200f, "Poured concrete"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_curtain_glass", AssemblyType.Wall,
                "Curtain Wall (Glass)",
                "Curtain wall system with low-E double glazing")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("glass_low_e", 0.024f, "Low-E IGU"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_curtain_spandrel", AssemblyType.Wall,
                "Curtain Wall (Spandrel)",
                "Insulated spandrel panel")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("glass_tinted", 0.006f, "Exterior glass"),
                    new AssemblyLayer("air_gap", 0.025f, "Air space"),
                    new AssemblyLayer("insulation_rigid_polyiso", 0.050f, "Polyiso insulation"),
                    new AssemblyLayer("aluminum_sheet", 0.003f, "Backing panel"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_brick_cavity", AssemblyType.Wall,
                "Brick Cavity Wall",
                "Brick veneer over CMU backup with insulated cavity")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("cmu_hollow", 0.200f, "Backup CMU"),
                    new AssemblyLayer("air_gap", 0.050f, "Cavity"),
                    new AssemblyLayer("insulation_rigid_xps", 0.050f, "Continuous insulation"),
                    new AssemblyLayer("brick_face", 0.100f, "Face brick veneer"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_brick_solid", AssemblyType.Wall,
                "Solid Brick Wall",
                "Historic solid masonry wall")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("plaster_gypsum", 0.019f, "Interior plaster"),
                    new AssemblyLayer("brick_common", 0.200f, "Solid brick"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_metal_insulated", AssemblyType.Wall,
                "Metal Panel Insulated",
                "Insulated metal panel wall system")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior gypsum"),
                    new AssemblyLayer("metal_stud_layer", 0.089f, "Metal stud with batt"),
                    new AssemblyLayer("insulation_rigid_polyiso", 0.038f, "Continuous insulation"),
                    new AssemblyLayer("metal_panel", 0.001f, "Metal panel"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_sip", AssemblyType.Wall,
                "Structural Insulated Panel",
                "SIP wall panel")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Interior finish"),
                    new AssemblyLayer("osb", 0.011f, "Interior OSB"),
                    new AssemblyLayer("insulation_rigid_eps", 0.114f, "EPS core"),
                    new AssemblyLayer("osb", 0.011f, "Exterior OSB"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("wall_icf", AssemblyType.Wall,
                "Insulated Concrete Form",
                "ICF wall system")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("insulation_rigid_eps", 0.064f, "Interior EPS"),
                    new AssemblyLayer("concrete_normal", 0.152f, "Concrete core"),
                    new AssemblyLayer("insulation_rigid_eps", 0.064f, "Exterior EPS"),
                }
            });
            
            // ===================================================================
            // FLOOR ASSEMBLIES
            // ===================================================================
            
            RegisterAssembly(new MaterialAssembly("floor_concrete_on_deck", AssemblyType.Floor,
                "Concrete on Metal Deck",
                "Composite metal deck floor with concrete and carpet")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("carpet_commercial", 0.010f, "Carpet finish"),
                    new AssemblyLayer("concrete_normal", 0.100f, "Concrete topping"),
                    new AssemblyLayer("steel_deck", 0.002f, "Metal deck"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("floor_concrete_slab", AssemblyType.Floor,
                "Concrete Slab on Grade",
                "Insulated slab on grade with vinyl finish")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("vinyl_tile", 0.005f, "Finish floor"),
                    new AssemblyLayer("concrete_normal", 0.100f, "Slab"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Moisture barrier"),
                    new AssemblyLayer("insulation_rigid_xps", 0.050f, "Sub-slab insulation"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("floor_wood_joist", AssemblyType.Floor,
                "Wood Joist Floor",
                "Wood frame floor with hardwood finish")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("hardwood_floor", 0.019f, "Hardwood finish"),
                    new AssemblyLayer("plywood", 0.019f, "Subfloor"),
                    new AssemblyLayer("air_gap", 0.241f, "Joist cavity"),
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Ceiling below"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("floor_wood_joist_insulated", AssemblyType.Floor,
                "Wood Joist Floor Insulated",
                "Insulated wood frame floor")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("hardwood_floor", 0.019f, "Hardwood finish"),
                    new AssemblyLayer("plywood", 0.019f, "Subfloor"),
                    new AssemblyLayer("insulation_fiberglass_batt", 0.241f, "Batt insulation"),
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Ceiling below"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("floor_raised_access", AssemblyType.Floor,
                "Raised Access Floor",
                "Raised access floor for data centers")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("raised_floor_panel", 0.040f, "Access floor panel"),
                    new AssemblyLayer("air_gap", 0.300f, "Plenum space"),
                    new AssemblyLayer("concrete_normal", 0.100f, "Structural slab"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("floor_gypcrete", AssemblyType.Floor,
                "Gypcrete Floor",
                "Gypsum concrete floor topping")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("carpet_commercial", 0.010f, "Carpet"),
                    new AssemblyLayer("gypcrete", 0.038f, "Gypcrete topping"),
                    new AssemblyLayer("plywood", 0.019f, "Subfloor"),
                    new AssemblyLayer("air_gap", 0.241f, "Joist cavity"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("slab_concrete_on_deck", AssemblyType.Floor,
                "Slab on Metal Deck",
                "Concrete slab on composite metal deck")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("concrete_normal", 0.127f, "Concrete topping"),
                    new AssemblyLayer("steel_deck", 0.0016f, "Metal deck"),
                }
            });
            
            // ===================================================================
            // CEILING ASSEMBLIES
            // ===================================================================
            
            RegisterAssembly(new MaterialAssembly("ceiling_suspended_acoustic", AssemblyType.Ceiling,
                "Suspended Acoustic Ceiling",
                "Suspended acoustic tile ceiling with plenum")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("acoustic_ceiling_tile", 0.016f, "ACT"),
                    new AssemblyLayer("air_gap", 0.300f, "Plenum space"),
                    new AssemblyLayer("steel_deck", 0.001f, "Metal deck above"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("ceiling_gypsum_direct", AssemblyType.Ceiling,
                "Direct-Applied Gypsum Ceiling",
                "Gypsum board direct-applied to structure")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Gypsum"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("ceiling_gypsum_furred", AssemblyType.Ceiling,
                "Furred Gypsum Ceiling",
                "Gypsum ceiling with furring space")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Gypsum"),
                    new AssemblyLayer("air_gap", 0.038f, "Furring space"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("ceiling_exposed_structure", AssemblyType.Ceiling,
                "Exposed Structure",
                "Exposed concrete or steel deck")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("concrete_normal", 0.127f, "Exposed slab"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("ceiling_wood_plank", AssemblyType.Ceiling,
                "Wood Plank Ceiling",
                "Decorative wood plank ceiling")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("wood_softwood", 0.019f, "Wood planks"),
                    new AssemblyLayer("air_gap", 0.100f, "Suspension space"),
                }
            });
            
            // ===================================================================
            // ROOF ASSEMBLIES
            // ===================================================================
            
            RegisterAssembly(new MaterialAssembly("roof_flat_membrane", AssemblyType.Roof,
                "Flat Membrane Roof",
                "Low-slope membrane roof with rigid insulation")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("membrane_tpo", 0.0015f, "TPO membrane"),
                    new AssemblyLayer("insulation_rigid_xps", 0.100f, "Roof insulation"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Vapor retarder"),
                    new AssemblyLayer("concrete_lightweight", 0.075f, "Lightweight fill"),
                    new AssemblyLayer("steel_deck", 0.002f, "Metal deck"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_flat_ballasted", AssemblyType.Roof,
                "Ballasted Membrane Roof",
                "Ballasted EPDM roof system")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("gravel_ballast", 0.050f, "Gravel ballast"),
                    new AssemblyLayer("membrane_epdm", 0.0015f, "EPDM membrane"),
                    new AssemblyLayer("insulation_rigid_polyiso", 0.100f, "Polyiso insulation"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Vapor retarder"),
                    new AssemblyLayer("steel_deck", 0.002f, "Metal deck"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_sloped_shingle", AssemblyType.Roof,
                "Sloped Shingle Roof",
                "Asphalt shingle roof over vented attic")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("asphalt_shingle", 0.005f, "Shingles"),
                    new AssemblyLayer("plywood", 0.012f, "Roof sheathing"),
                    new AssemblyLayer("air_gap", 0.038f, "Ventilation space"),
                    new AssemblyLayer("insulation_fiberglass_batt", 0.279f, "R-38 insulation"),
                    new AssemblyLayer("vapor_barrier", 0.00015f, "Vapor retarder"),
                    new AssemblyLayer("gypsum_regular", 0.0127f, "Ceiling"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_metal_standing_seam", AssemblyType.Roof,
                "Metal Standing Seam Roof",
                "Metal standing seam over spray foam")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("metal_roofing", 0.0006f, "Metal panels"),
                    new AssemblyLayer("air_gap", 0.025f, "Above-sheathing vent"),
                    new AssemblyLayer("plywood", 0.012f, "Sheathing"),
                    new AssemblyLayer("insulation_spray_foam_closed", 0.075f, "Spray foam"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_concrete_flat", AssemblyType.Roof,
                "Concrete Flat Roof",
                "Insulated concrete roof deck")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("membrane_tpo", 0.0015f, "TPO membrane"),
                    new AssemblyLayer("insulation_rigid_polyiso", 0.100f, "Polyiso insulation"),
                    new AssemblyLayer("concrete_normal", 0.150f, "Concrete deck"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_green", AssemblyType.Roof,
                "Green Roof",
                "Vegetated roof assembly")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("soil_growing_medium", 0.150f, "Growing medium"),
                    new AssemblyLayer("drainage_mat", 0.025f, "Drainage layer"),
                    new AssemblyLayer("root_barrier", 0.001f, "Root barrier"),
                    new AssemblyLayer("membrane_epdm", 0.0015f, "Waterproofing"),
                    new AssemblyLayer("insulation_rigid_xps", 0.100f, "Insulation"),
                    new AssemblyLayer("concrete_normal", 0.150f, "Structural deck"),
                }
            });
            
            RegisterAssembly(new MaterialAssembly("roof_tile_clay", AssemblyType.Roof,
                "Clay Tile Roof",
                "Clay tile on battens")
            {
                layers = new List<AssemblyLayer>
                {
                    new AssemblyLayer("clay_tile", 0.020f, "Clay tiles"),
                    new AssemblyLayer("wood_battens", 0.025f, "Battens"),
                    new AssemblyLayer("membrane_underlayment", 0.001f, "Underlayment"),
                    new AssemblyLayer("plywood", 0.012f, "Sheathing"),
                    new AssemblyLayer("insulation_fiberglass_batt", 0.200f, "Rafter insulation"),
                }
            });
            
            Debug.Log($"[AssemblyLibrary] Initialized with {assemblies.Count} assemblies");
        }
        
        /// <summary>
        /// Creates a custom assembly from layer specifications.
        /// </summary>
        public static MaterialAssembly CreateCustomAssembly(
            string name,
            AssemblyType type,
            string displayName,
            List<(string materialId, float thickness)> layerSpecs,
            string description = "")
        {
            var assembly = new MaterialAssembly(name, type, displayName, description);
            
            foreach (var (materialId, thickness) in layerSpecs)
            {
                assembly.layers.Add(new AssemblyLayer(materialId, thickness));
            }
            
            return assembly;
        }
        
        /// <summary>
        /// Calculates composite properties for an assembly.
        /// </summary>
        public static Dictionary<string, object> CalculateCompositeProperties(MaterialAssembly assembly)
        {
            return new Dictionary<string, object>
            {
                ["name"] = assembly.name,
                ["display_name"] = assembly.displayName,
                ["assembly_type"] = assembly.assemblyType.ToString(),
                ["total_thickness_m"] = assembly.TotalThickness(),
                ["total_thickness_in"] = assembly.TotalThicknessInches(),
                ["thermal"] = new Dictionary<string, float>
                {
                    ["r_value_si"] = assembly.EffectiveRValue(),
                    ["r_value_imperial"] = assembly.EffectiveRValueImperial(),
                    ["u_value"] = assembly.EffectiveUValue(),
                    ["thermal_mass"] = assembly.ThermalMass()
                },
                ["rf"] = new Dictionary<string, float>
                {
                    ["loss_2_4ghz_db"] = assembly.EffectiveRfLoss2_4GHz(),
                    ["loss_5ghz_db"] = assembly.EffectiveRfLoss5GHz(),
                    ["loss_28ghz_db"] = assembly.EffectiveRfLoss28GHz()
                },
                ["acoustic"] = new Dictionary<string, object>
                {
                    ["estimated_stc"] = assembly.EffectiveSTC(),
                    ["interior_nrc"] = assembly.EffectiveNRC()
                },
                ["physical"] = new Dictionary<string, float>
                {
                    ["mass_per_area_kg_m2"] = assembly.MassPerArea()
                },
                ["layer_count"] = assembly.layers.Count
            };
        }
    }
}
