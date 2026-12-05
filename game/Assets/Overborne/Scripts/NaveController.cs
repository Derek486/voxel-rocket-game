using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class NaveController : MonoBehaviour
{
    [Header("Entradas: teclado y mando")]
    [SerializeField] private InputActionAsset acciones;
    [Header("Propulsión")]
    [SerializeField, Min(0)] private float fuerzaPropulsion = 28f;
    [SerializeField, Min(.01f)] private float respuestaMotor = .18f;
    [SerializeField, Min(0)] private float velocidadHorizontalMaxima = 12f;
    [SerializeField, Min(0)] private float velocidadAscensoMaxima = 16f;
    [SerializeField, Min(0)] private float velocidadCaidaMaxima = 20f;
    [Header("Giro por empuje diferencial")]
    [SerializeField, Range(0, .85f)] private float diferenciaEmpuje = .8f;
    [SerializeField, Min(.001f)] private float distanciaSuelo = .06f;
    [SerializeField] private LayerMask capasSuelo = ~0;
    [SerializeField, Min(.01f)] private float velocidadAngularMaxima = 1.6f;
    [SerializeField, Min(.01f)] private float respuestaDireccion = 8f;
    [Header("Estabilidad de despegue")]
    [SerializeField] private bool mantenerTrayectoriaVertical = true;
    [SerializeField, Range(0, .5f)] private float umbralGiroIntencional = .08f;
    public bool TrayectoriaVerticalActiva { get; private set; }
    public static RigidbodyConstraints RestriccionesVuelo => RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
    public static RigidbodyConstraints RestriccionesVerticales => RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
    [Header("Combustible")]
    [SerializeField, Min(.01f)] private float combustibleMaximo = 100f;
    [SerializeField, Min(0)] private float consumoPorSegundo = 15f;
    [SerializeField, Min(0)] private float regeneracionPorSegundo = 5f;
    [Header("Audio")]
    [SerializeField] private float inicioBucle = 2f;
    [SerializeField] private float finBucle = 5.8f;
    [SerializeField, Min(.01f)] private float duracionFadeIn = .3f;
    [SerializeField, Min(.01f)] private float duracionFadeOut = .5f;

    public float Fuel01 => combustibleActual / Mathf.Max(.01f, combustibleMaximo);
    public float CombustibleActual => combustibleActual;
    public float CombustibleMaximo => combustibleMaximo;
    public bool VueloHabilitado { get; private set; } = true;
    public bool EntradaPilotoHabilitada { get; private set; } = true;
    public float Throttle01 { get; private set; }
    public Rigidbody Body => rb;
    public bool EnSuelo { get; private set; }
    public bool PuedeGirar => !EnSuelo && Throttle01 > .01f;
    public float DireccionLeida => solicitudGiro;
    public float DireccionAplicada => giroSuave;
    public Vector3 PuntoEmpujeLocal(int index) => index >= 0 && index < puntosEmpuje.Length ? puntosEmpuje[index] : Vector3.zero;
    public float PotenciaMotor(int index) => index >= 0 && index < potencias.Length ? potencias[index] : 0;
    private readonly Vector3[] puntosEmpuje = new Vector3[4];
    private readonly float[] potencias = new float[4];
    private readonly RaycastHit[] impactosSuelo = new RaycastHit[16];
    private Collider[] colisiones;
    private Bounds[] formasSuelo;
    private int numeroFormasSuelo;
    private RocketThrusterEffects efectos;

    public event Action Reiniciada;
    private float combustibleActual, volumenOriginal, solicitudMotor, solicitudGiro, solicitudFreno, giroSuave;
    private bool combustibleAgotado, tieneFoco = true;
    private AudioSource audioSource;
    private Rigidbody rb;
    private RocketInputActions entradas;
    private InputActionMap flight;
    private InputAction thrust, steer, brake, reset;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); audioSource = GetComponent<AudioSource>();
        rb.isKinematic = false; rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        CentrarModeloVisual();
        TrayectoriaVerticalActiva = mantenerTrayectoriaVertical;
        rb.constraints = TrayectoriaVerticalActiva ? RestriccionesVerticales : RestriccionesVuelo;
        RocketConvexColliders.Ensure(transform);
        RecalcularMasaCentrada();
        rb.maxAngularVelocity = velocidadAngularMaxima;
        colisiones = GetComponentsInChildren<Collider>();
        CrearSondasSuelo();
        ConfigurarPuntosEmpuje();
        efectos = new RocketThrusterEffects(transform, puntosEmpuje);
        ActualizarSuelo();
        // Damping is authored on Rigidbody in the Inspector; respect those values.
        combustibleActual = combustibleMaximo;
        posicionInicial = rb.position;
        rotacionInicial = mantenerTrayectoriaVertical ? Quaternion.identity : rb.rotation;
        rb.rotation = rotacionInicial; rb.WakeUp();
        volumenOriginal = audioSource.volume;
        audioSource.playOnAwake = false; audioSource.loop = true;
        audioSource.Stop(); audioSource.volume = 0;
    }
    void OnEnable()
    {
        entradas = new RocketInputActions(acciones);
        flight = entradas.Asset.FindActionMap("Flight", true);
        thrust = flight.FindAction("Thrust", true); steer = flight.FindAction("Steer", true);
        brake = flight.FindAction("Brake", true); reset = flight.FindAction("Reset", true);
        flight.Enable();
    }
    void OnDisable()
    {
        entradas?.Dispose(); entradas = null;
        LimpiarEntrada();
        if (audioSource != null) { audioSource.Stop(); audioSource.volume = 0; }
    }
    void OnDestroy() { efectos?.Dispose(); RocketConvexColliders.ReleaseRuntimeMeshes(transform); }
    void LateUpdate() { efectos?.Update(potencias); }
    void OnApplicationFocus(bool focused)
    {
        tieneFoco = focused;
        if (!focused) { LimpiarEntrada(); if (audioSource != null) audioSource.Stop(); }
    }
    void LimpiarEntrada()
    {
        solicitudMotor = solicitudGiro = solicitudFreno = giroSuave = 0; Throttle01 = 0;
        Array.Clear(potencias, 0, potencias.Length); efectos?.Update(potencias);
    }
    void Update()
    {
        if (!tieneFoco || Time.timeScale <= 0)
        {
            LimpiarEntrada(); ActualizarAudioPropulsion(); return;
        }
        bool pilotando = VueloHabilitado && EntradaPilotoHabilitada;
        solicitudMotor = pilotando ? Mathf.Clamp01(thrust.ReadValue<float>()) : 0;
        solicitudGiro = pilotando ? Mathf.Clamp(steer.ReadValue<float>(), -1, 1) : 0;
        solicitudFreno = pilotando ? Mathf.Clamp01(brake.ReadValue<float>()) : 0;
        if (EntradaPilotoHabilitada && reset.WasPressedThisFrame()) Reiniciar();
        ActualizarAudioPropulsion();
    }
    void FixedUpdate()
    {
        if (!VueloHabilitado) return;
        float dt = Time.fixedDeltaTime;
        ActualizarSuelo();
        float motor = Throttle01;
        float pedido = tieneFoco ? solicitudMotor * (1 - Mathf.Clamp01(solicitudFreno)) : 0;
        RocketFlightDynamics.StepMotor(ref combustibleActual, ref motor, ref combustibleAgotado,
            pedido, combustibleMaximo, consumoPorSegundo, regeneracionPorSegundo, respuestaMotor, dt);
        Throttle01 = motor;
        float giroPermitido = RocketFlightDynamics.PoweredSteering(
            solicitudGiro, Throttle01, EnSuelo, umbralGiroIntencional);
        if (Mathf.Abs(giroPermitido) > 0 && (TrayectoriaVerticalActiva || rb.constraints != RestriccionesVuelo))
        {
            TrayectoriaVerticalActiva = false;
            rb.constraints = RestriccionesVuelo;
            RecalcularMasaCentrada();
            rb.maxAngularVelocity = velocidadAngularMaxima; rb.WakeUp();
        }
        if (TrayectoriaVerticalActiva)
        {
            // Preserve the original launch corridor despite tiny contact-solver corrections.
            Vector3 p = rb.position;
            if (p.x != posicionInicial.x || p.z != posicionInicial.z)
                rb.position = new Vector3(posicionInicial.x, p.y, posicionInicial.z);
        }
        // No counter-torque or target-angle servo. Only powered imbalance can command a turn.
        giroSuave = PuedeGirar ? Mathf.MoveTowards(giroSuave, giroPermitido, respuestaDireccion * dt) : 0;
        Vector3 eje = rb.rotation * Vector3.up;
        for (int i = 0; i < puntosEmpuje.Length; i++)
        {
            float fraccion = RocketFlightDynamics.EngineFraction(giroSuave, puntosEmpuje[i].x, diferenciaEmpuje);
            potencias[i] = Throttle01 * fraccion * 4;
            if (Throttle01 <= 0) continue;
            Vector3 punto = rb.position + rb.rotation * Vector3.Scale(puntosEmpuje[i], transform.lossyScale);
            rb.AddForceAtPosition(eje * (fuerzaPropulsion * Throttle01 * fraccion), punto, ForceMode.Force);
        }
        Vector3 v = rb.linearVelocity;
        v.x = Mathf.Clamp(v.x, -velocidadHorizontalMaxima, velocidadHorizontalMaxima);
        v.y = Mathf.Clamp(v.y, -velocidadCaidaMaxima, velocidadAscensoMaxima);
        rb.linearVelocity = v;
    }
    private void ConfigurarPuntosEmpuje()
    {
        string[] labels = { "FL", "FR", "RL", "RR" };
        var visual = transform.Find("Visual_Cohete_Voxel");
        var meshes = visual == null ? new MeshFilter[0] : visual.GetComponentsInChildren<MeshFilter>();
        for (int i = 0; i < labels.Length; i++)
        {
            var nozzle = Array.Find(meshes, f => f.name == "11_Nozzle_" + labels[i] && f.sharedMesh != null);
            if (nozzle != null) puntosEmpuje[i] = transform.InverseTransformPoint(nozzle.transform.TransformPoint(nozzle.sharedMesh.bounds.center));
            else puntosEmpuje[i] = new Vector3((i % 2 == 0 ? -1 : 1) * .21f, -.71f, (i < 2 ? -1 : 1) * .21f);
        }
    }
    private void CrearSondasSuelo()
    {
        formasSuelo = new Bounds[colisiones.Length]; numeroFormasSuelo = 0;
        foreach (var c in colisiones)
        {
            if (c == null || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy || c.attachedRigidbody != rb) continue;
            Bounds shape;
            if (c is MeshCollider mesh && mesh.sharedMesh != null) shape = mesh.sharedMesh.bounds;
            else if (c is BoxCollider box) shape = new Bounds(box.center, box.size);
            else continue;
            Matrix4x4 local = transform.worldToLocalMatrix * c.transform.localToWorldMatrix;
            Bounds bodyShape = new Bounds(); bool first = true;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = shape.center + Vector3.Scale(shape.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 point = local.MultiplyPoint3x4(corner);
                if (first) { bodyShape = new Bounds(point, Vector3.zero); first = false; } else bodyShape.Encapsulate(point);
            }
            formasSuelo[numeroFormasSuelo++] = bodyShape;
        }
    }
    private Bounds FormaSueloFisica(int index)
    {
        return RocketGroundProbeMath.WorldBounds(formasSuelo[index], transform.lossyScale, rb.position, rb.rotation);
    }
    private void ActualizarSuelo()
    {
        EnSuelo = false; if (formasSuelo == null || numeroFormasSuelo == 0) return;
        // Queries use the physical Rigidbody pose, never interpolated renderer/Collider bounds.
        float lowest = float.PositiveInfinity;
        for (int i = 0; i < numeroFormasSuelo; i++) lowest = Mathf.Min(lowest, FormaSueloFisica(i).min.y);
        for (int shape = 0; shape < numeroFormasSuelo; shape++)
        {
            Bounds b = FormaSueloFisica(shape); if (b.min.y > lowest + distanciaSuelo) continue;
            for (int i = 0; i < 5; i++)
            {
                float x = i == 0 ? 0 : ((i & 1) == 0 ? -.8f : .8f);
                float z = i == 0 ? 0 : ((i & 2) == 0 ? -.8f : .8f);
                Vector3 origin = new Vector3(b.center.x + b.extents.x * x, lowest + .04f, b.center.z + b.extents.z * z);
                int count = Physics.RaycastNonAlloc(origin, Vector3.down, impactosSuelo, .04f + distanciaSuelo, capasSuelo, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < count; j++)
                {
                    var hit = impactosSuelo[j];
                    if (hit.collider != null && hit.collider.attachedRigidbody != rb &&
                        !hit.collider.transform.IsChildOf(transform) && hit.normal.y > .55f)
                    { EnSuelo = true; return; }
                }
            }
        }
    }
    public void Reiniciar()
    {
        VueloHabilitado = true;
        LimpiarEntrada(); combustibleActual = combustibleMaximo; combustibleAgotado = false;
        TrayectoriaVerticalActiva = mantenerTrayectoriaVertical;
        rb.constraints = TrayectoriaVerticalActiva ? RestriccionesVerticales : RestriccionesVuelo;
        rb.isKinematic = false; rb.useGravity = true;
        rb.position = posicionInicial; rb.rotation = rotacionInicial;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.WakeUp();
        audioSource.Stop(); audioSource.volume = 0;
        ActualizarSuelo();
        Reiniciada?.Invoke();
    }
    /// <summary>Recarga inmediata; permite volver a encender incluso tras agotar el deposito.</summary>
    public float RestaurarCombustible(float cantidad)
    {
        if (float.IsNaN(cantidad) || float.IsInfinity(cantidad) || cantidad <= 0) return 0;
        float anterior = combustibleActual;
        combustibleActual = Mathf.Clamp(combustibleActual + cantidad, 0, combustibleMaximo);
        if (combustibleActual > 0) combustibleAgotado = false;
        return combustibleActual - anterior;
    }
    public void HabilitarEntradaPiloto(bool habilitada)
    {
        if (EntradaPilotoHabilitada == habilitada) return;
        EntradaPilotoHabilitada = habilitada;
        if (!habilitada) LimpiarEntrada();
    }
    /// <summary>Finaliza el intento sin desactivar el componente ni la entrada de reinicio.</summary>
    public void DetenerVuelo()
    {
        VueloHabilitado = false;
        LimpiarEntrada();
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        audioSource.Stop(); audioSource.volume = 0;
    }
    public void CentrarModeloVisual()
    {
        var visual = transform.Find("Visual_Cohete_Voxel"); if (visual == null) return;
        bool first = true; Bounds bounds = new Bounds();
        foreach (var filter in visual.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;
            Bounds b = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 point = transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
            }
        }
        if (!first) visual.localPosition -= new Vector3(bounds.center.x, 0, bounds.center.z);
    }
    public void RecalcularMasaCentrada()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        var collisionRoot = transform.Find("FlightColliders");
        if (collisionRoot == null)
        {
            rb.ResetCenterOfMass(); Vector3 center = rb.centerOfMass;
            rb.centerOfMass = new Vector3(0, center.y, 0); rb.ResetInertiaTensor(); return;
        }
        var boxes = collisionRoot.GetComponentsInChildren<Collider>();
        var centers = new Vector3[boxes.Length]; var sizes = new Vector3[boxes.Length];
        float volume = 0, momentY = 0;
        for (int i = 0; i < boxes.Length; i++)
        {
            if (!boxes[i].enabled || boxes[i].isTrigger) continue;
            Bounds shape;
            if (boxes[i] is BoxCollider box) shape = new Bounds(box.center, box.size);
            else if (boxes[i] is MeshCollider mesh && mesh.sharedMesh != null) shape = mesh.sharedMesh.bounds;
            else continue;
            Vector3 scale = boxes[i].transform.lossyScale, parentScale = transform.lossyScale;
            sizes[i] = Vector3.Scale(shape.size, new Vector3(
                Mathf.Abs(scale.x / parentScale.x), Mathf.Abs(scale.y / parentScale.y), Mathf.Abs(scale.z / parentScale.z)));
            centers[i] = transform.InverseTransformPoint(boxes[i].transform.TransformPoint(shape.center));
            float v = sizes[i].x * sizes[i].y * sizes[i].z;
            volume += v; momentY += v * centers[i].y;
        }
        if (volume <= 0) return;
        Vector3 massCenter = new Vector3(0, momentY / volume, 0), inertia = Vector3.zero;
        for (int i = 0; i < boxes.Length; i++)
        {
            Vector3 size = sizes[i], d = centers[i] - massCenter;
            float mass = rb.mass * size.x * size.y * size.z / volume;
            inertia.x += mass * ((size.y * size.y + size.z * size.z) / 12f + d.y * d.y + d.z * d.z);
            inertia.y += mass * ((size.x * size.x + size.z * size.z) / 12f + d.x * d.x + d.z * d.z);
            inertia.z += mass * ((size.x * size.x + size.y * size.y) / 12f + d.x * d.x + d.y * d.y);
        }
        rb.centerOfMass = massCenter; rb.inertiaTensor = inertia;
        rb.inertiaTensorRotation = Quaternion.identity;
    }
    private void ActualizarAudioPropulsion()
    {
        if (audioSource.clip == null) return;
        bool activo = Throttle01 > .01f && tieneFoco && Time.timeScale > 0;
        if (activo && !audioSource.isPlaying) { audioSource.volume = 0; audioSource.Play(); }
        if (!audioSource.isPlaying) return;
        float fin = Mathf.Clamp(finBucle, .02f, Mathf.Max(.02f, audioSource.clip.length - .02f));
        float inicio = Mathf.Clamp(inicioBucle, 0, fin - .02f);
        if (activo && audioSource.time >= fin) audioSource.time = inicio;
        float duracion = activo ? duracionFadeIn : duracionFadeOut;
        audioSource.volume = Mathf.MoveTowards(audioSource.volume, activo ? volumenOriginal * Throttle01 : 0,
            volumenOriginal * Time.unscaledDeltaTime / Mathf.Max(.01f, duracion));
        audioSource.pitch = Mathf.Lerp(.92f, 1.08f, Throttle01);
        if (!activo && audioSource.volume <= 0) audioSource.Stop();
    }
}
