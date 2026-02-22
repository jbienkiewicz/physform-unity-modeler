using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.UI
{
    /// <summary>
    /// Panel for viewing and editing physics properties of building elements.
    /// Displays all 11 physics channels with visual indicators.
    /// </summary>
    public class PhysicsPanel
    {
        // Visualization settings
        private bool showRfProperties = true;
        private bool showThermalProperties = true;
        private bool showAcousticProperties = true;
        private bool showPhysicalProperties = true;
        
        // Visualization channel for scene view
        private int visualizationChannel = -1;
        
        // Scroll position
        private Vector2 scrollPosition;
        
        // Styles
        private GUIStyle headerStyle;
        private GUIStyle channelLabelStyle;
        private bool stylesInitialized;
        
        // Color maps for visualization
        private static readonly Gradient RfGradient = CreateGradient(Color.green, Color.yellow, Color.red);
        private static readonly Gradient ThermalGradient = CreateGradient(Color.blue, Color.yellow, Color.red);
        private static readonly Gradient AcousticGradient = CreateGradient(Color.white, Color.cyan, Color.blue);
        
        public int VisualizationChannel
        {
            get => visualizationChannel;
            set => visualizationChannel = value;
        }
        
        private void InitializeStyles()
        {
            if (stylesInitialized) return;
            
            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12
            };
            
            channelLabelStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10
            };
            
            stylesInitialized = true;
        }
        
        /// <summary>
        /// Draws the physics panel for the selected object.
        /// </summary>
        public void DrawPanel(GameObject selected)
        {
            InitializeStyles();
            
            if (selected == null)
            {
                EditorGUILayout.HelpBox("Select an object to view physics properties.", MessageType.Info);
                return;
            }
            
            // Try to get physics properties from the object
            PhysicsProperties props = null;
            string materialName = "Unknown";
            
            // Check different component types
            if (selected.TryGetComponent<PhysFormWall>(out var wall))
            {
                props = GetPhysicsFromWall(wall);
                materialName = "Wall";
            }
            else if (selected.TryGetComponent<PhysFormFloor>(out var floor))
            {
                props = GetPhysicsFromFloor(floor);
                materialName = "Floor";
            }
            else if (selected.TryGetComponent<PhysFormRoom>(out var room))
            {
                props = GetPhysicsFromRoom(room);
                materialName = "Room";
            }
            else if (selected.TryGetComponent<PhysFormStair>(out var stair))
            {
                props = stair.stairData.physics;
                materialName = stair.stairData.material.ToString();
            }
            else if (selected.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                props = new PhysicsProperties
                {
                    rfPenetrationLoss2_4GHz = mat.RfPenetrationLoss,
                    thermalConductivity = mat.ThermalConductivity,
                    specificHeat = mat.ThermalCapacity,
                    acousticAbsorption = mat.AcousticAbsorption,
                    density = mat.Density,
                    frictionStatic = mat.FrictionStatic,
                    frictionDynamic = mat.FrictionDynamic
                };
                materialName = mat.MaterialId ?? "Unknown";
            }
            
            if (props == null)
            {
                EditorGUILayout.HelpBox("Selected object has no physics properties.", MessageType.Warning);
                return;
            }
            
            // Header
            EditorGUILayout.LabelField($"Physics Properties: {materialName}", headerStyle);
            EditorGUILayout.Space();
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            // RF Properties
            showRfProperties = EditorGUILayout.Foldout(showRfProperties, "RF Properties", true);
            if (showRfProperties)
            {
                EditorGUI.indentLevel++;
                DrawRfProperties(props);
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space();
            
            // Thermal Properties
            showThermalProperties = EditorGUILayout.Foldout(showThermalProperties, "Thermal Properties", true);
            if (showThermalProperties)
            {
                EditorGUI.indentLevel++;
                DrawThermalProperties(props);
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space();
            
            // Acoustic Properties
            showAcousticProperties = EditorGUILayout.Foldout(showAcousticProperties, "Acoustic Properties", true);
            if (showAcousticProperties)
            {
                EditorGUI.indentLevel++;
                DrawAcousticProperties(props);
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.Space();
            
            // Physical Properties
            showPhysicalProperties = EditorGUILayout.Foldout(showPhysicalProperties, "Physical Properties", true);
            if (showPhysicalProperties)
            {
                EditorGUI.indentLevel++;
                DrawPhysicalProperties(props);
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.EndScrollView();
            
            EditorGUILayout.Space();
            
            // Visualization controls
            DrawVisualizationControls();
        }
        
        private void DrawRfProperties(PhysicsProperties props)
        {
            DrawChannelWithBar("Permittivity (ε)", props.rfPermittivity, 1f, 100f, "");
            DrawChannelWithBar("Conductivity", props.rfConductivity, 0f, 1e7f, "S/m", true);
            
            EditorGUILayout.LabelField("Penetration Loss:", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            DrawChannelWithBar("@ 2.4 GHz", props.rfPenetrationLoss2_4GHz, 0f, 50f, "dB");
            DrawChannelWithBar("@ 5 GHz", props.rfPenetrationLoss5GHz, 0f, 60f, "dB");
            DrawChannelWithBar("@ 28 GHz", props.rfPenetrationLoss28GHz, 0f, 80f, "dB");
            EditorGUI.indentLevel--;
        }
        
        private void DrawThermalProperties(PhysicsProperties props)
        {
            DrawChannelWithBar("Conductivity", props.thermalConductivity, 0f, 500f, "W/(m·K)", true);
            DrawChannelWithBar("R-Value", props.thermalRValue, 0f, 10f, "m²·K/W");
            DrawChannelWithBar("Specific Heat", props.specificHeat, 0f, 5000f, "J/(kg·K)");
            
            // Calculate thermal mass for 0.1m thickness
            float thermalMass = props.CalculateThermalMass(0.1f);
            DrawChannelWithBar("Thermal Mass (0.1m)", thermalMass, 0f, 500000f, "J/(m²·K)");
        }
        
        private void DrawAcousticProperties(PhysicsProperties props)
        {
            DrawChannelWithBar("Absorption (NRC)", props.acousticAbsorption, 0f, 1f, "");
            DrawChannelWithBar("STC Rating", props.soundTransmissionClass, 0f, 70f, "");
        }
        
        private void DrawPhysicalProperties(PhysicsProperties props)
        {
            DrawChannelWithBar("Density", props.density, 0f, 10000f, "kg/m³");
            DrawChannelWithBar("Static Friction", props.frictionStatic, 0f, 1f, "");
            DrawChannelWithBar("Dynamic Friction", props.frictionDynamic, 0f, 1f, "");
        }
        
        private void DrawChannelWithBar(string label, float value, float min, float max, string unit, bool useLog = false)
        {
            EditorGUILayout.BeginHorizontal();
            
            EditorGUILayout.LabelField(label, GUILayout.Width(120));
            
            // Calculate normalized value
            float normalized;
            if (useLog && value > 0)
            {
                float logMin = min > 0 ? Mathf.Log10(min) : -10f;
                float logMax = Mathf.Log10(max);
                float logVal = Mathf.Log10(Mathf.Max(value, 1e-10f));
                normalized = (logVal - logMin) / (logMax - logMin);
            }
            else
            {
                normalized = (value - min) / (max - min);
            }
            normalized = Mathf.Clamp01(normalized);
            
            // Draw bar
            var barRect = GUILayoutUtility.GetRect(80, 16, GUILayout.Width(80));
            EditorGUI.DrawRect(barRect, new Color(0.2f, 0.2f, 0.2f));
            
            var filledRect = new Rect(barRect.x, barRect.y, barRect.width * normalized, barRect.height);
            var color = GetBarColor(normalized);
            EditorGUI.DrawRect(filledRect, color);
            
            // Draw value
            string valueStr;
            if (value >= 1e6f)
                valueStr = $"{value:E2}";
            else if (value >= 1000f)
                valueStr = $"{value:F0}";
            else if (value >= 1f)
                valueStr = $"{value:F2}";
            else
                valueStr = $"{value:F4}";
            
            EditorGUILayout.LabelField($"{valueStr} {unit}", GUILayout.Width(100));
            
            EditorGUILayout.EndHorizontal();
        }
        
        private Color GetBarColor(float normalized)
        {
            // Green -> Yellow -> Red gradient
            if (normalized < 0.5f)
            {
                return Color.Lerp(Color.green, Color.yellow, normalized * 2f);
            }
            else
            {
                return Color.Lerp(Color.yellow, Color.red, (normalized - 0.5f) * 2f);
            }
        }
        
        private void DrawVisualizationControls()
        {
            EditorGUILayout.LabelField("Visualization", headerStyle);
            
            string[] channelNames = new string[PhysicsChannels.ChannelCount + 1];
            channelNames[0] = "None";
            for (int i = 0; i < PhysicsChannels.ChannelCount; i++)
            {
                channelNames[i + 1] = PhysicsChannels.GetChannelDisplayName(i);
            }
            
            int selected = visualizationChannel + 1;
            int newSelected = EditorGUILayout.Popup("Visualize Channel", selected, channelNames);
            
            if (newSelected != selected)
            {
                visualizationChannel = newSelected - 1;
                SceneView.RepaintAll();
            }
            
            if (visualizationChannel >= 0)
            {
                EditorGUILayout.HelpBox(
                    $"Showing: {PhysicsChannels.GetChannelDisplayName(visualizationChannel)}\n" +
                    $"Unit: {PhysicsChannels.GetChannelUnit(visualizationChannel)}",
                    MessageType.Info);
            }
        }
        
        private PhysicsProperties GetPhysicsFromWall(PhysFormWall wall)
        {
            if (wall.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                return new PhysicsProperties
                {
                    rfPenetrationLoss2_4GHz = mat.RfPenetrationLoss,
                    thermalConductivity = mat.ThermalConductivity,
                    specificHeat = mat.ThermalCapacity,
                    acousticAbsorption = mat.AcousticAbsorption,
                    density = mat.Density,
                    frictionStatic = mat.FrictionStatic,
                    frictionDynamic = mat.FrictionDynamic
                };
            }
            return PhysicsProperties.Concrete();
        }
        
        private PhysicsProperties GetPhysicsFromFloor(PhysFormFloor floor)
        {
            if (floor.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                return new PhysicsProperties
                {
                    rfPenetrationLoss2_4GHz = mat.RfPenetrationLoss,
                    thermalConductivity = mat.ThermalConductivity,
                    specificHeat = mat.ThermalCapacity,
                    acousticAbsorption = mat.AcousticAbsorption,
                    density = mat.Density,
                    frictionStatic = mat.FrictionStatic,
                    frictionDynamic = mat.FrictionDynamic
                };
            }
            return PhysicsProperties.Concrete();
        }
        
        private PhysicsProperties GetPhysicsFromRoom(PhysFormRoom room)
        {
            // Rooms are air by default
            return PhysicsProperties.Air();
        }
        
        private static Gradient CreateGradient(Color low, Color mid, Color high)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(low, 0f),
                    new GradientColorKey(mid, 0.5f),
                    new GradientColorKey(high, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
            return gradient;
        }
        
        /// <summary>
        /// Draws physics heatmap visualization in scene view.
        /// </summary>
        public void DrawSceneVisualization()
        {
            if (visualizationChannel < 0) return;
            
            // Find all PhysForm elements and color them by the selected channel
            foreach (var wall in Object.FindObjectsOfType<PhysFormWall>())
            {
                DrawElementVisualization(wall.gameObject, GetPhysicsFromWall(wall));
            }
            
            foreach (var floor in Object.FindObjectsOfType<PhysFormFloor>())
            {
                DrawElementVisualization(floor.gameObject, GetPhysicsFromFloor(floor));
            }
            
            foreach (var stair in Object.FindObjectsOfType<PhysFormStair>())
            {
                if (stair.stairData.physics != null)
                {
                    DrawElementVisualization(stair.gameObject, stair.stairData.physics);
                }
            }
        }
        
        private void DrawElementVisualization(GameObject obj, PhysicsProperties props)
        {
            if (!obj.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) return;
            
            float[] channels = PhysicsChannels.ExtractChannels(props, 0.1f);
            float value = channels[visualizationChannel];
            
            // Normalize based on channel
            float normalized = NormalizeChannelValue(visualizationChannel, value);
            
            // Get color from gradient
            Color color = RfGradient.Evaluate(normalized);
            color.a = 0.5f;
            
            // Draw colored overlay
            var bounds = mf.sharedMesh.bounds;
            bounds = TransformBounds(bounds, obj.transform);
            
            Handles.color = color;
            Handles.DrawWireCube(bounds.center, bounds.size);
            
            // Draw value label
            Handles.Label(bounds.center, $"{value:G4}");
        }
        
        private float NormalizeChannelValue(int channel, float value)
        {
            // Define typical ranges for each channel
            return channel switch
            {
                PhysicsChannels.RF_PERMITTIVITY => Mathf.InverseLerp(1f, 10f, value),
                PhysicsChannels.RF_CONDUCTIVITY => Mathf.InverseLerp(0f, 1e7f, Mathf.Log10(Mathf.Max(value, 1e-10f) + 1) / 7f),
                PhysicsChannels.RF_PENETRATION_LOSS => Mathf.InverseLerp(0f, 50f, value),
                PhysicsChannels.THERMAL_CONDUCTIVITY => Mathf.InverseLerp(0f, 50f, value),
                PhysicsChannels.THERMAL_RESISTANCE => Mathf.InverseLerp(0f, 5f, value),
                PhysicsChannels.THERMAL_MASS => Mathf.InverseLerp(0f, 100000f, value),
                PhysicsChannels.ACOUSTIC_ABSORPTION => value,
                PhysicsChannels.ACOUSTIC_TRANSMISSION => Mathf.InverseLerp(0f, 60f, value),
                PhysicsChannels.DENSITY => Mathf.InverseLerp(0f, 8000f, value),
                PhysicsChannels.FRICTION_STATIC => value,
                PhysicsChannels.FRICTION_DYNAMIC => value,
                _ => 0.5f
            };
        }
        
        private Bounds TransformBounds(Bounds localBounds, Transform transform)
        {
            var center = transform.TransformPoint(localBounds.center);
            var extents = localBounds.extents;
            
            var axisX = transform.TransformVector(Vector3.right * extents.x);
            var axisY = transform.TransformVector(Vector3.up * extents.y);
            var axisZ = transform.TransformVector(Vector3.forward * extents.z);
            
            var worldExtents = new Vector3(
                Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
                Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
                Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)
            );
            
            return new Bounds(center, worldExtents * 2);
        }
    }
}
