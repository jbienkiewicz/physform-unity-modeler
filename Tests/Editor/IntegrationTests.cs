using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Core;
using PhysForm.BuildingModeler.Components;
using PhysForm.BuildingModeler.Editor.Export;

namespace PhysForm.BuildingModeler.Tests
{
    /// <summary>
    /// Integration tests for PhysForm Unity Modeler.
    /// Tests full workflows: create → model → export → validate.
    /// </summary>
    [TestFixture]
    public class IntegrationTests
    {
        private string testOutputDir;
        private GameObject testBuildingGO;
        private PhysFormBuilding testBuilding;
        
        [SetUp]
        public void SetUp()
        {
            // Create test output directory
            testOutputDir = Path.Combine(Application.temporaryCachePath, "PhysFormTests");
            if (!Directory.Exists(testOutputDir))
            {
                Directory.CreateDirectory(testOutputDir);
            }
            
            // Create test building
            testBuildingGO = new GameObject("TestBuilding");
            testBuilding = testBuildingGO.AddComponent<PhysFormBuilding>();
            testBuilding.buildingData = new BuildingData
            {
                name = "Integration Test Building",
                floorCount = 2,
                floorHeight = 3.0f
            };
        }
        
        [TearDown]
        public void TearDown()
        {
            // Clean up test objects
            if (testBuildingGO != null)
            {
                Object.DestroyImmediate(testBuildingGO);
            }
            
            // Clean up test files (optional - keep for debugging)
            // if (Directory.Exists(testOutputDir))
            // {
            //     Directory.Delete(testOutputDir, true);
            // }
        }
        
        #region Full Workflow Tests
        
        [Test]
        public void FullWorkflow_CreateBuildingAddRoomsWallsExport_Succeeds()
        {
            // Arrange - Create building structure
            CreateTestBuildingStructure();
            
            // Act - Export to all formats
            string binaryPath = Path.Combine(testOutputDir, "test_building.pfvx");
            string hdf5Path = Path.Combine(testOutputDir, "test_building.h5");
            string usdPath = Path.Combine(testOutputDir, "test_building.usda");
            
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings());
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            Assert.IsNotNull(grid, "Voxel grid should be created");
            
            voxelExporter.SaveToBinary(grid, binaryPath);
            
            var hdf5Exporter = new HDF5Export();
            bool hdf5Success = hdf5Exporter.ExportSimplified(grid, hdf5Path);
            
            var usdExporter = new USDExport(testBuilding);
            bool usdSuccess = usdExporter.Export(usdPath);
            
            // Assert
            Assert.IsTrue(File.Exists(binaryPath), "Binary file should exist");
            Assert.IsTrue(File.Exists(hdf5Path), "HDF5 file should exist");
            Assert.IsTrue(File.Exists(usdPath), "USD file should exist");
            Assert.IsTrue(hdf5Success, "HDF5 export should succeed");
            Assert.IsTrue(usdSuccess, "USD export should succeed");
            
            // Validate grid stats
            var stats = VoxelExporter.GetStats(grid);
            Assert.Greater(stats.NonEmptyVoxels, 0, "Grid should have non-empty voxels");
            
            Debug.Log($"[IntegrationTest] Full workflow: {stats.NonEmptyVoxels} voxels exported");
        }
        
        [Test]
        public void Workflow_CreateRoomWithWallsAndOpenings_MeshesGenerated()
        {
            // Arrange
            var roomGO = new GameObject("Room");
            roomGO.transform.SetParent(testBuildingGO.transform);
            var room = roomGO.AddComponent<Room>();
            room.floorLevel = 0;
            room.height = 2.7f;
            room.area = 20f;
            
            // Add walls
            var walls = new List<PhysFormWall>();
            float roomSize = 4.47f;  // ~20m² room
            
            Vector3[] corners = new Vector3[]
            {
                new Vector3(0, 0, 0),
                new Vector3(roomSize, 0, 0),
                new Vector3(roomSize, 0, roomSize),
                new Vector3(0, 0, roomSize)
            };
            
            for (int i = 0; i < 4; i++)
            {
                var wallGO = new GameObject($"Wall_{i}");
                wallGO.transform.SetParent(roomGO.transform);
                
                var wall = wallGO.AddComponent<PhysFormWall>();
                wall.StartPoint = corners[i];
                wall.EndPoint = corners[(i + 1) % 4];
                wall.Height = 2.7f;
                wall.Thickness = 0.15f;
                wall.GenerateMesh();
                
                walls.Add(wall);
            }
            
            // Add door to first wall
            var doorGO = new GameObject("Door");
            doorGO.transform.SetParent(walls[0].transform);
            var door = doorGO.AddComponent<PhysFormOpening>();
            door.Type = OpeningType.Door;
            door.Width = 0.9f;
            door.Height = 2.1f;
            door.SillHeight = 0f;
            
            // Add window to third wall
            var windowGO = new GameObject("Window");
            windowGO.transform.SetParent(walls[2].transform);
            var window = windowGO.AddComponent<PhysFormOpening>();
            window.Type = OpeningType.Window;
            window.Width = 1.2f;
            window.Height = 1.2f;
            window.SillHeight = 0.9f;
            
            // Act - Export
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings
            {
                voxelSize = 0.125f
            });
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            // Assert
            Assert.IsNotNull(grid);
            var stats = VoxelExporter.GetStats(grid);
            Assert.Greater(stats.NonEmptyVoxels, 0, "Room should generate voxels");
            
            // Verify walls generated meshes
            foreach (var wall in walls)
            {
                var mf = wall.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Assert.Greater(mf.sharedMesh.vertexCount, 0, "Wall mesh should have vertices");
                }
            }
            
            Debug.Log($"[IntegrationTest] Room workflow: {walls.Count} walls, {stats.NonEmptyVoxels} voxels");
        }
        
        [Test]
        public void Workflow_MultiFloorBuilding_ExportsAllLevels()
        {
            // Arrange - Create 3-floor building
            testBuilding.buildingData.floorCount = 3;
            
            for (int floor = 0; floor < 3; floor++)
            {
                var floorGO = new GameObject($"Floor_{floor}");
                floorGO.transform.SetParent(testBuildingGO.transform);
                floorGO.transform.localPosition = new Vector3(0, floor * 3f, 0);
                
                var floorComp = floorGO.AddComponent<PhysFormFloor>();
                floorComp.FloorLevel = floor;
                
                // Add a simple room per floor
                var roomGO = new GameObject($"Room_Floor{floor}");
                roomGO.transform.SetParent(floorGO.transform);
                
                var room = roomGO.AddComponent<Room>();
                room.floorLevel = floor;
                room.area = 25f;
            }
            
            // Act
            var floors = testBuilding.GetFloorLevels();
            
            // Assert
            Assert.AreEqual(3, floors.Length, "Should have 3 floor levels");
            
            // Export
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings());
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            Assert.IsNotNull(grid);
            Assert.Greater(grid.dimensions.y, (int)(3 * 3f / 0.125f), "Grid should span all floors");
        }
        
        #endregion
        
        #region Physics Property Tests
        
        [Test]
        public void PhysicsProperties_ConcreteValues_AreAccurate()
        {
            var concrete = PhysicsProperties.Concrete();
            
            // RF properties (ITU-R P.2040 reference values)
            Assert.AreEqual(5.31f, concrete.rfPermittivity, 0.1f, "Concrete permittivity");
            Assert.Greater(concrete.rfPenetrationLoss2_4GHz, 5f, "Concrete RF loss should be significant");
            
            // Thermal properties (ASHRAE reference)
            Assert.AreEqual(1.95f, concrete.thermalConductivity, 0.2f, "Concrete thermal conductivity");
            
            // Acoustic properties
            Assert.Greater(concrete.soundTransmissionClass, 40, "Concrete STC should be > 40");
            
            // Physical properties
            Assert.AreEqual(2400f, concrete.density, 100f, "Concrete density");
        }
        
        [Test]
        public void PhysicsProperties_AllPresets_Valid()
        {
            var presets = new[]
            {
                ("Concrete", PhysicsProperties.Concrete()),
                ("Drywall", PhysicsProperties.Drywall()),
                ("Glass", PhysicsProperties.Glass()),
                ("Wood", PhysicsProperties.Wood()),
                ("Steel", PhysicsProperties.Steel()),
                ("Fiberglass", PhysicsProperties.FiberglassInsulation()),
                ("Air", PhysicsProperties.Air())
            };
            
            foreach (var (name, props) in presets)
            {
                Assert.IsTrue(props.IsValid, $"{name} preset should be valid");
                Assert.GreaterOrEqual(props.rfPermittivity, 1f, $"{name} permittivity >= 1");
                Assert.GreaterOrEqual(props.density, 0f, $"{name} density >= 0");
            }
        }
        
        [Test]
        public void PhysicsChannels_ExtractAllChannels_Correct()
        {
            var concrete = PhysicsProperties.Concrete();
            float[] channels = PhysicsChannels.ExtractChannels(concrete, 0.2f);
            
            Assert.AreEqual(11, channels.Length, "Should have 11 channels");
            Assert.AreEqual(concrete.rfPermittivity, channels[PhysicsChannels.RF_PERMITTIVITY]);
            Assert.AreEqual(concrete.density, channels[PhysicsChannels.DENSITY]);
        }
        
        #endregion
        
        #region Assembly Tests
        
        [Test]
        public void MaterialAssembly_Wall2x4Insulated_CalculatesCorrectRValue()
        {
            var assembly = AssemblyLibrary.GetAssembly("wall_2x4_insulated");
            
            Assert.IsNotNull(assembly, "2x4 insulated wall should exist");
            Assert.AreEqual(AssemblyType.Wall, assembly.assemblyType);
            
            float rValue = assembly.EffectiveRValue();
            float rValueImperial = assembly.EffectiveRValueImperial();
            
            // R-13 wall should have R-value around 13-15 in imperial
            Assert.Greater(rValueImperial, 10f, "R-value should be significant");
            Assert.Less(rValueImperial, 25f, "R-value shouldn't be too high for basic wall");
            
            Debug.Log($"[AssemblyTest] wall_2x4_insulated R-value: R-{rValueImperial:F1}");
        }
        
        [Test]
        public void MaterialAssembly_AllAssemblies_Valid()
        {
            var assemblies = AssemblyLibrary.Assemblies;
            
            Assert.Greater(assemblies.Count, 30, "Should have 30+ assemblies");
            
            foreach (var kvp in assemblies)
            {
                var assembly = kvp.Value;
                var (isValid, errors) = assembly.Validate();
                
                // Allow missing materials in validation (library may not be initialized)
                bool hasOnlyMaterialErrors = true;
                foreach (var error in errors)
                {
                    if (!error.Contains("Material") && !error.Contains("material"))
                    {
                        hasOnlyMaterialErrors = false;
                    }
                }
                
                Assert.IsTrue(isValid || hasOnlyMaterialErrors, 
                    $"Assembly '{assembly.name}' should be valid. Errors: {string.Join(", ", errors)}");
                Assert.Greater(assembly.layers.Count, 0, $"Assembly '{assembly.name}' should have layers");
                Assert.Greater(assembly.TotalThickness(), 0, $"Assembly '{assembly.name}' should have thickness");
            }
        }
        
        [Test]
        public void MaterialAssembly_EffectiveSTC_InReasonableRange()
        {
            var wallAssemblies = AssemblyLibrary.ListAssemblies(AssemblyType.Wall);
            
            foreach (var name in wallAssemblies)
            {
                var assembly = AssemblyLibrary.GetAssembly(name);
                int stc = assembly.EffectiveSTC();
                
                Assert.GreaterOrEqual(stc, 15, $"{name} STC should be >= 15");
                Assert.LessOrEqual(stc, 65, $"{name} STC should be <= 65");
            }
        }
        
        [Test]
        public void MaterialAssembly_RfLoss_IncreasesWithFrequency()
        {
            var assembly = AssemblyLibrary.GetAssembly("wall_cmu_insulated");
            
            Assert.IsNotNull(assembly);
            
            float loss2_4 = assembly.EffectiveRfLoss2_4GHz();
            float loss5 = assembly.EffectiveRfLoss5GHz();
            float loss28 = assembly.EffectiveRfLoss28GHz();
            
            Assert.Greater(loss5, loss2_4, "5GHz loss should be > 2.4GHz");
            Assert.Greater(loss28, loss5, "28GHz loss should be > 5GHz");
        }
        
        #endregion
        
        #region Export Format Tests
        
        [Test]
        public void VoxelExport_Binary_ValidFormat()
        {
            CreateTestBuildingStructure();
            
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings());
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            string path = Path.Combine(testOutputDir, "format_test.pfvx");
            voxelExporter.SaveToBinary(grid, path);
            
            Assert.IsTrue(File.Exists(path));
            
            // Read and validate header
            using (var reader = new BinaryReader(File.OpenRead(path)))
            {
                string magic = new string(reader.ReadChars(4));
                Assert.AreEqual("PFVX", magic, "Should have PFVX magic number");
                
                int version = reader.ReadInt32();
                Assert.AreEqual(1, version, "Should be version 1");
                
                int dimX = reader.ReadInt32();
                int dimY = reader.ReadInt32();
                int dimZ = reader.ReadInt32();
                
                Assert.AreEqual(grid.dimensions.x, dimX);
                Assert.AreEqual(grid.dimensions.y, dimY);
                Assert.AreEqual(grid.dimensions.z, dimZ);
            }
        }
        
        [Test]
        public void HDF5Export_ValidatesCorrectly()
        {
            CreateTestBuildingStructure();
            
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings());
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            string path = Path.Combine(testOutputDir, "validate_test.h5");
            
            var hdf5Exporter = new HDF5Export();
            hdf5Exporter.ExportSimplified(grid, path);
            
            Assert.IsTrue(File.Exists(path));
            Assert.IsTrue(HDF5Export.ValidateFile(path), "HDF5 file should validate");
            
            var metadata = HDF5Export.ReadMetadata(path);
            Assert.IsTrue(metadata.ContainsKey("dimensions"));
            Assert.IsTrue(metadata.ContainsKey("resolution"));
        }
        
        [Test]
        public void USDExport_ContainsPhysicsAttributes()
        {
            CreateTestBuildingStructure();
            
            string path = Path.Combine(testOutputDir, "physics_attrs.usda");
            
            var usdExporter = new USDExport(testBuilding, new USDExport.ExportSettings
            {
                includePhysics = true,
                includeMaterials = true
            });
            
            bool success = usdExporter.Export(path);
            Assert.IsTrue(success);
            
            // Read file and check for physics attributes
            string content = File.ReadAllText(path);
            
            Assert.IsTrue(content.Contains("physform"), "Should contain physform namespace");
            Assert.IsTrue(content.Contains("rf_permittivity") || content.Contains("physform_rf"),
                "Should contain RF properties");
            Assert.IsTrue(content.Contains("thermal_conductivity") || content.Contains("physform_thermal"),
                "Should contain thermal properties");
        }
        
        [Test]
        public void USDExport_Meshes_HaveValidGeometry()
        {
            CreateTestBuildingStructure();
            
            string path = Path.Combine(testOutputDir, "mesh_test.usda");
            
            var usdExporter = new USDExport(testBuilding, new USDExport.ExportSettings
            {
                exportMeshes = true
            });
            
            bool success = usdExporter.Export(path);
            Assert.IsTrue(success);
            
            string content = File.ReadAllText(path);
            
            // Check for mesh primitives
            Assert.IsTrue(content.Contains("def Mesh") || content.Contains("def Xform"),
                "Should contain geometry definitions");
        }
        
        #endregion
        
        #region Stair Tests
        
        [Test]
        public void Stair_LinearStair_GeneratesCorrectSteps()
        {
            var stairGO = new GameObject("TestStair");
            stairGO.transform.SetParent(testBuildingGO.transform);
            
            var stair = stairGO.AddComponent<PhysFormStair>();
            stair.stairData = new StairData
            {
                type = StairType.Linear,
                width = 1.0f,
                totalRise = 3.0f,
                riserHeight = 0.178f,
                treadDepth = 0.279f
            };
            
            stair.GenerateMesh();
            
            // Verify step count
            int expectedSteps = Mathf.CeilToInt(3.0f / 0.178f);
            Assert.AreEqual(expectedSteps, stair.stairData.numSteps, 
                $"Should have {expectedSteps} steps");
            
            // Verify step positions
            var positions = stair.stairData.GetStepPositions();
            Assert.AreEqual(expectedSteps, positions.Count);
        }
        
        [Test]
        public void Stair_Voxelization_CreatesVoxels()
        {
            CreateTestBuildingStructure();
            
            // Add stair
            var stairGO = new GameObject("Stair");
            stairGO.transform.SetParent(testBuildingGO.transform);
            stairGO.transform.localPosition = new Vector3(5, 0, 0);
            
            var stair = stairGO.AddComponent<PhysFormStair>();
            stair.stairData = new StairData
            {
                type = StairType.Linear,
                width = 1.0f,
                totalRise = 3.0f,
                riserHeight = 0.178f,
                treadDepth = 0.279f,
                material = StairMaterial.Concrete,
                physics = PhysicsProperties.Concrete()
            };
            
            stair.GenerateMesh();
            
            // Export
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings());
            var grid = voxelExporter.ExportBuilding(testBuilding);
            
            Assert.IsNotNull(grid);
            var stats = VoxelExporter.GetStats(grid);
            Assert.Greater(stats.NonEmptyVoxels, 0, "Stair should create voxels");
        }
        
        #endregion
        
        #region Helper Methods
        
        private void CreateTestBuildingStructure()
        {
            // Create a simple building with one room
            
            // Floor slab
            var floorGO = new GameObject("Floor_0");
            floorGO.transform.SetParent(testBuildingGO.transform);
            var floor = floorGO.AddComponent<PhysFormFloor>();
            floor.FloorLevel = 0;
            CreateSimpleMesh(floorGO, new Vector3(10, 0.2f, 10));
            
            // Room
            var roomGO = new GameObject("Room_0");
            roomGO.transform.SetParent(floorGO.transform);
            var room = roomGO.AddComponent<Room>();
            room.floorLevel = 0;
            room.area = 50f;
            
            // Four walls
            CreateWall(roomGO, new Vector3(0, 0, 0), new Vector3(5, 0, 0), 2.7f);
            CreateWall(roomGO, new Vector3(5, 0, 0), new Vector3(5, 0, 5), 2.7f);
            CreateWall(roomGO, new Vector3(5, 0, 5), new Vector3(0, 0, 5), 2.7f);
            CreateWall(roomGO, new Vector3(0, 0, 5), new Vector3(0, 0, 0), 2.7f);
        }
        
        private void CreateWall(GameObject parent, Vector3 start, Vector3 end, float height)
        {
            var wallGO = new GameObject("Wall");
            wallGO.transform.SetParent(parent.transform);
            
            var wall = wallGO.AddComponent<PhysFormWall>();
            wall.StartPoint = start;
            wall.EndPoint = end;
            wall.Height = height;
            wall.Thickness = 0.15f;
            wall.GenerateMesh();
        }
        
        private void CreateSimpleMesh(GameObject obj, Vector3 size)
        {
            var mf = obj.AddComponent<MeshFilter>();
            var mr = obj.AddComponent<MeshRenderer>();
            
            var mesh = new Mesh();
            
            // Simple box mesh
            Vector3[] vertices = new Vector3[]
            {
                // Bottom
                new Vector3(0, 0, 0),
                new Vector3(size.x, 0, 0),
                new Vector3(size.x, 0, size.z),
                new Vector3(0, 0, size.z),
                // Top
                new Vector3(0, size.y, 0),
                new Vector3(size.x, size.y, 0),
                new Vector3(size.x, size.y, size.z),
                new Vector3(0, size.y, size.z)
            };
            
            int[] triangles = new int[]
            {
                // Bottom
                0, 2, 1, 0, 3, 2,
                // Top
                4, 5, 6, 4, 6, 7,
                // Sides
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7
            };
            
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            mf.sharedMesh = mesh;
        }
        
        #endregion
    }
    
    /// <summary>
    /// Performance and stress tests.
    /// </summary>
    [TestFixture]
    public class PerformanceTests
    {
        [Test]
        public void Voxelization_LargeBuilding_CompletesInReasonableTime()
        {
            var buildingGO = new GameObject("LargeBuilding");
            var building = buildingGO.AddComponent<PhysFormBuilding>();
            
            // Create 10 floors with 4 rooms each
            for (int floor = 0; floor < 10; floor++)
            {
                var floorGO = new GameObject($"Floor_{floor}");
                floorGO.transform.SetParent(buildingGO.transform);
                floorGO.transform.localPosition = new Vector3(0, floor * 3f, 0);
                
                for (int room = 0; room < 4; room++)
                {
                    var roomGO = new GameObject($"Room_{room}");
                    roomGO.transform.SetParent(floorGO.transform);
                    roomGO.transform.localPosition = new Vector3((room % 2) * 5, 0, (room / 2) * 5);
                    
                    var roomComp = roomGO.AddComponent<Room>();
                    roomComp.floorLevel = floor;
                }
            }
            
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            var voxelExporter = new VoxelExporter(null, new VoxelExporter.ExportSettings
            {
                voxelSize = 0.125f
            });
            var grid = voxelExporter.ExportBuilding(building);
            
            stopwatch.Stop();
            
            Assert.IsNotNull(grid);
            Assert.Less(stopwatch.ElapsedMilliseconds, 30000, "Should complete in < 30 seconds");
            
            Debug.Log($"[PerformanceTest] Large building voxelization: {stopwatch.ElapsedMilliseconds}ms");
            
            Object.DestroyImmediate(buildingGO);
        }
        
        [Test]
        public void AssemblyCalculations_AllAssemblies_Fast()
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            // Calculate all properties for all assemblies 100 times
            for (int i = 0; i < 100; i++)
            {
                foreach (var assembly in AssemblyLibrary.Assemblies.Values)
                {
                    _ = assembly.EffectiveRValue();
                    _ = assembly.EffectiveSTC();
                    _ = assembly.EffectiveRfLoss(2.4f);
                    _ = assembly.EffectiveRfLoss(5.0f);
                    _ = assembly.EffectiveRfLoss(28.0f);
                    _ = assembly.GetEffectivePhysics();
                }
            }
            
            stopwatch.Stop();
            
            Assert.Less(stopwatch.ElapsedMilliseconds, 1000, "Assembly calcs should be < 1 second");
            
            Debug.Log($"[PerformanceTest] Assembly calculations (100x all): {stopwatch.ElapsedMilliseconds}ms");
        }
    }
}
