using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using PhysForm.BuildingModeler.Core;

namespace PhysForm.BuildingModeler.Tests
{
    /// <summary>
    /// Unit tests for PhysForm core components.
    /// </summary>
    [TestFixture]
    public class PhysFormCoreTests
    {
        #region PhysicsProperties Tests
        
        [Test]
        public void PhysicsProperties_DefaultValues_AreReasonable()
        {
            var props = new PhysicsProperties();
            
            Assert.That(props.rfPermittivity, Is.GreaterThanOrEqualTo(1.0f), "Permittivity must be >= 1");
            Assert.That(props.rfConductivity, Is.GreaterThanOrEqualTo(0f), "Conductivity must be >= 0");
            Assert.That(props.thermalConductivity, Is.GreaterThan(0f), "Thermal conductivity must be > 0");
            Assert.That(props.density, Is.GreaterThan(0f), "Density must be > 0");
            Assert.That(props.frictionStatic, Is.GreaterThanOrEqualTo(0f), "Static friction must be >= 0");
        }
        
        [Test]
        public void PhysicsProperties_Concrete_HasCorrectValues()
        {
            var props = PhysicsProperties.Concrete();
            
            Assert.That(props.rfPermittivity, Is.InRange(4.0f, 6.0f), "Concrete permittivity should be ~5");
            Assert.That(props.thermalConductivity, Is.InRange(1.5f, 2.5f), "Concrete thermal conductivity ~1.95 W/(m·K)");
            Assert.That(props.density, Is.InRange(2200f, 2600f), "Concrete density ~2400 kg/m³");
        }
        
        [Test]
        public void PhysicsProperties_Steel_HasHighConductivity()
        {
            var props = PhysicsProperties.Steel();
            
            Assert.That(props.rfConductivity, Is.GreaterThan(1e6f), "Steel has very high conductivity");
            Assert.That(props.rfPenetrationLoss2_4GHz, Is.GreaterThan(30f), "Steel blocks RF signals");
            Assert.That(props.density, Is.InRange(7500f, 8000f), "Steel density ~7850 kg/m³");
        }
        
        [Test]
        public void PhysicsProperties_Validate_DetectsInvalidValues()
        {
            var props = new PhysicsProperties
            {
                rfPermittivity = 0.5f,  // Invalid: < 1
                density = -100f,        // Invalid: < 0
                frictionStatic = 0.3f,
                frictionDynamic = 0.5f  // Invalid: > static
            };
            
            var errors = props.Validate();
            
            Assert.That(errors.Count, Is.GreaterThan(0), "Should detect validation errors");
            Assert.That(errors, Has.Some.Contains("permittivity"), "Should detect invalid permittivity");
            Assert.That(errors, Has.Some.Contains("density"), "Should detect invalid density");
            Assert.That(errors, Has.Some.Contains("friction"), "Should detect friction inconsistency");
        }
        
        [Test]
        public void PhysicsProperties_Clone_CreatesIndependentCopy()
        {
            var original = PhysicsProperties.Concrete();
            var clone = original.Clone();
            
            clone.density = 9999f;
            
            Assert.That(original.density, Is.Not.EqualTo(clone.density), "Clone should be independent");
        }
        
        [Test]
        public void PhysicsProperties_CalculateRValue_IsCorrect()
        {
            var props = new PhysicsProperties { thermalConductivity = 0.5f };
            
            float rValue = props.CalculateRValue(0.1f); // 0.1m thickness
            
            Assert.That(rValue, Is.EqualTo(0.2f).Within(0.001f), "R = thickness / k = 0.1 / 0.5 = 0.2");
        }
        
        [Test]
        public void PhysicsProperties_GetRfPenetrationLoss_InterpolatesCorrectly()
        {
            var props = new PhysicsProperties
            {
                rfPenetrationLoss2_4GHz = 10f,
                rfPenetrationLoss5GHz = 20f,
                rfPenetrationLoss28GHz = 50f
            };
            
            // Test at known frequencies
            Assert.That(props.GetRfPenetrationLoss(2.4f), Is.EqualTo(10f).Within(0.01f));
            Assert.That(props.GetRfPenetrationLoss(5.0f), Is.EqualTo(20f).Within(0.01f));
            
            // Test interpolation
            float midLoss = props.GetRfPenetrationLoss(3.7f); // Midpoint between 2.4 and 5
            Assert.That(midLoss, Is.InRange(10f, 20f), "Should interpolate between known values");
        }
        
        #endregion
        
        #region PhysicsChannels Tests
        
        [Test]
        public void PhysicsChannels_HasCorrectChannelCount()
        {
            Assert.That(PhysicsChannels.ChannelCount, Is.EqualTo(11), "Should have 11 physics channels");
            Assert.That(PhysicsChannels.ChannelNames.Length, Is.EqualTo(11), "Should have 11 channel names");
        }
        
        [Test]
        public void PhysicsChannels_ExtractChannels_ReturnsCorrectCount()
        {
            var props = PhysicsProperties.Concrete();
            float[] channels = PhysicsChannels.ExtractChannels(props, 0.1f);
            
            Assert.That(channels.Length, Is.EqualTo(11), "Should extract 11 channels");
        }
        
        [Test]
        public void PhysicsChannels_ChannelNames_AreNotEmpty()
        {
            foreach (var name in PhysicsChannels.ChannelNames)
            {
                Assert.That(name, Is.Not.Null.And.Not.Empty, "Channel name should not be empty");
            }
        }
        
        #endregion
        
        #region Room Tests
        
        [Test]
        public void Room_FloorArea_CalculatesCorrectly()
        {
            var room = new Room
            {
                polygon = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(4, 0, 0),
                    new Vector3(4, 0, 3),
                    new Vector3(0, 0, 3)
                }
            };
            
            float area = room.FloorArea();
            
            Assert.That(area, Is.EqualTo(12f).Within(0.01f), "4m x 3m = 12 m²");
        }
        
        [Test]
        public void Room_Volume_IsAreaTimesHeight()
        {
            var room = new Room
            {
                height = 2.5f,
                polygon = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(4, 0, 0),
                    new Vector3(4, 0, 3),
                    new Vector3(0, 0, 3)
                }
            };
            
            float volume = room.Volume();
            
            Assert.That(volume, Is.EqualTo(30f).Within(0.01f), "12 m² × 2.5m = 30 m³");
        }
        
        [Test]
        public void Room_Perimeter_CalculatesCorrectly()
        {
            var room = new Room
            {
                polygon = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(4, 0, 0),
                    new Vector3(4, 0, 3),
                    new Vector3(0, 0, 3)
                }
            };
            
            float perimeter = room.Perimeter();
            
            Assert.That(perimeter, Is.EqualTo(14f).Within(0.01f), "2×(4+3) = 14m");
        }
        
        [Test]
        public void Room_Centroid_IsCenter()
        {
            var room = new Room
            {
                height = 2.0f,
                polygon = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(4, 0, 0),
                    new Vector3(4, 0, 4),
                    new Vector3(0, 0, 4)
                }
            };
            
            Vector3 centroid = room.Centroid();
            
            Assert.That(centroid.x, Is.EqualTo(2f).Within(0.01f));
            Assert.That(centroid.y, Is.EqualTo(1f).Within(0.01f), "Height/2");
            Assert.That(centroid.z, Is.EqualTo(2f).Within(0.01f));
        }
        
        [Test]
        public void Room_Validate_RequiresMinimumPoints()
        {
            var room = new Room
            {
                name = "Test",
                polygon = new List<Vector3> { Vector3.zero, Vector3.right }
            };
            
            var errors = room.Validate();
            
            Assert.That(errors, Has.Some.Contains("at least 3 points"));
        }
        
        [Test]
        public void Room_CreateRectangular_HasCorrectDimensions()
        {
            var room = Room.CreateRectangular("Office", RoomType.Office, 5f, 4f, 2.7f, Vector3.zero);
            
            Assert.That(room.name, Is.EqualTo("Office"));
            Assert.That(room.roomType, Is.EqualTo(RoomType.Office));
            Assert.That(room.height, Is.EqualTo(2.7f));
            Assert.That(room.polygon.Count, Is.EqualTo(4));
            Assert.That(room.FloorArea(), Is.EqualTo(20f).Within(0.01f), "5×4 = 20 m²");
        }
        
        #endregion
        
        #region Stair Tests
        
        [Test]
        public void Stair_CreateStraight_HasValidGeometry()
        {
            var stair = Stair.CreateStraight(0, 1, 3.0f);
            
            Assert.That(stair.stairType, Is.EqualTo(StairType.Straight));
            Assert.That(stair.TotalRise, Is.EqualTo(3.0f).Within(0.1f), "Should rise one floor");
            Assert.That(stair.NumRisers, Is.GreaterThan(10), "Should have reasonable number of risers");
        }
        
        [Test]
        public void Stair_Validate_ChecksBuildingCode()
        {
            var stair = new Stair
            {
                startFloor = 0,
                endFloor = 1,
                width = 0.5f,      // Too narrow
                riserHeight = 0.25f // Too high
            };
            
            var errors = stair.Validate();
            
            Assert.That(errors.Count, Is.GreaterThan(0), "Should have validation errors");
            Assert.That(errors, Has.Some.Contains("width"), "Should flag narrow width");
            Assert.That(errors, Has.Some.Contains("Riser height"), "Should flag tall risers");
        }
        
        [Test]
        public void Stair_SlopeAngle_IsReasonable()
        {
            var stair = Stair.CreateStraight(0, 1, 3.0f);
            
            float angle = stair.SlopeAngle;
            
            Assert.That(angle, Is.InRange(25f, 45f), "Stair slope should be comfortable");
        }
        
        [Test]
        public void Stair_GetStepPositions_ReturnsCorrectCount()
        {
            var stair = Stair.CreateStraight(0, 1, 3.0f);
            var steps = stair.GetStepPositions();
            
            Assert.That(steps.Count, Is.EqualTo(stair.NumTreads), "Should have one position per tread");
        }
        
        [Test]
        public void Stair_CreateLShaped_HasLanding()
        {
            var stair = Stair.CreateLShaped(0, 1, 3.0f);
            
            Assert.That(stair.stairType, Is.EqualTo(StairType.LShaped));
            Assert.That(stair.flights.Count, Is.EqualTo(2), "L-shape has 2 flights");
            Assert.That(stair.landings.Count, Is.EqualTo(1), "L-shape has 1 landing");
        }
        
        #endregion
        
        #region Building Tests
        
        [Test]
        public void Building_CreateSimple_HasCorrectFloors()
        {
            var building = Building.CreateSimple("Test", 3, 3.0f);
            
            Assert.That(building.name, Is.EqualTo("Test"));
            Assert.That(building.FloorCount, Is.EqualTo(3));
            Assert.That(building.TotalHeight, Is.EqualTo(9f).Within(0.1f), "3 floors × 3m = 9m");
        }
        
        [Test]
        public void Building_AddFloor_IncreasesCount()
        {
            var building = new Building();
            var floor = new Floor(0, "Ground", 3.0f);
            
            building.AddFloor(floor);
            
            Assert.That(building.FloorCount, Is.EqualTo(1));
            Assert.That(building.GetFloor(floor.id), Is.EqualTo(floor));
        }
        
        [Test]
        public void Building_Validate_RequiresAtLeastOneFloor()
        {
            var building = new Building { name = "Empty" };
            
            var errors = building.Validate();
            
            Assert.That(errors, Has.Some.Contains("at least one floor"));
        }
        
        [Test]
        public void Building_GetAllRooms_ReturnsAllRooms()
        {
            var building = Building.CreateSimple("Test", 2);
            
            var room1 = Room.CreateRectangular("Room1", RoomType.Office, 5, 5, 2.7f, Vector3.zero);
            var room2 = Room.CreateRectangular("Room2", RoomType.Office, 5, 5, 2.7f, new Vector3(5, 0, 0));
            
            building.floors[0].AddRoom(room1);
            building.floors[1].AddRoom(room2);
            
            var allRooms = building.GetAllRooms();
            
            Assert.That(allRooms.Count, Is.EqualTo(2));
        }
        
        [Test]
        public void Building_FindRoom_FindsRoomAcrossFloors()
        {
            var building = Building.CreateSimple("Test", 2);
            var room = Room.CreateRectangular("Target", RoomType.Office, 5, 5, 2.7f, Vector3.zero);
            building.floors[1].AddRoom(room);
            
            var found = building.FindRoom(room.id);
            
            Assert.That(found, Is.EqualTo(room));
        }
        
        #endregion
        
        #region MaterialLibrary Tests
        
        [Test]
        public void MaterialLibrary_InitializeDefaults_HasMaterials()
        {
            var library = ScriptableObject.CreateInstance<MaterialLibrary>();
            library.InitializeDefaults();
            
            Assert.That(library.Count, Is.GreaterThan(40), "Should have 45+ materials");
        }
        
        [Test]
        public void MaterialLibrary_GetMaterial_FindsByName()
        {
            var library = ScriptableObject.CreateInstance<MaterialLibrary>();
            library.InitializeDefaults();
            
            var concrete = library.GetMaterial("concrete_normal");
            
            Assert.That(concrete, Is.Not.Null);
            Assert.That(concrete.displayName, Does.Contain("Concrete"));
        }
        
        [Test]
        public void MaterialLibrary_GetByCategory_FiltersCorrectly()
        {
            var library = ScriptableObject.CreateInstance<MaterialLibrary>();
            library.InitializeDefaults();
            
            var metals = library.GetByCategory(MaterialCategory.Metal);
            
            Assert.That(metals, Is.Not.Empty);
            foreach (var mat in metals)
            {
                Assert.That(mat.category, Is.EqualTo(MaterialCategory.Metal));
            }
        }
        
        [Test]
        public void MaterialLibrary_Search_FindsMaterials()
        {
            var library = ScriptableObject.CreateInstance<MaterialLibrary>();
            library.InitializeDefaults();
            
            var results = library.Search("steel");
            
            Assert.That(results, Is.Not.Empty);
        }
        
        #endregion
        
        #region Floor Tests
        
        [Test]
        public void Floor_GrossArea_CalculatesFromPolygon()
        {
            var floor = new Floor(0, "Ground", 3.0f)
            {
                slabPolygon = new List<Vector2>
                {
                    new Vector2(0, 0),
                    new Vector2(10, 0),
                    new Vector2(10, 10),
                    new Vector2(0, 10)
                }
            };
            
            Assert.That(floor.GrossArea(), Is.EqualTo(100f).Within(0.01f), "10×10 = 100 m²");
        }
        
        [Test]
        public void Floor_NetArea_SumsRoomAreas()
        {
            var floor = new Floor(0, "Ground", 3.0f);
            floor.AddRoom(Room.CreateRectangular("R1", RoomType.Office, 5, 4, 2.7f, Vector3.zero));
            floor.AddRoom(Room.CreateRectangular("R2", RoomType.Office, 3, 3, 2.7f, new Vector3(5, 0, 0)));
            
            Assert.That(floor.NetArea(), Is.EqualTo(29f).Within(0.01f), "20 + 9 = 29 m²");
        }
        
        #endregion
    }
}
