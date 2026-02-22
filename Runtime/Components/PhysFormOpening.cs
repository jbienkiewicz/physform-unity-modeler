using UnityEngine;

namespace PhysForm.BuildingModeler.Components
{
    /// <summary>
    /// Component representing a door, window, or other opening in a wall.
    /// Handles positioning, sizing, and frame properties.
    /// </summary>
    [AddComponentMenu("PhysForm/Opening")]
    [DisallowMultipleComponent]
    public class PhysFormOpening : MonoBehaviour
    {
        [Header("Opening Geometry")]
        [Tooltip("Position along the parent wall (meters from start)")]
        [SerializeField] private float positionAlongWall = 1f;
        
        [Tooltip("Height from floor to bottom of opening (meters)")]
        [SerializeField] private float heightFromFloor = 0f;
        
        [Tooltip("Opening width in meters")]
        [SerializeField] private float width = 0.9f;
        
        [Tooltip("Opening height in meters")]
        [SerializeField] private float height = 2.1f;
        
        [Header("Opening Properties")]
        [Tooltip("Unique identifier for this opening")]
        [SerializeField] private string openingId;
        
        [Tooltip("Type of opening")]
        [SerializeField] private OpeningType openingType = OpeningType.Door;
        
        [Tooltip("Opening style")]
        [SerializeField] private OpeningStyle openingStyle = OpeningStyle.Single;
        
        [Tooltip("Swing direction (for doors)")]
        [SerializeField] private SwingDirection swingDirection = SwingDirection.Left;
        
        [Header("Frame Properties")]
        [Tooltip("Frame width in meters")]
        [SerializeField] private float frameWidth = 0.05f;
        
        [Tooltip("Frame depth in meters")]
        [SerializeField] private float frameDepth = 0.025f;
        
        [Tooltip("Sill depth for windows")]
        [SerializeField] private float sillDepth = 0.05f;
        
        [Tooltip("Has threshold (doors) or sill (windows)")]
        [SerializeField] private bool hasThreshold = true;
        
        [Header("Glazing (for windows/glass doors)")]
        [Tooltip("Number of glass panes")]
        [SerializeField] private int paneCount = 1;
        
        [Tooltip("Glass material component (optional)")]
        [SerializeField] private PhysFormMaterial glassMaterial;
        
        [Header("Frame Material")]
        [Tooltip("Frame material component")]
        [SerializeField] private PhysFormMaterial frameMaterial;
        
        [Header("Hardware")]
        [Tooltip("Has lockable hardware")]
        [SerializeField] private bool hasLock = true;
        
        [Tooltip("Hardware type")]
        [SerializeField] private HardwareType hardwareType = HardwareType.Lever;
        
        // Parent wall reference
        private PhysFormWall _parentWall;
        
        // Public accessors
        public float PositionAlongWall => positionAlongWall;
        public float HeightFromFloor => heightFromFloor;
        public float Width => width;
        public float Height => height;
        public string OpeningId => openingId;
        public OpeningType Type => openingType;
        public OpeningStyle Style => openingStyle;
        public SwingDirection Swing => swingDirection;
        public float FrameWidth => frameWidth;
        public float FrameDepth => frameDepth;
        public float SillDepth => sillDepth;
        public bool HasThreshold => hasThreshold;
        public int PaneCount => paneCount;
        public PhysFormMaterial GlassMaterial => glassMaterial;
        public PhysFormMaterial FrameMaterial => frameMaterial;
        public bool HasLock => hasLock;
        public HardwareType Hardware => hardwareType;
        public PhysFormWall ParentWall => _parentWall;
        
        /// <summary>
        /// Gets the area of the opening in square meters.
        /// </summary>
        public float Area => width * height;
        
        /// <summary>
        /// Gets the glass area (for glazed openings).
        /// </summary>
        public float GlassArea
        {
            get
            {
                if (openingType == OpeningType.Door && openingStyle != OpeningStyle.French)
                    return 0f;
                
                // Subtract frame area
                float glassWidth = width - (frameWidth * 2);
                float glassHeight = height - (frameWidth * 2);
                
                if (hasThreshold && openingType == OpeningType.Window)
                {
                    glassHeight -= sillDepth;
                }
                
                return Mathf.Max(0, glassWidth * glassHeight);
            }
        }
        
        /// <summary>
        /// Sets the parent wall for this opening.
        /// </summary>
        public void SetParentWall(PhysFormWall wall)
        {
            _parentWall = wall;
        }
        
        /// <summary>
        /// Sets the opening geometry.
        /// </summary>
        public void SetGeometry(float posAlongWall, float heightFromFlr, float w, float h)
        {
            positionAlongWall = posAlongWall;
            heightFromFloor = heightFromFlr;
            width = w;
            height = h;
            
            UpdateTransform();
            
            if (_parentWall != null)
            {
                _parentWall.RegenerateMesh();
            }
        }
        
        /// <summary>
        /// Updates the transform to match the position in the parent wall.
        /// </summary>
        public void UpdateTransform()
        {
            if (_parentWall == null) return;
            
            Vector3 wallStart = _parentWall.StartPoint;
            Vector3 wallDir = _parentWall.Direction;
            Vector3 up = Vector3.up;
            
            Vector3 position = wallStart + wallDir * positionAlongWall + up * (heightFromFloor + height / 2f);
            transform.localPosition = position;
            
            // Align rotation to wall
            transform.localRotation = Quaternion.LookRotation(-_parentWall.Normal, up);
        }
        
        /// <summary>
        /// Gets the world-space bounding box of the opening.
        /// </summary>
        public Bounds GetWorldBounds()
        {
            if (_parentWall == null) return new Bounds(transform.position, Vector3.one);
            
            Vector3 center = transform.position;
            Vector3 size = new Vector3(width, height, _parentWall.Thickness);
            
            return new Bounds(center, size);
        }
        
        /// <summary>
        /// Validates this opening can fit in a wall with the given length and height.
        /// </summary>
        public bool ValidateForWall(float wallLength, float wallHeight)
        {
            float halfWidth = width / 2f;
            
            // Check horizontal bounds
            if (positionAlongWall - halfWidth < 0.05f || positionAlongWall + halfWidth > wallLength - 0.05f)
                return false;
            
            // Check vertical bounds
            if (heightFromFloor < 0 || heightFromFloor + height > wallHeight - 0.05f)
                return false;
            
            return true;
        }
        
        /// <summary>
        /// Creates a standard interior door preset.
        /// </summary>
        public void ApplyInteriorDoorPreset()
        {
            openingType = OpeningType.Door;
            openingStyle = OpeningStyle.Single;
            width = 0.9f;
            height = 2.1f;
            heightFromFloor = 0f;
            frameWidth = 0.05f;
            hasThreshold = false;
            hasLock = true;
            hardwareType = HardwareType.Lever;
        }
        
        /// <summary>
        /// Creates a standard exterior door preset.
        /// </summary>
        public void ApplyExteriorDoorPreset()
        {
            openingType = OpeningType.Door;
            openingStyle = OpeningStyle.Single;
            width = 0.9f;
            height = 2.1f;
            heightFromFloor = 0f;
            frameWidth = 0.06f;
            hasThreshold = true;
            hasLock = true;
            hardwareType = HardwareType.Lever;
        }
        
        /// <summary>
        /// Creates a standard window preset.
        /// </summary>
        public void ApplyStandardWindowPreset()
        {
            openingType = OpeningType.Window;
            openingStyle = OpeningStyle.Double;
            width = 1.2f;
            height = 1.2f;
            heightFromFloor = 0.9f;
            frameWidth = 0.05f;
            sillDepth = 0.1f;
            hasThreshold = true;
            paneCount = 2;
        }
        
        /// <summary>
        /// Creates a large picture window preset.
        /// </summary>
        public void ApplyPictureWindowPreset()
        {
            openingType = OpeningType.Window;
            openingStyle = OpeningStyle.Fixed;
            width = 2.0f;
            height = 1.5f;
            heightFromFloor = 0.75f;
            frameWidth = 0.04f;
            sillDepth = 0.08f;
            hasThreshold = true;
            paneCount = 1;
        }
        
        /// <summary>
        /// Calculates approximate RF transmission through the opening.
        /// </summary>
        public float CalculateRfTransmission()
        {
            // Openings generally allow RF to pass through more easily
            if (openingType == OpeningType.Window || openingStyle == OpeningStyle.French)
            {
                // Glass has relatively low RF loss
                if (glassMaterial != null)
                {
                    return 100f - glassMaterial.RfPenetrationLoss;
                }
                return 90f; // Default glass transmission
            }
            else if (openingType == OpeningType.Door)
            {
                // Solid doors have varying RF properties
                return 50f; // Typical wood door
            }
            
            return 95f; // Open doorway
        }
        
        /// <summary>
        /// Gets the swing arc rectangle for doors (for clearance checking).
        /// </summary>
        public Rect GetSwingClearanceRect()
        {
            if (openingType != OpeningType.Door) return Rect.zero;
            
            float swingRadius = width * 0.95f; // Door width
            float centerX = positionAlongWall;
            float centerZ = 0f; // On wall plane
            
            // Swing extends perpendicular to wall
            return new Rect(centerX - swingRadius, centerZ, swingRadius * 2, swingRadius);
        }
        
#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_parentWall == null) return;
            
            // Draw opening outline
            Gizmos.color = openingType == OpeningType.Door ? Color.yellow : Color.cyan;
            
            var bounds = GetWorldBounds();
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            
            // Draw swing arc for doors
            if (openingType == OpeningType.Door)
            {
                Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
                
                Vector3 hingePos = transform.position;
                if (swingDirection == SwingDirection.Left)
                {
                    hingePos -= _parentWall.Direction * (width / 2f);
                }
                else
                {
                    hingePos += _parentWall.Direction * (width / 2f);
                }
                hingePos.y = heightFromFloor;
                
                // Draw swing arc (simplified)
                int segments = 12;
                Vector3 lastPos = hingePos + _parentWall.Normal * width;
                for (int i = 1; i <= segments; i++)
                {
                    float angle = (90f / segments) * i * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle) * width;
                    float z = Mathf.Sin(angle) * width;
                    
                    Vector3 pos = hingePos;
                    pos += _parentWall.Normal * x;
                    pos += (swingDirection == SwingDirection.Left ? -1 : 1) * _parentWall.Direction * z;
                    
                    Gizmos.DrawLine(lastPos, pos);
                    lastPos = pos;
                }
            }
        }
        
        private void OnDrawGizmosSelected()
        {
            // Draw frame detail
            Gizmos.color = Color.white;
            
            var bounds = GetWorldBounds();
            Vector3 center = bounds.center;
            
            // Draw frame outline
            float halfW = (width - frameWidth * 2) / 2f;
            float halfH = (height - frameWidth * 2) / 2f;
            
            Vector3 frameSize = new Vector3(halfW * 2, halfH * 2, frameDepth);
            Gizmos.DrawWireCube(center, frameSize);
        }
#endif
    }
    
    /// <summary>
    /// Opening type classification.
    /// </summary>
    public enum OpeningType
    {
        Door,
        Window,
        Archway,
        PassThrough,
        Skylight
    }
    
    /// <summary>
    /// Opening style variants.
    /// </summary>
    public enum OpeningStyle
    {
        Single,
        Double,
        Sliding,
        Casement,
        Awning,
        Fixed,
        French,
        Bi_Fold,
        Pocket
    }
    
    /// <summary>
    /// Door swing direction.
    /// </summary>
    public enum SwingDirection
    {
        Left,
        Right,
        Both
    }
    
    /// <summary>
    /// Door/window hardware type.
    /// </summary>
    public enum HardwareType
    {
        Lever,
        Knob,
        Pull,
        Push,
        CrankHandle,
        None
    }
}
