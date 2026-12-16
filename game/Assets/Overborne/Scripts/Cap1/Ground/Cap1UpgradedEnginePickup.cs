using System;
using UnityEngine;

/// <summary>
/// Motor mejorado en la cámara final tras derrotar al Jefe del Capítulo I.
/// Al recogerlo desbloquea el retorno a la nave para completar el capítulo.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public sealed class Cap1UpgradedEnginePickup : MonoBehaviour
{
    [SerializeField] Cap1GroundExtractionPoint extractionPoint;

    Vector3 basePos;
    bool collected;

    public bool IsCollected => collected;

    public event Action OnEngineCollected;
    public static event Action<string> OnAnyEngineToast;

    void Awake()
    {
        basePos = transform.position;
        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        if (col.radius < 1.2f)
            col.radius = 1.6f;
    }

    public void Configure(Cap1GroundExtractionPoint extraction)
    {
        extractionPoint = extraction;
    }

    void Update()
    {
        if (collected) return;
        float bob = Mathf.Sin(Time.time * 2.4f) * 0.16f;
        transform.position = basePos + Vector3.up * bob;
        transform.Rotate(Vector3.up, 48f * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || other == null) return;
        if (other.GetComponentInParent<Cap1GroundPlayerController>() == null) return;

        collected = true;
        if (extractionPoint != null)
            extractionPoint.SetUnlocked(true);

        Cap1FlightVfx.SpawnSparkBurst(transform.position, new Color(0.24f, 0.90f, 1f), 14);
        OnAnyEngineToast?.Invoke("¡Motor Mejorado equipado! Regresa a tu nave [E] para escapar.");
        OnEngineCollected?.Invoke();
        Destroy(gameObject);
    }
}
