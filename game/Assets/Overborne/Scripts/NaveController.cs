using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class NaveController : MonoBehaviour
{
    public enum NavigationState { Grounded, TakingOff, Steering, Thrusting, Boosting, AutoStabilizing, Braking, Hovering, Landing }
    private enum OrientacionInicial { Derecha, Izquierda }

    [Header("Entradas: teclado y mando")]
    [SerializeField] private InputActionAsset acciones;
    [Header("Navegación")]
    [SerializeField] private RocketNavigationSettings perfil;
    [SerializeField] private Transform modularExterior;
    [SerializeField] private Transform modularPhysics;
    [SerializeField] private OrientacionInicial reposoInicial;
    [SerializeField, Range(.01f, .5f)] private float zonaMuertaDireccion = .08f;
    [SerializeField, Min(.001f)] private float distanciaSuelo = .06f;
    [SerializeField] private LayerMask capasSuelo = ~0;
    [Header("Motor")]
    [SerializeField, Min(0)] private float fuerzaPropulsion = 28f;
    [SerializeField, Min(.01f)] private float respuestaMotor = .18f;
    [SerializeField, Min(0)] private float velocidadHorizontalMaxima = 12f;
    [SerializeField, Min(0)] private float velocidadAscensoMaxima = 16f;
    [SerializeField, Min(0)] private float velocidadCaidaMaxima = 20f;
    public static RigidbodyConstraints RestriccionesVuelo => RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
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
    public float Boost01 { get; private set; }
    public float EngineVisual => potenciaVisual;
    public float CorrectionVisual => correccionVisual;
    public Rigidbody Body => rb;
    public bool EnSuelo { get; private set; }
    public NavigationState Estado { get; private set; }
    public Vector2 DireccionSolicitada { get; private set; }
    public float AnguloActual => Mathf.DeltaAngle(0, rb.rotation.eulerAngles.z);
    public float AnguloObjetivo { get; private set; }
    public float AnguloReposo { get; private set; }
    public float VelocidadAngular => rb.angularVelocity.z * Mathf.Rad2Deg;
    public float EstabilizacionLineal { get; private set; }
    public float EstabilizacionAngular { get; private set; }
    public string UltimoImpacto { get; private set; }
    public static Vector2 DireccionDeProa(float angulo) => Quaternion.AngleAxis(angulo, Vector3.forward) * Vector3.up;

    public event Action Reiniciada;
    private readonly RaycastHit[] impactosSuelo = new RaycastHit[16];
    private Bounds[] formasSuelo;
    private int numeroFormasSuelo;
    private RocketNavigationSettings ajustes;
    private RocketThrusterEffects efectos;
    private Transform visualPivot;
    private float combustibleActual, motor, boostMezcla, potenciaVisual, correccionVisual, volumenOriginal;
    private float intensidadDireccion, solicitudFreno, alturaAlDespegar, anguloEstacionado;
    private Collider cubiertaAtraque;
    private float alcanceAtraque = 5;
    private bool atraqueAsistido;
    private float velocidadInicialEstabilizacion, errorInicialEstabilizacion;
    private float giroVisual, velocidadGiroVisual, flotacionVisual;
    private float tiempoEstabilizacion;
    private bool izquierdaFisica;
    private Quaternion trimFisico;
    private ShipSystems sistemas;
    private ShipStats stats;
    private float GiroMaximo => sistemas != null && stats.RotationSpeed > 0 ? stats.RotationSpeed : ajustes.velocidadAngular;
    private float Aceleracion => sistemas != null && stats.Acceleration > 0
        ? (sistemas.Integrity > 0 ? stats.Acceleration : 0) : fuerzaPropulsion / rb.mass;
    private bool combustibleAgotado, tieneFoco = true, solicitaBoost, contactoSuelo, estabilizando, izquierdaVisual;
    private AudioSource audioSource;
    private Rigidbody rb;
    private RocketInputActions entradas;
    private InputAction move, boost, brake, reset;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;
    internal bool Docking => atraqueAsistido;
    internal bool AllowBoost { get; set; } = true;

    internal bool CanDock => !Docking && VueloHabilitado && Estado != NavigationState.Grounded &&
        rb.linearVelocity.sqrMagnitude <= 16 && CubiertaBajoElCasco();

    internal bool TryDock()
    {
        if (!CanDock) return false;
        LimpiarEntrada();
        atraqueAsistido = true;
        Estado = NavigationState.Landing;
        return true;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        sistemas = GetComponent<ShipSystems>();
        audioSource = GetComponent<AudioSource>();
        ajustes = perfil != null ? perfil : ScriptableObject.CreateInstance<RocketNavigationSettings>();
        rb.isKinematic = false;
        rb.constraints = RestriccionesVuelo;
        rb.linearDamping = 0;
        rb.angularDamping = 0;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.maxAngularVelocity = ajustes.velocidadAngular * Mathf.Deg2Rad;
        Vector3 desplazamientoPivote = Vector3.zero;
        if (modularExterior == null)
        {
            CentrarModeloVisual();
            RocketConvexColliders.Ensure(transform);
            desplazamientoPivote = CentrarPivoteFisico();
        }
        else rb.centerOfMass = Vector3.zero;
        if (modularPhysics != null) trimFisico = modularPhysics.localRotation;
        CrearSondasSuelo();
        CrearPresentacion(desplazamientoPivote);
        posicionInicial = rb.position;
        rotacionInicial = rb.rotation;
        volumenOriginal = audioSource.volume;
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        InicializarNavegacion();
    }

    void OnEnable()
    {
        entradas = new RocketInputActions(acciones);
        var flight = entradas.Asset.FindActionMap("Flight", true);
        move = flight.FindAction("Move", true);
        boost = flight.FindAction("Boost", true);
        brake = flight.FindAction("Brake", true);
        reset = flight.FindAction("Reset", true);
        flight.Enable();
    }

    void OnDisable()
    {
        entradas?.Dispose();
        entradas = null;
        LimpiarEntrada();
        ApagarMotores();
    }

    void OnDestroy()
    {
        efectos?.Dispose();
        RocketConvexColliders.ReleaseRuntimeMeshes(transform);
        if (perfil == null && ajustes != null) Destroy(ajustes);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        float proaX = (transform.rotation * Vector3.up).x;
        if (Mathf.Abs(proaX) > .12f) izquierdaVisual = proaX < 0;
        // El medio giro alrededor de la proa conserva proa y silueta, con la cubierta hacia arriba.
        giroVisual = Mathf.SmoothDamp(giroVisual, izquierdaVisual ? 180f : 0f, ref velocidadGiroVisual, .09f);
        if (modularExterior == null)
        {
            flotacionVisual = Mathf.MoveTowards(flotacionVisual, Estado == NavigationState.Hovering ? 1f : 0f, dt * 2);
            visualPivot.localPosition = transform.InverseTransformVector(Vector3.up * (Mathf.Sin(Time.time * 2f) * .018f * flotacionVisual));
        }
        visualPivot.localRotation = Quaternion.AngleAxis(giroVisual, Vector3.up);
        efectos?.Update(potenciaVisual, correccionVisual);
    }

    void OnApplicationFocus(bool focused)
    {
        tieneFoco = focused;
        if (!focused) LimpiarEntrada();
    }

    void LimpiarEntrada()
    {
        DireccionSolicitada = Vector2.zero;
        intensidadDireccion = solicitudFreno = 0;
        solicitaBoost = false;
    }

    void Update()
    {
        if (!tieneFoco || Time.timeScale <= 0)
            LimpiarEntrada();
        else
        {
            if (EntradaPilotoHabilitada && reset.WasPressedThisFrame()) Reiniciar();
            if (VueloHabilitado && EntradaPilotoHabilitada && !Docking)
            {
                LeerDireccion(move.ReadValue<Vector2>());
                solicitaBoost = AllowBoost && boost.IsPressed();
                solicitudFreno = Mathf.Clamp01(brake.ReadValue<float>());
            }
        }
        ActualizarAudioPropulsion();
    }

    void LeerDireccion(Vector2 entrada)
    {
        float magnitud = entrada.magnitude;
        intensidadDireccion = magnitud > zonaMuertaDireccion ? Mathf.Min(1f, magnitud) : 0f;
        DireccionSolicitada = intensidadDireccion > 0f ? entrada / magnitud : Vector2.zero;
    }

    void FixedUpdate()
    {
        if (!VueloHabilitado) return;
        float dt = Time.fixedDeltaTime;
        AlinearCascoFisico();
        bool tocoSuelo = contactoSuelo;
        contactoSuelo = false;
        EnSuelo = tocoSuelo || BuscarSuelo(distanciaSuelo);
        Vector2 direccion = DireccionSolicitada;
        if (Mathf.Abs(direccion.x * intensidadDireccion) > zonaMuertaDireccion)
            AnguloReposo = direccion.x > 0 ? -90f : 90f;

        bool frenando = solicitudFreno > .05f;
        bool maniobra = intensidadDireccion > 0 && !frenando;
        bool puedeDespegar = maniobra && direccion.y >= 0 && (!combustibleAgotado || Emergencia) && Aceleracion > 0;
        if (Docking && SimularAtraque(dt)) return;
        if (Estado == NavigationState.Grounded && !EnSuelo) Estado = NavigationState.AutoStabilizing;
        if (!puedeDespegar && Estado != NavigationState.Grounded && tocoSuelo && rb.linearVelocity.y < .35f)
            Estado = NavigationState.Landing;
        if (Estado == NavigationState.Grounded || Estado == NavigationState.Landing)
        {
            if (puedeDespegar && EnSuelo)
            {
                alturaAlDespegar = rb.position.y;
                Estado = NavigationState.TakingOff;
            }
            else if (Estado == NavigationState.Grounded || EnSuelo || BuscarSuelo(ajustes.alcanceAterrizaje))
            {
                SimularSuperficie(dt);
                return;
            }
            else Estado = NavigationState.AutoStabilizing;
        }
        rb.useGravity = false;

        if (maniobra)
        {
            bool despegando = Estado == NavigationState.TakingOff && puedeDespegar &&
                rb.position.y - alturaAlDespegar < ajustes.alturaDespegue;
            Propulsar(despegando ? Vector2.up : direccion, despegando, dt);
        }
        else
        {
            InterrumpirPropulsion(dt);
            AnguloObjetivo = AnguloReposo;
            bool estable = Estabilizar(frenando ? Mathf.Lerp(1, ajustes.multiplicadorFreno, solicitudFreno) : 1, dt, out _);
            Estado = frenando ? NavigationState.Braking : estable ? NavigationState.Hovering : NavigationState.AutoStabilizing;
        }
        ActualizarEmision(dt);
    }

    private bool SimularAtraque(float dt)
    {
        if (!CubiertaBajoElCasco())
        {
            Estado = NavigationState.AutoStabilizing;
            atraqueAsistido = false;
            return false;
        }

        InterrumpirPropulsion(dt);
        AnguloObjetivo = AnguloReposo;
        float descensoAnterior = rb.linearVelocity.y;
        bool estable = Estabilizar(ajustes.multiplicadorFreno, dt, out bool horizontal);
        rb.useGravity = false;
        if (horizontal && EnSuelo)
        {
            rb.useGravity = true;
            if (estable)
            {
                anguloEstacionado = AnguloObjetivo;
                Estado = NavigationState.Grounded;
                atraqueAsistido = false;
            }
        }
        else if (horizontal)
        {
            float velocidad = Mathf.MoveTowards(descensoAnterior, -2.35f, dt * 12f);
            rb.AddForce(Vector3.up * (velocidad - rb.linearVelocity.y), ForceMode.VelocityChange);
        }
        ActualizarEmision(dt);
        return true;
    }

    private bool CubiertaBajoElCasco()
    {
        if (cubiertaAtraque == null || !cubiertaAtraque.enabled || !cubiertaAtraque.gameObject.activeInHierarchy) return false;
        // Exige cubierta despejada tanto bajo el centro como en los extremos del casco horizontal.
        float margen = 0;
        for (int i = 0; i < numeroFormasSuelo; i++)
            margen = Mathf.Max(margen, Mathf.Abs(formasSuelo[i].center.y) + formasSuelo[i].extents.y);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 origen = rb.position + Vector3.right * (i * margen);
            int count = Physics.RaycastNonAlloc(origen, Vector3.down, impactosSuelo, alcanceAtraque,
                capasSuelo, QueryTriggerInteraction.Ignore);
            RaycastHit nearest = default;
            for (int j = 0; j < count; j++)
            {
                var hit = impactosSuelo[j];
                if (hit.collider.attachedRigidbody != rb && (nearest.collider == null || hit.distance < nearest.distance))
                    nearest = hit;
            }
            if (nearest.collider != cubiertaAtraque || nearest.normal.y < .95f) return false;
        }
        return true;
    }

    private void SimularSuperficie(float dt)
    {
        InterrumpirPropulsion(dt);
        AnguloObjetivo = Estado == NavigationState.Grounded ? anguloEstacionado : AnguloReposo;
        float amortiguacion = EnSuelo || solicitudFreno > .05f ? ajustes.multiplicadorFreno : 1f;
        bool estable = Estabilizar(amortiguacion, dt, out bool actitudEstable);
        // Durante el giro de aterrizaje, dejar que el contacto resuelva el espacio del casco sin cargarlo con su peso.
        rb.useGravity = Estado == NavigationState.Grounded || actitudEstable;
        if (estable && EnSuelo)
        {
            anguloEstacionado = AnguloObjetivo;
            Estado = NavigationState.Grounded;
        }
        ActualizarEmision(dt);
    }

    private bool Emergencia => combustibleAgotado && sistemas != null && sistemas.Campaign && sistemas.Integrity > 0;

    private void Propulsar(Vector2 direccion, bool despegando, float dt)
    {
        estabilizando = false;
        EstabilizacionLineal = EstabilizacionAngular = 0;
        AnguloObjetivo = Vector2.SignedAngle(Vector2.up, direccion);
        float alineacion = Mathf.Max(0, Vector2.Dot(DireccionDeProa(AnguloActual), direccion));
        CorregirActitud(dt);
        ActualizarMotor(Aceleracion > 0 ? intensidadDireccion * alineacion * alineacion : 0, solicitaBoost, dt);
        if (Emergencia)
        {
            boostMezcla = Boost01 = 0;
            Throttle01 = intensidadDireccion * alineacion * alineacion;
        }
        if (Throttle01 > 0)
        {
            float boostVelocidad = stats.BoostMultiplier > 0 ? stats.BoostMultiplier : ajustes.velocidadBoost;
            float velocidad = VelocidadMaxima(direccion) * Mathf.Lerp(1, boostVelocidad, boostMezcla);
            if (Emergencia) velocidad *= .3f;
            float aceleracion = Aceleracion * Mathf.Lerp(1, ajustes.aceleracionBoost, boostMezcla);
            Vector2 actual = rb.linearVelocity;
            Vector2 siguiente = Vector2.MoveTowards(actual, direccion * velocidad, aceleracion * Throttle01 * dt);
            rb.AddForce(siguiente - actual, ForceMode.VelocityChange);
        }
        else if (combustibleAgotado || Aceleracion <= 0)
            Desacelerar(1, dt);

        if (despegando && (!combustibleAgotado || Emergencia)) Estado = NavigationState.TakingOff;
        else if (Throttle01 <= .01f || alineacion < .85f) Estado = NavigationState.Steering;
        else Estado = solicitaBoost && !Emergencia ? NavigationState.Boosting : NavigationState.Thrusting;
    }

    private float VelocidadMaxima(Vector2 direccion)
    {
        if (stats.MaxSpeed > 0) return stats.MaxSpeed;
        float vertical = direccion.y >= 0 ? velocidadAscensoMaxima : velocidadCaidaMaxima;
        if ((Mathf.Abs(direccion.x) > .001f && velocidadHorizontalMaxima <= 0) ||
            (Mathf.Abs(direccion.y) > .001f && vertical <= 0)) return 0;
        var limite = new Vector2(direccion.x / Mathf.Max(.001f, velocidadHorizontalMaxima),
            direccion.y / Mathf.Max(.001f, vertical));
        return 1f / limite.magnitude;
    }

    private void ActualizarMotor(float pedido, bool quiereBoost, float dt)
    {
        boostMezcla = Mathf.MoveTowards(boostMezcla, quiereBoost && !combustibleAgotado ? 1 : 0, dt / ajustes.transicionBoost);
        bool modular = stats.MaxFuel > 0;
        float consumo = modular ? stats.FuelConsumption(consumoPorSegundo, ajustes.consumoBoost - 1, boostMezcla)
            : consumoPorSegundo * Mathf.Lerp(1, ajustes.consumoBoost, boostMezcla);
        Throttle01 = RocketFlightDynamics.StepMotor(ref combustibleActual, ref motor, ref combustibleAgotado,
             pedido, combustibleMaximo, consumo, modular ? 0 : regeneracionPorSegundo, respuestaMotor, dt);
        Boost01 = Throttle01 * boostMezcla;
    }

    private void InterrumpirPropulsion(float dt)
    {
        boostMezcla = 0;
        ActualizarMotor(0, false, dt);
    }

    private bool Estabilizar(float intensidadFreno, float dt, out bool angular)
    {
        float velocidad = rb.linearVelocity.magnitude;
        float error = Mathf.Abs(Mathf.DeltaAngle(AnguloActual, AnguloObjetivo));
        if (!estabilizando)
        {
            velocidadInicialEstabilizacion = ajustes.toleranciaVelocidad;
            errorInicialEstabilizacion = ajustes.toleranciaAngular;
            tiempoEstabilizacion = 0;
            estabilizando = true;
        }
        tiempoEstabilizacion += dt;
        velocidadInicialEstabilizacion = Mathf.Max(velocidadInicialEstabilizacion, velocidad);
        errorInicialEstabilizacion = Mathf.Max(errorInicialEstabilizacion, error);
        bool lineal = Desacelerar(intensidadFreno, dt);
        angular = CorregirActitud(dt);
        EstabilizacionLineal = lineal ? 1 : 1 - velocidad / velocidadInicialEstabilizacion;
        EstabilizacionAngular = angular ? 1 : 1 - error / errorInicialEstabilizacion;
        return lineal && angular;
    }

    private bool Desacelerar(float intensidad, float dt)
    {
        Vector3 actual = rb.linearVelocity;
        Vector3 siguiente = stats.AutoDeceleration > 0
            ? Vector3.MoveTowards(actual, Vector3.zero, stats.AutoDeceleration * intensidad * dt)
            : actual * Mathf.Exp(-ajustes.amortiguacionLineal * intensidad * dt);
        bool estable = siguiente.sqrMagnitude <= ajustes.toleranciaVelocidad * ajustes.toleranciaVelocidad;
        if (estable) siguiente = Vector3.zero;
        if (actual.sqrMagnitude > 0) rb.linearVelocity = siguiente;
        return estable;
    }

    private bool CorregirActitud(float dt)
    {
        float error = Mathf.DeltaAngle(AnguloActual, AnguloObjetivo);
        float velocidad = VelocidadAngular;
        if (Mathf.Abs(error) <= ajustes.toleranciaAngular && Mathf.Abs(velocidad) <= ajustes.toleranciaVelocidadAngular)
        {
            if (Mathf.Abs(error) > .0001f) rb.rotation = Quaternion.AngleAxis(AnguloObjetivo, Vector3.forward);
            if (velocidad != 0) rb.angularVelocity = Vector3.zero;
            return true;
        }
        float respuesta = estabilizando && stats.AutoLevelTime > 0
            ? Mathf.Max(dt, stats.AutoLevelTime - tiempoEstabilizacion) : ajustes.respuestaAngular;
        float nueva = RocketFlightDynamics.AngularRate(error, velocidad, GiroMaximo, ajustes.aceleracionAngular, respuesta, dt);
        rb.angularVelocity = Vector3.forward * (nueva * Mathf.Deg2Rad);
        return false;
    }

    private void ActualizarEmision(float dt)
    {
        float minima = Estado == NavigationState.Hovering ? .065f : 0f;
        potenciaVisual = Mathf.MoveTowards(potenciaVisual, Mathf.Max(minima, Throttle01 + .75f * Boost01), dt / .25f);
        float objetivo = estabilizando && Estado != NavigationState.Grounded && Estado != NavigationState.Hovering
             ? VelocidadAngular / GiroMaximo : 0f;
        correccionVisual = Mathf.MoveTowards(correccionVisual, objetivo, dt / .12f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        UltimoImpacto = $"{collision.gameObject.name} · {Estado}";
        RegistrarApoyo(collision);
    }

    private void OnCollisionStay(Collision collision) => RegistrarApoyo(collision);

    private void RegistrarApoyo(Collision collision)
    {
        if ((capasSuelo.value & (1 << collision.gameObject.layer)) == 0) return;
        for (int i = 0; i < collision.contactCount; i++)
            if (collision.GetContact(i).normal.y > .55f)
            {
                contactoSuelo = true;
                return;
            }
    }

    private Vector3 CentrarPivoteFisico()
    {
        // Mover el origen al centro de masa conserva la pose del modelo y evita traslación por giro.
        rb.ResetCenterOfMass();
        Vector3 centro = new Vector3(0, rb.centerOfMass.y, 0);
        foreach (Transform hijo in transform) hijo.localPosition -= centro;
        rb.position += transform.TransformVector(centro);
        rb.centerOfMass = Vector3.zero;
        rb.ResetInertiaTensor();
        return centro;
    }

    private void CrearPresentacion(Vector3 desplazamientoPivote)
    {
        var visual = transform.Find("Visual_Cohete_Voxel");
        var escotilla = transform.Find("Escotilla exterior");
        visualPivot = new GameObject("Presentación de vuelo").transform;
        visualPivot.SetParent(transform, false);
        if (modularExterior != null)
        {
            modularExterior.SetParent(visualPivot, false);
            return;
        }
        if (visual != null) visual.SetParent(visualPivot, false);
        if (escotilla != null) escotilla.SetParent(visualPivot, false);

        string[] labels = { "FL", "FR", "RL", "RR" };
        var meshes = visual == null ? Array.Empty<MeshFilter>() : visual.GetComponentsInChildren<MeshFilter>();
        var nozzles = new Vector3[labels.Length];
        for (int i = 0; i < nozzles.Length; i++)
        {
            var nozzle = Array.Find(meshes, f => f.name == "11_Nozzle_" + labels[i] && f.sharedMesh != null);
            nozzles[i] = nozzle != null
                ? visualPivot.InverseTransformPoint(nozzle.transform.TransformPoint(nozzle.sharedMesh.bounds.center))
                : new Vector3((i % 2 == 0 ? -1 : 1) * .21f, -.71f, (i < 2 ? -1 : 1) * .21f) - desplazamientoPivote;
        }
        efectos = new RocketThrusterEffects(visualPivot, nozzles);
    }

    private void CrearSondasSuelo()
    {
        var colisiones = GetComponentsInChildren<Collider>();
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

    private void AlinearCascoFisico()
    {
        if (modularPhysics == null) return;
        float proa = DireccionDeProa(AnguloActual).x;
        if (Mathf.Abs(proa) <= .12f || izquierdaFisica == (proa < 0)) return;
        izquierdaFisica = proa < 0;
        // La cubierta y las patas conservan su lado al cambiar de proa; el Rigidbody sigue en el plano XY.
        modularPhysics.localRotation = Quaternion.AngleAxis(izquierdaFisica ? 180f : 0f, Vector3.up) * trimFisico;
        Physics.SyncTransforms();
        rb.ResetInertiaTensor();
        CrearSondasSuelo();
    }
    private Bounds FormaSueloFisica(int index)
    {
        return RocketGroundProbeMath.WorldBounds(formasSuelo[index], transform.lossyScale, rb.position, rb.rotation);
    }
    private bool BuscarSuelo(float alcance)
    {
        if (numeroFormasSuelo == 0) return false;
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
                int count = Physics.RaycastNonAlloc(origin, Vector3.down, impactosSuelo, .04f + alcance, capasSuelo, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < count; j++)
                {
                    var hit = impactosSuelo[j];
                    if (hit.collider != null && hit.collider.attachedRigidbody != rb &&
                        !hit.collider.transform.IsChildOf(transform) && hit.normal.y > .55f)
                        return true;
                }
            }
        }
        return false;
    }

    public void Reiniciar()
    {
        float previo = combustibleActual;
        VueloHabilitado = true;
        rb.isKinematic = false;
        rb.position = posicionInicial;
        rb.rotation = rotacionInicial;
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        InicializarNavegacion();
        if (stats.MaxFuel > 0) SetFuel(previo);
        rb.WakeUp();
        Reiniciada?.Invoke();
    }

    internal void ArriveAt(Vector3 position, Quaternion rotation)
    {
        posicionInicial = position;
        rotacionInicial = rotation;
        // Actualizar también el ancla de cámara antes del primer paso de interpolación.
        transform.SetPositionAndRotation(position, rotation);
        Reiniciar();
    }

    internal void SetDockingDeck(Collider deck, float range = 5)
    {
        cubiertaAtraque = deck;
        alcanceAtraque = range;
    }

    public void ApplyShipStats(ShipStats effective, float fuel, bool refreshColliders)
    {
        stats = effective;
        combustibleMaximo = effective.MaxFuel;
        SetFuel(fuel);
        rb.maxAngularVelocity = GiroMaximo * Mathf.Deg2Rad;
        if (!refreshColliders) return;
        Physics.SyncTransforms();
        rb.ResetInertiaTensor();
        CrearSondasSuelo();
    }

    internal void SetFuel(float fuel)
    {
        combustibleActual = Mathf.Clamp(fuel, 0, combustibleMaximo);
        combustibleAgotado = combustibleActual <= 0;
    }

    private void InicializarNavegacion()
    {
        LimpiarEntrada();
        ApagarMotores();
        AlinearCascoFisico();
        combustibleActual = combustibleMaximo;
        combustibleAgotado = contactoSuelo = estabilizando = atraqueAsistido = false;
        UltimoImpacto = null;
        anguloEstacionado = AnguloActual;
        AnguloReposo = reposoInicial == OrientacionInicial.Derecha ? -90f : 90f;
        EnSuelo = BuscarSuelo(distanciaSuelo);
        AnguloObjetivo = EnSuelo ? anguloEstacionado : AnguloReposo;
        Estado = EnSuelo ? NavigationState.Grounded : NavigationState.AutoStabilizing;
        rb.useGravity = EnSuelo;
        EstabilizacionLineal = 1f;
        EstabilizacionAngular = EnSuelo ? 1f : 0f;
        izquierdaVisual = DireccionDeProa(AnguloActual).x < -.12f;
        giroVisual = izquierdaVisual ? 180f : 0f;
        velocidadGiroVisual = flotacionVisual = 0;
        visualPivot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.AngleAxis(giroVisual, Vector3.up));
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
        if (!VueloHabilitado) return;
        VueloHabilitado = false;
        LimpiarEntrada();
        ApagarMotores();
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }

    private void CentrarModeloVisual()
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
    private void ApagarMotores()
    {
        Throttle01 = Boost01 = motor = boostMezcla = potenciaVisual = correccionVisual = 0;
        efectos?.Update(0, 0);
        SilenciarMotor();
    }

    private void SilenciarMotor()
    {
        if (audioSource == null) return;
        audioSource.Stop();
        audioSource.volume = 0;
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
        audioSource.volume = Mathf.MoveTowards(audioSource.volume, activo ? Mathf.Min(1, volumenOriginal * (Throttle01 + Boost01 * .5f)) * ChapterSound.EffectGain : 0,
            volumenOriginal * Time.unscaledDeltaTime / Mathf.Max(.01f, duracion));
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, .92f + .16f * Throttle01 + .22f * Boost01,
            1 - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        if (!activo && audioSource.volume <= 0) audioSource.Stop();
    }
}
