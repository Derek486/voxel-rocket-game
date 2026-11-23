using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CoheteVoxelTools
{
    public class VariantImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/CoheteVoxel/Variants/Textures/")) return;
            var t=(TextureImporter)assetImporter;
            t.filterMode=FilterMode.Point; t.mipmapEnabled=false;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.wrapMode=TextureWrapMode.Clamp; t.sRGBTexture=true;
            t.alphaSource=TextureImporterAlphaSource.None;
        }
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/CoheteVoxel/Variants/") || !assetPath.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)) return;
            var m=(ModelImporter)assetImporter;
            m.importCameras=false; m.importLights=false; m.importAnimation=false;
            m.importNormals=ModelImporterNormals.Import; m.importTangents=ModelImporterTangents.CalculateMikk;
            m.globalScale=1; m.useFileScale=true;
            m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        }
        static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)
        {
            foreach (var path in imported)
                if (path=="Assets/CoheteVoxel/Variants/style_revision.txt")
                { EditorApplication.delayCall+=VariantsSetup.Check; break; }
        }
    }
    [InitializeOnLoad]
    public static class VariantsSetup
    {
        const string Root="Assets/CoheteVoxel";
        const string Revision=Root+"/Variants/style_revision.txt";
        const string Applied=Root+"/Variants/style_applied.txt";
        [Serializable] public class Entry { public string id; public string assetPath; public string texturePath; public float x; public int pieces; }
        [Serializable] public class Layout { public Entry[] models; }
        static VariantsSetup() { EditorApplication.delayCall+=Check; }
        internal static void Check()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall+=Check; return; }
            if (File.Exists(Root+"/Variants/layout.json") &&
                (!File.Exists(Root+"/Variants/Cohetes_Comparacion.prefab") ||
                (File.Exists(Revision) && (!File.Exists(Applied) || File.ReadAllText(Revision)!=File.ReadAllText(Applied))))) Build();
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent=Path.GetDirectoryName(path).Replace('\\','/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
        [MenuItem("Tools/Cohete Voxel/Preparar variantes al costado")]
        public static void Build()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if (shader==null) throw new InvalidOperationException("Falta URP/Lit.");
            if (AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/VX_Hull.mat")==null) Setup.Build();
            var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Root+"/Variants/layout.json"));
            string[] names={"VX_Hull","VX_Metal","VX_Glass","VX_Light"};
            float[] metal={.15f,.65f,.45f,.15f}; float[] smooth={.3f,.52f,.78f,.65f};
            var gallery=new GameObject("Cohetes_Comparacion");
            try
            {
                foreach (var entry in layout.models)
                {
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(entry.texturePath);
                    if (texture==null || texture.filterMode!=FilterMode.Point)
                        throw new InvalidOperationException("Textura pixelada incorrecta: "+entry.id);
                    var importer=(ModelImporter)AssetImporter.GetAtPath(entry.assetPath);
                    string folder=entry.id=="Actual" ? Root+"/Materials" : Root+"/Variants/Materials/"+entry.id;
                    EnsureFolder(folder);
                    for (int i=0;i<names.Length;i++)
                    {
                        string path=folder+"/"+names[i]+".mat";
                        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material==null)
                        {
                            material=new Material(shader);material.name=entry.id+"_"+names[i];
                            material.SetColor("_BaseColor",Color.white);
                            material.SetFloat("_Metallic",metal[i]);material.SetFloat("_Smoothness",smooth[i]);
                            AssetDatabase.CreateAsset(material,path);
                        }
                        // Update each palette explicitly, including already-created prefabs.
                        material.shader=shader;material.SetTexture("_BaseMap",texture);
                        if (i==3)
                        {
                            material.EnableKeyword("_EMISSION");material.SetTexture("_EmissionMap",texture);
                            material.SetColor("_EmissionColor",Color.white*.65f);
                        }
                        EditorUtility.SetDirty(material);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),names[i]),material);
                    }
                    importer.SaveAndReimport();
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(entry.assetPath);
                    if (model==null) throw new InvalidOperationException("Falta modelo "+entry.assetPath);
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name=entry.id;instance.transform.SetParent(gallery.transform,false);
                    instance.transform.localPosition=new Vector3(entry.x,0,0);
                    var renderers=instance.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length!=entry.pieces) throw new InvalidOperationException("Numero de piezas incorrecto: "+entry.id);
                    foreach (var r in renderers) foreach (var m in r.sharedMaterials)
                        if (m==null || m.shader!=shader || m.GetTexture("_BaseMap")!=texture)
                            throw new InvalidOperationException("Paleta incorrecta: "+entry.id+" / "+r.name);
                    if (entry.id!="Actual" && !File.Exists(Root+"/Variants/"+entry.id+".prefab"))
                    {
                        instance.transform.localPosition=Vector3.zero;
                        PrefabUtility.SaveAsPrefabAsset(instance,Root+"/Variants/"+entry.id+".prefab");
                        instance.transform.localPosition=new Vector3(entry.x,0,0);
                    }
                }
                if (!File.Exists(Root+"/Variants/Cohetes_Comparacion.prefab"))
                    PrefabUtility.SaveAsPrefabAsset(gallery,Root+"/Variants/Cohetes_Comparacion.prefab");
                AssetDatabase.SaveAssets();
                if (File.Exists(Revision)) File.WriteAllText(Applied,File.ReadAllText(Revision));
                File.WriteAllText(Root+"/Variants/import_validation.json","{\"validated_in_unity\":true,\"models\":4,\"materials\":\"URP/Lit individual palettes\"}");
                Debug.Log("VX_VARIANTS_UNITY_OK: cuatro paletas independientes, de claro a oscuro.");
            }
            finally { UnityEngine.Object.DestroyImmediate(gallery); }
        }
    }
}
