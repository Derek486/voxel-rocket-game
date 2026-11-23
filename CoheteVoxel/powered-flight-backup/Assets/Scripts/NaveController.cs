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
    [SerializeField, Min(0)] private float asistenciaFrenado = 2.2f;
    [Header("Rotación")]
    [SerializeField, Min(.01f)] private float fuerzaRotacion = 2.5f;
    [SerializeField, Min(.01f)] private float velocidadAngularMaxima = 1.2f;
    [SerializeField, Min(.01f)] private float respuestaDireccion = 5f;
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
    public float Throttle01 { get; private set; }
    public Rigidbody Body => rb;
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
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        CentrarModeloVisual();
        TrayectoriaVerticalActiva = mantenerTrayectoriaVertical;
        rb.constraints = TrayectoriaVerticalActiva ? RestriccionesVerticales : RestriccionesVuelo;
        RocketConvexColliders.Ensure(transform);
        RecalcularMasaCentrada();
        rb.maxAngularVelocity = velocidadAngularMaxima;
        // Damping is authored on Rigidbody in the Inspector; respect those values.
        combustibleActual = combustibleMaximo;
        posicionInicial = rb.position;
        rotacionInicial = mantenerTrayectoriaVertical ? Quaternion.identity : rb.rotation;
        rb.rotation = rotacionInicial;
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
    void OnDestroy() { RocketConvexColliders.ReleaseRuntimeMeshes(transform); }
    void OnApplicationFocus(bool focused)
    {
        tieneFoco = focused;
        if (!focused) { LimpiarEntrada(); if (audioSource != null) audioSource.Stop(); }
    }
    void LimpiarEntrada() { solicitudMotor = solicitudGiro = solicitudFreno = giroSuave = 0; Throttle01 = 0; }
    void Update()
    {
        if (!tieneFoco || Time.timeScale <= 0)
        {
            LimpiarEntrada(); ActualizarAudioPropulsion(); return;
        }
        solicitudMotor = Mathf.Clamp01(thrust.ReadValue<float>());
        solicitudGiro = Mathf.Clamp(steer.ReadValue<float>(), -1, 1);
        solicitudFreno = Mathf.Clamp01(brake.ReadValue<float>());
        if (reset.WasPressedThisFrame()) Reiniciar();
        ActualizarAudioPropulsion();
    }
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (!tieneFoco) return;
        float motor = Throttle01;
        RocketFlightDynamics.StepMotor(ref combustibleActual, ref motor, ref combustibleAgotado,
            solicitudMotor, combustibleMaximo, consumoPorSegundo, regeneracionPorSegundo, respuestaMotor, dt);
        Throttle01 = motor;
        if (TrayectoriaVerticalActiva && !RocketFlightDynamics.KeepVerticalPath(
            true, mantenerTrayectoriaVertical, solicitudGiro, umbralGiroIntencional))
        {
            // Unlock only on deliberate steering, never on contact jitter or stick noise.
            TrayectoriaVerticalActiva = false; rb.constraints = RestriccionesVuelo; rb.WakeUp();
        }
        Vector3 ejeEmpuje = TrayectoriaVerticalActiva ? Vector3.up : rb.rotation * Vector3.up;
        // AddForce acts through the centre of mass; visible thrusters do not add torque.
        if (Throttle01 > 0) rb.AddForce(ejeEmpuje * fuerzaPropulsion * Throttle01, ForceMode.Force);
        if (!TrayectoriaVerticalActiva)
        {
            giroSuave = Mathf.MoveTowards(giroSuave, solicitudGiro, respuestaDireccion * dt);
            float deseada = -giroSuave * velocidadAngularMaxima;
            float aceleracion = (deseada - rb.angularVelocity.z) * fuerzaRotacion * 4f;
            rb.AddTorque(Vector3.forward * aceleracion, ForceMode.Acceleration);
        }
        if (solicitudFreno > 0)
            rb.AddForce(-rb.linearVelocity * asistenciaFrenado * solicitudFreno, ForceMode.Acceleration);
        Vector3 v = rb.linearVelocity;
        v.x = Mathf.Clamp(v.x, -velocidadHorizontalMaxima, velocidadHorizontalMaxima);
        v.y = Mathf.Clamp(v.y, -velocidadCaidaMaxima, velocidadAscensoMaxima);
        rb.linearVelocity = v;
    }
    public void Reiniciar()
    {
        LimpiarEntrada(); combustibleActual = combustibleMaximo; combustibleAgotado = false;
        TrayectoriaVerticalActiva = mantenerTrayectoriaVertical;
        rb.constraints = TrayectoriaVerticalActiva ? RestriccionesVerticales : RestriccionesVuelo;
        rb.position = posicionInicial; rb.rotation = rotacionInicial;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        audioSource.Stop(); audioSource.volume = 0;
        Reiniciada?.Invoke();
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
