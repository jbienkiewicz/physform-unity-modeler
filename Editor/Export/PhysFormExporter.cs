using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using PhysForm.BuildingModeler.Components;

namespace PhysForm.BuildingModeler.Editor.Export
{
    /// <summary>
    /// Handles exporting PhysForm buildings to various formats.
    /// Preserves physics metadata in exported files.
    /// </summary>
    public static class PhysFormExporter
    {
        /// <summary>
        /// Export selected objects to FBX format.
        /// Note: Unity's built-in FBX export requires the FBX Exporter package.
        /// </summary>
        public static void ExportSelectedToFBX()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Export Error", "Please select a PhysForm building or element to export.", "OK");
                return;
            }
            
            string path = EditorUtility.SaveFilePanel(
                "Export to FBX",
                "",
                selected.name + ".fbx",
                "fbx");
            
            if (string.IsNullOrEmpty(path)) return;
            
            // Check if FBX Exporter package is installed
            #if UNITY_EDITOR && UNITY_2019_1_OR_NEWER
            try
            {
                var exportOptions = new UnityEditor.Formats.Fbx.Exporter.ExportModelSettingsSerialize();
                UnityEditor.Formats.Fbx.Exporter.ModelExporter.ExportObject(path, selected);
                
                // Export physics metadata as sidecar JSON
                ExportPhysicsMetadata(selected, path + ".physform.json");
                
                Debug.Log($"[PhysForm] Exported to FBX: {path}");
                EditorUtility.RevealInFinder(path);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PhysForm] FBX export failed: {e.Message}");
                EditorUtility.DisplayDialog("Export Error", 
                    "FBX export failed. Make sure the FBX Exporter package is installed.\n\n" +
                    "Install via Package Manager: com.unity.formats.fbx", "OK");
            }
            #else
            EditorUtility.DisplayDialog("FBX Export", 
                "FBX export requires Unity 2019.1+ and the FBX Exporter package.\n\n" +
                "Install via Package Manager: com.unity.formats.fbx", "OK");
            #endif
        }
        
        /// <summary>
        /// Export selected objects to glTF format.
        /// Note: Requires a glTF export package like UnityGLTF.
        /// </summary>
        public static void ExportSelectedToGLTF()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Export Error", "Please select a PhysForm building or element to export.", "OK");
                return;
            }
            
            string path = EditorUtility.SaveFilePanel(
                "Export to glTF",
                "",
                selected.name + ".gltf",
                "gltf");
            
            if (string.IsNullOrEmpty(path)) return;
            
            // Export OBJ as fallback (always works)
            string objPath = Path.ChangeExtension(path, ".obj");
            ExportToOBJ(selected, objPath);
            
            // Export physics metadata
            ExportPhysicsMetadata(selected, path + ".physform.json");
            
            Debug.Log($"[PhysForm] Exported to OBJ (glTF fallback): {objPath}");
            EditorUtility.DisplayDialog("Export Complete", 
                $"Exported to OBJ format (glTF requires additional package).\n\n" +
                $"Files created:\n• {Path.GetFileName(objPath)}\n• {Path.GetFileName(path)}.physform.json", "OK");
            EditorUtility.RevealInFinder(objPath);
        }
        
        /// <summary>
        /// Create a prefab from the selected building.
        /// </summary>
        public static void CreatePrefab()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Prefab Error", "Please select a PhysForm building to create a prefab.", "OK");
                return;
            }
            
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Prefab",
                selected.name,
                "prefab",
                "Choose a location for the prefab");
            
            if (string.IsNullOrEmpty(path)) return;
            
            // Create prefab
            var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                selected, path, InteractionMode.UserAction);
            
            Debug.Log($"[PhysForm] Created prefab: {path}");
            EditorGUIUtility.PingObject(prefab);
        }
        
        /// <summary>
        /// Export to OBJ format (universal fallback).
        /// </summary>
        private static void ExportToOBJ(GameObject obj, string path)
        {
            var meshFilters = obj.GetComponentsInChildren<MeshFilter>();
            if (meshFilters.Length == 0)
            {
                Debug.LogWarning("[PhysForm] No meshes found to export.");
                return;
            }
            
            var sb = new StringBuilder();
            var mtlSb = new StringBuilder();
            
            sb.AppendLine("# PhysForm Building Export");
            sb.AppendLine($"# Object: {obj.name}");
            sb.AppendLine($"# Date: {System.DateTime.Now}");
            sb.AppendLine($"mtllib {Path.GetFileNameWithoutExtension(path)}.mtl");
            sb.AppendLine();
            
            int vertexOffset = 0;
            int materialIndex = 0;
            var materials = new Dictionary<Material, string>();
            
            foreach (var mf in meshFilters)
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                
                var renderer = mf.GetComponent<MeshRenderer>();
                var material = renderer?.sharedMaterial;
                
                // Get or create material name
                string matName;
                if (material != null && !materials.TryGetValue(material, out matName))
                {
                    matName = $"mat_{materialIndex++}";
                    materials[material] = matName;
                    
                    // Add to MTL file
                    var color = material.color;
                    mtlSb.AppendLine($"newmtl {matName}");
                    mtlSb.AppendLine($"Kd {color.r:F4} {color.g:F4} {color.b:F4}");
                    mtlSb.AppendLine($"d {color.a:F4}");
                    mtlSb.AppendLine();
                }
                
                sb.AppendLine($"o {mf.gameObject.name}");
                
                // Transform vertices to world space
                var worldMatrix = mf.transform.localToWorldMatrix;
                
                // Vertices
                foreach (var v in mesh.vertices)
                {
                    var worldV = worldMatrix.MultiplyPoint3x4(v);
                    sb.AppendLine($"v {worldV.x:F6} {worldV.y:F6} {worldV.z:F6}");
                }
                
                // Normals
                foreach (var n in mesh.normals)
                {
                    var worldN = worldMatrix.MultiplyVector(n).normalized;
                    sb.AppendLine($"vn {worldN.x:F6} {worldN.y:F6} {worldN.z:F6}");
                }
                
                // UVs
                foreach (var uv in mesh.uv)
                {
                    sb.AppendLine($"vt {uv.x:F6} {uv.y:F6}");
                }
                
                // Use material
                if (material != null && materials.TryGetValue(material, out matName))
                {
                    sb.AppendLine($"usemtl {matName}");
                }
                
                // Faces
                var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int v1 = triangles[i] + vertexOffset + 1;
                    int v2 = triangles[i + 1] + vertexOffset + 1;
                    int v3 = triangles[i + 2] + vertexOffset + 1;
                    sb.AppendLine($"f {v1}/{v1}/{v1} {v2}/{v2}/{v2} {v3}/{v3}/{v3}");
                }
                
                sb.AppendLine();
                vertexOffset += mesh.vertexCount;
            }
            
            // Write OBJ file
            File.WriteAllText(path, sb.ToString());
            
            // Write MTL file
            string mtlPath = Path.ChangeExtension(path, ".mtl");
            File.WriteAllText(mtlPath, mtlSb.ToString());
        }
        
        /// <summary>
        /// Export physics metadata as JSON sidecar file.
        /// </summary>
        private static void ExportPhysicsMetadata(GameObject obj, string path)
        {
            var metadata = new PhysFormExportMetadata
            {
                name = obj.name,
                exportDate = System.DateTime.Now.ToString("o"),
                elements = new List<ElementMetadata>()
            };
            
            // Collect walls
            foreach (var wall in obj.GetComponentsInChildren<PhysFormWall>())
            {
                var mat = wall.GetComponent<PhysFormMaterial>();
                metadata.elements.Add(new ElementMetadata
                {
                    name = wall.gameObject.name,
                    type = "wall",
                    materialId = mat?.MaterialId ?? "unknown",
                    properties = new Dictionary<string, object>
                    {
                        { "length", wall.Length },
                        { "height", wall.Height },
                        { "thickness", wall.Thickness },
                        { "area", wall.Area },
                        { "volume", wall.Volume }
                    },
                    physics = mat != null ? new PhysicsProperties
                    {
                        density = mat.Density,
                        frictionStatic = mat.FrictionStatic,
                        frictionDynamic = mat.FrictionDynamic,
                        rfPenetrationLoss = mat.RfPenetrationLoss,
                        rfReflectionLoss = mat.RfReflectionLoss,
                        thermalConductivity = mat.ThermalConductivity,
                        thermalCapacity = mat.ThermalCapacity,
                        acousticAbsorption = mat.AcousticAbsorption,
                        acousticTransmissionLoss = mat.AcousticTransmissionLoss
                    } : null
                });
            }
            
            // Collect floors
            foreach (var floor in obj.GetComponentsInChildren<PhysFormFloor>())
            {
                var mat = floor.GetComponent<PhysFormMaterial>();
                metadata.elements.Add(new ElementMetadata
                {
                    name = floor.gameObject.name,
                    type = floor.Type.ToString().ToLower(),
                    materialId = mat?.MaterialId ?? "unknown",
                    properties = new Dictionary<string, object>
                    {
                        { "elevation", floor.Elevation },
                        { "thickness", floor.Thickness },
                        { "area", floor.Area },
                        { "perimeter", floor.Perimeter }
                    },
                    physics = mat != null ? new PhysicsProperties
                    {
                        density = mat.Density,
                        frictionStatic = mat.FrictionStatic,
                        frictionDynamic = mat.FrictionDynamic,
                        rfPenetrationLoss = mat.RfPenetrationLoss,
                        rfReflectionLoss = mat.RfReflectionLoss,
                        thermalConductivity = mat.ThermalConductivity,
                        thermalCapacity = mat.ThermalCapacity,
                        acousticAbsorption = mat.AcousticAbsorption,
                        acousticTransmissionLoss = mat.AcousticTransmissionLoss
                    } : null
                });
            }
            
            // Write JSON
            string json = JsonUtility.ToJson(metadata, true);
            File.WriteAllText(path, json);
        }
        
        [System.Serializable]
        private class PhysFormExportMetadata
        {
            public string name;
            public string exportDate;
            public List<ElementMetadata> elements;
        }
        
        [System.Serializable]
        private class ElementMetadata
        {
            public string name;
            public string type;
            public string materialId;
            public Dictionary<string, object> properties;
            public PhysicsProperties physics;
        }
        
        [System.Serializable]
        private class PhysicsProperties
        {
            public float density;
            public float frictionStatic;
            public float frictionDynamic;
            public float rfPenetrationLoss;
            public float rfReflectionLoss;
            public float thermalConductivity;
            public float thermalCapacity;
            public float acousticAbsorption;
            public float acousticTransmissionLoss;
        }
    }
}
