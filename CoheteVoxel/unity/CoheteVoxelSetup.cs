// Scoped exclusively to Assets/CoheteVoxel. No scene or project setting changes.
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace CoheteVoxelTools
{
    public class PixelImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath != "Assets/CoheteVoxel/Textures/VX_PixelAtlas.png") return;
            var t = (TextureImporter)assetImporter;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.wrapMode = TextureWrapMode.Clamp;
            t.sRGBTexture = true;
            t.alphaSource = TextureImporterAlphaSource.None;
        }
        void OnPreprocessModel()
        {
            if (assetPath != "Assets/CoheteVoxel/CoheteVoxel.fbx") return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = false;
            m.importLights = false;
            m.importAnimation = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.globalScale = 1;
            m.useFileScale = true;
            m.isReadable = false;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
    [InitializeOnLoad]
    public static class Setup
    {
        const string Root = "Assets/CoheteVoxel";
        static Setup() { EditorApplication.delayCall += AutoSetup; }
        static void AutoSetup()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += AutoSetup; return; }
            if (File.Exists(Root + "/CoheteVoxel.fbx") && !File.Exists(Root + "/CoheteVoxel.prefab")) Build();
        }
        [MenuItem("Tools/Cohete Voxel/Preparar materiales y prefab")]
        public static void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP/Lit no disponible en este proyecto.");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/VX_PixelAtlas.png");
            if (texture == null) throw new InvalidOperationException("Falta VX_PixelAtlas.png.");
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Root + "/CoheteVoxel.fbx");
            string[] names = { "VX_Hull", "VX_Metal", "VX_Glass", "VX_Light" };
            float[] metallic = { .15f, .65f, .45f, .15f };
            float[] smoothness = { .3f, .52f, .78f, .65f };
            for (int i=0; i<names.Length; i++)
            {
                string path = Root + "/Materials/" + names[i] + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader); mat.name = names[i];
                    mat.SetTexture("_BaseMap", texture); mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Metallic", metallic[i]); mat.SetFloat("_Smoothness", smoothness[i]);
                    if (i == 3)
                    {
                        mat.EnableKeyword("_EMISSION"); mat.SetTexture("_EmissionMap", texture);
                        mat.SetColor("_EmissionColor", Color.white * .65f);
                    }
                    AssetDatabase.CreateAsset(mat, path);
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),names[i]),mat);
            }
            importer.SaveAndReimport(); AssetDatabase.SaveAssets();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/CoheteVoxel.fbx");
            if (!File.Exists(Root + "/CoheteVoxel.prefab"))
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                try { PrefabUtility.SaveAsPrefabAsset(instance, Root + "/CoheteVoxel.prefab"); }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderers) foreach (var mat in r.sharedMaterials)
                if (mat == null || mat.shader != shader || mat.GetTexture("_BaseMap") != texture)
                    throw new InvalidOperationException("Material sin configurar: " + r.name);
            if (texture.filterMode != FilterMode.Point) throw new InvalidOperationException("Filtro de textura incorrecto.");
            File.WriteAllText(Root + "/import_validation.json", "{\"validated_in_unity\":true,\"mesh_renderers\":" + renderers.Length + ",\"shader\":\"URP/Lit\",\"filter\":\"Point\"}");
            Debug.Log("VX_UNITY_OK: " + renderers.Length + " mesh renderers, URP/Lit, Point texture, prefab listo.");
        }
    }
}
