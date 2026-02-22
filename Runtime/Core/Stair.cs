using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhysForm.BuildingModeler.Core
{
    /// <summary>
    /// Types of stairs by configuration.
    /// </summary>
    public enum StairType
    {
        Straight,
        LShaped,
        UShaped,
        Winder,      // L-shape with pie-shaped steps at turn
        Spiral,
        Curved,
        Scissor      // Two interlocking flights
    }
    
    /// <summary>
    /// Common stair materials.
    /// </summary>
    public enum StairMaterial
    {
        Concrete,
        Wood,
        Steel,
        Glass,
        Stone
    }
    
    /// <summary>
    /// Which side(s) have handrails.
    /// </summary>
    public enum HandrailSide
    {
        Left,
        Right,
        Both,
        None
    }
    
    /// <summary>
    /// A single flight (run) of stairs between landings.
    /// </summary>
    [Serializable]
    public class StairFlight
    {
        [Tooltip("Number of risers in this flight")]
        public int numRisers = 12;
        
        [Tooltip("Direction of travel in degrees (0 = +X, 90 = +Z)")]
        public float direction;
        
        [Tooltip("Starting point of this flight")]
        public Vector3 startPosition;
        
        public StairFlight() { }
        
        public StairFlight(int risers, float dir, Vector3 start)
        {
            numRisers = risers;
            direction = dir;
            startPosition = start;
        }
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["num_risers"] = numRisers,
                ["direction"] = direction,
                ["start_position"] = new float[] { startPosition.x, startPosition.y, startPosition.z }
            };
        }
    }
    
    /// <summary>
    /// A landing platform between stair flights.
    /// </summary>
    [Serializable]
    public class Landing
    {
        [Tooltip("Landing width in meters")]
        public float width = 1.2f;
        
        [Tooltip("Landing depth in meters")]
        public float depth = 1.2f;
        
        [Tooltip("Position of landing corner")]
        public Vector3 position;
        
        [Tooltip("Height from reference floor")]
        public float elevation;
        
        public Landing() { }
        
        public Landing(float w, float d, Vector3 pos, float elev)
        {
            width = w;
            depth = d;
            position = pos;
            elevation = elev;
        }
        
        /// <summary>Calculates landing area.</summary>
        public float Area() => width * depth;
        
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["width"] = width,
                ["depth"] = depth,
                ["position"] = new float[] { position.x, position.y, position.z },
                ["elevation"] = elevation
            };
        }
    }
    
    /// <summary>
    /// A stair connecting two floors.
    /// 
    /// Stairs are defined by their type, dimensions, and the floors they connect.
    /// Geometry is computed from these parameters following IBC building code.
    /// </summary>
    [Serializable]
    public class Stair
    {
        [Header("Identification")]
        [Tooltip("Unique identifier for this stair")]
        public string id;
        
        [Header("Floor Connections")]
        [Tooltip("Floor level where stair starts (bottom)")]
        public int startFloor;
        
        [Tooltip("Floor level where stair ends (top)")]
        public int endFloor = 1;
        
        [Header("Configuration")]
        [Tooltip("Stair configuration type")]
        public StairType stairType = StairType.Straight;
        
        [Tooltip("Primary stair material")]
        public StairMaterial material = StairMaterial.Concrete;
        
        [Header("Dimensions")]
        [Tooltip("Stair width in meters (clear width between walls/rails)")]
        [Range(0.9f, 3.0f)]
        public float width = 1.0f;
        
        [Tooltip("Horizontal depth of each step in meters")]
        [Range(0.25f, 0.35f)]
        public float treadDepth = 0.28f;
        
        [Tooltip("Vertical height of each step in meters")]
        [Range(0.10f, 0.20f)]
        public float riserHeight = 0.18f;
        
        [Header("Position")]
        [Tooltip("Starting position (bottom of first riser)")]
        public Vector3 position;
        
        [Tooltip("Rotation angle in degrees (direction of ascent)")]
        public float rotation;
        
        [Header("Flights & Landings")]
        [Tooltip("List of stair flights")]
        public List<StairFlight> flights = new List<StairFlight>();
        
        [Tooltip("List of intermediate landings")]
        public List<Landing> landings = new List<Landing>();
        
        [Header("Handrails")]
        [Tooltip("Which sides have handrails")]
        public HandrailSide handrailSide = HandrailSide.Both;
        
        [Tooltip("Handrail height above nosing in meters")]
        [Range(0.86f, 0.96f)]
        public float handrailHeight = 0.9f;
        
        [Tooltip("Tread nosing overhang in meters")]
        public float nosingDepth = 0.025f;
        
        [Header("Safety")]
        [Tooltip("Whether stair is in an enclosed stairwell")]
        public bool isEnclosed;
        
        [Tooltip("Whether this is a fire escape stair")]
        public bool isFireStair;
        
        [Tooltip("Minimum headroom clearance in meters")]
        [Range(2.0f, 3.0f)]
        public float headroom = 2.0f;
        
        [Header("Physics")]
        [Tooltip("Physics properties of the stair")]
        public PhysicsProperties physics;
        
        [TextArea(1, 3)]
        public string notes;
        
        public Stair()
        {
            id = Guid.NewGuid().ToString();
            physics = PhysicsProperties.Concrete();
        }
        
        /// <summary>Gets the total number of risers.</summary>
        public int NumRisers
        {
            get
            {
                if (flights.Count > 0)
                    return flights.ConvertAll(f => f.numRisers).Aggregate((a, b) => a + b);
                return 14; // Default for ~2.5m floor height
            }
        }
        
        /// <summary>Gets the number of treads (one less than risers).</summary>
        public int NumTreads => Mathf.Max(0, NumRisers - 1);
        
        /// <summary>Calculates total vertical rise in meters.</summary>
        public float TotalRise => NumRisers * riserHeight;
        
        /// <summary>Calculates total horizontal run in meters.</summary>
        public float TotalRun => NumTreads * treadDepth;
        
        /// <summary>Calculates stair slope angle in degrees.</summary>
        public float SlopeAngle
        {
            get
            {
                if (treadDepth == 0) return 90f;
                return Mathf.Atan(riserHeight / treadDepth) * Mathf.Rad2Deg;
            }
        }
        
        /// <summary>Calculates stringer length (hypotenuse) in meters.</summary>
        public float StringerLength => Mathf.Sqrt(TotalRise * TotalRise + TotalRun * TotalRun);
        
        /// <summary>Calculates floor area footprint of stair.</summary>
        public float FootprintArea
        {
            get
            {
                float baseArea = TotalRun * width;
                float landingArea = 0f;
                foreach (var landing in landings)
                    landingArea += landing.Area();
                return baseArea + landingArea;
            }
        }
        
        /// <summary>Validates stair geometry against IBC building code requirements.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            
            // Floor validation
            if (startFloor >= endFloor)
                errors.Add("start_floor must be less than end_floor");
            
            // Dimension validation (IBC requirements)
            if (width < 0.9f)
                errors.Add("Stair width must be >= 0.9m (IBC minimum)");
            if (treadDepth < 0.25f)
                errors.Add("Tread depth must be >= 0.25m (IBC minimum 10\")");
            if (treadDepth > 0.35f)
                errors.Add("Tread depth > 0.35m may be uncomfortable");
            if (riserHeight < 0.10f)
                errors.Add("Riser height must be >= 0.10m (4\")");
            if (riserHeight > 0.20f)
                errors.Add("Riser height must be <= 0.20m (IBC max 7.75\")");
            
            // Riser/tread relationship (comfort formula: 2R + T = 600-650mm)
            float comfort = 2 * riserHeight + treadDepth;
            if (comfort < 0.60f || comfort > 0.65f)
                errors.Add($"Riser/tread ratio may be uncomfortable (2R + T = {comfort:F3}m, ideal 0.60-0.65m)");
            
            // Headroom
            if (headroom < 2.0f)
                errors.Add("Headroom must be >= 2.0m (IBC minimum 6'8\")");
            
            // Handrail
            if (handrailHeight < 0.86f || handrailHeight > 0.96f)
                errors.Add("Handrail height should be 0.86-0.96m (34-38\")");
            
            // Physics validation
            if (physics != null)
                errors.AddRange(physics.Validate());
            
            return errors;
        }
        
        /// <summary>Checks if stair is valid.</summary>
        public bool IsValid => Validate().Count == 0;
        
        /// <summary>Calculates bounding box for the stair.</summary>
        public Bounds BoundingBox()
        {
            float rad = rotation * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rad);
            float sinR = Mathf.Sin(rad);
            
            float run = TotalRun;
            float rise = TotalRise;
            
            var corners = new Vector3[]
            {
                position,
                new Vector3(
                    position.x + run * cosR,
                    position.y,
                    position.z + run * sinR
                ),
                new Vector3(
                    position.x + run * cosR - width * sinR,
                    position.y + rise,
                    position.z + run * sinR + width * cosR
                ),
                new Vector3(
                    position.x - width * sinR,
                    position.y + rise,
                    position.z + width * cosR
                )
            };
            
            var bounds = new Bounds(corners[0], Vector3.zero);
            foreach (var c in corners)
                bounds.Encapsulate(c);
            
            return bounds;
        }
        
        /// <summary>Gets position and elevation of each step.</summary>
        public List<(Vector3 position, float elevation)> GetStepPositions()
        {
            var steps = new List<(Vector3, float)>();
            float rad = rotation * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rad);
            float sinR = Mathf.Sin(rad);
            
            for (int i = 0; i < NumTreads; i++)
            {
                float dist = i * treadDepth;
                float elev = (i + 1) * riserHeight;
                var pos = new Vector3(
                    position.x + dist * cosR,
                    position.y + elev,
                    position.z + dist * sinR
                );
                steps.Add((pos, elev));
            }
            
            return steps;
        }
        
        /// <summary>Serializes to dictionary for JSON export.</summary>
        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["id"] = id,
                ["start_floor"] = startFloor,
                ["end_floor"] = endFloor,
                ["stair_type"] = stairType.ToString().ToLower(),
                ["material"] = material.ToString().ToLower(),
                ["width"] = width,
                ["tread_depth"] = treadDepth,
                ["riser_height"] = riserHeight,
                ["position"] = new float[] { position.x, position.y, position.z },
                ["rotation"] = rotation,
                ["flights"] = flights.ConvertAll(f => f.ToDict()),
                ["landings"] = landings.ConvertAll(l => l.ToDict()),
                ["handrail_side"] = handrailSide.ToString().ToLower(),
                ["handrail_height"] = handrailHeight,
                ["nosing_depth"] = nosingDepth,
                ["is_enclosed"] = isEnclosed,
                ["is_fire_stair"] = isFireStair,
                ["headroom"] = headroom,
                ["physics"] = physics?.ToDict(),
                ["notes"] = notes
            };
        }
        
        /// <summary>
        /// Creates a straight stair between two floors.
        /// Calculates appropriate riser height based on floor-to-floor height.
        /// </summary>
        public static Stair CreateStraight(
            int startFloor,
            int endFloor,
            float floorHeight,
            float width = 1.0f,
            Vector3? position = null,
            float rotation = 0f,
            StairMaterial material = StairMaterial.Concrete)
        {
            var pos = position ?? Vector3.zero;
            
            float totalRise = floorHeight * (endFloor - startFloor);
            float targetRiser = 0.175f; // ~7" ideal
            int numRisers = Mathf.RoundToInt(totalRise / targetRiser);
            float actualRiser = totalRise / numRisers;
            
            var stair = new Stair
            {
                startFloor = startFloor,
                endFloor = endFloor,
                stairType = StairType.Straight,
                material = material,
                width = width,
                treadDepth = 0.28f,
                riserHeight = actualRiser,
                position = pos,
                rotation = rotation,
                flights = new List<StairFlight>
                {
                    new StairFlight(numRisers, rotation, pos)
                }
            };
            
            // Set physics based on material
            stair.physics = material switch
            {
                StairMaterial.Concrete => PhysicsProperties.Concrete(),
                StairMaterial.Wood => PhysicsProperties.Wood(),
                StairMaterial.Steel => PhysicsProperties.Steel(),
                _ => PhysicsProperties.Concrete()
            };
            
            return stair;
        }
        
        /// <summary>
        /// Creates an L-shaped stair with landing.
        /// </summary>
        public static Stair CreateLShaped(
            int startFloor,
            int endFloor,
            float floorHeight,
            float width = 1.0f,
            Vector3? position = null,
            float rotation = 0f,
            bool turnLeft = true,
            StairMaterial material = StairMaterial.Concrete)
        {
            var pos = position ?? Vector3.zero;
            
            float totalRise = floorHeight * (endFloor - startFloor);
            float targetRiser = 0.175f;
            int numRisers = Mathf.RoundToInt(totalRise / targetRiser);
            float actualRiser = totalRise / numRisers;
            
            int risersPerFlight = numRisers / 2;
            int remainder = numRisers % 2;
            
            float turnAngle = turnLeft ? -90f : 90f;
            
            // Calculate landing position
            float rad = rotation * Mathf.Deg2Rad;
            float landingElev = risersPerFlight * actualRiser;
            var landingPos = new Vector3(
                pos.x + (risersPerFlight - 1) * 0.28f * Mathf.Cos(rad),
                pos.y + landingElev,
                pos.z + (risersPerFlight - 1) * 0.28f * Mathf.Sin(rad)
            );
            
            var stair = new Stair
            {
                startFloor = startFloor,
                endFloor = endFloor,
                stairType = StairType.LShaped,
                material = material,
                width = width,
                treadDepth = 0.28f,
                riserHeight = actualRiser,
                position = pos,
                rotation = rotation,
                flights = new List<StairFlight>
                {
                    new StairFlight(risersPerFlight, rotation, pos),
                    new StairFlight(risersPerFlight + remainder, rotation + turnAngle, landingPos)
                },
                landings = new List<Landing>
                {
                    new Landing(width, width, landingPos, landingElev)
                }
            };
            
            stair.physics = material switch
            {
                StairMaterial.Concrete => PhysicsProperties.Concrete(),
                StairMaterial.Wood => PhysicsProperties.Wood(),
                StairMaterial.Steel => PhysicsProperties.Steel(),
                _ => PhysicsProperties.Concrete()
            };
            
            return stair;
        }
    }
    
    /// <summary>
    /// MonoBehaviour component for stairs in the scene hierarchy.
    /// </summary>
    [AddComponentMenu("PhysForm/Stair")]
    public class PhysFormStair : MonoBehaviour
    {
        [Header("Stair Data")]
        public Stair stairData = new Stair();
        
        [Header("References")]
        public MaterialLibrary materialLibrary;
        
        // Cached mesh references
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private MeshCollider _meshCollider;
        
        /// <summary>Gets the total number of risers.</summary>
        public int NumRisers => stairData.NumRisers;
        
        /// <summary>Gets the total rise.</summary>
        public float TotalRise => stairData.TotalRise;
        
        /// <summary>Gets the total run.</summary>
        public float TotalRun => stairData.TotalRun;
        
        private void Reset()
        {
            stairData = new Stair();
        }
        
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(stairData.id))
            {
                stairData.id = Guid.NewGuid().ToString();
            }
        }
        
        /// <summary>Regenerates the stair mesh.</summary>
        public void RegenerateMesh()
        {
            if (_meshFilter == null)
                _meshFilter = GetComponent<MeshFilter>() ?? gameObject.AddComponent<MeshFilter>();
            if (_meshRenderer == null)
                _meshRenderer = GetComponent<MeshRenderer>() ?? gameObject.AddComponent<MeshRenderer>();
            
            var mesh = GenerateStairMesh();
            _meshFilter.sharedMesh = mesh;
            
            if (_meshCollider == null)
                _meshCollider = GetComponent<MeshCollider>();
            if (_meshCollider != null)
                _meshCollider.sharedMesh = mesh;
        }
        
        private Mesh GenerateStairMesh()
        {
            var mesh = new Mesh { name = $"Stair_{stairData.id.Substring(0, 8)}" };
            
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            
            float rad = stairData.rotation * Mathf.Deg2Rad;
            Vector3 forward = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
            Vector3 right = new Vector3(-Mathf.Sin(rad), 0, Mathf.Cos(rad));
            
            // Generate each step
            for (int i = 0; i < stairData.NumTreads; i++)
            {
                float y = i * stairData.riserHeight;
                float z = i * stairData.treadDepth;
                
                // Tread (horizontal surface)
                int baseIdx = vertices.Count;
                
                Vector3 treadBL = forward * z + Vector3.up * (y + stairData.riserHeight);
                Vector3 treadBR = treadBL + right * stairData.width;
                Vector3 treadFL = treadBL + forward * stairData.treadDepth;
                Vector3 treadFR = treadFL + right * stairData.width;
                
                vertices.Add(treadBL);
                vertices.Add(treadBR);
                vertices.Add(treadFR);
                vertices.Add(treadFL);
                
                // Top face
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 1);
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 3);
                triangles.Add(baseIdx + 2);
                
                // Riser (vertical face)
                baseIdx = vertices.Count;
                
                Vector3 riserBL = forward * z + Vector3.up * y;
                Vector3 riserBR = riserBL + right * stairData.width;
                Vector3 riserTL = riserBL + Vector3.up * stairData.riserHeight;
                Vector3 riserTR = riserTL + right * stairData.width;
                
                vertices.Add(riserBL);
                vertices.Add(riserBR);
                vertices.Add(riserTR);
                vertices.Add(riserTL);
                
                // Front face
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 1);
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 3);
                triangles.Add(baseIdx + 2);
                
                // UVs
                for (int j = 0; j < 8; j++)
                {
                    uvs.Add(new Vector2(vertices[vertices.Count - 8 + j].x, vertices[vertices.Count - 8 + j].z));
                }
            }
            
            // Transform to local space
            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] = transform.InverseTransformPoint(stairData.position + vertices[i]);
            }
            
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            return mesh;
        }
        
        /// <summary>Validates the stair configuration.</summary>
        public List<string> Validate() => stairData.Validate();
        
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Draw step positions
            Gizmos.color = Color.cyan;
            
            foreach (var (pos, elev) in stairData.GetStepPositions())
            {
                Gizmos.DrawWireCube(pos, new Vector3(stairData.width, 0.05f, stairData.treadDepth));
            }
            
            // Draw bounding box
            Gizmos.color = Color.yellow;
            var bounds = stairData.BoundingBox();
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            
            // Draw direction
            Gizmos.color = Color.green;
            float rad = stairData.rotation * Mathf.Deg2Rad;
            Gizmos.DrawRay(stairData.position, new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad)) * 2);
        }
#endif
    }
}
