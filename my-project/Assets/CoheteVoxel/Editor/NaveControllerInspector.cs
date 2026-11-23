using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NaveController))]
public class NaveControllerInspector : Editor
{
    [InitializeOnLoadMethod]
    static void ApplyPendingSteeringPreset()
    {
        EditorApplication.delayCall += () =>
        {
            const string folder = CoheteVoxelTools.RocketVerticalRouteSetup.Folder;
            const string revision = "steering-responsive-v1";
            string request = folder + "/validation_requested.txt", applied = folder + "/validation_applied.txt";
            if (System.IO.File.Exists(request) && System.IO.File.ReadAllText(request).Trim() == revision &&
                (!System.IO.File.Exists(applied) || System.IO.File.ReadAllText(applied).Trim() != revision)) ApplyAgileSteering();
        };
    }

    [MenuItem("Tools/Cohete Voxel/Aplicar giro agil sin guardar escena")]
    public static void ApplyAgileSteering()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var ship in Object.FindObjectsByType<NaveController>())
        {
            if (ship.gameObject.scene.path != CoheteVoxelTools.RocketFlightIntegration.ScenePath) continue;
            var data = new SerializedObject(ship);
            data.FindProperty("diferenciaEmpuje").floatValue = .8f;
            data.FindProperty("velocidadAngularMaxima").floatValue = 1.6f;
            data.FindProperty("respuestaDireccion").floatValue = 8f;
            if (data.ApplyModifiedProperties())
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(ship);
                Debug.Log("VX_STEERING_PRESET_APPLIED: giro agil aplicado sin guardar otros cambios de escena.", ship);
            }
            // No guardar: conservar cualquier otro cambio pendiente del usuario.
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if(!Application.isPlaying)return;
        var ship=(NaveController)target;
        EditorGUILayout.Space();EditorGUILayout.LabelField("Estado fisico en vivo",EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Contacto",ship.EnSuelo ? "En suelo: giro por motores bloqueado" : "En aire");
        EditorGUILayout.LabelField("Control de giro",ship.PuedeGirar ? "Disponible con A/D" : "Requiere aire y potencia");
        using(new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.FloatField("Entrada A/D",ship.DireccionLeida);
            EditorGUILayout.FloatField("Reparto de giro",ship.DireccionAplicada);
            if(ship.Body!=null)EditorGUILayout.EnumFlagsField("Restricciones activas",ship.Body.constraints);
            if(ship.Body!=null)EditorGUILayout.FloatField("Velocidad giro Z",ship.Body.angularVelocity.z);
            if(ship.Body!=null)EditorGUILayout.Vector3Field("Velocidad (m/s)",ship.Body.linearVelocity);
            for(int i=0;i<4;i++)EditorGUILayout.Slider("Potencia relativa motor "+(i+1),ship.PotenciaMotor(i),0,1.85f);
        }
        Repaint();
    }
}
