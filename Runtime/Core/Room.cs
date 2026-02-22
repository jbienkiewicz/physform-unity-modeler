using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Standard room types for classification.
    /// </summary>
    public enum RoomType
    {
        Office,
        Conference,
        Corridor,
        Lobby,
        Bathroom,
        Kitchen,
        Storage,
        Mechanical,
        Electrical,
        DataCenter,
        Laboratory,
        CleanRoom,
        Warehouse,
        Retail,
        Residential,
        Bedroom,
        LivingRoom,
        Stairwell,
        Elevator,
        Custom
    }
    
    /// <summary>
    /// A horizontal slab element (floor or ceiling).
    /// </summary>
    [Serializable]
    public class Slab
    {
        [Tooltip("Unique identifier for this slab")]
        public string id;
        
        [Tooltip("Boundary polygon vertices (XZ plane, local space)")]
        public List<Vector2> polygon = new List<Vector2>();
        
        [Tooltip("Z elevation of slab top surface (meters)")]
        public float elevation;
        
        [Tooltip("Slab thickness (meters)")]
        public float thickness = 0.2f;
        
        [Tooltip("Whether this is a floor (true) or ceiling (false)")]
        public bool isFloor = true;
        
        [Tooltip("Material ID for the slab")]
        public string materialId = "concrete_normal";
        
        [Tooltip("Physics properties of this slab")]
        public PhysicsProperties physics;
        
        [Header("Raised Floor / Drop Ceiling")]
        [Tooltip("Whether there's a raised access floor")]
        public bool hasRaisedFloor;
        
        [Tooltip("Height of raised floor void (meters)")]
        public float raisedFloorHeight;
        
        [Tooltip("Whether there's a dropped ceiling")]
        public bool hasDropCeiling;
        
        [Tooltip("Height of ceiling plenum (meters)")]
        public float dropCeilingHeight;
        
        [TextArea(1, 3)]
        public string notes;
        
        public Slab()
        {
            id = Guid.NewGuid().ToString();
            physics = PhysicsProperties.Concrete();
        }
        
        /// <summary>Calculates slab area in square meters.</summary>
        public float Area()
        {
            if (polygon.Count < 3) return 0f;
            
            // Shoelace formula
            float area = 0f;
            int n = polygon.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += polygon[i].x * polygon[j].y;
                area -= polygon[j].x * polygon[i].y;
            }
            return Mathf.Abs(area) / 2f;
        }
        
        /// <summary>Calculates slab volume in cubic meters.</summary>
        public float Volume() => Area() * thickness;
        
        /// <summary>Validates slab geometry.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            if (polygon.Count < 3)
                errors.Add("Slab polygon must have at least 3 points");
            if (thickness <= 0)
                errors.Add("Slab thickness must be > 0");
            if (hasRaisedFloor && raisedFloorHeight <= 0)
                errors.Add("Raised floor height must be > 0 if has raised floor");
            if (hasDropCeiling && dropCeilingHeight <= 0)
                errors.Add("Drop ceiling height must be > 0 if has drop ceiling");
            
            if (physics != null)
                errors.AddRange(physics.Validate());
            
            return errors;
        }
        
        /// <summary>Serializes to dictionary for JSON export.</summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["polygon"] = polygon.ConvertAll(p => new float[] { p.x, p.y }),
                ["elevation"] = elevation,
                ["thickness"] = thickness,
                ["is_floor"] = isFloor,
                ["material_id"] = materialId,
                ["physics"] = physics?.ToDict(),
                ["has_raised_floor"] = hasRaisedFloor,
                ["raised_floor_height"] = raisedFloorHeight,
                ["has_drop_ceiling"] = hasDropCeiling,
                ["drop_ceiling_height"] = dropCeilingHeight,
                ["notes"] = notes
            };
        }
    }
    
    /// <summary>
    /// A room defined by boundary walls.
    /// 
    /// Rooms are bounded spaces within a floor, defined by:
    /// - A polygon boundary (for area calculations)
    /// - References to walls that enclose the space
    /// - Optional floor and ceiling slabs
    /// </summary>
    [Serializable]
    public class Room
    {
        [Header("Identification")]
        [Tooltip("Unique identifier for this room")]
        public string id;
        
        [Tooltip("Room name/number")]
        public string name;
        
        [Tooltip("Room type classification")]
        public RoomType roomType = RoomType.Office;
        
        [Header("Geometry")]
        [Tooltip("Boundary polygon vertices (XZ plane, local space)")]
        public List<Vector3> polygon = new List<Vector3>();
        
        [Tooltip("Wall IDs that bound this room")]
        public List<string> wallIds = new List<string>();
        
        [Tooltip("Room height (floor to ceiling) in meters")]
        public float height = 2.7f;
        
        [Tooltip("Floor elevation relative to building origin")]
        public float elevation;
        
        [Header("Slabs")]
        [Tooltip("Floor slab for this room")]
        public Slab floorSlab;
        
        [Tooltip("Ceiling slab for this room")]
        public Slab ceilingSlab;
        
        [Header("Environmental")]
        [Tooltip("Design occupancy (number of people)")]
        public int occupancyLoad;
        
        [Tooltip("Target lighting level in lux")]
        public float lightingLevel = 500f;
        
        [Tooltip("Target temperature in Celsius")]
        public float temperatureSetpoint = 22f;
        
        [Tooltip("Target relative humidity (0-100%)")]
        [Range(0, 100)]
        public float humiditySetpoint = 50f;
        
        [Header("Pressure Control")]
        [Tooltip("Whether room is pressure-controlled")]
        public bool isPressurized;
        
        [Tooltip("Pressure vs adjacent spaces (Pa)")]
        public float pressureDifferential;
        
        [Header("Metadata")]
        [Tooltip("Custom tags for filtering/grouping")]
        public List<string> tags = new List<string>();
        
        [TextArea(1, 4)]
        public string notes;
        
        public Room()
        {
            id = Guid.NewGuid().ToString();
        }
        
        /// <summary>Calculates room floor area in square meters using shoelace formula.</summary>
        public float FloorArea()
        {
            if (polygon.Count < 3) return 0f;
            
            float area = 0f;
            int n = polygon.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += polygon[i].x * polygon[j].z;
                area -= polygon[j].x * polygon[i].z;
            }
            return Mathf.Abs(area) / 2f;
        }
        
        /// <summary>Calculates room volume in cubic meters.</summary>
        public float Volume() => FloorArea() * height;
        
        /// <summary>Calculates room perimeter in meters.</summary>
        public float Perimeter()
        {
            if (polygon.Count < 2) return 0f;
            
            float total = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                int j = (i + 1) % polygon.Count;
                total += Vector3.Distance(polygon[i], polygon[j]);
            }
            return total;
        }
        
        /// <summary>Calculates room centroid.</summary>
        public Vector3 Centroid()
        {
            if (polygon.Count == 0) return Vector3.zero;
            
            float cx = 0, cz = 0;
            foreach (var p in polygon)
            {
                cx += p.x;
                cz += p.z;
            }
            return new Vector3(cx / polygon.Count, elevation + height / 2f, cz / polygon.Count);
        }
        
        /// <summary>Calculates bounding box for the room.</summary>
        public Bounds BoundingBox()
        {
            if (polygon.Count == 0) return new Bounds();
            
            Vector3 min = new Vector3(float.MaxValue, elevation, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, elevation + height, float.MinValue);
            
            foreach (var p in polygon)
            {
                min.x = Mathf.Min(min.x, p.x);
                min.z = Mathf.Min(min.z, p.z);
                max.x = Mathf.Max(max.x, p.x);
                max.z = Mathf.Max(max.z, p.z);
            }
            
            var center = (min + max) / 2f;
            var size = max - min;
            return new Bounds(center, size);
        }
        
        /// <summary>Validates room configuration.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            if (string.IsNullOrEmpty(name))
                errors.Add("Room must have a name");
            if (polygon.Count < 3)
                errors.Add("Room polygon must have at least 3 points");
            if (height <= 0)
                errors.Add("Room height must be > 0");
            
            if (temperatureSetpoint < -40 || temperatureSetpoint > 60)
                errors.Add("Temperature setpoint seems unrealistic");
            if (humiditySetpoint < 0 || humiditySetpoint > 100)
                errors.Add("Humidity must be 0-100%");
            
            if (floorSlab != null)
                errors.AddRange(floorSlab.Validate());
            if (ceilingSlab != null)
                errors.AddRange(ceilingSlab.Validate());
            
            return errors;
        }
        
        /// <summary>Checks if room is valid.</summary>
        public bool IsValid => Validate().Count == 0;
        
        /// <summary>Serializes to dictionary for JSON export.</summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["name"] = name,
                ["room_type"] = roomType.ToString().ToLower(),
                ["polygon"] = polygon.ConvertAll(p => new float[] { p.x, p.y, p.z }),
                ["wall_ids"] = wallIds,
                ["height"] = height,
                ["elevation"] = elevation,
                ["floor_slab"] = floorSlab?.ToDict(),
                ["ceiling_slab"] = ceilingSlab?.ToDict(),
                ["occupancy_load"] = occupancyLoad,
                ["lighting_level"] = lightingLevel,
                ["temperature_setpoint"] = temperatureSetpoint,
                ["humidity_setpoint"] = humiditySetpoint,
                ["is_pressurized"] = isPressurized,
                ["pressure_differential"] = pressureDifferential,
                ["tags"] = tags,
                ["notes"] = notes
            };
        }
        
        /// <summary>Creates a simple rectangular room.</summary>
        public static Room CreateRectangular(
            string name,
            RoomType type,
            float width,
            float depth,
            float height,
            Vector3 origin)
        {
            var room = new Room
            {
                name = name,
                roomType = type,
                height = height,
                elevation = origin.y,
                polygon = new List<Vector3>
                {
                    new Vector3(origin.x, origin.y, origin.z),
                    new Vector3(origin.x + width, origin.y, origin.z),
                    new Vector3(origin.x + width, origin.y, origin.z + depth),
                    new Vector3(origin.x, origin.y, origin.z + depth)
                }
            };
            return room;
        }
    }
    
    /// <summary>
    /// MonoBehaviour component for rooms in the scene hierarchy.
    /// </summary>
    [AddComponentMenu("PhysForm/Room")]
    public class PhysFormRoom : MonoBehaviour
    {
        [Header("Room Data")]
        public Room roomData = new Room();
        
        [Header("References")]
        [Tooltip("Material library reference")]
        public MaterialLibrary materialLibrary;
        
        // Cached mesh references
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        
        /// <summary>Gets or sets the room name.</summary>
        public string RoomName
        {
            get => roomData.name;
            set => roomData.name = value;
        }
        
        /// <summary>Gets or sets the room type.</summary>
        public RoomType RoomType
        {
            get => roomData.roomType;
            set => roomData.roomType = value;
        }
        
        /// <summary>Gets the room floor area.</summary>
        public float FloorArea => roomData.FloorArea();
        
        /// <summary>Gets the room volume.</summary>
        public float Volume => roomData.Volume();
        
        private void Reset()
        {
            roomData = new Room
            {
                name = gameObject.name
            };
        }
        
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(roomData.id))
            {
                roomData.id = Guid.NewGuid().ToString();
            }
        }
        
        /// <summary>Sets the room boundary polygon from a list of points.</summary>
        public void SetPolygon(List<Vector3> points)
        {
            roomData.polygon = new List<Vector3>(points);
            RegenerateMesh();
        }
        
        /// <summary>Regenerates the room floor visualization mesh.</summary>
        public void RegenerateMesh()
        {
            if (roomData.polygon.Count < 3) return;
            
            if (_meshFilter == null)
                _meshFilter = GetComponent<MeshFilter>() ?? gameObject.AddComponent<MeshFilter>();
            if (_meshRenderer == null)
                _meshRenderer = GetComponent<MeshRenderer>() ?? gameObject.AddComponent<MeshRenderer>();
            
            var mesh = new Mesh { name = $"Room_{roomData.name}" };
            
            // Create floor polygon mesh
            var vertices = new Vector3[roomData.polygon.Count];
            var uvs = new Vector2[roomData.polygon.Count];
            
            for (int i = 0; i < roomData.polygon.Count; i++)
            {
                vertices[i] = transform.InverseTransformPoint(roomData.polygon[i]);
                uvs[i] = new Vector2(vertices[i].x, vertices[i].z);
            }
            
            // Simple fan triangulation (works for convex polygons)
            var triangles = new List<int>();
            for (int i = 1; i < roomData.polygon.Count - 1; i++)
            {
                triangles.Add(0);
                triangles.Add(i);
                triangles.Add(i + 1);
            }
            
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            _meshFilter.sharedMesh = mesh;
        }
        
        /// <summary>Validates the room configuration.</summary>
        public List<string> Validate() => roomData.Validate();
        
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (roomData.polygon.Count < 3) return;
            
            // Draw room outline
            Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.8f);
            for (int i = 0; i < roomData.polygon.Count; i++)
            {
                int j = (i + 1) % roomData.polygon.Count;
                
                // Floor edge
                Gizmos.DrawLine(roomData.polygon[i], roomData.polygon[j]);
                
                // Ceiling edge
                var ci = roomData.polygon[i] + Vector3.up * roomData.height;
                var cj = roomData.polygon[j] + Vector3.up * roomData.height;
                Gizmos.DrawLine(ci, cj);
                
                // Vertical edge
                Gizmos.DrawLine(roomData.polygon[i], ci);
            }
            
            // Draw centroid marker
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(roomData.Centroid(), 0.1f);
            
            // Draw label
            UnityEditor.Handles.Label(roomData.Centroid(), 
                $"{roomData.name}\n{roomData.FloorArea():F1} m²");
        }
#endif
    }
}
