using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton persistente durante la sesión que mantiene el estado de la run de Capítulo I
/// entre cambios de escena (Hub / Mapa / Niveles de Nave / Niveles a Pie).
/// </summary>
public sealed class Cap1RunManager : MonoBehaviour
{
    public static Cap1RunManager Instance { get; private set; }

    [SerializeField] Cap1MapGraph defaultMapGraph;
    [SerializeField] string hubSceneName = "Overborne_Cap1_Hub";

    public Cap1SessionState Session { get; } = new();
    public Cap1MapGraph DefaultMapGraph => defaultMapGraph;
    public string HubSceneName => hubSceneName;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (Session.ActiveMap == null && defaultMapGraph != null)
            Session.StartNewRun(defaultMapGraph);
    }

    public void StartNewRun(Cap1MapGraph mapOverride = null)
    {
        var map = mapOverride != null ? mapOverride : defaultMapGraph;
        Session.StartNewRun(map);
    }

    public void SetDefaultMapIfUnset(Cap1MapGraph map)
    {
        if (defaultMapGraph == null)
            defaultMapGraph = map;

        if (Session.ActiveMap == null && defaultMapGraph != null)
            Session.StartNewRun(defaultMapGraph);
    }

    /// <summary>
    /// Carga la escena asociada al nodo actual si existe en Build Settings;
    /// si está vacía o aún no existe, el Hub muestra la vista previa/simulador del nodo.
    /// </summary>
    public bool TryLoadCurrentNodeScene()
    {
        var node = Session.CurrentNode;
        if (node == null || string.IsNullOrWhiteSpace(node.SceneName))
            return false;

        if (!Application.CanStreamedLevelBeLoaded(node.SceneName))
            return false;

        SceneManager.LoadScene(node.SceneName);
        return true;
    }

    public void ReturnToHubScene()
    {
        LoadSceneByName(hubSceneName);
    }

    public bool LoadSceneByName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            return false;
        SceneManager.LoadScene(sceneName);
        return true;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (defaultMapGraph == null)
        {
            defaultMapGraph = UnityEditor.AssetDatabase.LoadAssetAtPath<Cap1MapGraph>(
                "Assets/Overborne/Gameplay/Content/Cap1/Cap1_MapGraph.asset");
        }
    }
#endif
}
