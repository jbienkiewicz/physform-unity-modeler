using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Complete physics properties for building elements and materials.
    /// 
    /// Properties are used for:
    /// - RF/wireless signal propagation simulation
    /// - Thermal analysis and energy modeling
    /// - Acoustic simulation and sound transmission
    /// - Physical simulation (friction, collisions)
    /// 
    /// All values use SI units unless otherwise specified.
    /// Sources: ITU-R P.2040-1 (2021), ASHRAE Handbook 2021, ASTM standards.
    /// </summary>
    [Serializable]
    public class PhysicsProperties
    {
        #region RF Properties
        
        [Header("RF Properties (ITU-R P.2040)")]
        
        [Tooltip("Relative permittivity (dielectric constant), dimensionless. Minimum 1.0 (vacuum).")]
        [Range(1f, 100f)]
        public float rfPermittivity = 1.0f;
        
        [Tooltip("Electrical conductivity in S/m (Siemens per meter).")]
        [Range(0f, 1e8f)]
        public float rfConductivity = 0.0f;
        
        [Tooltip("RF penetration loss at 2.4 GHz in dB.")]
        [Range(0f, 100f)]
        public float rfPenetrationLoss2_4GHz = 0.0f;
        
        [Tooltip("RF penetration loss at 5 GHz in dB.")]
        [Range(0f, 100f)]
        public float rfPenetrationLoss5GHz = 0.0f;
        
        [Tooltip("RF penetration loss at 28 GHz (mmWave) in dB.")]
        [Range(0f, 100f)]
        public float rfPenetrationLoss28GHz = 0.0f;
        
        #endregion
        
        #region Thermal Properties
        
        [Header("Thermal Properties (ASHRAE)")]
        
        [Tooltip("Thermal conductivity in W/(m·K). How well the material conducts heat.")]
        [Range(0.001f, 500f)]
        public float thermalConductivity = 1.0f;
        
        [Tooltip("Thermal resistance (R-value) in m²·K/W per unit thickness.")]
        [Range(0f, 50f)]
        public float thermalRValue = 0.0f;
        
        [Tooltip("Specific heat capacity in J/(kg·K). Energy to raise 1kg by 1°C.")]
        [Range(100f, 5000f)]
        public float specificHeat = 1000.0f;
        
        #endregion
        
        #region Acoustic Properties
        
        [Header("Acoustic Properties")]
        
        [Tooltip("Noise Reduction Coefficient (NRC), 0.0-1.0. Fraction of sound absorbed.")]
        [Range(0f, 1f)]
        public float acousticAbsorption = 0.0f;
        
        [Tooltip("Sound Transmission Class (STC) rating. Higher = better sound blocking.")]
        [Range(0, 80)]
        public int soundTransmissionClass = 0;
        
        #endregion
        
        #region Physical Properties
        
        [Header("Physical Properties")]
        
        [Tooltip("Material density in kg/m³.")]
        [Range(0.1f, 25000f)]
        public float density = 1000.0f;
        
        [Tooltip("Static friction coefficient (μs), dimensionless.")]
        [Range(0f, 2f)]
        public float frictionStatic = 0.5f;
        
        [Tooltip("Dynamic (kinetic) friction coefficient (μk), dimensionless.")]
        [Range(0f, 2f)]
        public float frictionDynamic = 0.4f;
        
        #endregion
        
        /// <summary>
        /// Creates default physics properties (air-like).
        /// </summary>
        public PhysicsProperties()
        {
        }
        
        /// <summary>
        /// Creates physics properties with all values specified.
        /// </summary>
        public PhysicsProperties(
            float rfPermittivity,
            float rfConductivity,
            float rfPenetrationLoss2_4GHz,
            float rfPenetrationLoss5GHz,
            float rfPenetrationLoss28GHz,
            float thermalConductivity,
            float thermalRValue,
            float specificHeat,
            float acousticAbsorption,
            int soundTransmissionClass,
            float density,
            float frictionStatic,
            float frictionDynamic)
        {
            this.rfPermittivity = rfPermittivity;
            this.rfConductivity = rfConductivity;
            this.rfPenetrationLoss2_4GHz = rfPenetrationLoss2_4GHz;
            this.rfPenetrationLoss5GHz = rfPenetrationLoss5GHz;
            this.rfPenetrationLoss28GHz = rfPenetrationLoss28GHz;
            this.thermalConductivity = thermalConductivity;
            this.thermalRValue = thermalRValue;
            this.specificHeat = specificHeat;
            this.acousticAbsorption = acousticAbsorption;
            this.soundTransmissionClass = soundTransmissionClass;
            this.density = density;
            this.frictionStatic = frictionStatic;
            this.frictionDynamic = frictionDynamic;
        }
        
        /// <summary>
        /// Creates a deep copy of these properties.
        /// </summary>
        public PhysicsProperties Clone()
        {
            return new PhysicsProperties(
                rfPermittivity,
                rfConductivity,
                rfPenetrationLoss2_4GHz,
                rfPenetrationLoss5GHz,
                rfPenetrationLoss28GHz,
                thermalConductivity,
                thermalRValue,
                specificHeat,
                acousticAbsorption,
                soundTransmissionClass,
                density,
                frictionStatic,
                frictionDynamic
            );
        }
        
        /// <summary>
        /// Validates physics properties are within reasonable ranges.
        /// </summary>
        /// <returns>List of validation error messages (empty if valid).</returns>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            // RF validation
            if (rfPermittivity < 1.0f)
                errors.Add("RF permittivity must be >= 1.0 (vacuum)");
            if (rfConductivity < 0.0f)
                errors.Add("RF conductivity must be >= 0.0");
            
            // Thermal validation
            if (thermalConductivity <= 0.0f)
                errors.Add("Thermal conductivity must be > 0.0");
            if (thermalRValue < 0.0f)
                errors.Add("Thermal R-value must be >= 0.0");
            if (specificHeat <= 0.0f)
                errors.Add("Specific heat must be > 0.0");
            
            // Acoustic validation
            if (acousticAbsorption < 0.0f || acousticAbsorption > 1.0f)
                errors.Add("Acoustic absorption must be between 0.0 and 1.0");
            if (soundTransmissionClass < 0)
                errors.Add("Sound transmission class must be >= 0");
            
            // Physical validation
            if (density <= 0.0f)
                errors.Add("Density must be > 0.0");
            if (frictionStatic < 0.0f)
                errors.Add("Static friction must be >= 0.0");
            if (frictionDynamic < 0.0f)
                errors.Add("Dynamic friction must be >= 0.0");
            if (frictionDynamic > frictionStatic)
                errors.Add("Dynamic friction should be <= static friction");
            
            return errors;
        }
        
        /// <summary>
        /// Checks if these properties are valid.
        /// </summary>
        public bool IsValid => Validate().Count == 0;
        
        /// <summary>
        /// Gets RF penetration loss at a specific frequency.
        /// Interpolates between known frequencies.
        /// </summary>
        /// <param name="frequencyGHz">Frequency in GHz.</param>
        /// <returns>Estimated penetration loss in dB.</returns>
        public float GetRfPenetrationLoss(float frequencyGHz)
        {
            if (frequencyGHz <= 2.4f)
                return rfPenetrationLoss2_4GHz * (frequencyGHz / 2.4f);
            else if (frequencyGHz <= 5.0f)
                return Mathf.Lerp(rfPenetrationLoss2_4GHz, rfPenetrationLoss5GHz, 
                    (frequencyGHz - 2.4f) / (5.0f - 2.4f));
            else if (frequencyGHz <= 28.0f)
                return Mathf.Lerp(rfPenetrationLoss5GHz, rfPenetrationLoss28GHz,
                    (frequencyGHz - 5.0f) / (28.0f - 5.0f));
            else
                return rfPenetrationLoss28GHz * (frequencyGHz / 28.0f);
        }
        
        /// <summary>
        /// Calculates the R-value for a given material thickness.
        /// </summary>
        /// <param name="thicknessMeters">Material thickness in meters.</param>
        /// <returns>R-value in m²·K/W.</returns>
        public float CalculateRValue(float thicknessMeters)
        {
            if (thermalConductivity <= 0) return float.MaxValue;
            return thicknessMeters / thermalConductivity;
        }
        
        /// <summary>
        /// Calculates thermal mass (heat capacity per unit area).
        /// </summary>
        /// <param name="thicknessMeters">Material thickness in meters.</param>
        /// <returns>Thermal mass in J/(m²·K).</returns>
        public float CalculateThermalMass(float thicknessMeters)
        {
            return density * specificHeat * thicknessMeters;
        }
        
        /// <summary>
        /// Serializes properties to a dictionary for JSON export.
        /// </summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["rf_permittivity"] = rfPermittivity,
                ["rf_conductivity"] = rfConductivity,
                ["rf_penetration_loss_2_4ghz"] = rfPenetrationLoss2_4GHz,
                ["rf_penetration_loss_5ghz"] = rfPenetrationLoss5GHz,
                ["rf_penetration_loss_28ghz"] = rfPenetrationLoss28GHz,
                ["thermal_conductivity"] = thermalConductivity,
                ["thermal_r_value"] = thermalRValue,
                ["specific_heat"] = specificHeat,
                ["acoustic_absorption"] = acousticAbsorption,
                ["sound_transmission_class"] = soundTransmissionClass,
                ["density"] = density,
                ["friction_static"] = frictionStatic,
                ["friction_dynamic"] = frictionDynamic
            };
        }
        
        /// <summary>
        /// Deserializes properties from a dictionary.
        /// </summary>
        public static PhysicsProperties FromDict(Dictionary<string, object> data)
        {
            var props = new PhysicsProperties();
            
            if (data.TryGetValue("rf_permittivity", out var v)) props.rfPermittivity = Convert.ToSingle(v);
            if (data.TryGetValue("rf_conductivity", out v)) props.rfConductivity = Convert.ToSingle(v);
            if (data.TryGetValue("rf_penetration_loss_2_4ghz", out v)) props.rfPenetrationLoss2_4GHz = Convert.ToSingle(v);
            if (data.TryGetValue("rf_penetration_loss_5ghz", out v)) props.rfPenetrationLoss5GHz = Convert.ToSingle(v);
            if (data.TryGetValue("rf_penetration_loss_28ghz", out v)) props.rfPenetrationLoss28GHz = Convert.ToSingle(v);
            if (data.TryGetValue("thermal_conductivity", out v)) props.thermalConductivity = Convert.ToSingle(v);
            if (data.TryGetValue("thermal_r_value", out v)) props.thermalRValue = Convert.ToSingle(v);
            if (data.TryGetValue("specific_heat", out v)) props.specificHeat = Convert.ToSingle(v);
            if (data.TryGetValue("acoustic_absorption", out v)) props.acousticAbsorption = Convert.ToSingle(v);
            if (data.TryGetValue("sound_transmission_class", out v)) props.soundTransmissionClass = Convert.ToInt32(v);
            if (data.TryGetValue("density", out v)) props.density = Convert.ToSingle(v);
            if (data.TryGetValue("friction_static", out v)) props.frictionStatic = Convert.ToSingle(v);
            if (data.TryGetValue("friction_dynamic", out v)) props.frictionDynamic = Convert.ToSingle(v);
            
            return props;
        }
        
        /// <summary>
        /// Gets a formatted summary of all properties.
        /// </summary>
        public override string ToString()
        {
            return $"RF: ε={rfPermittivity:F2}, σ={rfConductivity:E2} S/m, Loss@2.4GHz={rfPenetrationLoss2_4GHz:F1}dB\n" +
                   $"Thermal: k={thermalConductivity:F3} W/(m·K), R={thermalRValue:F2} m²·K/W, c={specificHeat:F0} J/(kg·K)\n" +
                   $"Acoustic: NRC={acousticAbsorption:F2}, STC={soundTransmissionClass}\n" +
                   $"Physical: ρ={density:F0} kg/m³, μs={frictionStatic:F2}, μk={frictionDynamic:F2}";
        }
        
        #region Preset Factory Methods
        
        /// <summary>Creates physics properties for standard concrete.</summary>
        public static PhysicsProperties Concrete() => new PhysicsProperties(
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
        );
        
        /// <summary>Creates physics properties for gypsum drywall.</summary>
        public static PhysicsProperties Drywall() => new PhysicsProperties(
            rfPermittivity: 2.94f,
            rfConductivity: 0.0116f,
            rfPenetrationLoss2_4GHz: 1.5f,
            rfPenetrationLoss5GHz: 2.5f,
            rfPenetrationLoss28GHz: 6.0f,
            thermalConductivity: 0.16f,
            thermalRValue: 0.08f,
            specificHeat: 1090.0f,
            acousticAbsorption: 0.05f,
            soundTransmissionClass: 28,
            density: 800.0f,
            frictionStatic: 0.50f,
            frictionDynamic: 0.40f
        );
        
        /// <summary>Creates physics properties for clear glass.</summary>
        public static PhysicsProperties Glass() => new PhysicsProperties(
            rfPermittivity: 6.27f,
            rfConductivity: 0.0043f,
            rfPenetrationLoss2_4GHz: 2.0f,
            rfPenetrationLoss5GHz: 3.0f,
            rfPenetrationLoss28GHz: 8.0f,
            thermalConductivity: 1.05f,
            thermalRValue: 0.003f,
            specificHeat: 840.0f,
            acousticAbsorption: 0.04f,
            soundTransmissionClass: 27,
            density: 2500.0f,
            frictionStatic: 0.40f,
            frictionDynamic: 0.25f
        );
        
        /// <summary>Creates physics properties for softwood lumber.</summary>
        public static PhysicsProperties Wood() => new PhysicsProperties(
            rfPermittivity: 1.99f,
            rfConductivity: 0.0047f,
            rfPenetrationLoss2_4GHz: 2.5f,
            rfPenetrationLoss5GHz: 4.0f,
            rfPenetrationLoss28GHz: 10.0f,
            thermalConductivity: 0.12f,
            thermalRValue: 0.88f,
            specificHeat: 1630.0f,
            acousticAbsorption: 0.10f,
            soundTransmissionClass: 25,
            density: 510.0f,
            frictionStatic: 0.50f,
            frictionDynamic: 0.35f
        );
        
        /// <summary>Creates physics properties for structural steel.</summary>
        public static PhysicsProperties Steel() => new PhysicsProperties(
            rfPermittivity: 1.0f,
            rfConductivity: 6.99e6f,
            rfPenetrationLoss2_4GHz: 40.0f,
            rfPenetrationLoss5GHz: 45.0f,
            rfPenetrationLoss28GHz: 60.0f,
            thermalConductivity: 50.0f,
            thermalRValue: 0.0001f,
            specificHeat: 480.0f,
            acousticAbsorption: 0.0f,
            soundTransmissionClass: 50,
            density: 7850.0f,
            frictionStatic: 0.74f,
            frictionDynamic: 0.57f
        );
        
        /// <summary>Creates physics properties for fiberglass insulation.</summary>
        public static PhysicsProperties FiberglassInsulation() => new PhysicsProperties(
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
        );
        
        /// <summary>Creates physics properties for air gap.</summary>
        public static PhysicsProperties Air() => new PhysicsProperties(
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
        );
        
        #endregion
    }
    
    /// <summary>
    /// Defines the 11 physics channels used for voxel export.
    /// </summary>
    public static class PhysicsChannels
    {
        /// <summary>Channel names matching Isaac Sim export format.</summary>
        public static readonly string[] ChannelNames = new string[]
        {
            "rf_permittivity",
            "rf_conductivity",
            "rf_penetration_loss",
            "thermal_conductivity",
            "thermal_resistance",
            "thermal_mass",
            "acoustic_absorption",
            "acoustic_transmission",
            "density",
            "friction_static",
            "friction_dynamic"
        };
        
        /// <summary>Number of physics channels.</summary>
        public const int ChannelCount = 11;
        
        /// <summary>Channel indices for fast lookup.</summary>
        public const int RF_PERMITTIVITY = 0;
        public const int RF_CONDUCTIVITY = 1;
        public const int RF_PENETRATION_LOSS = 2;
        public const int THERMAL_CONDUCTIVITY = 3;
        public const int THERMAL_RESISTANCE = 4;
        public const int THERMAL_MASS = 5;
        public const int ACOUSTIC_ABSORPTION = 6;
        public const int ACOUSTIC_TRANSMISSION = 7;
        public const int DENSITY = 8;
        public const int FRICTION_STATIC = 9;
        public const int FRICTION_DYNAMIC = 10;
        
        /// <summary>
        /// Extracts all channel values from physics properties.
        /// </summary>
        /// <param name="props">Source physics properties.</param>
        /// <param name="thickness">Element thickness for R-value calculation.</param>
        /// <returns>Array of 11 channel values.</returns>
        public static float[] ExtractChannels(PhysicsProperties props, float thickness = 0.1f)
        {
            return new float[]
            {
                props.rfPermittivity,
                props.rfConductivity,
                props.rfPenetrationLoss2_4GHz,  // Default to 2.4 GHz
                props.thermalConductivity,
                props.CalculateRValue(thickness),
                props.CalculateThermalMass(thickness),
                props.acousticAbsorption,
                props.soundTransmissionClass,
                props.density,
                props.frictionStatic,
                props.frictionDynamic
            };
        }
        
        /// <summary>
        /// Gets the unit string for a channel.
        /// </summary>
        public static string GetChannelUnit(int channel)
        {
            return channel switch
            {
                RF_PERMITTIVITY => "",
                RF_CONDUCTIVITY => "S/m",
                RF_PENETRATION_LOSS => "dB",
                THERMAL_CONDUCTIVITY => "W/(m·K)",
                THERMAL_RESISTANCE => "m²·K/W",
                THERMAL_MASS => "J/(m²·K)",
                ACOUSTIC_ABSORPTION => "",
                ACOUSTIC_TRANSMISSION => "STC",
                DENSITY => "kg/m³",
                FRICTION_STATIC => "",
                FRICTION_DYNAMIC => "",
                _ => ""
            };
        }
        
        /// <summary>
        /// Gets the display name for a channel.
        /// </summary>
        public static string GetChannelDisplayName(int channel)
        {
            return channel switch
            {
                RF_PERMITTIVITY => "RF Permittivity",
                RF_CONDUCTIVITY => "RF Conductivity",
                RF_PENETRATION_LOSS => "RF Penetration Loss",
                THERMAL_CONDUCTIVITY => "Thermal Conductivity",
                THERMAL_RESISTANCE => "Thermal Resistance (R-value)",
                THERMAL_MASS => "Thermal Mass",
                ACOUSTIC_ABSORPTION => "Acoustic Absorption (NRC)",
                ACOUSTIC_TRANSMISSION => "Sound Transmission Class",
                DENSITY => "Density",
                FRICTION_STATIC => "Static Friction",
                FRICTION_DYNAMIC => "Dynamic Friction",
                _ => "Unknown"
            };
        }
    }
}
