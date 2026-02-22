using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Standard building archetypes for classification.
    /// </summary>
    public enum BuildingArchetype
    {
        Office,
        Warehouse,
        Hospital,
        School,
        Retail,
        Hotel,
        ResidentialSingle,
        ResidentialMulti,
        Industrial,
        DataCenter,
        Laboratory,
        MixedUse,
        Custom
    }
    
    /// <summary>
    /// Geographic location for the building.
    /// </summary>
    [Serializable]
    public class GeoLocation
    {
        [Tooltip("Latitude in decimal degrees")]
        public double latitude;
        
        [Tooltip("Longitude in decimal degrees")]
        public double longitude;
        
        [Tooltip("Altitude above sea level in meters")]
        public float altitude;
        
        [Tooltip("Street address")]
        public string address;
        
        [Tooltip("City name")]
        public string city;
        
        [Tooltip("Country name")]
        public string country;
        
        [Tooltip("Timezone string (e.g., 'America/New_York')")]
        public string timezone = "UTC";
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["latitude"] = latitude,
                ["longitude"] = longitude,
                ["altitude"] = altitude,
                ["address"] = address,
                ["city"] = city,
                ["country"] = country,
                ["timezone"] = timezone
            };
        }
    }
    
    /// <summary>
    /// Metadata about the building.
    /// </summary>
    [Serializable]
    public class BuildingMetadata
    {
        [Tooltip("Building type classification")]
        public BuildingArchetype archetype = BuildingArchetype.Office;
        
        [Tooltip("Target gross floor area in square meters")]
        public float targetArea;
        
        [Tooltip("Timestamp when building was created")]
        public string createdAt;
        
        [Tooltip("Timestamp when building was last modified")]
        public string modifiedAt;
        
        [Tooltip("Name of the creator/author")]
        public string author;
        
        [Tooltip("Model version string")]
        public string version = "1.0.0";
        
        [TextArea(2, 4)]
        [Tooltip("Description of the building")]
        public string description;
        
        [Tooltip("Applicable building code (e.g., 'IBC 2021')")]
        public string buildingCode;
        
        [Tooltip("Building code occupancy classification")]
        public string occupancyClass;
        
        [Tooltip("Construction type classification")]
        public string constructionType;
        
        [Tooltip("Year of construction")]
        public int yearBuilt;
        
        [Tooltip("Year of last major renovation")]
        public int yearRenovated;
        
        [Tooltip("Custom tags for organization")]
        public List<string> tags = new List<string>();
        
        public BuildingMetadata()
        {
            createdAt = DateTime.UtcNow.ToString("o");
            modifiedAt = createdAt;
        }
        
        /// <summary>Updates the modified timestamp.</summary>
        public void UpdateModified()
        {
            modifiedAt = DateTime.UtcNow.ToString("o");
        }
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["archetype"] = archetype.ToString().ToLower(),
                ["target_area"] = targetArea,
                ["created_at"] = createdAt,
                ["modified_at"] = modifiedAt,
                ["author"] = author,
                ["version"] = version,
                ["description"] = description,
                ["building_code"] = buildingCode,
                ["occupancy_class"] = occupancyClass,
                ["construction_type"] = constructionType,
                ["year_built"] = yearBuilt,
                ["year_renovated"] = yearRenovated,
                ["tags"] = tags
            };
        }
    }
    
    /// <summary>
    /// A floor level within the building.
    /// </summary>
    [Serializable]
    public class Floor
    {
        [Header("Identification")]
        [Tooltip("Unique identifier for this floor")]
        public string id;
        
        [Tooltip("Floor name (e.g., 'Ground Floor', 'Level 1')")]
        public string name;
        
        [Tooltip("Floor level number (0 = ground, negative = basement)")]
        public int level;
        
        [Header("Dimensions")]
        [Tooltip("Floor-to-floor height in meters")]
        public float height = 3.0f;
        
        [Tooltip("Elevation of floor slab from building origin")]
        public float elevation;
        
        [Tooltip("Whether this floor is below grade")]
        public bool isBelowGrade;
        
        [Header("Contents")]
        [Tooltip("Rooms on this floor")]
        public List<Room> rooms = new List<Room>();
        
        [Tooltip("Stairs on this floor")]
        public List<Stair> stairs = new List<Stair>();
        
        [Tooltip("Wall IDs on this floor")]
        public List<string> wallIds = new List<string>();
        
        [Header("Floor Slab")]
        [Tooltip("Floor slab polygon")]
        public List<Vector2> slabPolygon = new List<Vector2>();
        
        [Tooltip("Floor slab thickness")]
        public float slabThickness = 0.2f;
        
        [Tooltip("Material ID for the floor slab")]
        public string slabMaterialId = "concrete_normal";
        
        [TextArea(1, 3)]
        public string notes;
        
        public Floor()
        {
            id = Guid.NewGuid().ToString();
        }
        
        public Floor(int level, string name, float height)
        {
            id = Guid.NewGuid().ToString();
            this.level = level;
            this.name = name;
            this.height = height;
            this.isBelowGrade = level < 0;
        }
        
        /// <summary>Calculates gross floor area from slab polygon.</summary>
        public float GrossArea()
        {
            if (slabPolygon.Count < 3) return 0f;
            
            float area = 0f;
            int n = slabPolygon.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += slabPolygon[i].x * slabPolygon[j].y;
                area -= slabPolygon[j].x * slabPolygon[i].y;
            }
            return Mathf.Abs(area) / 2f;
        }
        
        /// <summary>Calculates net floor area (sum of room areas).</summary>
        public float NetArea()
        {
            return rooms.Sum(r => r.FloorArea());
        }
        
        /// <summary>Gets number of rooms.</summary>
        public int RoomCount => rooms.Count;
        
        /// <summary>Gets a room by ID.</summary>
        public Room GetRoom(string roomId)
        {
            return rooms.FirstOrDefault(r => r.id == roomId);
        }
        
        /// <summary>Adds a room to this floor.</summary>
        public void AddRoom(Room room)
        {
            room.elevation = elevation;
            rooms.Add(room);
        }
        
        /// <summary>Removes a room by ID.</summary>
        public bool RemoveRoom(string roomId)
        {
            int idx = rooms.FindIndex(r => r.id == roomId);
            if (idx >= 0)
            {
                rooms.RemoveAt(idx);
                return true;
            }
            return false;
        }
        
        /// <summary>Adds a stair to this floor.</summary>
        public void AddStair(Stair stair)
        {
            stair.startFloor = level;
            stairs.Add(stair);
        }
        
        /// <summary>Validates floor configuration.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            if (string.IsNullOrEmpty(name))
                errors.Add("Floor must have a name");
            if (height <= 0)
                errors.Add("Floor height must be > 0");
            
            foreach (var room in rooms)
                errors.AddRange(room.Validate().Select(e => $"Room '{room.name}': {e}"));
            
            foreach (var stair in stairs)
                errors.AddRange(stair.Validate().Select(e => $"Stair: {e}"));
            
            return errors;
        }
        
        /// <summary>Calculates bounding box for the floor.</summary>
        public Bounds BoundingBox()
        {
            if (slabPolygon.Count == 0 && rooms.Count == 0)
                return new Bounds();
            
            Vector3 min = new Vector3(float.MaxValue, elevation, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, elevation + height, float.MinValue);
            
            foreach (var p in slabPolygon)
            {
                min.x = Mathf.Min(min.x, p.x);
                min.z = Mathf.Min(min.z, p.y);
                max.x = Mathf.Max(max.x, p.x);
                max.z = Mathf.Max(max.z, p.y);
            }
            
            foreach (var room in rooms)
            {
                var rb = room.BoundingBox();
                min = Vector3.Min(min, rb.min);
                max = Vector3.Max(max, rb.max);
            }
            
            var center = (min + max) / 2f;
            var size = max - min;
            return new Bounds(center, size);
        }
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["name"] = name,
                ["level"] = level,
                ["height"] = height,
                ["elevation"] = elevation,
                ["is_below_grade"] = isBelowGrade,
                ["rooms"] = rooms.ConvertAll(r => r.ToDict()),
                ["stairs"] = stairs.ConvertAll(s => s.ToDict()),
                ["wall_ids"] = wallIds,
                ["slab_polygon"] = slabPolygon.ConvertAll(p => new float[] { p.x, p.y }),
                ["slab_thickness"] = slabThickness,
                ["slab_material_id"] = slabMaterialId,
                ["notes"] = notes
            };
        }
    }
    
    /// <summary>
    /// Top-level building container.
    /// 
    /// A Building is the root object of the model hierarchy, containing:
    /// - Multiple floors at different elevations
    /// - Building-wide metadata and properties
    /// - Geographic location information
    /// - Global coordinate transform
    /// </summary>
    [Serializable]
    public class Building
    {
        [Header("Identification")]
        [Tooltip("Unique identifier for this building")]
        public string id;
        
        [Tooltip("Building name")]
        public string name = "New Building";
        
        [Header("Floors")]
        [Tooltip("List of floors in the building")]
        public List<Floor> floors = new List<Floor>();
        
        [Header("Metadata")]
        public BuildingMetadata metadata = new BuildingMetadata();
        
        [Header("Location")]
        public GeoLocation location = new GeoLocation();
        
        [Header("Defaults")]
        [Tooltip("Default floor-to-floor height for new floors")]
        public float defaultFloorHeight = 3.0f;
        
        [Tooltip("Elevation of ground floor above datum (meters)")]
        public float groundElevation;
        
        public Building()
        {
            id = Guid.NewGuid().ToString();
        }
        
        #region Floor Management
        
        /// <summary>Adds a floor to the building.</summary>
        public void AddFloor(Floor floor)
        {
            floors.Add(floor);
            SortFloors();
            metadata.UpdateModified();
        }
        
        /// <summary>Removes a floor by ID.</summary>
        public bool RemoveFloor(string floorId)
        {
            int idx = floors.FindIndex(f => f.id == floorId);
            if (idx >= 0)
            {
                floors.RemoveAt(idx);
                metadata.UpdateModified();
                return true;
            }
            return false;
        }
        
        /// <summary>Gets a floor by ID.</summary>
        public Floor GetFloor(string floorId)
        {
            return floors.FirstOrDefault(f => f.id == floorId);
        }
        
        /// <summary>Gets a floor by level number.</summary>
        public Floor GetFloorByLevel(int level)
        {
            return floors.FirstOrDefault(f => f.level == level);
        }
        
        /// <summary>Sorts floors by level (lowest to highest).</summary>
        private void SortFloors()
        {
            floors.Sort((a, b) => a.level.CompareTo(b.level));
        }
        
        #endregion
        
        #region Computed Properties
        
        /// <summary>Gets number of floors.</summary>
        public int FloorCount => floors.Count;
        
        /// <summary>Gets number of floors above grade.</summary>
        public int AboveGradeFloors => floors.Count(f => !f.isBelowGrade);
        
        /// <summary>Gets number of floors below grade.</summary>
        public int BelowGradeFloors => floors.Count(f => f.isBelowGrade);
        
        /// <summary>Calculates total building height (above ground).</summary>
        public float TotalHeight
        {
            get
            {
                var aboveGrade = floors.Where(f => !f.isBelowGrade).ToList();
                if (aboveGrade.Count == 0) return 0f;
                return aboveGrade.Sum(f => f.height);
            }
        }
        
        /// <summary>Calculates total below-grade depth.</summary>
        public float TotalDepth
        {
            get
            {
                var belowGrade = floors.Where(f => f.isBelowGrade).ToList();
                if (belowGrade.Count == 0) return 0f;
                return belowGrade.Sum(f => f.height);
            }
        }
        
        /// <summary>Calculates total gross floor area across all floors.</summary>
        public float GrossFloorArea => floors.Sum(f => f.GrossArea());
        
        /// <summary>Calculates total net floor area (usable room area).</summary>
        public float NetFloorArea => floors.Sum(f => f.NetArea());
        
        /// <summary>Gets total number of rooms in building.</summary>
        public int RoomCount => floors.Sum(f => f.RoomCount);
        
        /// <summary>Calculates bounding box for entire building.</summary>
        public Bounds BoundingBox()
        {
            if (floors.Count == 0) return new Bounds();
            
            var bounds = floors[0].BoundingBox();
            for (int i = 1; i < floors.Count; i++)
            {
                bounds.Encapsulate(floors[i].BoundingBox());
            }
            return bounds;
        }
        
        #endregion
        
        #region Element Queries
        
        /// <summary>Gets all rooms from all floors.</summary>
        public List<Room> GetAllRooms()
        {
            return floors.SelectMany(f => f.rooms).ToList();
        }
        
        /// <summary>Gets all stairs from all floors.</summary>
        public List<Stair> GetAllStairs()
        {
            return floors.SelectMany(f => f.stairs).ToList();
        }
        
        /// <summary>Finds a room by ID anywhere in the building.</summary>
        public Room FindRoom(string roomId)
        {
            foreach (var floor in floors)
            {
                var room = floor.GetRoom(roomId);
                if (room != null) return room;
            }
            return null;
        }
        
        #endregion
        
        #region Validation
        
        /// <summary>Validates entire building model.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            if (string.IsNullOrEmpty(name))
                errors.Add("Building must have a name");
            
            if (floors.Count == 0)
                errors.Add("Building must have at least one floor");
            
            // Check for duplicate floor levels
            var levels = floors.Select(f => f.level).ToList();
            if (levels.Count != levels.Distinct().Count())
                errors.Add("Duplicate floor levels found");
            
            // Validate each floor
            foreach (var floor in floors)
            {
                errors.AddRange(floor.Validate().Select(e => $"Floor '{floor.name}': {e}"));
            }
            
            // Check floor heights are consistent
            foreach (var floor in floors)
            {
                if (floor.height <= 0)
                    errors.Add($"Floor '{floor.name}' has invalid height");
            }
            
            return errors;
        }
        
        /// <summary>Checks if building model is valid.</summary>
        public bool IsValid => Validate().Count == 0;
        
        #endregion
        
        #region Serialization
        
        /// <summary>Serializes to dictionary for JSON export.</summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["name"] = name,
                ["floors"] = floors.ConvertAll(f => f.ToDict()),
                ["metadata"] = metadata.ToDict(),
                ["location"] = location.ToDict(),
                ["default_floor_height"] = defaultFloorHeight,
                ["ground_elevation"] = groundElevation
            };
        }
        
        /// <summary>Serializes to JSON string.</summary>
        public string ToJson(bool prettyPrint = true)
        {
            // Using Unity's JsonUtility would lose nested dictionaries,
            // so we'd need Newtonsoft.Json for proper serialization
            // For now, return placeholder
            return JsonUtility.ToJson(this, prettyPrint);
        }
        
        #endregion
        
        #region Factory Methods
        
        /// <summary>Creates a simple building with empty floors.</summary>
        public static Building CreateSimple(
            string name,
            int numFloors = 1,
            float floorHeight = 3.0f,
            BuildingArchetype archetype = BuildingArchetype.Office)
        {
            var building = new Building
            {
                name = name,
                defaultFloorHeight = floorHeight,
                metadata = new BuildingMetadata { archetype = archetype }
            };
            
            float elevation = 0f;
            for (int level = 0; level < numFloors; level++)
            {
                var floor = new Floor(level, $"Level {level}", floorHeight)
                {
                    elevation = elevation
                };
                building.AddFloor(floor);
                elevation += floorHeight;
            }
            
            return building;
        }
        
        #endregion
    }
    
    /// <summary>
    /// MonoBehaviour component for buildings in the scene hierarchy.
    /// Acts as the root container for all building elements.
    /// </summary>
    [AddComponentMenu("PhysForm/Building")]
    [DisallowMultipleComponent]
    public class PhysFormBuilding : MonoBehaviour
    {
        [Header("Building Data")]
        public Building buildingData = new Building();
        
        [Header("References")]
        [Tooltip("Material library for this building")]
        public MaterialLibrary materialLibrary;
        
        [Header("Display")]
        [Tooltip("Show floor boundaries in scene view")]
        public bool showFloorBounds = true;
        
        [Tooltip("Show room labels in scene view")]
        public bool showRoomLabels = true;
        
        /// <summary>Gets the building name.</summary>
        public string BuildingName
        {
            get => buildingData.name;
            set => buildingData.name = value;
        }
        
        /// <summary>Gets the number of floors.</summary>
        public int FloorCount => buildingData.FloorCount;
        
        /// <summary>Gets the total floor area.</summary>
        public float TotalArea => buildingData.GrossFloorArea;
        
        /// <summary>Gets the total height.</summary>
        public float TotalHeight => buildingData.TotalHeight;
        
        private void Reset()
        {
            buildingData = new Building { name = gameObject.name };
            
            // Create default floor containers
            CreateFloorContainer("Floors");
            CreateFloorContainer("Walls");
            CreateFloorContainer("Openings");
            CreateFloorContainer("Stairs");
        }
        
        private void CreateFloorContainer(string name)
        {
            var existing = transform.Find(name);
            if (existing == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform);
                go.transform.localPosition = Vector3.zero;
            }
        }
        
        /// <summary>Adds a new floor to the building.</summary>
        public Floor AddFloor(int level, string name, float height)
        {
            var floor = new Floor(level, name, height);
            
            // Calculate elevation based on existing floors
            float elevation = buildingData.groundElevation;
            foreach (var f in buildingData.floors.Where(f => f.level < level))
            {
                elevation += f.height;
            }
            floor.elevation = elevation;
            
            buildingData.AddFloor(floor);
            return floor;
        }
        
        /// <summary>Gets all PhysFormWall components in this building.</summary>
        public Components.PhysFormWall[] GetWalls()
        {
            return GetComponentsInChildren<Components.PhysFormWall>();
        }
        
        /// <summary>Gets all PhysFormFloor components in this building.</summary>
        public Components.PhysFormFloor[] GetFloors()
        {
            return GetComponentsInChildren<Components.PhysFormFloor>();
        }
        
        /// <summary>Gets all PhysFormOpening components in this building.</summary>
        public Components.PhysFormOpening[] GetOpenings()
        {
            return GetComponentsInChildren<Components.PhysFormOpening>();
        }
        
        /// <summary>Gets all PhysFormRoom components in this building.</summary>
        public PhysFormRoom[] GetRooms()
        {
            return GetComponentsInChildren<PhysFormRoom>();
        }
        
        /// <summary>Gets all PhysFormStair components in this building.</summary>
        public PhysFormStair[] GetStairs()
        {
            return GetComponentsInChildren<PhysFormStair>();
        }
        
        /// <summary>Gets rooms on a specific floor level.</summary>
        public Room[] GetRoomsOnFloor(int level)
        {
            var rooms = new List<Room>();
            foreach (var room in GetComponentsInChildren<Room>())
            {
                if (room.floorLevel == level)
                {
                    rooms.Add(room);
                }
            }
            return rooms.ToArray();
        }
        
        /// <summary>Gets walls on a specific floor level.</summary>
        public Components.PhysFormWall[] GetWallsOnFloor(int level)
        {
            var walls = new List<Components.PhysFormWall>();
            foreach (var wall in GetWalls())
            {
                if (wall.FloorLevel == level)
                {
                    walls.Add(wall);
                }
            }
            return walls.ToArray();
        }
        
        /// <summary>Gets floor slabs on a specific floor level.</summary>
        public Components.PhysFormFloor[] GetFloorsOnFloor(int level)
        {
            var floors = new List<Components.PhysFormFloor>();
            foreach (var floor in GetFloors())
            {
                if (floor.FloorLevel == level)
                {
                    floors.Add(floor);
                }
            }
            return floors.ToArray();
        }
        
        /// <summary>Gets all unique floor levels in the building.</summary>
        public int[] GetFloorLevels()
        {
            var levels = new HashSet<int>();
            
            // From building data
            foreach (var floor in buildingData.floors)
            {
                levels.Add(floor.level);
            }
            
            // From floor components
            foreach (var floor in GetFloors())
            {
                levels.Add(floor.FloorLevel);
            }
            
            // From walls
            foreach (var wall in GetWalls())
            {
                levels.Add(wall.FloorLevel);
            }
            
            // From rooms
            foreach (var room in GetComponentsInChildren<Room>())
            {
                levels.Add(room.floorLevel);
            }
            
            var sorted = new List<int>(levels);
            sorted.Sort();
            return sorted.ToArray();
        }
        
        /// <summary>Validates the building configuration.</summary>
        public List<string> Validate() => buildingData.Validate();
        
        /// <summary>Exports building data to dictionary.</summary>
        public Dictionary<string, object> ExportData() => buildingData.ToDict();
        
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!showFloorBounds) return;
            
            // Draw building bounding box
            var bounds = buildingData.BoundingBox();
            if (bounds.size != Vector3.zero)
            {
                Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.3f);
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
            
            // Draw floor elevations
            Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            foreach (var floor in buildingData.floors)
            {
                var floorBounds = floor.BoundingBox();
                if (floorBounds.size != Vector3.zero)
                {
                    Vector3 center = new Vector3(floorBounds.center.x, floor.elevation, floorBounds.center.z);
                    Vector3 size = new Vector3(floorBounds.size.x, 0.01f, floorBounds.size.z);
                    Gizmos.DrawCube(center, size);
                }
            }
            
            // Draw labels
            if (showRoomLabels)
            {
                foreach (var room in buildingData.GetAllRooms())
                {
                    UnityEditor.Handles.Label(room.Centroid(), room.name);
                }
            }
        }
#endif
    }
}
