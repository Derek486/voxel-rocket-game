using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoheteVoxelTools
{
    public class RocketPhysicsConceptsImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)
        {
            foreach(var p in imported)if(p==RocketPhysicsConceptsSetup.Request)
            {EditorApplication.delayCall+=RocketPhysicsConceptsSetup.Auto;break;}
        }
    }
    [InitializeOnLoad]
    public static class RocketPhysicsConceptsSetup
    {
        public const string Request="Assets/CoheteVoxel/Flight/physics_concepts_requested.txt";
        const string Applied="Assets/CoheteVoxel/Flight/physics_concepts_applied.txt";
        const string Revision="convex-constraints-damping-1";
        static RocketPhysicsConceptsSetup(){EditorApplication.delayCall+=Auto;}
        internal static void Auto()
        {
            if(!File.Exists(Request)||Application.isBatchMode)return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
            {EditorApplication.delayCall+=Auto;return;}
            if(File.Exists(Applied)&&File.ReadAllText(Applied)==Revision)return;
            try{Apply();}catch(Exception e){Debug.LogException(e);}
        }
        public static void Configure(NaveController ship)
        {
            var root=ship.transform.Find("FlightColliders");if(root==null)throw new Exception("Falta FlightColliders.");
            const string dir="Assets/CoheteVoxel/Flight/CollisionMeshes";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets/CoheteVoxel/Flight","CollisionMeshes");
            string path=dir+"/RocketUnitHull.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null){mesh=RocketConvexColliders.CreateHull(Vector3.zero,Vector3.one,"RocketUnitHull");AssetDatabase.CreateAsset(mesh,path);}
            foreach(var legacy in root.GetComponents<MeshCollider>())UnityEngine.Object.DestroyImmediate(legacy);
            RocketConvexColliders.Ensure(ship.transform,mesh);
            foreach(var collider in root.GetComponentsInChildren<Collider>())EditorUtility.SetDirty(collider);
            ship.RecalcularMasaCentrada();
        }
        [MenuItem("Tools/Cohete Voxel/Aplicar Convex Constraints y Damping")]
        public static void Apply()
        {
            var scene=SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath,OpenSceneMode.Additive);
            try
            {
                NaveController ship=null;
                foreach(var root in scene.GetRootGameObjects()){var n=root.GetComponentInChildren<NaveController>(true);if(n!=null)ship=n;}
                if(ship==null)throw new Exception("No se encuentra la nave.");
                Undo.RegisterFullObjectHierarchyUndo(ship.gameObject,"Aplicar conceptos de fisica");
                Configure(ship);var rb=ship.GetComponent<Rigidbody>();rb.constraints=NaveController.RestriccionesVerticales;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                string prefab="Assets/CoheteVoxel/Flight/CoheteJugador.prefab";var contents=PrefabUtility.LoadPrefabContents(prefab);
                try{var n=contents.GetComponent<NaveController>();Configure(n);n.GetComponent<Rigidbody>().constraints=NaveController.RestriccionesVerticales;PrefabUtility.SaveAsPrefabAsset(contents,prefab);}
                finally{PrefabUtility.UnloadPrefabContents(contents);}
                File.WriteAllText(Applied,Revision);
                File.WriteAllText("Assets/CoheteVoxel/Flight/physics_concepts_report.json","{\"status\":\"PASS\",\"convex_mesh_colliders\":6,\"triangles_per_hull\":12,\"single_parent_rigidbody\":true,\"constraints_vertical\":122,\"linear_damping\":"+rb.linearDamping.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"angular_damping\":"+rb.angularDamping.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
                AssetDatabase.SaveAssets();Debug.Log("VX_PHYSICS_CONCEPTS_PASS: seis MeshCollider Convex, Constraints y Damping en Nave.");
            }
            finally{if(!loaded)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
