using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.Export
{
    /// <summary>
    /// USD (Universal Scene Description) exporter for PhysForm buildings.
    /// 
    /// Exports building geometry with physics custom attributes.
    /// Compatible with Omniverse, Isaac Sim, and standard USD viewers.
    /// 
    /// Supports both ASCII (.usda) and placeholder binary (.usdc) formats.
    /// </summary>
    public class USDExport
    {
        #region Constants
        
        /// <summary>PhysForm physics attribute namespace.</summary>
        public const string PHYSFORM_NS = "physform";
        
        /// <summary>USD version string.</summary>
        private const string USD_VERSION = "1.0";
        
        #endregion
        
        #region Export Settings
        
        /// <summary>
        /// USD export settings.
        /// </summary>
        [Serializable]
        public class ExportSettings
        {
            public bool includePhysics = true;
            public bool includeMaterials = true;
            public bool includeMetadata = true;
            public bool exportMeshes = true;
            public bool binaryFormat = false;  // .usdc vs .usda
            public string upAxis = "Z";
            public float metersPerUnit = 1.0f;
            public bool useReferences = false;  // Reference external assets
            public string comment = "";
        }
        
        #endregion
        
        #region Fields
        
        private PhysFormBuilding building;
        private ExportSettings settings;
        private StringBuilder usdContent;
        private int indentLevel;
        private HashSet<string> definedMaterials;
        private Dictionary<string, PhysicsProperties> materialPhysics;
        
        #endregion
        
        #region Constructor
        
        public USDExport(PhysFormBuilding building, ExportSettings settings = null)
        {
            this.building = building;
            this.settings = settings ?? new ExportSettings();
            usdContent = new StringBuilder();
            definedMaterials = new HashSet<string>();
            materialPhysics = new Dictionary<string, PhysicsProperties>();
        }
        
        #endregion
        
        #region Export Methods
        
        /// <summary>
        /// Exports the building to a USD file.
        /// </summary>
        /// <param name="filePath">Output file path.</param>
        /// <returns>True if export successful.</returns>
        public bool Export(string filePath)
        {
            if (building == null)
            {
                Debug.LogError("[USDExport] Building is null");
                return false;
            }
            
            try
            {
                usdContent.Clear();
                indentLevel = 0;
                
                // Write header
                WriteHeader();
                
                // Write root scope
                WriteLine("#usda 1.0");
                WriteLine("(");
                indentLevel++;
                WriteLine($"defaultPrim = \"World\"");
                WriteLine($"metersPerUnit = {settings.metersPerUnit}");
                WriteLine($"upAxis = \"{settings.upAxis}\"");
                
                if (settings.includeMetadata)
                {
                    WriteLine($"doc = \"PhysForm Building Export - {building.BuildingName}\"");
                    WriteCustomData(new Dictionary<string, object>
                    {
                        ["physform:export_version"] = "1.0",
                        ["physform:export_date"] = DateTime.UtcNow.ToString("O"),
                        ["physform:building_name"] = building.BuildingName
                    });
                }
                
                indentLevel--;
                WriteLine(")");
                WriteLine();
                
                // Write materials
                if (settings.includeMaterials)
                {
                    WriteMaterialsScope();
                }
                
                // Write world/building hierarchy
                WriteWorldScope();
                
                // Save file
                string extension = Path.GetExtension(filePath).ToLowerInvariant();
                if (extension == ".usdc" || settings.binaryFormat)
                {
                    // For binary format, save as USDA with .usdc extension
                    // (True binary would require USD SDK)
                    Debug.LogWarning("[USDExport] Binary USD (.usdc) requires USD SDK. Exporting as ASCII.");
                }
                
                File.WriteAllText(filePath, usdContent.ToString(), Encoding.UTF8);
                
                Debug.Log($"[USDExport] Successfully exported to {filePath}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[USDExport] Export failed: {e.Message}");
                return false;
            }
        }
        
        #endregion
        
        #region Header and Global Scope
        
        private void WriteHeader()
        {
            // Comments
            usdContent.AppendLine("# PhysForm Building Export");
            usdContent.AppendLine($"# Building: {building.BuildingName}");
            usdContent.AppendLine($"# Exported: {DateTime.Now}");
            usdContent.AppendLine($"# PhysForm Unity v1.0");
            usdContent.AppendLine();
        }
        
        private void WriteCustomData(Dictionary<string, object> data)
        {
            if (data.Count == 0) return;
            
            WriteLine("customLayerData = {");
            indentLevel++;
            
            foreach (var kvp in data)
            {
                WriteAttribute(kvp.Key, kvp.Value);
            }
            
            indentLevel--;
            WriteLine("}");
        }
        
        #endregion
        
        #region Materials
        
        private void WriteMaterialsScope()
        {
            WriteLine("def Scope \"Materials\"");
            WriteLine("{");
            indentLevel++;
            
            // Collect unique materials from building
            var materials = CollectBuildingMaterials();
            
            foreach (var mat in materials)
            {
                WriteMaterial(mat.Key, mat.Value);
            }
            
            indentLevel--;
            WriteLine("}");
            WriteLine();
        }
        
        private Dictionary<string, PhysicsProperties> CollectBuildingMaterials()
        {
            var materials = new Dictionary<string, PhysicsProperties>();
            
            // Add default materials
            materials["concrete"] = PhysicsProperties.Concrete();
            materials["drywall"] = PhysicsProperties.Drywall();
            materials["glass"] = PhysicsProperties.Glass();
            materials["wood"] = PhysicsProperties.Wood();
            materials["steel"] = PhysicsProperties.Steel();
            materials["insulation"] = PhysicsProperties.FiberglassInsulation();
            
            // Scan building for additional materials
            foreach (var wall in building.GetWalls())
            {
                if (wall.TryGetComponent<PhysFormMaterial>(out var mat))
                {
                    string id = mat.MaterialId ?? "custom";
                    if (!materials.ContainsKey(id))
                    {
                        materials[id] = GetPhysicsFromMaterial(mat);
                    }
                }
            }
            
            materialPhysics = materials;
            return materials;
        }
        
        private void WriteMaterial(string name, PhysicsProperties physics)
        {
            if (definedMaterials.Contains(name)) return;
            definedMaterials.Add(name);
            
            string safeName = SanitizeName(name);
            
            WriteLine($"def Material \"{safeName}\"");
            WriteLine("{");
            indentLevel++;
            
            // Basic USD Preview Surface
            WriteLine("token outputs:surface.connect = </Materials/" + safeName + "/PreviewSurface.outputs:surface>");
            WriteLine();
            
            // Shader definition
            WriteLine($"def Shader \"PreviewSurface\"");
            WriteLine("{");
            indentLevel++;
            WriteLine("uniform token info:id = \"UsdPreviewSurface\"");
            WriteLine($"color3f inputs:diffuseColor = {GetMaterialColor(name)}");
            WriteLine($"float inputs:roughness = 0.5");
            WriteLine($"float inputs:metallic = {(name == "steel" ? "1.0" : "0.0")}");
            WriteLine("token outputs:surface");
            indentLevel--;
            WriteLine("}");
            
            // PhysForm physics properties
            if (settings.includePhysics)
            {
                WriteLine();
                WritePhysicsAttributes(physics, "");
            }
            
            indentLevel--;
            WriteLine("}");
            WriteLine();
        }
        
        private string GetMaterialColor(string name)
        {
            return name.ToLowerInvariant() switch
            {
                "concrete" => "(0.6, 0.6, 0.6)",
                "drywall" => "(0.95, 0.95, 0.92)",
                "glass" => "(0.7, 0.85, 0.95)",
                "wood" => "(0.6, 0.4, 0.2)",
                "steel" => "(0.75, 0.75, 0.78)",
                "insulation" => "(1.0, 0.85, 0.7)",
                "brick" => "(0.7, 0.3, 0.2)",
                _ => "(0.5, 0.5, 0.5)"
            };
        }
        
        #endregion
        
        #region World and Building Hierarchy
        
        private void WriteWorldScope()
        {
            WriteLine("def Xform \"World\"");
            WriteLine("{");
            indentLevel++;
            
            // Building root
            WriteLine($"def Xform \"Building\" (");
            indentLevel++;
            WriteLine($"doc = \"{building.BuildingName}\"");
            indentLevel--;
            WriteLine(")");
            WriteLine("{");
            indentLevel++;
            
            // Building metadata
            if (settings.includeMetadata)
            {
                WriteAttribute($"{PHYSFORM_NS}:building_name", building.BuildingName);
                WriteAttribute($"{PHYSFORM_NS}:total_floors", building.buildingData?.floorCount ?? 1);
                WriteLine();
            }
            
            // Export each floor level
            var floors = building.GetFloorLevels();
            foreach (var floor in floors)
            {
                WriteFloor(floor);
            }
            
            // Export stairs
            var stairs = building.GetStairs();
            if (stairs.Length > 0)
            {
                WriteLine("def Xform \"Stairs\"");
                WriteLine("{");
                indentLevel++;
                
                for (int i = 0; i < stairs.Length; i++)
                {
                    WriteStair(stairs[i], i);
                }
                
                indentLevel--;
                WriteLine("}");
            }
            
            indentLevel--;
            WriteLine("}");  // End Building
            
            indentLevel--;
            WriteLine("}");  // End World
        }
        
        private void WriteFloor(int level)
        {
            var rooms = building.GetRoomsOnFloor(level);
            var walls = building.GetWallsOnFloor(level);
            var floors = building.GetFloorsOnFloor(level);
            
            WriteLine($"def Xform \"Floor_{level}\"");
            WriteLine("{");
            indentLevel++;
            
            WriteAttribute($"{PHYSFORM_NS}:level", level);
            WriteAttribute($"{PHYSFORM_NS}:elevation", level * 3.0f);  // Assume 3m floor height
            WriteLine();
            
            // Walls
            if (walls.Length > 0)
            {
                WriteLine("def Xform \"Walls\"");
                WriteLine("{");
                indentLevel++;
                
                for (int i = 0; i < walls.Length; i++)
                {
                    WriteWall(walls[i], i);
                }
                
                indentLevel--;
                WriteLine("}");
            }
            
            // Floors
            if (floors.Length > 0)
            {
                WriteLine("def Xform \"Floors\"");
                WriteLine("{");
                indentLevel++;
                
                for (int i = 0; i < floors.Length; i++)
                {
                    WriteFloorSlab(floors[i], i);
                }
                
                indentLevel--;
                WriteLine("}");
            }
            
            // Rooms (as scopes with metadata)
            if (rooms.Length > 0)
            {
                WriteLine("def Scope \"Rooms\"");
                WriteLine("{");
                indentLevel++;
                
                for (int i = 0; i < rooms.Length; i++)
                {
                    WriteRoom(rooms[i], i);
                }
                
                indentLevel--;
                WriteLine("}");
            }
            
            indentLevel--;
            WriteLine("}");
        }
        
        #endregion
        
        #region Element Writers
        
        private void WriteWall(PhysFormWall wall, int index)
        {
            string name = $"Wall_{index}";
            
            if (settings.exportMeshes && wall.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                WriteMesh(name, wall.transform, mf.sharedMesh, wall.gameObject);
            }
            else
            {
                // Write as Xform with bounds
                WriteLine($"def Xform \"{name}\"");
                WriteLine("{");
                indentLevel++;
                
                WriteTransform(wall.transform);
                WriteAttribute($"{PHYSFORM_NS}:element_type", "wall");
                WriteAttribute($"{PHYSFORM_NS}:length", wall.Length);
                WriteAttribute($"{PHYSFORM_NS}:height", wall.Height);
                WriteAttribute($"{PHYSFORM_NS}:thickness", wall.Thickness);
                
                // Physics
                if (settings.includePhysics)
                {
                    var physics = GetPhysicsFromGameObject(wall.gameObject);
                    WritePhysicsAttributes(physics, "");
                }
                
                // Openings
                var openings = wall.GetOpenings();
                for (int i = 0; i < openings.Length; i++)
                {
                    WriteOpening(openings[i], i);
                }
                
                indentLevel--;
                WriteLine("}");
            }
        }
        
        private void WriteFloorSlab(PhysFormFloor floor, int index)
        {
            string name = $"Slab_{index}";
            
            if (settings.exportMeshes && floor.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                WriteMesh(name, floor.transform, mf.sharedMesh, floor.gameObject);
            }
            else
            {
                WriteLine($"def Xform \"{name}\"");
                WriteLine("{");
                indentLevel++;
                
                WriteTransform(floor.transform);
                WriteAttribute($"{PHYSFORM_NS}:element_type", "floor");
                
                if (settings.includePhysics)
                {
                    var physics = GetPhysicsFromGameObject(floor.gameObject);
                    WritePhysicsAttributes(physics, "");
                }
                
                indentLevel--;
                WriteLine("}");
            }
        }
        
        private void WriteOpening(PhysFormOpening opening, int index)
        {
            string type = opening.Type == OpeningType.Door ? "Door" : "Window";
            string name = $"{type}_{index}";
            
            WriteLine($"def Xform \"{name}\"");
            WriteLine("{");
            indentLevel++;
            
            WriteTransform(opening.transform);
            WriteAttribute($"{PHYSFORM_NS}:element_type", type.ToLowerInvariant());
            WriteAttribute($"{PHYSFORM_NS}:width", opening.Width);
            WriteAttribute($"{PHYSFORM_NS}:height", opening.Height);
            WriteAttribute($"{PHYSFORM_NS}:sill_height", opening.SillHeight);
            
            if (settings.includePhysics)
            {
                // Glass for windows, air for doors
                var physics = opening.Type == OpeningType.Window ?
                    PhysicsProperties.Glass() : PhysicsProperties.Air();
                WritePhysicsAttributes(physics, "");
            }
            
            indentLevel--;
            WriteLine("}");
        }
        
        private void WriteRoom(Room room, int index)
        {
            string name = $"Room_{index}";
            
            WriteLine($"def Scope \"{name}\"");
            WriteLine("{");
            indentLevel++;
            
            WriteAttribute($"{PHYSFORM_NS}:room_type", room.roomType.ToString());
            WriteAttribute($"{PHYSFORM_NS}:area", room.area);
            WriteAttribute($"{PHYSFORM_NS}:perimeter", room.perimeter);
            WriteAttribute($"{PHYSFORM_NS}:height", room.height);
            
            indentLevel--;
            WriteLine("}");
        }
        
        private void WriteStair(PhysFormStair stair, int index)
        {
            string name = $"Stair_{index}";
            
            if (settings.exportMeshes && stair.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                WriteMesh(name, stair.transform, mf.sharedMesh, stair.gameObject);
            }
            else
            {
                WriteLine($"def Xform \"{name}\"");
                WriteLine("{");
                indentLevel++;
                
                WriteTransform(stair.transform);
                WriteAttribute($"{PHYSFORM_NS}:element_type", "stair");
                WriteAttribute($"{PHYSFORM_NS}:stair_type", stair.stairData.type.ToString());
                WriteAttribute($"{PHYSFORM_NS}:width", stair.stairData.width);
                WriteAttribute($"{PHYSFORM_NS}:num_steps", stair.stairData.numSteps);
                WriteAttribute($"{PHYSFORM_NS}:rise", stair.stairData.riserHeight);
                WriteAttribute($"{PHYSFORM_NS}:run", stair.stairData.treadDepth);
                
                if (settings.includePhysics && stair.stairData.physics != null)
                {
                    WritePhysicsAttributes(stair.stairData.physics, "");
                }
                
                indentLevel--;
                WriteLine("}");
            }
        }
        
        #endregion
        
        #region Mesh Writers
        
        private void WriteMesh(string name, Transform transform, Mesh mesh, GameObject source)
        {
            WriteLine($"def Mesh \"{name}\"");
            WriteLine("{");
            indentLevel++;
            
            // Transform
            WriteTransform(transform);
            
            // Extent (bounding box)
            var bounds = mesh.bounds;
            WriteLine($"float3[] extent = [({FormatVector(bounds.min)}), ({FormatVector(bounds.max)})]");
            
            // Face vertex counts (all quads or tris)
            var triangles = mesh.triangles;
            int faceCount = triangles.Length / 3;
            StringBuilder faceCounts = new StringBuilder();
            faceCounts.Append("int[] faceVertexCounts = [");
            for (int i = 0; i < faceCount; i++)
            {
                if (i > 0) faceCounts.Append(", ");
                faceCounts.Append("3");
            }
            faceCounts.Append("]");
            WriteLine(faceCounts.ToString());
            
            // Face vertex indices
            StringBuilder faceIndices = new StringBuilder();
            faceIndices.Append("int[] faceVertexIndices = [");
            for (int i = 0; i < triangles.Length; i++)
            {
                if (i > 0) faceIndices.Append(", ");
                faceIndices.Append(triangles[i]);
            }
            faceIndices.Append("]");
            WriteLine(faceIndices.ToString());
            
            // Points
            var vertices = mesh.vertices;
            StringBuilder points = new StringBuilder();
            points.Append("point3f[] points = [");
            for (int i = 0; i < vertices.Length; i++)
            {
                if (i > 0) points.Append(", ");
                points.Append($"({FormatVector(vertices[i])})");
            }
            points.Append("]");
            WriteLine(points.ToString());
            
            // Normals
            var normals = mesh.normals;
            if (normals != null && normals.Length > 0)
            {
                StringBuilder normalsStr = new StringBuilder();
                normalsStr.Append("normal3f[] normals = [");
                for (int i = 0; i < normals.Length; i++)
                {
                    if (i > 0) normalsStr.Append(", ");
                    normalsStr.Append($"({FormatVector(normals[i])})");
                }
                normalsStr.Append("]");
                WriteLine(normalsStr.ToString());
                WriteLine("uniform token normals:interpolation = \"vertex\"");
            }
            
            // Material binding
            if (settings.includeMaterials)
            {
                string matName = GetMaterialName(source);
                WriteLine($"rel material:binding = </Materials/{matName}>");
            }
            
            // Physics properties
            if (settings.includePhysics)
            {
                var physics = GetPhysicsFromGameObject(source);
                WritePhysicsAttributes(physics, "");
            }
            
            // Element type attribute
            string elementType = GetElementType(source);
            WriteAttribute($"{PHYSFORM_NS}:element_type", elementType);
            
            indentLevel--;
            WriteLine("}");
        }
        
        private void WriteTransform(Transform transform)
        {
            // Position
            var pos = transform.position;
            if (pos != Vector3.zero)
            {
                // Convert to Z-up if needed
                if (settings.upAxis == "Z")
                {
                    WriteLine($"double3 xformOp:translate = ({pos.x}, {pos.z}, {pos.y})");
                }
                else
                {
                    WriteLine($"double3 xformOp:translate = ({pos.x}, {pos.y}, {pos.z})");
                }
            }
            
            // Rotation
            var rot = transform.eulerAngles;
            if (rot != Vector3.zero)
            {
                if (settings.upAxis == "Z")
                {
                    WriteLine($"float3 xformOp:rotateXYZ = ({rot.x}, {rot.z}, {rot.y})");
                }
                else
                {
                    WriteLine($"float3 xformOp:rotateXYZ = ({rot.x}, {rot.y}, {rot.z})");
                }
            }
            
            // Scale
            var scale = transform.localScale;
            if (scale != Vector3.one)
            {
                WriteLine($"float3 xformOp:scale = ({scale.x}, {scale.y}, {scale.z})");
            }
            
            // XformOp order
            if (pos != Vector3.zero || rot != Vector3.zero || scale != Vector3.one)
            {
                WriteLine("uniform token[] xformOpOrder = [\"xformOp:translate\", \"xformOp:rotateXYZ\", \"xformOp:scale\"]");
            }
        }
        
        #endregion
        
        #region Physics Attributes
        
        private void WritePhysicsAttributes(PhysicsProperties physics, string prefix)
        {
            if (physics == null) return;
            
            string ns = string.IsNullOrEmpty(prefix) ? PHYSFORM_NS : $"{PHYSFORM_NS}:{prefix}";
            
            WriteAttribute($"{ns}:rf_permittivity", physics.rfPermittivity);
            WriteAttribute($"{ns}:rf_conductivity", physics.rfConductivity);
            WriteAttribute($"{ns}:rf_loss_2_4ghz", physics.rfPenetrationLoss2_4GHz);
            WriteAttribute($"{ns}:rf_loss_5ghz", physics.rfPenetrationLoss5GHz);
            WriteAttribute($"{ns}:rf_loss_28ghz", physics.rfPenetrationLoss28GHz);
            WriteAttribute($"{ns}:thermal_conductivity", physics.thermalConductivity);
            WriteAttribute($"{ns}:thermal_r_value", physics.thermalRValue);
            WriteAttribute($"{ns}:specific_heat", physics.specificHeat);
            WriteAttribute($"{ns}:acoustic_absorption", physics.acousticAbsorption);
            WriteAttribute($"{ns}:sound_transmission_class", physics.soundTransmissionClass);
            WriteAttribute($"{ns}:density", physics.density);
            WriteAttribute($"{ns}:friction_static", physics.frictionStatic);
            WriteAttribute($"{ns}:friction_dynamic", physics.frictionDynamic);
        }
        
        #endregion
        
        #region Helpers
        
        private void WriteLine(string line = "")
        {
            usdContent.Append(new string(' ', indentLevel * 4));
            usdContent.AppendLine(line);
        }
        
        private void WriteAttribute(string name, object value)
        {
            string attrName = name.Replace(":", "_");
            
            if (value is float f)
            {
                WriteLine($"custom float {attrName} = {f:G6}");
            }
            else if (value is int i)
            {
                WriteLine($"custom int {attrName} = {i}");
            }
            else if (value is string s)
            {
                WriteLine($"custom string {attrName} = \"{EscapeString(s)}\"");
            }
            else if (value is bool b)
            {
                WriteLine($"custom bool {attrName} = {(b ? "true" : "false")}");
            }
            else if (value is Vector3 v)
            {
                WriteLine($"custom float3 {attrName} = ({FormatVector(v)})");
            }
        }
        
        private string FormatVector(Vector3 v)
        {
            return $"{v.x:G6}, {v.y:G6}, {v.z:G6}";
        }
        
        private string EscapeString(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
        
        private string SanitizeName(string name)
        {
            // USD identifiers must start with letter/underscore and contain only alphanum/underscore
            var sb = new StringBuilder();
            
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    sb.Append(c);
                }
                else if (c == ' ' || c == '-')
                {
                    sb.Append('_');
                }
            }
            
            string result = sb.ToString();
            
            // Ensure starts with letter or underscore
            if (result.Length > 0 && char.IsDigit(result[0]))
            {
                result = "_" + result;
            }
            
            return string.IsNullOrEmpty(result) ? "_unnamed" : result;
        }
        
        private PhysicsProperties GetPhysicsFromGameObject(GameObject obj)
        {
            if (obj.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                return GetPhysicsFromMaterial(mat);
            }
            
            // Try to determine from component type
            if (obj.TryGetComponent<PhysFormWall>(out _))
            {
                return PhysicsProperties.Concrete();
            }
            if (obj.TryGetComponent<PhysFormFloor>(out _))
            {
                return PhysicsProperties.Concrete();
            }
            
            return PhysicsProperties.Concrete();
        }
        
        private PhysicsProperties GetPhysicsFromMaterial(PhysFormMaterial mat)
        {
            return new PhysicsProperties
            {
                rfPermittivity = 4.0f,
                rfConductivity = 0.01f,
                rfPenetrationLoss2_4GHz = mat.RfPenetrationLoss,
                rfPenetrationLoss5GHz = mat.RfPenetrationLoss * 1.5f,
                rfPenetrationLoss28GHz = mat.RfPenetrationLoss * 3.5f,
                thermalConductivity = mat.ThermalConductivity,
                specificHeat = mat.ThermalCapacity,
                acousticAbsorption = mat.AcousticAbsorption,
                density = mat.Density,
                frictionStatic = mat.FrictionStatic,
                frictionDynamic = mat.FrictionDynamic
            };
        }
        
        private string GetMaterialName(GameObject obj)
        {
            if (obj.TryGetComponent<PhysFormMaterial>(out var mat) && !string.IsNullOrEmpty(mat.MaterialId))
            {
                return SanitizeName(mat.MaterialId);
            }
            
            // Default based on component type
            if (obj.TryGetComponent<PhysFormWall>(out _)) return "concrete";
            if (obj.TryGetComponent<PhysFormFloor>(out _)) return "concrete";
            if (obj.TryGetComponent<PhysFormOpening>(out var op))
            {
                return op.Type == OpeningType.Window ? "glass" : "wood";
            }
            
            return "concrete";
        }
        
        private string GetElementType(GameObject obj)
        {
            if (obj.TryGetComponent<PhysFormWall>(out _)) return "wall";
            if (obj.TryGetComponent<PhysFormFloor>(out _)) return "floor";
            if (obj.TryGetComponent<PhysFormOpening>(out var op))
            {
                return op.Type == OpeningType.Door ? "door" : "window";
            }
            if (obj.TryGetComponent<PhysFormStair>(out _)) return "stair";
            
            return "unknown";
        }
        
        #endregion
        
        #region Static Export Methods
        
        /// <summary>
        /// Quick export of a building to USD format.
        /// </summary>
        public static bool QuickExport(PhysFormBuilding building, string filePath,
            ExportSettings settings = null)
        {
            var exporter = new USDExport(building, settings);
            return exporter.Export(filePath);
        }
        
        #endregion
    }
    
    /// <summary>
    /// Editor window for USD export.
    /// </summary>
    public class USDExportWindow : EditorWindow
    {
        private PhysFormBuilding selectedBuilding;
        private USDExport.ExportSettings settings = new USDExport.ExportSettings();
        private string lastExportPath = "";
        private Vector2 scrollPos;
        
        [MenuItem("PhysForm/Export/USD Export...", false, 302)]
        public static void ShowWindow()
        {
            var window = GetWindow<USDExportWindow>("USD Export");
            window.minSize = new Vector2(400, 400);
            window.Show();
        }
        
        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            
            EditorGUILayout.LabelField("PhysForm USD Export", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Export building to USD format with physics attributes.\n" +
                "Compatible with Omniverse, Isaac Sim, and standard USD viewers.",
                MessageType.Info);
            EditorGUILayout.Space();
            
            // Source
            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            selectedBuilding = EditorGUILayout.ObjectField("Building", selectedBuilding,
                typeof(PhysFormBuilding), true) as PhysFormBuilding;
            
            if (selectedBuilding == null)
            {
                selectedBuilding = FindObjectOfType<PhysFormBuilding>();
            }
            
            EditorGUILayout.Space();
            
            // Settings
            EditorGUILayout.LabelField("Export Settings", EditorStyles.boldLabel);
            settings.includePhysics = EditorGUILayout.Toggle("Include Physics", settings.includePhysics);
            settings.includeMaterials = EditorGUILayout.Toggle("Include Materials", settings.includeMaterials);
            settings.includeMetadata = EditorGUILayout.Toggle("Include Metadata", settings.includeMetadata);
            settings.exportMeshes = EditorGUILayout.Toggle("Export Meshes", settings.exportMeshes);
            
            EditorGUILayout.Space();
            
            // Format settings
            EditorGUILayout.LabelField("Format", EditorStyles.boldLabel);
            settings.upAxis = EditorGUILayout.Popup("Up Axis", 
                settings.upAxis == "Z" ? 0 : 1, 
                new[] { "Z (Omniverse)", "Y (Unity)" }) == 0 ? "Z" : "Y";
            settings.metersPerUnit = EditorGUILayout.FloatField("Meters Per Unit", settings.metersPerUnit);
            settings.comment = EditorGUILayout.TextField("Comment", settings.comment);
            
            EditorGUILayout.Space();
            
            // Export buttons
            EditorGUI.BeginDisabledGroup(selectedBuilding == null);
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Export USDA (ASCII)", GUILayout.Height(30)))
            {
                ExportUSD(false);
            }
            
            if (GUILayout.Button("Export USDC (Binary)*", GUILayout.Height(30)))
            {
                ExportUSD(true);
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.HelpBox("*Binary format requires USD SDK. Falls back to ASCII.", MessageType.None);
            
            EditorGUI.EndDisabledGroup();
            
            // Status
            if (!string.IsNullOrEmpty(lastExportPath))
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox($"Last export: {lastExportPath}", MessageType.None);
                
                if (GUILayout.Button("Show in Finder"))
                {
                    EditorUtility.RevealInFinder(lastExportPath);
                }
            }
            
            if (selectedBuilding == null)
            {
                EditorGUILayout.HelpBox("Select a PhysFormBuilding to export.", MessageType.Warning);
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void ExportUSD(bool binary)
        {
            string extension = binary ? "usdc" : "usda";
            string path = EditorUtility.SaveFilePanel(
                "Export USD",
                "",
                $"{selectedBuilding.BuildingName}.{extension}",
                extension
            );
            
            if (string.IsNullOrEmpty(path)) return;
            
            settings.binaryFormat = binary;
            
            EditorUtility.DisplayProgressBar("USD Export", "Exporting building...", 0.5f);
            
            try
            {
                bool success = USDExport.QuickExport(selectedBuilding, path, settings);
                
                if (success)
                {
                    lastExportPath = path;
                    
                    EditorUtility.DisplayDialog("Export Complete",
                        $"Successfully exported to:\n{Path.GetFileName(path)}\n\n" +
                        $"Physics: {(settings.includePhysics ? "Yes" : "No")}\n" +
                        $"Materials: {(settings.includeMaterials ? "Yes" : "No")}\n" +
                        $"Meshes: {(settings.exportMeshes ? "Yes" : "No")}",
                        "OK");
                }
                else
                {
                    EditorUtility.DisplayDialog("Export Failed", "Failed to export USD file.", "OK");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
