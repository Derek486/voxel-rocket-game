using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform objetivo;
    [SerializeField] private Vector3 offset = new Vector3(0, 2.5f, -12);
    [SerializeField] private Vector3 centroVisual = new Vector3(0, .3f, 0);
    [SerializeField, Min(.01f)] private float suavizado = .18f;
    [SerializeField, Min(0)] private float anticipacion = .22f;
    [SerializeField, Min(0)] private float anticipacionMaxima = 2.5f;
    [SerializeField, Min(0)] private float distanciaBoost = 2.3f;
    [SerializeField] private Vector2 limitesDistancia = new Vector2(8, 22);
    [SerializeField] private InputActionAsset acciones;
    public Transform Objetivo => objetivo;
    internal InputActionAsset ActionAsset => acciones;
    public bool BlockManualInput { get; set; }
    private Vector3 velocidadCamara, anticipacionSuave, velocidadAnticipacion;
    private Rigidbody body;
    private NaveController nave;
    private RocketInputActions entradas;
    private InputAction zoom, recenter;
    private Camera camara;
    private float distancia, distanciaInicial;
    private bool pendienteSnap = true, lateral;
    private bool perspectivaExterior;

    void OnEnable()
    {
        camara = GetComponent<Camera>();
        perspectivaExterior = camara.orthographic;
        distanciaInicial = Mathf.Clamp(offset.magnitude, limitesDistancia.x, limitesDistancia.y);
        distancia = distanciaInicial;
        entradas = new RocketInputActions(acciones);
        var map = entradas.Asset.FindActionMap("Camera", true);
        zoom = map.FindAction("Zoom", true); recenter = map.FindAction("Recenter", true); map.Enable();
        Vincular(); pendienteSnap = true;
    }
    void OnDisable()
    {
        if (nave != null) nave.Reiniciada -= Snap;
        entradas?.Dispose(); entradas = null;
    }
    void Vincular()
    {
        if (nave != null) nave.Reiniciada -= Snap;
        body = objetivo == null ? null : objetivo.GetComponentInParent<Rigidbody>();
        nave = objetivo == null ? null : objetivo.GetComponentInParent<NaveController>();
        if (nave != null) nave.Reiniciada += Snap;
    }
    public void SetTarget(Transform target, bool sideView = false)
    {
        objetivo = target;
        lateral = sideView;
        camara.orthographic = lateral || perspectivaExterior;
        Vincular();
        Snap();
    }
    public void Snap() { pendienteSnap = true; velocidadCamara = velocidadAnticipacion = anticipacionSuave = Vector3.zero; }
    void LateUpdate()
    {
        if (objetivo == null || Time.timeScale <= 0) return;
        float dt = Time.deltaTime;
        if (!BlockManualInput)
        {
            float scroll = zoom.ReadValue<float>();
            if (zoom.activeControl != null && zoom.activeControl.device is Mouse) distancia -= scroll * .007f;
            else distancia -= scroll * dt * 5f;
            distancia = Mathf.Clamp(distancia, limitesDistancia.x, limitesDistancia.y);
            if (recenter.WasPressedThisFrame()) { distancia = distanciaInicial; Snap(); }
        }
        Vector3 prediccion = body == null ? Vector3.zero : Vector3.ClampMagnitude(body.linearVelocity * anticipacion, anticipacionMaxima);
        prediccion.z = 0;
        anticipacionSuave = Vector3.SmoothDamp(anticipacionSuave, prediccion, ref velocidadAnticipacion, .35f, Mathf.Infinity, dt);
        Vector3 foco = (nave == null ? objetivo.TransformPoint(centroVisual) : objetivo.position + centroVisual) + anticipacionSuave;
        Vector3 direccion = lateral ? new Vector3(0, .06f, -1).normalized :
            offset.sqrMagnitude > .01f ? offset.normalized : Vector3.back;
        float impulso = nave == null ? 0 : nave.Boost01;
        float distanciaVuelo = Mathf.Min(limitesDistancia.y, distancia + impulso * distanciaBoost);
        if (camara.orthographic)
            camara.orthographicSize = Mathf.Lerp(camara.orthographicSize, distanciaVuelo * (nave == null ? .39f : .55f),
                pendienteSnap ? 1 : 1 - Mathf.Exp(-5 * dt));
        Vector3 deseada = foco + direccion * distanciaVuelo;
        bool salto = (deseada - transform.position).sqrMagnitude > 900;
        if (pendienteSnap || salto) { transform.position = deseada; pendienteSnap = false; }
        else transform.position = Vector3.SmoothDamp(transform.position, deseada, ref velocidadCamara, suavizado, Mathf.Infinity, dt);
        Quaternion rotacion = Quaternion.LookRotation(-direccion, Vector3.up);
        transform.rotation = rotacion; // No inherited ship roll or angular jitter.
        float fov = 58f + (body == null ? 0 : Mathf.Clamp01(body.linearVelocity.magnitude / 18f) * 5f);
        camara.fieldOfView = Mathf.Lerp(camara.fieldOfView, fov, 1 - Mathf.Exp(-3 * dt));
    }
}
