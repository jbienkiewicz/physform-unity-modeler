# PhysForm Unity Modeler

**Physics-aware building modeler for Unity with RF, thermal, and acoustic simulation support.**

[![Unity](https://img.shields.io/badge/Unity-2021.3%2B-blue.svg)](https://unity.com)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

## Overview

PhysForm Unity Modeler is a comprehensive building modeling toolkit designed for physics-based simulations. It enables architects, engineers, and researchers to create building models with accurate material physics properties for:

- **RF Signal Propagation** - WiFi, 5G, mmWave coverage planning
- **Thermal Analysis** - Energy modeling, HVAC sizing, envelope performance
- **Acoustic Simulation** - Sound transmission, noise control, room acoustics

### Key Features

- **11 Physics Channels** per voxel matching Isaac Sim format
- **45+ Materials** with validated physics properties (ITU-R P.2040, ASHRAE)
- **37+ Assembly Types** (wall, floor, ceiling, roof assemblies)
- **Multiple Export Formats** - HDF5, USD, Binary voxel grids
- **Full Editor Tools** - Room, wall, stair, opening drawing tools
- **Measurement Tools** - Distance, area, volume measurements
- **Hierarchy Panel** - Building structure tree view

## Installation

### Requirements

- Unity 2021.3 LTS or newer
- .NET Standard 2.1

### Package Installation

1. Open Unity Package Manager (Window → Package Manager)
2. Click "+" → "Add package from git URL"
3. Enter: `https://github.com/your-repo/physform-unity-modeler.git`

Or add to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.physform.buildingmodeler": "https://github.com/your-repo/physform-unity-modeler.git"
  }
}
```

### Manual Installation

1. Clone or download this repository
2. Copy the entire folder to your Unity project's `Packages/` directory
3. Unity will automatically import the package

## Quick Start

### Creating a Building

1. **Menu** → **PhysForm** → **Create Building**
2. A new PhysFormBuilding object will be created
3. Use the **PhysForm Modeler** window to add elements

### Drawing Walls

1. Open **PhysForm** → **Modeler Window**
2. Select the **Wall Tool** from the toolbar
3. Click to place wall start point, click again for end point
4. Press **Enter** to confirm or **Escape** to cancel

### Adding Rooms

1. Select the **Room Tool**
2. Click corners to define room polygon
3. Double-click to close the room
4. Room automatically generates floor slab and ceiling

### Exporting for Simulation

1. **PhysForm** → **Export** → **HDF5 Export**
2. Select your building and configure settings
3. Click **Export** to generate physics-labeled voxel grid

## Project Structure

```
physform-unity-modeler/
├── Runtime/
│   ├── Core/
│   │   ├── Building.cs           # Building container
│   │   ├── Room.cs               # Room definition
│   │   ├── Stair.cs              # Stair types and generation
│   │   ├── MaterialLibrary.cs    # 45+ material definitions
│   │   ├── MaterialAssembly.cs   # Multi-layer assemblies
│   │   ├── PhysicsProperties.cs  # 11-channel physics data
│   │   └── PhysFormMaterial.cs   # Material component
│   ├── Components/
│   │   ├── PhysFormWall.cs       # Wall component
│   │   ├── PhysFormFloor.cs      # Floor/slab component
│   │   ├── PhysFormOpening.cs    # Door/window component
│   │   └── PhysFormMaterial.cs   # Material assignment
│   └── Data/
│       ├── MaterialDefinition.cs
│       └── PhysFormMaterialLibrary.cs
├── Editor/
│   ├── PhysFormModelerWindow.cs  # Main modeler window
│   ├── Tools/
│   │   ├── WallDrawingTool.cs    # Wall drawing
│   │   ├── RoomTool.cs           # Room drawing
│   │   ├── StairTool.cs          # Stair placement
│   │   ├── SelectionTool.cs      # Selection handling
│   │   ├── OpeningTool.cs        # Door/window placement
│   │   ├── MeasureTool.cs        # Measurement tool
│   │   └── FloorPlacementTool.cs
│   ├── UI/
│   │   ├── ToolbarPanel.cs       # Tool selection
│   │   ├── PhysicsPanel.cs       # Physics properties
│   │   ├── MaterialPicker.cs     # Material selection
│   │   ├── PropertiesPanel.cs    # Element properties
│   │   ├── HierarchyPanel.cs     # Building tree view
│   │   └── StatusBar.cs          # Status display
│   └── Export/
│       ├── VoxelExporter.cs      # Voxel grid generation
│       ├── HDF5Export.cs         # HDF5 format export
│       ├── USDExport.cs          # USD format export
│       └── PhysFormExporter.cs   # Export utilities
└── Tests/
    └── Editor/
        ├── PhysFormCoreTests.cs  # Unit tests
        └── IntegrationTests.cs   # Workflow tests
```

## Physics Channels

PhysForm uses 11 physics channels per voxel, matching Isaac Sim format:

| Channel | Name | Unit | Description |
|---------|------|------|-------------|
| 0 | rf_permittivity | ε | Relative permittivity (dielectric constant) |
| 1 | rf_conductivity | S/m | Electrical conductivity |
| 2 | rf_penetration_loss | dB | RF penetration loss at reference frequency |
| 3 | thermal_conductivity | W/(m·K) | Thermal conductivity |
| 4 | thermal_resistance | m²·K/W | R-value per thickness |
| 5 | thermal_mass | J/(m²·K) | Heat capacity per area |
| 6 | acoustic_absorption | NRC | Sound absorption coefficient |
| 7 | acoustic_transmission | STC | Sound Transmission Class |
| 8 | density | kg/m³ | Material density |
| 9 | friction_static | μs | Static friction coefficient |
| 10 | friction_dynamic | μk | Dynamic friction coefficient |

## Material Library

### Material Categories

- **Concrete** - Normal, lightweight, reinforced
- **Masonry** - CMU, brick, stone
- **Wood** - Softwood, hardwood, plywood, OSB
- **Metal** - Steel, aluminum, copper
- **Glass** - Clear, tinted, low-E, IGU
- **Insulation** - Fiberglass, XPS, EPS, polyiso, spray foam
- **Gypsum** - Regular, fire-rated, moisture-resistant
- **Roofing** - Membrane, shingles, metal panels
- **Finishes** - Paint, carpet, vinyl, tile

### Using Materials

```csharp
// Get physics for a material
var concrete = PhysicsProperties.Concrete();
var drywall = PhysicsProperties.Drywall();

// Apply to wall
wall.AddComponent<PhysFormMaterial>();
wall.GetComponent<PhysFormMaterial>().SetMaterial("concrete_normal");
```

## Assembly System

Assemblies define multi-layer wall, floor, and roof constructions:

```csharp
// Get a pre-defined assembly
var assembly = AssemblyLibrary.GetAssembly("wall_2x4_insulated");

// Calculate composite properties
float rValue = assembly.EffectiveRValue();
float rfLoss = assembly.EffectiveRfLoss(2.4f);  // at 2.4 GHz
int stc = assembly.EffectiveSTC();

// Create custom assembly
var custom = AssemblyLibrary.CreateCustomAssembly(
    "my_wall",
    AssemblyType.Wall,
    "Custom Wall",
    new List<(string, float)>
    {
        ("gypsum_regular", 0.0127f),
        ("insulation_fiberglass_batt", 0.089f),
        ("osb", 0.012f)
    }
);
```

### Pre-defined Assemblies

**Walls:**
- `wall_2x4_insulated` - Standard 2x4 with R-13
- `wall_2x6_insulated` - 2x6 with R-21 + continuous
- `wall_cmu_insulated` - CMU with interior insulation
- `wall_curtain_glass` - Curtain wall with low-E IGU
- `wall_brick_cavity` - Brick veneer over CMU
- `wall_sip` - Structural insulated panel
- `wall_icf` - Insulated concrete form

**Floors:**
- `floor_concrete_on_deck` - Composite metal deck
- `floor_wood_joist` - Wood frame floor
- `floor_raised_access` - Raised access floor

**Roofs:**
- `roof_flat_membrane` - TPO membrane with insulation
- `roof_sloped_shingle` - Asphalt shingle with attic
- `roof_metal_standing_seam` - Metal panels over spray foam

## Export Formats

### HDF5 Export

Compatible with Isaac Sim and ML training pipelines:

```csharp
var voxelExporter = new VoxelExporter(materialLibrary, settings);
var grid = voxelExporter.ExportBuilding(building);

var hdf5Exporter = new HDF5Export();
hdf5Exporter.ExportSimplified(grid, "output.h5");
```

Schema:
```
/physics (11, nx, ny, nz) float32
/semantic (nx, ny, nz) uint8
attributes:
  resolution: 0.125
  origin: (x, y, z)
  channels: [names...]
```

### USD Export

Compatible with Omniverse and standard USD viewers:

```csharp
var usdExporter = new USDExport(building, new USDExport.ExportSettings
{
    includePhysics = true,
    includeMaterials = true,
    exportMeshes = true
});
usdExporter.Export("output.usda");
```

Physics attributes use `physform:` namespace:
- `physform:rf_permittivity`
- `physform:thermal_conductivity`
- `physform:sound_transmission_class`
- etc.

### Binary Voxel Export

Custom binary format for fast loading:

```csharp
voxelExporter.SaveToBinary(grid, "output.pfvx");
```

## Tools Reference

### Keyboard Shortcuts

| Key | Action |
|-----|--------|
| V | Select Tool |
| W | Wall Tool |
| R | Room Tool |
| S | Stair Tool |
| O | Opening Tool |
| M | Measure Tool |
| Escape | Cancel/Clear |
| Enter | Confirm |
| Delete | Delete Selection |
| Ctrl+Z | Undo |

### Status Bar

Shows current tool, selection info, cursor coordinates, and grid settings.

### Hierarchy Panel

Tree view of building structure with:
- Selection sync with Scene view
- Context menus for add/delete
- Double-click to frame in Scene

## API Reference

### PhysFormBuilding

```csharp
public class PhysFormBuilding : MonoBehaviour
{
    // Building data
    public BuildingData buildingData;
    public string BuildingName { get; }
    
    // Query methods
    public PhysFormWall[] GetWalls();
    public PhysFormFloor[] GetFloors();
    public PhysFormOpening[] GetOpenings();
    public PhysFormStair[] GetStairs();
    public Room[] GetRoomsOnFloor(int level);
    public int[] GetFloorLevels();
}
```

### PhysicsProperties

```csharp
public class PhysicsProperties
{
    // RF Properties
    public float rfPermittivity;
    public float rfConductivity;
    public float rfPenetrationLoss2_4GHz;
    public float rfPenetrationLoss5GHz;
    public float rfPenetrationLoss28GHz;
    
    // Thermal Properties
    public float thermalConductivity;
    public float thermalRValue;
    public float specificHeat;
    
    // Acoustic Properties
    public float acousticAbsorption;
    public int soundTransmissionClass;
    
    // Physical Properties
    public float density;
    public float frictionStatic;
    public float frictionDynamic;
    
    // Factory methods
    public static PhysicsProperties Concrete();
    public static PhysicsProperties Drywall();
    public static PhysicsProperties Glass();
    public static PhysicsProperties Wood();
    public static PhysicsProperties Steel();
    public static PhysicsProperties Air();
}
```

### MaterialAssembly

```csharp
public class MaterialAssembly
{
    public string name;
    public AssemblyType assemblyType;
    public List<AssemblyLayer> layers;
    
    // Calculations
    public float TotalThickness();
    public float EffectiveRValue();
    public float EffectiveUValue();
    public float EffectiveRfLoss(float frequencyGHz);
    public int EffectiveSTC();
    public float EffectiveNRC();
    public PhysicsProperties GetEffectivePhysics();
}
```

## Testing

Run tests via Unity Test Runner:

1. **Window** → **General** → **Test Runner**
2. Select **Edit Mode** tab
3. Click **Run All**

Or via command line:

```bash
unity -runTests -projectPath . -testResults results.xml
```

## Performance

### Voxelization Performance

| Building Size | Voxels | Time |
|--------------|--------|------|
| Small (1 room) | ~10K | <1s |
| Medium (10 rooms) | ~100K | 2-5s |
| Large (100 rooms) | ~1M | 10-20s |

### Memory Usage

- Base overhead: ~50MB
- Per million voxels: ~50MB (11 channels × float32)

## Troubleshooting

### Common Issues

**"Material not found" warnings:**
- Ensure MaterialLibrary asset exists in project
- Check material IDs match library entries

**Export fails with empty grid:**
- Verify building has wall/floor components
- Check that components have GenerateMesh() called

**USD export has no geometry:**
- Enable "Export Meshes" in settings
- Ensure MeshFilter components exist

## Contributing

1. Fork the repository
2. Create a feature branch
3. Add tests for new functionality
4. Submit a pull request

## License

MIT License - see [LICENSE](LICENSE) for details.

## Credits

- Physics data: ITU-R P.2040-1 (2021), ASHRAE Handbook 2021
- Acoustic data: ASTM standards
- Developed for integration with NVIDIA Isaac Sim

## Support

- **Issues**: GitHub Issues
- **Documentation**: This README and inline XML docs
- **API Docs**: Generated from XML comments

---

*PhysForm Unity Modeler v1.0 - Physics-aware building modeling for Unity*
