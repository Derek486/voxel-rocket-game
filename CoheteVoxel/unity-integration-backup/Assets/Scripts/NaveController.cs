using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class NaveController : MonoBehaviour
{
    [Header("Propulsión")]
    [SerializeField] private float fuerzaPropulsion = 20f;

    [Header("Rotación")]
    [SerializeField] private float fuerzaRotacion = 2.5f;
    [SerializeField] private float velocidadAngularMaxima = 1.2f;

    [Header("Combustible")]
    [SerializeField] private float combustibleMaximo = 100f;
    [SerializeField] private float consumoPorSegundo = 15f;
    [SerializeField] private float regeneracionPorSegundo = 5f;

    [Header("Audio")]
    [SerializeField] private float inicioBucle = 2f;
    [SerializeField] private float finBucle = 5.8f;
    [SerializeField] private float duracionFadeIn = 0.3f;
    [SerializeField] private float duracionFadeOut = 0.5f;

    private float combustibleActual;
    private float volumenOriginal;

    private bool espacioPresionado;
    private bool propulsando;

    private AudioSource audioSource;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();

        rb.mass = 1.5f;
        rb.linearDamping = 0.2f;
        rb.angularDamping = 3f;
        rb.maxAngularVelocity = velocidadAngularMaxima;

        combustibleActual = combustibleMaximo;

        audioSource.playOnAwake = false;
        audioSource.loop = true;

        volumenOriginal = audioSource.volume;
        audioSource.Stop();
        audioSource.volume = 0f;
    }

    void Update()
    {
        espacioPresionado = Keyboard.current != null &&
                           Keyboard.current.spaceKey.isPressed;

        if (!espacioPresionado)
        {
            combustibleActual = Mathf.Min(
                combustibleActual + regeneracionPorSegundo * Time.deltaTime,
                combustibleMaximo
            );
        }

        propulsando = espacioPresionado && combustibleActual > 0f;

        ActualizarAudioPropulsion(propulsando);
    }

    void FixedUpdate()
    {
        Propulsar();
        Rotar();
    }

    private void Propulsar()
    {
        if (!propulsando)
            return;

        Vector3 direccionPropulsion = transform.up;

        rb.AddForce(
            direccionPropulsion * fuerzaPropulsion,
            ForceMode.Force
        );

        combustibleActual = Mathf.Max(
            combustibleActual - consumoPorSegundo * Time.fixedDeltaTime,
            0f
        );
    }

    private void ActualizarAudioPropulsion(bool propulsando)
    {
        if (audioSource.clip == null)
            return;

        if (propulsando && !audioSource.isPlaying)
        {
            audioSource.volume = 0f;
            audioSource.Play();
        }

        if (!audioSource.isPlaying)
            return;

        if (propulsando && audioSource.time >= finBucle)
        {
            audioSource.time = Mathf.Clamp(
                inicioBucle,
                0f,
                audioSource.clip.length
            );
        }

        float volumenObjetivo = propulsando
            ? volumenOriginal
            : 0f;

        float duracion = propulsando
            ? duracionFadeIn
            : duracionFadeOut;

        audioSource.volume = Mathf.MoveTowards(
            audioSource.volume,
            volumenObjetivo,
            (volumenOriginal / Mathf.Max(duracion, 0.01f))
                * Time.deltaTime
        );

        if (!propulsando && audioSource.volume <= 0f)
        {
            audioSource.Stop();
        }
    }

    private void Rotar()
    {
        if (Keyboard.current == null)
            return;

        float direccion = 0f;

        if (Keyboard.current.aKey.isPressed)
            direccion = 1f;

        if (Keyboard.current.dKey.isPressed)
            direccion = -1f;

        if (direccion != 0f)
        {
            rb.AddTorque(
                Vector3.forward * direccion * fuerzaRotacion,
                ForceMode.Force
            );
        }
    }
}
