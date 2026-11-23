using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CoheteVoxelTools
{
    public class VariantImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/CoheteVoxel/Variants/") || !assetPath.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)) return;
            var m=(ModelImporter)assetImporter;
            m.importCameras=false; m.importLights=false; m.importAnimation=false;
            m.importNormals=ModelImporterNormals.Import; m.importTangents=ModelImporterTangents.CalculateMikk;
            m.globalScale=1; m.useFileScale=true;
            m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        }
    }
    [InitializeOnLoad]
    public static class VariantsSetup
    {
        const string Root="Assets/CoheteVoxel";
        [Serializable] public class Entry { public string id; public string assetPath; public float x; public int pieces; }
        [Serializable] public class Layout { public Entry[] models; }
        static VariantsSetup() { EditorApplication.delayCall+=Auto; }
        static void Auto()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall+=Auto; return; }
            if (File.Exists(Root+"/Variants/layout.json") && !File.Exists(Root+"/Variants/Cohetes_Comparacion.prefab")) Build();
        }
        [MenuItem("Tools/Cohete Voxel/Preparar variantes al costado")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/VX_Hull.mat")==null) Setup.Build();
            var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Root+"/Variants/layout.json"));
            string[] names={"VX_Hull","VX_Metal","VX_Glass","VX_Light"};
            var gallery=new GameObject("Cohetes_Comparacion");
            try
            {
                foreach (var entry in layout.models)
                {
                    if (entry.id!="Actual")
                    {
                        var importer=(ModelImporter)AssetImporter.GetAtPath(entry.assetPath);
                        foreach (var name in names)
                        {
                            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+name+".mat");
                            if (material==null) throw new InvalidOperationException("Falta material "+name);
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),material);
                        }
                        importer.SaveAndReimport();
                    }
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(entry.assetPath);
                    if (model==null) throw new InvalidOperationException("Falta modelo "+entry.assetPath);
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name=entry.id; instance.transform.SetParent(gallery.transform,false);
                    instance.transform.localPosition=new Vector3(entry.x,0,0);
                    var renderers=instance.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length!=entry.pieces) throw new InvalidOperationException("Numero de piezas incorrecto: "+entry.id);
                    foreach (var r in renderers) foreach (var m in r.sharedMaterials)
                        if (m==null || m.shader.name!="Universal Render Pipeline/Lit" || m.GetTexture("_BaseMap")==null)
                            throw new InvalidOperationException("Material incorrecto: "+entry.id+" / "+r.name);
                    if (entry.id!="Actual" && !File.Exists(Root+"/Variants/"+entry.id+".prefab"))
                    {
                        // Save a separate origin-centered variant, preserving the comparison position.
                        instance.transform.localPosition=Vector3.zero;
                        PrefabUtility.SaveAsPrefabAsset(instance,Root+"/Variants/"+entry.id+".prefab");
                        instance.transform.localPosition=new Vector3(entry.x,0,0);
                    }
                }
                if (!File.Exists(Root+"/Variants/Cohetes_Comparacion.prefab"))
                    PrefabUtility.SaveAsPrefabAsset(gallery,Root+"/Variants/Cohetes_Comparacion.prefab");
                AssetDatabase.SaveAssets();
                File.WriteAllText(Root+"/Variants/import_validation.json","{\"validated_in_unity\":true,\"models\":4,\"materials\":\"URP/Lit shared atlas\"}");
                Debug.Log("VX_VARIANTS_UNITY_OK: cuatro cohetes al costado, materiales URP y prefabs.");
            }
            finally { UnityEngine.Object.DestroyImmediate(gallery); }
        }
    }
}
