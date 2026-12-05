using UnityEngine;

/// <summary>Recorrido manual XY. Los triggers deben cruzarse en orden; R reinicia todo.</summary>
public class RocketRoute : MonoBehaviour
{
    public enum RouteState { Flying, Crashed, Completed }

    [SerializeField] private NaveController nave;
    [SerializeField] private RocketRouteCheckpoint[] puntos = new RocketRouteCheckpoint[0];
    [SerializeField] private RocketFuelPickup[] recargas = new RocketFuelPickup[0];
    [SerializeField] private Bounds limites = new Bounds(new Vector3(0, 54, 0), new Vector3(64, 132, 16));
    [SerializeField, Min(.1f)] private float demoraReinicio = 1.5f;
    [SerializeField] private bool mostrarAyuda = true;
    [SerializeField] private bool detenerNaveAlCompletar = true;

    public RouteState Estado { get; private set; }
    public int SiguienteIndice { get; private set; }
    public int TotalPuntos => puntos.Length;
    public int RecargasRecogidas { get; private set; }
    public NaveController Nave => nave;
    public RocketRouteCheckpoint SiguientePunto => SiguienteIndice < puntos.Length ? puntos[SiguienteIndice] : null;
    private bool EnCurso => Estado == RouteState.Flying || (Estado == RouteState.Completed && !detenerNaveAlCompletar);
    private float reiniciarEn, avisoHasta;
    private string aviso = "Despega de A y cruza las balizas en orden.";

    public void Configure(NaveController ship, RocketRouteCheckpoint[] checkpoints, RocketFuelPickup[] pickups, Bounds bounds)
    {
        nave = ship; puntos = checkpoints; recargas = pickups; limites = bounds;
    }

    void OnEnable()
    {
        if (nave != null) nave.Reiniciada += ResetRoute;
    }

    void Start()
    {
        if (nave == null || puntos.Length == 0)
        {
            Debug.LogError("Ruta sin nave o checkpoints configurados.", this);
            enabled = false; return;
        }
        ResetRoute();
    }

    void OnDisable()
    {
        if (nave != null) nave.Reiniciada -= ResetRoute;
    }

    void ResetRoute()
    {
        Estado = RouteState.Flying; SiguienteIndice = 0; RecargasRecogidas = 0;
        reiniciarEn = 0; avisoHasta = Time.time + 5;
        aviso = "Despega de A y cruza las balizas en orden.";
        foreach (var punto in puntos) if (punto != null) punto.SetReached(false);
        foreach (var recarga in recargas) if (recarga != null) recarga.ResetPickup();
    }

    void Update()
    {
        if (nave == null) return;
        if (Estado == RouteState.Crashed && Time.time >= reiniciarEn) nave.Reiniciar();
        else if (EnCurso && !limites.Contains(nave.Body.position))
            Crash(nave, "Fuera de la zona de vuelo");
    }

    public bool TryReach(RocketRouteCheckpoint point, NaveController ship)
    {
        if (ship != nave || Estado != RouteState.Flying || point == null || point != SiguientePunto) return false;
        point.SetReached(true); SiguienteIndice++;
        aviso = "Baliza " + SiguienteIndice + "/" + TotalPuntos + " alcanzada";
        avisoHasta = Time.time + 2;
        if (SiguienteIndice == puntos.Length)
        {
            Estado = RouteState.Completed;
            aviso = "Ruta A -> B completada. Pulsa R para repetir.";
            if (detenerNaveAlCompletar) nave.DetenerVuelo();
        }
        return true;
    }

    public bool CanCollect(NaveController ship) => ship == nave && EnCurso;

    public void NotifyFuel(float restored)
    {
        RecargasRecogidas++;
        aviso = "Combustible +" + Mathf.RoundToInt(restored);
        avisoHasta = Time.time + 2;
    }

    public void Crash(NaveController ship, string reason)
    {
        if (ship != nave || !EnCurso) return;
        Estado = RouteState.Crashed; aviso = reason + ". Reiniciando desde A...";
        reiniciarEn = Time.time + demoraReinicio;
        nave.DetenerVuelo();
    }

    void OnGUI()
    {
        if (!mostrarAyuda || nave == null) return;
        float scale = Mathf.Clamp(Screen.width / 1100f, .7f, 1.5f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.Box(new Rect(12, 12, 480, 126), "ASCENSO VOXEL  A -> B");
        GUI.Label(new Rect(24, 38, 460, 24), "Combustible: " + Mathf.CeilToInt(nave.Fuel01 * 100) + "%   |   Balizas: " + SiguienteIndice + "/" + TotalPuntos);
        GUI.Label(new Rect(24, 62, 460, 24), "WASD / flechas: vuelo | Shift: boost | Espacio: freno | R: reiniciar");
        string target = SiguientePunto == null ? "B" : SiguientePunto.name;
        GUI.Label(new Rect(24, 86, 460, 24), "Destino: " + target + " | Recargas: " + RecargasRecogidas + "/" + recargas.Length);
        if (Estado != RouteState.Flying || Time.time < avisoHasta)
            GUI.Label(new Rect(24, 110, 460, 24), aviso);
        GUI.matrix = previous;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan; Gizmos.DrawWireCube(limites.center, limites.size);
        Vector3 previous = nave != null ? nave.transform.position : transform.position;
        foreach (var point in puntos)
        {
            if (point == null) continue;
            Gizmos.DrawLine(previous, point.transform.position); previous = point.transform.position;
        }
    }
}
