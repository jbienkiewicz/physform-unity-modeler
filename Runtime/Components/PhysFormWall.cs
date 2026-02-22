using System.Collections.Generic;
using UnityEngine;

namespace PhysForm.BuildingModeler.Components
{
    /// <summary>
    /// Component representing a wall in the building model.
    /// Stores wall geometry, openings, and structural information.
    /// </summary>
    [AddComponentMenu("PhysForm/Wall")]
    [RequireComponent(typeof(PhysFormMaterial))]
    [DisallowMultipleComponent]
    public class PhysFormWall : MonoBehaviour
    {
        [Header("Wall Geometry")]
        [Tooltip("Start point of the wall (local space)")]
        [SerializeField] private Vector3 startPoint;
        
        [Tooltip("End point of the wall (local space)")]
        [SerializeField] private Vector3 endPoint;
        
        [Tooltip("Wall height in meters")]
        [SerializeField] private float height = 2.7f;
        
        [Tooltip("Wall thickness in meters")]
        [SerializeField] private float thickness = 0.15f;
        
        [Header("Wall Properties")]
        [Tooltip("Unique identifier for this wall")]
        [SerializeField] private string wallId;
        
        [Tooltip("Wall type classification")]
        [SerializeField] private WallType wallType = WallType.Interior;
        
        [Tooltip("Is this wall load-bearing?")]
        [SerializeField] private bool isLoadBearing = false;
        
        [Tooltip("Floor level this wall is on")]
        [SerializeField] private int floorLevel = 0;
        
        [Header("Openings")]
        [Tooltip("List of openings (doors/windows) in this wall")]
        [SerializeField] private List<PhysFormOpening> openings = new List<PhysFormOpening>();
        
        [Header("Layers")]
        [Tooltip("Wall layer composition from exterior to interior")]
        [SerializeField] private List<WallLayer> layers = new List<WallLayer>();
        
        // Cached references
        private PhysFormMaterial _materialComponent;
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
        
        // Public accessors
        public Vector3 StartPoint { get => startPoint; set => startPoint = value; }
        public Vector3 EndPoint { get => endPoint; set => endPoint = value; }
        public float Height { get => height; set => height = value; }
        public float Thickness { get => thickness; set => thickness = value; }
        public int FloorLevel { get => floorLevel; set => floorLevel = value; }
        public string WallId => wallId;
        public WallType Type => wallType;
        public bool IsLoadBearing => isLoadBearing;
        public IReadOnlyList<PhysFormOpening> Openings => openings.AsReadOnly();
        public IReadOnlyList<WallLayer> Layers => layers.AsReadOnly();
        
        /// <summary>
        /// Gets the wall length in meters.
        /// </summary>
        public float Length => Vector3.Distance(startPoint, endPoint);
        
        /// <summary>
        /// Gets the wall area (without openings) in square meters.
        /// </summary>
        public float GrossArea => Length * height;
        
        /// <summary>
        /// Gets the net wall area (minus openings) in square meters.
        /// </summary>
        public float Area => NetArea;
        
        /// <summary>
        /// Gets the wall volume in cubic meters.
        /// </summary>
        public float Volume => NetArea * thickness;
        
        /// <summary>
        /// Gets the net wall area (minus openings) in square meters.
        /// </summary>
        public float NetArea
        {
            get
            {
                float openingArea = 0f;
                foreach (var opening in openings)
                {
                    if (opening != null)
                    {
                        openingArea += opening.Width * opening.Height;
                    }
                }
                return GrossArea - openingArea;
            }
        }
        
        /// <summary>
        /// Gets the wall direction vector (normalized).
        /// </summary>
        public Vector3 Direction => (endPoint - startPoint).normalized;
        
        /// <summary>
        /// Gets the wall normal vector (perpendicular to the wall).
        /// </summary>
        public Vector3 Normal => Vector3.Cross(Direction, Vector3.up).normalized;
        
        private void Awake()
        {
            CacheComponents();
        }
        
        private void CacheComponents()
        {
            _materialComponent = GetComponent<PhysFormMaterial>();
            _meshFilter = GetComponent<MeshFilter>();
            _meshCollider = GetComponent<MeshCollider>();
        }
        
        /// <summary>
        /// Sets the wall geometry.
        /// </summary>
        public void SetGeometry(Vector3 start, Vector3 end, float wallHeight, float wallThickness)
        {
            startPoint = start;
            endPoint = end;
            height = wallHeight;
            thickness = wallThickness;
            
            RegenerateMesh();
        }
        
        /// <summary>
        /// Adds an opening to this wall.
        /// </summary>
        public bool AddOpening(PhysFormOpening opening)
        {
            if (opening == null) return false;
            
            // Validate opening position
            if (!ValidateOpeningPosition(opening))
            {
                Debug.LogWarning($"[PhysForm] Opening position invalid for wall {wallId}");
                return false;
            }
            
            // Check for overlaps
            if (CheckOpeningOverlap(opening))
            {
                Debug.LogWarning($"[PhysForm] Opening overlaps with existing opening in wall {wallId}");
                return false;
            }
            
            openings.Add(opening);
            opening.transform.SetParent(transform);
            opening.SetParentWall(this);
            
            RegenerateMesh();
            return true;
        }
        
        /// <summary>
        /// Removes an opening from this wall.
        /// </summary>
        public bool RemoveOpening(PhysFormOpening opening)
        {
            if (opening == null) return false;
            
            bool removed = openings.Remove(opening);
            if (removed)
            {
                opening.transform.SetParent(null);
                RegenerateMesh();
            }
            return removed;
        }
        
        /// <summary>
        /// Validates that an opening fits within the wall bounds.
        /// </summary>
        public bool ValidateOpeningPosition(PhysFormOpening opening)
        {
            if (opening == null) return false;
            
            float posAlongWall = opening.PositionAlongWall;
            float halfWidth = opening.Width / 2f;
            
            // Check horizontal bounds
            if (posAlongWall - halfWidth < 0 || posAlongWall + halfWidth > Length)
                return false;
            
            // Check vertical bounds
            float bottom = opening.HeightFromFloor;
            float top = bottom + opening.Height;
            
            if (bottom < 0 || top > height)
                return false;
            
            return true;
        }
        
        /// <summary>
        /// Checks if an opening overlaps with existing openings.
        /// </summary>
        public bool CheckOpeningOverlap(PhysFormOpening newOpening)
        {
            foreach (var existing in openings)
            {
                if (existing == newOpening) continue;
                
                // Check horizontal overlap
                float newLeft = newOpening.PositionAlongWall - newOpening.Width / 2f;
                float newRight = newOpening.PositionAlongWall + newOpening.Width / 2f;
                float existLeft = existing.PositionAlongWall - existing.Width / 2f;
                float existRight = existing.PositionAlongWall + existing.Width / 2f;
                
                bool hOverlap = newLeft < existRight && newRight > existLeft;
                
                // Check vertical overlap
                float newBottom = newOpening.HeightFromFloor;
                float newTop = newBottom + newOpening.Height;
                float existBottom = existing.HeightFromFloor;
                float existTop = existBottom + existing.Height;
                
                bool vOverlap = newBottom < existTop && newTop > existBottom;
                
                if (hOverlap && vOverlap)
                    return true;
            }
            return false;
        }
        
        /// <summary>
        /// Regenerates the wall mesh including openings.
        /// </summary>
        public void RegenerateMesh()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
                if (_meshFilter == null)
                {
                    _meshFilter = gameObject.AddComponent<MeshFilter>();
                }
            }
            
            Mesh mesh = GenerateWallMesh();
            _meshFilter.sharedMesh = mesh;
            
            // Update collider
            if (_meshCollider == null)
            {
                _meshCollider = GetComponent<MeshCollider>();
            }
            
            if (_meshCollider != null)
            {
                _meshCollider.sharedMesh = mesh;
            }
        }
        
        private Mesh GenerateWallMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = $"Wall_{wallId}";
            
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            
            // Generate base wall quad (will be extruded)
            Vector3 dir = Direction;
            Vector3 normal = Normal;
            Vector3 up = Vector3.up;
            
            // Calculate corner points
            Vector3 halfThick = normal * (thickness / 2f);
            
            // Front face vertices (exterior)
            Vector3 v0 = startPoint - halfThick;                    // Bottom-left
            Vector3 v1 = endPoint - halfThick;                      // Bottom-right
            Vector3 v2 = endPoint - halfThick + up * height;        // Top-right
            Vector3 v3 = startPoint - halfThick + up * height;      // Top-left
            
            // Back face vertices (interior)
            Vector3 v4 = startPoint + halfThick;                    // Bottom-left
            Vector3 v5 = endPoint + halfThick;                      // Bottom-right
            Vector3 v6 = endPoint + halfThick + up * height;        // Top-right
            Vector3 v7 = startPoint + halfThick + up * height;      // Top-left
            
            if (openings.Count == 0)
            {
                // Simple wall without openings
                GenerateSimpleWallMesh(v0, v1, v2, v3, v4, v5, v6, v7, vertices, triangles, uvs);
            }
            else
            {
                // Complex wall with openings - use boolean operations
                GenerateWallWithOpenings(v0, v1, v2, v3, v4, v5, v6, v7, vertices, triangles, uvs);
            }
            
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            return mesh;
        }
        
        private void GenerateSimpleWallMesh(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                            Vector3 v4, Vector3 v5, Vector3 v6, Vector3 v7,
                                            List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
        {
            int baseIndex = vertices.Count;
            
            // Add all 8 vertices
            vertices.AddRange(new[] { v0, v1, v2, v3, v4, v5, v6, v7 });
            
            // Front face (0,1,2,3)
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            // Back face (4,5,6,7) - reversed winding
            AddQuad(triangles, baseIndex + 5, baseIndex + 4, baseIndex + 7, baseIndex + 6);
            
            // Top face (3,2,6,7)
            AddQuad(triangles, baseIndex + 3, baseIndex + 2, baseIndex + 6, baseIndex + 7);
            
            // Bottom face (0,1,5,4) - reversed winding
            AddQuad(triangles, baseIndex + 1, baseIndex + 0, baseIndex + 4, baseIndex + 5);
            
            // Left face (0,3,7,4)
            AddQuad(triangles, baseIndex + 0, baseIndex + 3, baseIndex + 7, baseIndex + 4);
            
            // Right face (1,2,6,5) - reversed winding
            AddQuad(triangles, baseIndex + 2, baseIndex + 1, baseIndex + 5, baseIndex + 6);
            
            // Generate UVs based on world position
            float uScale = 1f / 2f;
            float vScale = 1f / 2f;
            
            foreach (var v in vertices.GetRange(baseIndex, 8))
            {
                uvs.Add(new Vector2(v.x * uScale, v.y * vScale));
            }
        }
        
        private void GenerateWallWithOpenings(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                              Vector3 v4, Vector3 v5, Vector3 v6, Vector3 v7,
                                              List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
        {
            // For walls with openings, we generate horizontal strips
            // Each strip is either solid or has cutouts
            
            // Sort openings by position along wall
            var sortedOpenings = new List<PhysFormOpening>(openings);
            sortedOpenings.Sort((a, b) => a.PositionAlongWall.CompareTo(b.PositionAlongWall));
            
            Vector3 dir = Direction;
            Vector3 normal = Normal;
            Vector3 halfThick = normal * (thickness / 2f);
            
            // Generate front and back faces with openings
            GenerateFaceWithOpenings(startPoint - halfThick, dir, Vector3.up, 
                                     Length, height, sortedOpenings, -normal,
                                     vertices, triangles, uvs);
            
            GenerateFaceWithOpenings(startPoint + halfThick, dir, Vector3.up,
                                     Length, height, sortedOpenings, normal,
                                     vertices, triangles, uvs);
            
            // Generate side faces, top, bottom
            int baseIndex = vertices.Count;
            
            // Add end cap vertices
            vertices.AddRange(new[] { v0, v3, v7, v4 }); // Left end
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            baseIndex = vertices.Count;
            vertices.AddRange(new[] { v1, v2, v6, v5 }); // Right end
            AddQuad(triangles, baseIndex + 1, baseIndex + 0, baseIndex + 3, baseIndex + 2);
            
            // Top and bottom
            baseIndex = vertices.Count;
            vertices.AddRange(new[] { v3, v2, v6, v7 }); // Top
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            baseIndex = vertices.Count;
            vertices.AddRange(new[] { v0, v1, v5, v4 }); // Bottom
            AddQuad(triangles, baseIndex + 1, baseIndex + 0, baseIndex + 3, baseIndex + 2);
            
            // Generate opening reveals (inner faces of openings)
            foreach (var opening in sortedOpenings)
            {
                GenerateOpeningReveal(opening, dir, normal, vertices, triangles, uvs);
            }
            
            // UVs for end caps
            for (int i = vertices.Count - 16; i < vertices.Count; i++)
            {
                var v = vertices[i];
                uvs.Add(new Vector2(v.x * 0.5f, v.y * 0.5f));
            }
        }
        
        private void GenerateFaceWithOpenings(Vector3 origin, Vector3 horizontal, Vector3 vertical,
                                              float width, float height, List<PhysFormOpening> openings,
                                              Vector3 faceNormal, List<Vector3> vertices, 
                                              List<int> triangles, List<Vector2> uvs)
        {
            // Build list of horizontal segments at various heights
            var heightEvents = new SortedSet<float> { 0, height };
            
            foreach (var op in openings)
            {
                heightEvents.Add(op.HeightFromFloor);
                heightEvents.Add(op.HeightFromFloor + op.Height);
            }
            
            var heights = new List<float>(heightEvents);
            
            bool flipWinding = Vector3.Dot(faceNormal, Vector3.Cross(horizontal, vertical)) < 0;
            
            // Generate strips between each pair of heights
            for (int i = 0; i < heights.Count - 1; i++)
            {
                float yBottom = heights[i];
                float yTop = heights[i + 1];
                
                // Find openings that span this height range
                var activeOpenings = openings.FindAll(op => 
                    op.HeightFromFloor < yTop && op.HeightFromFloor + op.Height > yBottom);
                
                // Generate horizontal segments for this strip
                var xEvents = new SortedSet<float> { 0, width };
                foreach (var op in activeOpenings)
                {
                    float left = op.PositionAlongWall - op.Width / 2f;
                    float right = op.PositionAlongWall + op.Width / 2f;
                    xEvents.Add(Mathf.Max(0, left));
                    xEvents.Add(Mathf.Min(width, right));
                }
                
                var xPositions = new List<float>(xEvents);
                
                for (int j = 0; j < xPositions.Count - 1; j++)
                {
                    float xLeft = xPositions[j];
                    float xRight = xPositions[j + 1];
                    
                    // Check if this segment is blocked by any opening
                    float midX = (xLeft + xRight) / 2f;
                    float midY = (yBottom + yTop) / 2f;
                    
                    bool isBlocked = activeOpenings.Exists(op =>
                    {
                        float opLeft = op.PositionAlongWall - op.Width / 2f;
                        float opRight = op.PositionAlongWall + op.Width / 2f;
                        return midX > opLeft && midX < opRight &&
                               midY > op.HeightFromFloor && midY < op.HeightFromFloor + op.Height;
                    });
                    
                    if (!isBlocked)
                    {
                        // Generate quad for this segment
                        int baseIndex = vertices.Count;
                        
                        vertices.Add(origin + horizontal * xLeft + vertical * yBottom);
                        vertices.Add(origin + horizontal * xRight + vertical * yBottom);
                        vertices.Add(origin + horizontal * xRight + vertical * yTop);
                        vertices.Add(origin + horizontal * xLeft + vertical * yTop);
                        
                        if (flipWinding)
                        {
                            AddQuad(triangles, baseIndex + 0, baseIndex + 3, baseIndex + 2, baseIndex + 1);
                        }
                        else
                        {
                            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
                        }
                        
                        uvs.Add(new Vector2(xLeft, yBottom));
                        uvs.Add(new Vector2(xRight, yBottom));
                        uvs.Add(new Vector2(xRight, yTop));
                        uvs.Add(new Vector2(xLeft, yTop));
                    }
                }
            }
        }
        
        private void GenerateOpeningReveal(PhysFormOpening opening, Vector3 wallDir, Vector3 wallNormal,
                                           List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
        {
            Vector3 halfThick = wallNormal * (thickness / 2f);
            Vector3 up = Vector3.up;
            
            float posX = opening.PositionAlongWall;
            float halfW = opening.Width / 2f;
            float yBottom = opening.HeightFromFloor;
            float yTop = yBottom + opening.Height;
            
            // Calculate opening corner positions
            Vector3 bottomLeft = startPoint + wallDir * (posX - halfW) + up * yBottom;
            Vector3 bottomRight = startPoint + wallDir * (posX + halfW) + up * yBottom;
            Vector3 topLeft = startPoint + wallDir * (posX - halfW) + up * yTop;
            Vector3 topRight = startPoint + wallDir * (posX + halfW) + up * yTop;
            
            // Left reveal
            int baseIndex = vertices.Count;
            vertices.Add(bottomLeft - halfThick);
            vertices.Add(topLeft - halfThick);
            vertices.Add(topLeft + halfThick);
            vertices.Add(bottomLeft + halfThick);
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            // Right reveal
            baseIndex = vertices.Count;
            vertices.Add(bottomRight + halfThick);
            vertices.Add(topRight + halfThick);
            vertices.Add(topRight - halfThick);
            vertices.Add(bottomRight - halfThick);
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            // Top reveal (header)
            baseIndex = vertices.Count;
            vertices.Add(topLeft - halfThick);
            vertices.Add(topRight - halfThick);
            vertices.Add(topRight + halfThick);
            vertices.Add(topLeft + halfThick);
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            // Bottom reveal (sill)
            baseIndex = vertices.Count;
            vertices.Add(bottomLeft + halfThick);
            vertices.Add(bottomRight + halfThick);
            vertices.Add(bottomRight - halfThick);
            vertices.Add(bottomLeft - halfThick);
            AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            
            // UVs
            for (int i = vertices.Count - 16; i < vertices.Count; i++)
            {
                var v = vertices[i];
                uvs.Add(new Vector2(v.x * 0.5f, v.y * 0.5f));
            }
        }
        
        private void AddQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }
        
        /// <summary>
        /// Gets all openings (doors/windows) in this wall.
        /// </summary>
        public PhysFormOpening[] GetOpenings()
        {
            return openings.ToArray();
        }
        
        /// <summary>
        /// Generates the wall mesh. Public wrapper for RegenerateMesh.
        /// </summary>
        public void GenerateMesh()
        {
            RegenerateMesh();
        }
        
        /// <summary>
        /// Calculates the total R-value of the wall assembly.
        /// </summary>
        public float CalculateTotalRValue()
        {
            if (layers.Count == 0)
            {
                // Use primary material
                var mat = _materialComponent ?? GetComponent<PhysFormMaterial>();
                if (mat != null)
                {
                    return thickness / mat.ThermalConductivity;
                }
                return 0f;
            }
            
            float totalR = 0f;
            foreach (var layer in layers)
            {
                if (layer.material != null)
                {
                    totalR += layer.thickness / layer.material.ThermalConductivity;
                }
            }
            return totalR;
        }
        
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Draw wall outline
            Gizmos.color = Color.cyan;
            
            Vector3 halfThick = Normal * (thickness / 2f);
            Vector3 up = Vector3.up * height;
            
            // Front face
            Gizmos.DrawLine(startPoint - halfThick, endPoint - halfThick);
            Gizmos.DrawLine(startPoint - halfThick + up, endPoint - halfThick + up);
            Gizmos.DrawLine(startPoint - halfThick, startPoint - halfThick + up);
            Gizmos.DrawLine(endPoint - halfThick, endPoint - halfThick + up);
            
            // Back face
            Gizmos.DrawLine(startPoint + halfThick, endPoint + halfThick);
            Gizmos.DrawLine(startPoint + halfThick + up, endPoint + halfThick + up);
            Gizmos.DrawLine(startPoint + halfThick, startPoint + halfThick + up);
            Gizmos.DrawLine(endPoint + halfThick, endPoint + halfThick + up);
            
            // Draw openings
            Gizmos.color = Color.yellow;
            foreach (var opening in openings)
            {
                if (opening == null) continue;
                
                float posX = opening.PositionAlongWall;
                float halfW = opening.Width / 2f;
                
                Vector3 center = startPoint + Direction * posX + 
                                 Vector3.up * (opening.HeightFromFloor + opening.Height / 2f);
                
                Gizmos.DrawWireCube(center, 
                    new Vector3(opening.Width, opening.Height, thickness + 0.02f));
            }
        }
#endif
    }
    
    /// <summary>
    /// Wall type classification.
    /// </summary>
    public enum WallType
    {
        Exterior,
        Interior,
        Partition,
        Curtain,
        Foundation,
        Retaining,
        Parapet
    }
    
    /// <summary>
    /// Represents a single layer in a multi-layer wall assembly.
    /// </summary>
    [System.Serializable]
    public class WallLayer
    {
        public string name;
        public PhysFormMaterial material;
        public float thickness;
        
        public WallLayer(string name, PhysFormMaterial mat, float thickness)
        {
            this.name = name;
            this.material = mat;
            this.thickness = thickness;
        }
    }
}
