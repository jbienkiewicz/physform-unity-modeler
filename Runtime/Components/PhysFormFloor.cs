using System.Collections.Generic;
using UnityEngine;

namespace PhysForm.BuildingModeler.Components
{
    /// <summary>
    /// Component representing a floor or ceiling in the building model.
    /// Supports arbitrary polygon shapes with holes.
    /// </summary>
    [AddComponentMenu("PhysForm/Floor")]
    [RequireComponent(typeof(PhysFormMaterial))]
    [DisallowMultipleComponent]
    public class PhysFormFloor : MonoBehaviour
    {
        [Header("Floor Geometry")]
        [Tooltip("Vertices defining the floor polygon (local space, Y is constant)")]
        [SerializeField] private List<Vector2> vertices = new List<Vector2>();
        
        [Tooltip("Y position (elevation) of the floor surface")]
        [SerializeField] private float elevation = 0f;
        
        [Tooltip("Floor thickness in meters")]
        [SerializeField] private float thickness = 0.2f;
        
        [Header("Floor Properties")]
        [Tooltip("Unique identifier for this floor")]
        [SerializeField] private string floorId;
        
        [Tooltip("Floor type classification")]
        [SerializeField] private FloorType floorType = FloorType.Floor;
        
        [Tooltip("Story/level this floor belongs to")]
        [SerializeField] private int storyLevel = 0;
        
        [Header("Holes")]
        [Tooltip("List of holes in the floor (stairs, voids, etc.)")]
        [SerializeField] private List<FloorHole> holes = new List<FloorHole>();
        
        // Cached references
        private PhysFormMaterial _materialComponent;
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
        private float _cachedArea = -1f;
        
        // Public accessors
        public IReadOnlyList<Vector2> Vertices => vertices.AsReadOnly();
        public float Elevation => elevation;
        public float Thickness => thickness;
        public string FloorId => floorId;
        public FloorType Type => floorType;
        public int StoryLevel => storyLevel;
        public int FloorLevel { get => storyLevel; set => storyLevel = value; }
        public IReadOnlyList<FloorHole> Holes => holes.AsReadOnly();
        
        /// <summary>
        /// Gets the gross floor area in square meters (including holes).
        /// </summary>
        public float GrossArea
        {
            get
            {
                if (_cachedArea < 0)
                {
                    _cachedArea = CalculatePolygonArea(vertices);
                }
                return _cachedArea;
            }
        }
        
        /// <summary>
        /// Gets the floor area (net, excluding holes).
        /// </summary>
        public float Area => NetArea;
        
        /// <summary>
        /// Gets the net floor area in square meters (excluding holes).
        /// </summary>
        public float NetArea
        {
            get
            {
                float holeArea = 0f;
                foreach (var hole in holes)
                {
                    if (hole != null && hole.vertices != null)
                    {
                        holeArea += CalculatePolygonArea(hole.vertices);
                    }
                }
                return GrossArea - holeArea;
            }
        }
        
        /// <summary>
        /// Gets the perimeter length in meters.
        /// </summary>
        public float Perimeter
        {
            get
            {
                if (vertices.Count < 2) return 0f;
                
                float perimeter = 0f;
                for (int i = 0; i < vertices.Count; i++)
                {
                    int next = (i + 1) % vertices.Count;
                    perimeter += Vector2.Distance(vertices[i], vertices[next]);
                }
                return perimeter;
            }
        }
        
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
        /// Sets the floor vertices.
        /// </summary>
        public void SetVertices(List<Vector2> newVertices)
        {
            vertices = new List<Vector2>(newVertices);
            _cachedArea = -1f;
            RegenerateMesh();
        }
        
        /// <summary>
        /// Adds a vertex to the floor polygon.
        /// </summary>
        public void AddVertex(Vector2 vertex)
        {
            vertices.Add(vertex);
            _cachedArea = -1f;
            RegenerateMesh();
        }
        
        /// <summary>
        /// Removes a vertex from the floor polygon.
        /// </summary>
        public bool RemoveVertex(int index)
        {
            if (index < 0 || index >= vertices.Count) return false;
            
            vertices.RemoveAt(index);
            _cachedArea = -1f;
            RegenerateMesh();
            return true;
        }
        
        /// <summary>
        /// Sets the floor elevation.
        /// </summary>
        public void SetElevation(float newElevation)
        {
            elevation = newElevation;
            RegenerateMesh();
        }
        
        /// <summary>
        /// Adds a hole to the floor.
        /// </summary>
        public bool AddHole(FloorHole hole)
        {
            if (hole == null || hole.vertices == null || hole.vertices.Count < 3)
                return false;
            
            holes.Add(hole);
            RegenerateMesh();
            return true;
        }
        
        /// <summary>
        /// Removes a hole from the floor.
        /// </summary>
        public bool RemoveHole(int index)
        {
            if (index < 0 || index >= holes.Count) return false;
            
            holes.RemoveAt(index);
            RegenerateMesh();
            return true;
        }
        
        /// <summary>
        /// Checks if a point is inside the floor polygon.
        /// </summary>
        public bool ContainsPoint(Vector2 point)
        {
            return IsPointInPolygon(point, vertices) && !IsPointInAnyHole(point);
        }
        
        private bool IsPointInAnyHole(Vector2 point)
        {
            foreach (var hole in holes)
            {
                if (hole != null && IsPointInPolygon(point, hole.vertices))
                    return true;
            }
            return false;
        }
        
        /// <summary>
        /// Regenerates the floor mesh.
        /// </summary>
        public void RegenerateMesh()
        {
            if (vertices.Count < 3) return;
            
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
                if (_meshFilter == null)
                {
                    _meshFilter = gameObject.AddComponent<MeshFilter>();
                }
            }
            
            Mesh mesh = GenerateFloorMesh();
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
        
        private Mesh GenerateFloorMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = $"Floor_{floorId}";
            
            // Triangulate the polygon using ear clipping
            var triangulator = new PolygonTriangulator(vertices, holes);
            var indices = triangulator.Triangulate();
            
            if (indices == null || indices.Length == 0)
            {
                Debug.LogWarning($"[PhysForm] Failed to triangulate floor {floorId}");
                return mesh;
            }
            
            // Build all vertices (outer + holes)
            var allVerts2D = new List<Vector2>(vertices);
            foreach (var hole in holes)
            {
                if (hole != null && hole.vertices != null)
                {
                    allVerts2D.AddRange(hole.vertices);
                }
            }
            
            var meshVertices = new List<Vector3>();
            var meshTriangles = new List<int>();
            var meshUVs = new List<Vector2>();
            
            // Create top face
            int topBaseIndex = meshVertices.Count;
            foreach (var v2d in allVerts2D)
            {
                meshVertices.Add(new Vector3(v2d.x, elevation, v2d.y));
                meshUVs.Add(v2d * 0.5f);
            }
            
            foreach (var idx in indices)
            {
                meshTriangles.Add(topBaseIndex + idx);
            }
            
            // Create bottom face (reversed winding)
            int bottomBaseIndex = meshVertices.Count;
            foreach (var v2d in allVerts2D)
            {
                meshVertices.Add(new Vector3(v2d.x, elevation - thickness, v2d.y));
                meshUVs.Add(v2d * 0.5f);
            }
            
            for (int i = indices.Length - 1; i >= 0; i -= 3)
            {
                meshTriangles.Add(bottomBaseIndex + indices[i - 2]);
                meshTriangles.Add(bottomBaseIndex + indices[i - 1]);
                meshTriangles.Add(bottomBaseIndex + indices[i]);
            }
            
            // Create side faces for outer perimeter
            GenerateSideFaces(vertices, 0, meshVertices, meshTriangles, meshUVs, true);
            
            // Create side faces for holes (reversed winding)
            int holeOffset = vertices.Count;
            foreach (var hole in holes)
            {
                if (hole != null && hole.vertices != null)
                {
                    GenerateSideFaces(hole.vertices, holeOffset, meshVertices, meshTriangles, meshUVs, false);
                    holeOffset += hole.vertices.Count;
                }
            }
            
            mesh.SetVertices(meshVertices);
            mesh.SetTriangles(meshTriangles, 0);
            mesh.SetUVs(0, meshUVs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            return mesh;
        }
        
        private void GenerateSideFaces(List<Vector2> polygon, int baseOffset,
                                       List<Vector3> vertices, List<int> triangles, List<Vector2> uvs,
                                       bool outwardFacing)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                int next = (i + 1) % polygon.Count;
                
                Vector2 v0_2d = polygon[i];
                Vector2 v1_2d = polygon[next];
                
                int baseIndex = vertices.Count;
                
                // Add 4 vertices for this edge
                vertices.Add(new Vector3(v0_2d.x, elevation, v0_2d.y));
                vertices.Add(new Vector3(v1_2d.x, elevation, v1_2d.y));
                vertices.Add(new Vector3(v1_2d.x, elevation - thickness, v1_2d.y));
                vertices.Add(new Vector3(v0_2d.x, elevation - thickness, v0_2d.y));
                
                // UVs
                float edgeLength = Vector2.Distance(v0_2d, v1_2d);
                uvs.Add(new Vector2(0, 1));
                uvs.Add(new Vector2(edgeLength, 1));
                uvs.Add(new Vector2(edgeLength, 0));
                uvs.Add(new Vector2(0, 0));
                
                // Triangles
                if (outwardFacing)
                {
                    triangles.Add(baseIndex + 0);
                    triangles.Add(baseIndex + 1);
                    triangles.Add(baseIndex + 2);
                    triangles.Add(baseIndex + 0);
                    triangles.Add(baseIndex + 2);
                    triangles.Add(baseIndex + 3);
                }
                else
                {
                    triangles.Add(baseIndex + 0);
                    triangles.Add(baseIndex + 2);
                    triangles.Add(baseIndex + 1);
                    triangles.Add(baseIndex + 0);
                    triangles.Add(baseIndex + 3);
                    triangles.Add(baseIndex + 2);
                }
            }
        }
        
        private float CalculatePolygonArea(List<Vector2> polygon)
        {
            if (polygon == null || polygon.Count < 3) return 0f;
            
            float area = 0f;
            int j = polygon.Count - 1;
            
            for (int i = 0; i < polygon.Count; i++)
            {
                area += (polygon[j].x + polygon[i].x) * (polygon[j].y - polygon[i].y);
                j = i;
            }
            
            return Mathf.Abs(area / 2f);
        }
        
        private bool IsPointInPolygon(Vector2 point, List<Vector2> polygon)
        {
            if (polygon == null || polygon.Count < 3) return false;
            
            bool inside = false;
            int j = polygon.Count - 1;
            
            for (int i = 0; i < polygon.Count; i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / 
                              (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
                j = i;
            }
            
            return inside;
        }
        
        /// <summary>
        /// Calculates the centroid of the floor polygon.
        /// </summary>
        public Vector2 GetCentroid()
        {
            if (vertices.Count == 0) return Vector2.zero;
            
            Vector2 centroid = Vector2.zero;
            foreach (var v in vertices)
            {
                centroid += v;
            }
            return centroid / vertices.Count;
        }
        
        /// <summary>
        /// Gets the bounding rectangle of the floor.
        /// </summary>
        public Rect GetBounds()
        {
            if (vertices.Count == 0) return Rect.zero;
            
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            
            foreach (var v in vertices)
            {
                minX = Mathf.Min(minX, v.x);
                maxX = Mathf.Max(maxX, v.x);
                minY = Mathf.Min(minY, v.y);
                maxY = Mathf.Max(maxY, v.y);
            }
            
            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }
        
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (vertices.Count < 2) return;
            
            // Draw floor outline
            Gizmos.color = floorType == FloorType.Ceiling ? Color.magenta : Color.green;
            
            Vector3 up = Vector3.up * elevation;
            
            for (int i = 0; i < vertices.Count; i++)
            {
                int next = (i + 1) % vertices.Count;
                Vector3 p1 = new Vector3(vertices[i].x, elevation, vertices[i].y);
                Vector3 p2 = new Vector3(vertices[next].x, elevation, vertices[next].y);
                
                Gizmos.DrawLine(p1, p2);
                Gizmos.DrawLine(p1 - Vector3.up * thickness, p2 - Vector3.up * thickness);
                Gizmos.DrawLine(p1, p1 - Vector3.up * thickness);
            }
            
            // Draw holes
            Gizmos.color = Color.red;
            foreach (var hole in holes)
            {
                if (hole == null || hole.vertices == null || hole.vertices.Count < 2) continue;
                
                for (int i = 0; i < hole.vertices.Count; i++)
                {
                    int next = (i + 1) % hole.vertices.Count;
                    Vector3 p1 = new Vector3(hole.vertices[i].x, elevation, hole.vertices[i].y);
                    Vector3 p2 = new Vector3(hole.vertices[next].x, elevation, hole.vertices[next].y);
                    
                    Gizmos.DrawLine(p1, p2);
                }
            }
            
            // Draw centroid and area label
            var centroid = GetCentroid();
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(new Vector3(centroid.x, elevation, centroid.y), 0.1f);
        }
#endif
    }
    
    /// <summary>
    /// Floor type classification.
    /// </summary>
    public enum FloorType
    {
        Floor,
        Ceiling,
        Roof,
        Slab,
        Deck,
        Mezzanine,
        Landing
    }
    
    /// <summary>
    /// Represents a hole in a floor (for stairs, voids, etc.)
    /// </summary>
    [System.Serializable]
    public class FloorHole
    {
        public string name;
        public List<Vector2> vertices = new List<Vector2>();
        
        public FloorHole(string name, List<Vector2> vertices)
        {
            this.name = name;
            this.vertices = new List<Vector2>(vertices);
        }
    }
    
    /// <summary>
    /// Simple ear-clipping polygon triangulator with hole support.
    /// </summary>
    internal class PolygonTriangulator
    {
        private List<Vector2> _vertices;
        private List<FloorHole> _holes;
        
        public PolygonTriangulator(List<Vector2> vertices, List<FloorHole> holes)
        {
            _vertices = vertices;
            _holes = holes;
        }
        
        public int[] Triangulate()
        {
            if (_vertices == null || _vertices.Count < 3)
                return new int[0];
            
            // Create a working list combining outer polygon and holes
            var workList = new List<Vector2>(_vertices);
            
            // For simplicity, we'll just triangulate the outer polygon
            // A full implementation would merge holes using bridge edges
            
            // If there are holes, we need to connect them to the outer polygon
            if (_holes != null && _holes.Count > 0)
            {
                foreach (var hole in _holes)
                {
                    if (hole != null && hole.vertices != null && hole.vertices.Count >= 3)
                    {
                        // Find rightmost point in hole and closest point on outer
                        int holeRightIdx = 0;
                        float maxX = float.MinValue;
                        for (int i = 0; i < hole.vertices.Count; i++)
                        {
                            if (hole.vertices[i].x > maxX)
                            {
                                maxX = hole.vertices[i].x;
                                holeRightIdx = i;
                            }
                        }
                        
                        // Find closest visible point on outer polygon
                        int outerIdx = FindClosestVisiblePoint(workList, hole.vertices[holeRightIdx]);
                        
                        // Insert bridge
                        var bridged = new List<Vector2>();
                        for (int i = 0; i <= outerIdx; i++)
                        {
                            bridged.Add(workList[i]);
                        }
                        
                        // Add hole vertices starting from rightmost
                        for (int i = 0; i < hole.vertices.Count; i++)
                        {
                            int idx = (holeRightIdx + i) % hole.vertices.Count;
                            bridged.Add(hole.vertices[idx]);
                        }
                        bridged.Add(hole.vertices[holeRightIdx]); // Close hole
                        bridged.Add(workList[outerIdx]); // Bridge back
                        
                        // Continue with rest of outer
                        for (int i = outerIdx + 1; i < workList.Count; i++)
                        {
                            bridged.Add(workList[i]);
                        }
                        
                        workList = bridged;
                    }
                }
            }
            
            return EarClipTriangulate(workList);
        }
        
        private int FindClosestVisiblePoint(List<Vector2> polygon, Vector2 point)
        {
            int closest = 0;
            float minDist = float.MaxValue;
            
            for (int i = 0; i < polygon.Count; i++)
            {
                float dist = Vector2.Distance(polygon[i], point);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = i;
                }
            }
            
            return closest;
        }
        
        private int[] EarClipTriangulate(List<Vector2> polygon)
        {
            var indices = new List<int>();
            var available = new List<int>();
            
            // Ensure counter-clockwise winding
            if (GetSignedArea(polygon) < 0)
            {
                polygon.Reverse();
            }
            
            for (int i = 0; i < polygon.Count; i++)
            {
                available.Add(i);
            }
            
            int maxIterations = polygon.Count * polygon.Count;
            int iterations = 0;
            
            while (available.Count > 3 && iterations < maxIterations)
            {
                iterations++;
                bool earFound = false;
                
                for (int i = 0; i < available.Count; i++)
                {
                    int prev = available[(i - 1 + available.Count) % available.Count];
                    int curr = available[i];
                    int next = available[(i + 1) % available.Count];
                    
                    Vector2 a = polygon[prev];
                    Vector2 b = polygon[curr];
                    Vector2 c = polygon[next];
                    
                    // Check if this is an ear (convex and no points inside)
                    if (IsConvex(a, b, c))
                    {
                        bool containsPoint = false;
                        
                        for (int j = 0; j < available.Count; j++)
                        {
                            if (j == i || j == (i - 1 + available.Count) % available.Count ||
                                j == (i + 1) % available.Count)
                                continue;
                            
                            if (IsPointInTriangle(polygon[available[j]], a, b, c))
                            {
                                containsPoint = true;
                                break;
                            }
                        }
                        
                        if (!containsPoint)
                        {
                            indices.Add(prev);
                            indices.Add(curr);
                            indices.Add(next);
                            
                            available.RemoveAt(i);
                            earFound = true;
                            break;
                        }
                    }
                }
                
                if (!earFound)
                {
                    // Fallback: take any triangle
                    if (available.Count >= 3)
                    {
                        indices.Add(available[0]);
                        indices.Add(available[1]);
                        indices.Add(available[2]);
                        available.RemoveAt(1);
                    }
                }
            }
            
            // Add the final triangle
            if (available.Count == 3)
            {
                indices.Add(available[0]);
                indices.Add(available[1]);
                indices.Add(available[2]);
            }
            
            return indices.ToArray();
        }
        
        private float GetSignedArea(List<Vector2> polygon)
        {
            float area = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                int j = (i + 1) % polygon.Count;
                area += polygon[i].x * polygon[j].y;
                area -= polygon[j].x * polygon[i].y;
            }
            return area / 2f;
        }
        
        private bool IsConvex(Vector2 a, Vector2 b, Vector2 c)
        {
            return Cross(b - a, c - a) > 0;
        }
        
        private float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }
        
        private bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a);
            float d2 = Cross(c - b, p - b);
            float d3 = Cross(a - c, p - c);
            
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            
            return !(hasNeg && hasPos);
        }
    }
}
