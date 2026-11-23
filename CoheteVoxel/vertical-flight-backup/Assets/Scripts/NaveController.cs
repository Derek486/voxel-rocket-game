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
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // The existing game is a lateral flight game: keep motion on its XY plane.
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        rb.maxAngularVelocity = velocidadAngularMaxima;
        rb.linearDamping = .2f; rb.angularDamping = .6f;
        combustibleActual = combustibleMaximo;
        posicionInicial = rb.position; rotacionInicial = rb.rotation;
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
        if (Throttle01 > 0) rb.AddForce(transform.up * fuerzaPropulsion * Throttle01, ForceMode.Force);
        giroSuave = Mathf.MoveTowards(giroSuave, solicitudGiro, respuestaDireccion * dt);
        float deseada = -giroSuave * velocidadAngularMaxima;
        float aceleracion = (deseada - rb.angularVelocity.z) * fuerzaRotacion * 4f;
        rb.AddTorque(Vector3.forward * aceleracion, ForceMode.Acceleration);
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
        rb.position = posicionInicial; rb.rotation = rotacionInicial;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        audioSource.Stop(); audioSource.volume = 0;
        Reiniciada?.Invoke();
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
