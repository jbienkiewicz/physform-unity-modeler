using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.Export
{
    /// <summary>
    /// Exports building geometry to physics-labeled voxel grids.
    /// 
    /// Output format matches Isaac Sim reference:
    /// - Resolution: 0.125m (configurable)
    /// - 11 physics channels per voxel
    /// - HDF5 or binary format
    /// </summary>
    public class VoxelExporter
    {
        /// <summary>Default voxel size in meters.</summary>
        public const float DEFAULT_VOXEL_SIZE = 0.125f;
        
        /// <summary>Number of physics channels.</summary>
        public const int NUM_CHANNELS = 11;
        
        /// <summary>
        /// Voxel grid data structure.
        /// </summary>
        public class VoxelGrid
        {
            public Vector3Int dimensions;
            public Vector3 origin;
            public float voxelSize;
            public float[,,,] data; // [x, y, z, channel]
            public byte[,,] materialIndices; // Material index per voxel
            
            /// <summary>Gets total number of voxels.</summary>
            public int TotalVoxels => dimensions.x * dimensions.y * dimensions.z;
            
            /// <summary>Gets grid size in bytes for all channels.</summary>
            public long SizeBytes => (long)dimensions.x * dimensions.y * dimensions.z * NUM_CHANNELS * sizeof(float);
            
            /// <summary>Gets a voxel's world position (center).</summary>
            public Vector3 GetVoxelCenter(int x, int y, int z)
            {
                return origin + new Vector3(
                    (x + 0.5f) * voxelSize,
                    (y + 0.5f) * voxelSize,
                    (z + 0.5f) * voxelSize
                );
            }
            
            /// <summary>Gets voxel indices from world position.</summary>
            public Vector3Int WorldToVoxel(Vector3 worldPos)
            {
                Vector3 local = worldPos - origin;
                return new Vector3Int(
                    Mathf.FloorToInt(local.x / voxelSize),
                    Mathf.FloorToInt(local.y / voxelSize),
                    Mathf.FloorToInt(local.z / voxelSize)
                );
            }
            
            /// <summary>Checks if indices are within grid bounds.</summary>
            public bool InBounds(int x, int y, int z)
            {
                return x >= 0 && x < dimensions.x &&
                       y >= 0 && y < dimensions.y &&
                       z >= 0 && z < dimensions.z;
            }
            
            /// <summary>Sets physics properties for a voxel.</summary>
            public void SetVoxel(int x, int y, int z, PhysicsProperties props, float thickness = 0.125f)
            {
                if (!InBounds(x, y, z)) return;
                
                float[] channels = PhysicsChannels.ExtractChannels(props, thickness);
                for (int c = 0; c < NUM_CHANNELS; c++)
                {
                    data[x, y, z, c] = channels[c];
                }
            }
            
            /// <summary>Gets channel value for a voxel.</summary>
            public float GetChannel(int x, int y, int z, int channel)
            {
                if (!InBounds(x, y, z)) return 0f;
                return data[x, y, z, channel];
            }
        }
        
        /// <summary>
        /// Export settings.
        /// </summary>
        [Serializable]
        public class ExportSettings
        {
            public float voxelSize = DEFAULT_VOXEL_SIZE;
            public bool includeAirVoxels = false;
            public bool compressOutput = true;
            public string outputFormat = "hdf5"; // "hdf5" or "binary"
            public bool exportMaterialMap = true;
            public bool exportVisualization = true;
            public Vector3 padding = new Vector3(1f, 1f, 1f); // Padding around building bounds
        }
        
        private ExportSettings settings;
        private MaterialLibrary materialLibrary;
        private Dictionary<string, int> materialIndexMap;
        
        public VoxelExporter(MaterialLibrary library, ExportSettings settings = null)
        {
            this.materialLibrary = library;
            this.settings = settings ?? new ExportSettings();
            BuildMaterialIndexMap();
        }
        
        private void BuildMaterialIndexMap()
        {
            materialIndexMap = new Dictionary<string, int>();
            if (materialLibrary != null)
            {
                int idx = 1; // 0 = air
                foreach (var mat in materialLibrary.Materials)
                {
                    materialIndexMap[mat.id] = idx++;
                }
            }
        }
        
        /// <summary>
        /// Exports a building to a voxel grid.
        /// </summary>
        public VoxelGrid ExportBuilding(PhysFormBuilding building)
        {
            if (building == null)
            {
                Debug.LogError("[VoxelExporter] Building is null");
                return null;
            }
            
            // Calculate bounds with padding
            var bounds = CalculateBuildingBounds(building);
            bounds.Expand(settings.padding * 2);
            
            // Create grid
            var grid = CreateGrid(bounds);
            
            Debug.Log($"[VoxelExporter] Created grid: {grid.dimensions} = {grid.TotalVoxels:N0} voxels ({grid.SizeBytes / 1024 / 1024:F1} MB)");
            
            // Voxelize all elements
            VoxelizeWalls(building, grid);
            VoxelizeFloors(building, grid);
            VoxelizeOpenings(building, grid);
            VoxelizeStairs(building, grid);
            
            return grid;
        }
        
        /// <summary>
        /// Creates an empty voxel grid for the given bounds.
        /// </summary>
        private VoxelGrid CreateGrid(Bounds bounds)
        {
            var grid = new VoxelGrid
            {
                voxelSize = settings.voxelSize,
                origin = bounds.min
            };
            
            grid.dimensions = new Vector3Int(
                Mathf.CeilToInt(bounds.size.x / settings.voxelSize),
                Mathf.CeilToInt(bounds.size.y / settings.voxelSize),
                Mathf.CeilToInt(bounds.size.z / settings.voxelSize)
            );
            
            // Ensure minimum size
            grid.dimensions = Vector3Int.Max(grid.dimensions, Vector3Int.one);
            
            // Allocate arrays
            grid.data = new float[grid.dimensions.x, grid.dimensions.y, grid.dimensions.z, NUM_CHANNELS];
            grid.materialIndices = new byte[grid.dimensions.x, grid.dimensions.y, grid.dimensions.z];
            
            // Initialize with air properties if requested
            if (settings.includeAirVoxels)
            {
                var airProps = PhysicsProperties.Air();
                for (int x = 0; x < grid.dimensions.x; x++)
                {
                    for (int y = 0; y < grid.dimensions.y; y++)
                    {
                        for (int z = 0; z < grid.dimensions.z; z++)
                        {
                            grid.SetVoxel(x, y, z, airProps);
                        }
                    }
                }
            }
            
            return grid;
        }
        
        /// <summary>
        /// Calculates bounding box for entire building.
        /// </summary>
        private Bounds CalculateBuildingBounds(PhysFormBuilding building)
        {
            var bounds = new Bounds(building.transform.position, Vector3.zero);
            bool hasBounds = false;
            
            // Include all walls
            foreach (var wall in building.GetWalls())
            {
                if (wall.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var meshBounds = mf.sharedMesh.bounds;
                    meshBounds = TransformBounds(meshBounds, wall.transform);
                    
                    if (!hasBounds)
                    {
                        bounds = meshBounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(meshBounds);
                    }
                }
            }
            
            // Include all floors
            foreach (var floor in building.GetFloors())
            {
                if (floor.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var meshBounds = mf.sharedMesh.bounds;
                    meshBounds = TransformBounds(meshBounds, floor.transform);
                    
                    if (!hasBounds)
                    {
                        bounds = meshBounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(meshBounds);
                    }
                }
            }
            
            // Fallback to building data bounds
            if (!hasBounds)
            {
                bounds = building.buildingData.BoundingBox();
            }
            
            return bounds;
        }
        
        private Bounds TransformBounds(Bounds localBounds, Transform transform)
        {
            var center = transform.TransformPoint(localBounds.center);
            var extents = localBounds.extents;
            
            // Transform extents (conservative estimate)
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
        
        /// <summary>
        /// Voxelizes all walls in the building.
        /// </summary>
        private void VoxelizeWalls(PhysFormBuilding building, VoxelGrid grid)
        {
            var walls = building.GetWalls();
            int voxelCount = 0;
            
            foreach (var wall in walls)
            {
                var props = GetPhysicsProperties(wall.gameObject);
                var matId = GetMaterialId(wall.gameObject);
                byte matIdx = (byte)(materialIndexMap.TryGetValue(matId, out int idx) ? idx : 0);
                
                // Get wall geometry
                Vector3 start = wall.transform.TransformPoint(wall.StartPoint);
                Vector3 end = wall.transform.TransformPoint(wall.EndPoint);
                float height = wall.Height;
                float thickness = wall.Thickness;
                
                // Voxelize wall box
                voxelCount += VoxelizeOrientedBox(grid, start, end, height, thickness, props, matIdx);
            }
            
            Debug.Log($"[VoxelExporter] Voxelized {walls.Length} walls: {voxelCount:N0} voxels");
        }
        
        /// <summary>
        /// Voxelizes all floors in the building.
        /// </summary>
        private void VoxelizeFloors(PhysFormBuilding building, VoxelGrid grid)
        {
            var floors = building.GetFloors();
            int voxelCount = 0;
            
            foreach (var floor in floors)
            {
                var props = GetPhysicsProperties(floor.gameObject);
                var matId = GetMaterialId(floor.gameObject);
                byte matIdx = (byte)(materialIndexMap.TryGetValue(matId, out int idx) ? idx : 0);
                
                // Get floor bounds
                if (floor.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var bounds = mf.sharedMesh.bounds;
                    bounds = TransformBounds(bounds, floor.transform);
                    
                    voxelCount += VoxelizeBox(grid, bounds, props, matIdx);
                }
            }
            
            Debug.Log($"[VoxelExporter] Voxelized {floors.Length} floors: {voxelCount:N0} voxels");
        }
        
        /// <summary>
        /// Voxelizes openings (subtracts from existing voxels).
        /// </summary>
        private void VoxelizeOpenings(PhysFormBuilding building, VoxelGrid grid)
        {
            var openings = building.GetOpenings();
            int voxelCount = 0;
            
            foreach (var opening in openings)
            {
                // Get opening bounds
                Bounds openingBounds;
                if (opening.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    openingBounds = mf.sharedMesh.bounds;
                    openingBounds = TransformBounds(openingBounds, opening.transform);
                }
                else
                {
                    // Approximate from opening data
                    openingBounds = new Bounds(
                        opening.transform.position,
                        new Vector3(opening.Width, opening.Height, 0.3f)
                    );
                }
                
                // Get opening physics (glass for windows, air for doors)
                var props = opening.Type == OpeningType.Window ? 
                    PhysicsProperties.Glass() : 
                    PhysicsProperties.Air();
                
                var matId = opening.Type == OpeningType.Window ? "glass_clear_single" : "air_gap";
                byte matIdx = (byte)(materialIndexMap.TryGetValue(matId, out int idx) ? idx : 0);
                
                voxelCount += VoxelizeBox(grid, openingBounds, props, matIdx);
            }
            
            Debug.Log($"[VoxelExporter] Voxelized {openings.Length} openings: {voxelCount:N0} voxels");
        }
        
        /// <summary>
        /// Voxelizes stairs.
        /// </summary>
        private void VoxelizeStairs(PhysFormBuilding building, VoxelGrid grid)
        {
            var stairs = building.GetStairs();
            int voxelCount = 0;
            
            foreach (var stair in stairs)
            {
                var props = stair.stairData.physics ?? PhysicsProperties.Concrete();
                var matId = stair.stairData.material switch
                {
                    StairMaterial.Concrete => "concrete_normal",
                    StairMaterial.Wood => "wood_softwood",
                    StairMaterial.Steel => "steel_structural",
                    _ => "concrete_normal"
                };
                byte matIdx = (byte)(materialIndexMap.TryGetValue(matId, out int idx) ? idx : 0);
                
                // Voxelize each step
                foreach (var (stepPos, _) in stair.stairData.GetStepPositions())
                {
                    var bounds = new Bounds(
                        stepPos + Vector3.up * stair.stairData.riserHeight / 2,
                        new Vector3(stair.stairData.width, stair.stairData.riserHeight, stair.stairData.treadDepth)
                    );
                    
                    voxelCount += VoxelizeBox(grid, bounds, props, matIdx);
                }
            }
            
            Debug.Log($"[VoxelExporter] Voxelized {stairs.Length} stairs: {voxelCount:N0} voxels");
        }
        
        /// <summary>
        /// Voxelizes an axis-aligned bounding box.
        /// </summary>
        private int VoxelizeBox(VoxelGrid grid, Bounds bounds, PhysicsProperties props, byte matIdx)
        {
            var minVoxel = grid.WorldToVoxel(bounds.min);
            var maxVoxel = grid.WorldToVoxel(bounds.max);
            
            int count = 0;
            
            for (int x = minVoxel.x; x <= maxVoxel.x; x++)
            {
                for (int y = minVoxel.y; y <= maxVoxel.y; y++)
                {
                    for (int z = minVoxel.z; z <= maxVoxel.z; z++)
                    {
                        if (grid.InBounds(x, y, z))
                        {
                            grid.SetVoxel(x, y, z, props, settings.voxelSize);
                            grid.materialIndices[x, y, z] = matIdx;
                            count++;
                        }
                    }
                }
            }
            
            return count;
        }
        
        /// <summary>
        /// Voxelizes an oriented box (wall segment).
        /// </summary>
        private int VoxelizeOrientedBox(VoxelGrid grid, Vector3 start, Vector3 end, 
            float height, float thickness, PhysicsProperties props, byte matIdx)
        {
            // Calculate wall direction and normal
            Vector3 dir = (end - start).normalized;
            Vector3 normal = Vector3.Cross(dir, Vector3.up).normalized;
            float length = Vector3.Distance(start, end);
            
            // Create conservative AABB for the wall
            Vector3 halfThick = normal * (thickness / 2f);
            Vector3[] corners = new Vector3[]
            {
                start - halfThick,
                start + halfThick,
                end - halfThick,
                end + halfThick,
                start - halfThick + Vector3.up * height,
                start + halfThick + Vector3.up * height,
                end - halfThick + Vector3.up * height,
                end + halfThick + Vector3.up * height
            };
            
            Vector3 min = corners[0];
            Vector3 max = corners[0];
            foreach (var c in corners)
            {
                min = Vector3.Min(min, c);
                max = Vector3.Max(max, c);
            }
            
            var minVoxel = grid.WorldToVoxel(min);
            var maxVoxel = grid.WorldToVoxel(max);
            
            int count = 0;
            
            // Check each potential voxel
            for (int x = minVoxel.x; x <= maxVoxel.x; x++)
            {
                for (int y = minVoxel.y; y <= maxVoxel.y; y++)
                {
                    for (int z = minVoxel.z; z <= maxVoxel.z; z++)
                    {
                        if (!grid.InBounds(x, y, z)) continue;
                        
                        Vector3 voxelCenter = grid.GetVoxelCenter(x, y, z);
                        
                        // Check if voxel is inside the oriented box
                        if (IsPointInOrientedBox(voxelCenter, start, dir, normal, length, height, thickness))
                        {
                            grid.SetVoxel(x, y, z, props, settings.voxelSize);
                            grid.materialIndices[x, y, z] = matIdx;
                            count++;
                        }
                    }
                }
            }
            
            return count;
        }
        
        /// <summary>
        /// Checks if a point is inside an oriented box (wall).
        /// </summary>
        private bool IsPointInOrientedBox(Vector3 point, Vector3 origin, Vector3 dir, 
            Vector3 normal, float length, float height, float thickness)
        {
            // Transform point to wall local space
            Vector3 local = point - origin;
            
            float alongWall = Vector3.Dot(local, dir);
            float acrossWall = Vector3.Dot(local, normal);
            float verticalPos = local.y;
            
            // Check bounds
            return alongWall >= 0 && alongWall <= length &&
                   Mathf.Abs(acrossWall) <= thickness / 2f &&
                   verticalPos >= 0 && verticalPos <= height;
        }
        
        /// <summary>
        /// Gets physics properties for a game object.
        /// </summary>
        private PhysicsProperties GetPhysicsProperties(GameObject obj)
        {
            // Try to get from PhysFormMaterial component
            if (obj.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                // Convert legacy MaterialDefinition to PhysicsProperties
                return new PhysicsProperties
                {
                    rfPermittivity = 4.0f,
                    rfConductivity = 0.01f,
                    rfPenetrationLoss2_4GHz = mat.RfPenetrationLoss,
                    thermalConductivity = mat.ThermalConductivity,
                    specificHeat = mat.ThermalCapacity,
                    acousticAbsorption = mat.AcousticAbsorption,
                    density = mat.Density,
                    frictionStatic = mat.FrictionStatic,
                    frictionDynamic = mat.FrictionDynamic
                };
            }
            
            // Default to concrete
            return PhysicsProperties.Concrete();
        }
        
        /// <summary>
        /// Gets material ID for a game object.
        /// </summary>
        private string GetMaterialId(GameObject obj)
        {
            if (obj.TryGetComponent<PhysFormMaterial>(out var mat))
            {
                return mat.MaterialId ?? "concrete_normal";
            }
            return "concrete_normal";
        }
        
        /// <summary>
        /// Saves voxel grid to binary file.
        /// </summary>
        public void SaveToBinary(VoxelGrid grid, string filePath)
        {
            using (var writer = new BinaryWriter(File.Create(filePath)))
            {
                // Header
                writer.Write("PFVX"); // Magic number
                writer.Write(1); // Version
                
                // Dimensions
                writer.Write(grid.dimensions.x);
                writer.Write(grid.dimensions.y);
                writer.Write(grid.dimensions.z);
                
                // Origin
                writer.Write(grid.origin.x);
                writer.Write(grid.origin.y);
                writer.Write(grid.origin.z);
                
                // Voxel size
                writer.Write(grid.voxelSize);
                
                // Number of channels
                writer.Write(NUM_CHANNELS);
                
                // Channel names
                foreach (var name in PhysicsChannels.ChannelNames)
                {
                    writer.Write(name);
                }
                
                // Data (row-major order: x, y, z, channel)
                for (int x = 0; x < grid.dimensions.x; x++)
                {
                    for (int y = 0; y < grid.dimensions.y; y++)
                    {
                        for (int z = 0; z < grid.dimensions.z; z++)
                        {
                            for (int c = 0; c < NUM_CHANNELS; c++)
                            {
                                writer.Write(grid.data[x, y, z, c]);
                            }
                        }
                    }
                }
                
                // Material indices
                for (int x = 0; x < grid.dimensions.x; x++)
                {
                    for (int y = 0; y < grid.dimensions.y; y++)
                    {
                        for (int z = 0; z < grid.dimensions.z; z++)
                        {
                            writer.Write(grid.materialIndices[x, y, z]);
                        }
                    }
                }
            }
            
            Debug.Log($"[VoxelExporter] Saved voxel grid to {filePath}");
        }
        
        /// <summary>
        /// Saves voxel grid to JSON (for debugging/visualization).
        /// </summary>
        public void SaveToJson(VoxelGrid grid, string filePath, bool sparseFormat = true)
        {
            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("{");
                writer.WriteLine($"  \"dimensions\": [{grid.dimensions.x}, {grid.dimensions.y}, {grid.dimensions.z}],");
                writer.WriteLine($"  \"origin\": [{grid.origin.x:F4}, {grid.origin.y:F4}, {grid.origin.z:F4}],");
                writer.WriteLine($"  \"voxel_size\": {grid.voxelSize},");
                writer.WriteLine($"  \"channels\": [{string.Join(", ", Array.ConvertAll(PhysicsChannels.ChannelNames, n => $"\"{n}\""))}],");
                
                if (sparseFormat)
                {
                    // Only output non-empty voxels
                    writer.WriteLine("  \"voxels\": [");
                    bool first = true;
                    
                    for (int x = 0; x < grid.dimensions.x; x++)
                    {
                        for (int y = 0; y < grid.dimensions.y; y++)
                        {
                            for (int z = 0; z < grid.dimensions.z; z++)
                            {
                                // Check if voxel has any non-zero channel
                                bool hasData = false;
                                for (int c = 0; c < NUM_CHANNELS && !hasData; c++)
                                {
                                    if (grid.data[x, y, z, c] != 0) hasData = true;
                                }
                                
                                if (hasData)
                                {
                                    if (!first) writer.WriteLine(",");
                                    first = false;
                                    
                                    writer.Write($"    {{\"pos\": [{x}, {y}, {z}], \"mat\": {grid.materialIndices[x, y, z]}, \"data\": [");
                                    for (int c = 0; c < NUM_CHANNELS; c++)
                                    {
                                        if (c > 0) writer.Write(", ");
                                        writer.Write($"{grid.data[x, y, z, c]:G6}");
                                    }
                                    writer.Write("]}");
                                }
                            }
                        }
                    }
                    
                    writer.WriteLine("\n  ]");
                }
                
                writer.WriteLine("}");
            }
            
            Debug.Log($"[VoxelExporter] Saved voxel grid to {filePath}");
        }
        
        /// <summary>
        /// Gets statistics about the voxel grid.
        /// </summary>
        public static VoxelGridStats GetStats(VoxelGrid grid)
        {
            var stats = new VoxelGridStats
            {
                Dimensions = grid.dimensions,
                TotalVoxels = grid.TotalVoxels,
                VoxelSize = grid.voxelSize
            };
            
            // Count non-empty voxels per channel
            stats.ChannelStats = new float[NUM_CHANNELS, 3]; // min, max, nonzero count
            
            for (int c = 0; c < NUM_CHANNELS; c++)
            {
                stats.ChannelStats[c, 0] = float.MaxValue; // min
                stats.ChannelStats[c, 1] = float.MinValue; // max
            }
            
            int nonEmptyCount = 0;
            var materialCounts = new Dictionary<byte, int>();
            
            for (int x = 0; x < grid.dimensions.x; x++)
            {
                for (int y = 0; y < grid.dimensions.y; y++)
                {
                    for (int z = 0; z < grid.dimensions.z; z++)
                    {
                        byte matIdx = grid.materialIndices[x, y, z];
                        
                        if (matIdx > 0)
                        {
                            nonEmptyCount++;
                            
                            if (!materialCounts.ContainsKey(matIdx))
                                materialCounts[matIdx] = 0;
                            materialCounts[matIdx]++;
                        }
                        
                        for (int c = 0; c < NUM_CHANNELS; c++)
                        {
                            float val = grid.data[x, y, z, c];
                            if (val != 0) stats.ChannelStats[c, 2]++;
                            stats.ChannelStats[c, 0] = Mathf.Min(stats.ChannelStats[c, 0], val);
                            stats.ChannelStats[c, 1] = Mathf.Max(stats.ChannelStats[c, 1], val);
                        }
                    }
                }
            }
            
            stats.NonEmptyVoxels = nonEmptyCount;
            stats.MaterialCounts = materialCounts;
            stats.FillRatio = (float)nonEmptyCount / stats.TotalVoxels;
            
            return stats;
        }
        
        /// <summary>
        /// Statistics about a voxel grid.
        /// </summary>
        public struct VoxelGridStats
        {
            public Vector3Int Dimensions;
            public int TotalVoxels;
            public int NonEmptyVoxels;
            public float VoxelSize;
            public float FillRatio;
            public float[,] ChannelStats; // [channel, stat_type] where stat_type: 0=min, 1=max, 2=nonzero_count
            public Dictionary<byte, int> MaterialCounts;
            
            public override string ToString()
            {
                return $"VoxelGrid Stats:\n" +
                       $"  Dimensions: {Dimensions}\n" +
                       $"  Total Voxels: {TotalVoxels:N0}\n" +
                       $"  Non-empty: {NonEmptyVoxels:N0} ({FillRatio:P1})\n" +
                       $"  Voxel Size: {VoxelSize}m\n" +
                       $"  Materials: {MaterialCounts?.Count ?? 0}";
            }
        }
    }
    
    /// <summary>
    /// Editor window for voxel export.
    /// </summary>
    public class VoxelExportWindow : EditorWindow
    {
        private PhysFormBuilding selectedBuilding;
        private MaterialLibrary materialLibrary;
        private VoxelExporter.ExportSettings settings = new VoxelExporter.ExportSettings();
        private VoxelExporter.VoxelGrid lastGrid;
        private VoxelExporter.VoxelGridStats lastStats;
        
        [MenuItem("PhysForm/Export/Voxel Export...", false, 300)]
        public static void ShowWindow()
        {
            var window = GetWindow<VoxelExportWindow>("Voxel Export");
            window.minSize = new Vector2(400, 500);
            window.Show();
        }
        
        private void OnGUI()
        {
            EditorGUILayout.LabelField("PhysForm Voxel Export", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            // Building selection
            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            selectedBuilding = EditorGUILayout.ObjectField("Building", selectedBuilding, 
                typeof(PhysFormBuilding), true) as PhysFormBuilding;
            
            if (selectedBuilding == null)
            {
                // Try to find one
                selectedBuilding = FindObjectOfType<PhysFormBuilding>();
            }
            
            materialLibrary = EditorGUILayout.ObjectField("Material Library", materialLibrary,
                typeof(MaterialLibrary), false) as MaterialLibrary;
            
            EditorGUILayout.Space();
            
            // Settings
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            settings.voxelSize = EditorGUILayout.FloatField("Voxel Size (m)", settings.voxelSize);
            settings.voxelSize = Mathf.Max(0.01f, settings.voxelSize);
            
            settings.padding = EditorGUILayout.Vector3Field("Padding", settings.padding);
            settings.includeAirVoxels = EditorGUILayout.Toggle("Include Air Voxels", settings.includeAirVoxels);
            settings.exportMaterialMap = EditorGUILayout.Toggle("Export Material Map", settings.exportMaterialMap);
            
            EditorGUILayout.Space();
            
            // Preview
            if (GUILayout.Button("Preview Grid Size"))
            {
                PreviewGridSize();
            }
            
            if (lastStats.TotalVoxels > 0)
            {
                EditorGUILayout.HelpBox(lastStats.ToString(), MessageType.Info);
            }
            
            EditorGUILayout.Space();
            
            // Export
            EditorGUI.BeginDisabledGroup(selectedBuilding == null);
            
            EditorGUILayout.LabelField("Export", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Export to Binary (.pfvx)"))
            {
                ExportToBinary();
            }
            
            if (GUILayout.Button("Export to JSON (sparse)"))
            {
                ExportToJson();
            }
            
            EditorGUI.EndDisabledGroup();
            
            if (selectedBuilding == null)
            {
                EditorGUILayout.HelpBox("Select a PhysFormBuilding to export.", MessageType.Warning);
            }
        }
        
        private void PreviewGridSize()
        {
            if (selectedBuilding == null) return;
            
            var exporter = new VoxelExporter(materialLibrary, settings);
            lastGrid = exporter.ExportBuilding(selectedBuilding);
            
            if (lastGrid != null)
            {
                lastStats = VoxelExporter.GetStats(lastGrid);
            }
        }
        
        private void ExportToBinary()
        {
            if (selectedBuilding == null) return;
            
            string path = EditorUtility.SaveFilePanel(
                "Export Voxel Grid",
                "",
                $"{selectedBuilding.BuildingName}_voxels.pfvx",
                "pfvx"
            );
            
            if (string.IsNullOrEmpty(path)) return;
            
            var exporter = new VoxelExporter(materialLibrary, settings);
            var grid = exporter.ExportBuilding(selectedBuilding);
            
            if (grid != null)
            {
                exporter.SaveToBinary(grid, path);
                lastStats = VoxelExporter.GetStats(grid);
                
                EditorUtility.DisplayDialog("Export Complete",
                    $"Exported {lastStats.NonEmptyVoxels:N0} voxels to:\n{path}",
                    "OK");
            }
        }
        
        private void ExportToJson()
        {
            if (selectedBuilding == null) return;
            
            string path = EditorUtility.SaveFilePanel(
                "Export Voxel Grid (JSON)",
                "",
                $"{selectedBuilding.BuildingName}_voxels.json",
                "json"
            );
            
            if (string.IsNullOrEmpty(path)) return;
            
            var exporter = new VoxelExporter(materialLibrary, settings);
            var grid = exporter.ExportBuilding(selectedBuilding);
            
            if (grid != null)
            {
                exporter.SaveToJson(grid, path, sparseFormat: true);
                lastStats = VoxelExporter.GetStats(grid);
                
                EditorUtility.DisplayDialog("Export Complete",
                    $"Exported {lastStats.NonEmptyVoxels:N0} voxels to:\n{path}",
                    "OK");
            }
        }
    }
}
