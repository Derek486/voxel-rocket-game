using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoheteVoxelTools
{
    public class RocketPoweredFlightImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)
        {
            foreach(var path in imported)if(path==RocketPoweredFlightSetup.Request)
            {EditorApplication.delayCall+=RocketPoweredFlightSetup.Auto;break;}
        }
    }
    [InitializeOnLoad]
    public static class RocketPoweredFlightSetup
    {
        public const string Request="Assets/CoheteVoxel/Flight/powered_flight_requested.txt";
        const string Applied="Assets/CoheteVoxel/Flight/powered_flight_applied.txt";
        const string Revision="differential-thrust-1";
        static RocketPoweredFlightSetup(){EditorApplication.delayCall+=Auto;}
        internal static void Auto()
        {
            if(!File.Exists(Request)||Application.isBatchMode)return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
            {EditorApplication.delayCall+=Auto;return;}
            if(File.Exists(Applied)&&File.ReadAllText(Applied)==Revision)return;
            try{Apply();}catch(Exception e){Debug.LogException(e);}
        }
        public static void Configure(NaveController ship,Collider platform=null)
        {
            var rb=ship.GetComponent<Rigidbody>();rb.isKinematic=false;rb.useGravity=true;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints=NaveController.RestriccionesVerticales;
            ship.CentrarModeloVisual();RocketPhysicsConceptsSetup.Configure(ship);
            if(platform!=null)
            {
                var bounds=RocketFlightIntegration.LocalBounds(ship.transform,ship.transform.Find("Visual_Cohete_Voxel").GetComponentsInChildren<Renderer>());
                ship.transform.position=new Vector3(platform.bounds.center.x,platform.bounds.max.y-bounds.min.y+.012f,platform.bounds.center.z);
            }
            EditorUtility.SetDirty(rb);EditorUtility.SetDirty(ship);
            if(PrefabUtility.IsPartOfPrefabInstance(ship.transform))PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
        }
        [MenuItem("Tools/Cohete Voxel/Aplicar giro aereo por motores")]
        public static void Apply()
        {
            var scene=SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath,OpenSceneMode.Additive);
            try
            {
                NaveController ship=null;Collider platform=null;
                foreach(var root in scene.GetRootGameObjects())
                {
                    var n=root.GetComponentInChildren<NaveController>(true);if(n!=null)ship=n;
                    if(root.name=="Plataforma")platform=root.GetComponent<Collider>();
                }
                if(ship==null)throw new Exception("Falta Nave en SampleScene.");
                Undo.RegisterFullObjectHierarchyUndo(ship.gameObject,"Configurar giro por empuje diferencial");
                Configure(ship,platform);
                foreach(var root in scene.GetRootGameObjects())
                {
                    var camera=root.GetComponent<CameraController>();if(camera==null||camera.Objetivo!=ship.transform)continue;
                    var so=new SerializedObject(camera);
                    Vector3 center=so.FindProperty("centroVisual").vector3Value,offset=so.FindProperty("offset").vector3Value;
                    camera.transform.position=ship.transform.position+center+offset;
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                string path="Assets/CoheteVoxel/Flight/CoheteJugador.prefab";
                var contents=PrefabUtility.LoadPrefabContents(path);
                try{Configure(contents.GetComponent<NaveController>());PrefabUtility.SaveAsPrefabAsset(contents,path);}
                finally{PrefabUtility.UnloadPrefabContents(contents);}
                AssetDatabase.SaveAssets();File.WriteAllText(Applied,Revision);
                File.WriteAllText("Assets/CoheteVoxel/Flight/powered_flight_report.json","{\"status\":\"APPLIED\",\"gravity\":true,\"steering\":\"airborne and powered only\",\"actuation\":\"four AddForceAtPosition engines\"}");
                Debug.Log("VX_POWERED_FLIGHT_APPLIED: gravedad y giro aereo por motores diferenciales.");
            }
            finally{if(!loaded)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
