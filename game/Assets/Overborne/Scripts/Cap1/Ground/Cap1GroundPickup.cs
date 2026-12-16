using System;
using UnityEngine;

public enum Cap1PickupKind
{
    FuelInstant,
    Resource,
    Credits
}

/// <summary>
/// Pickup en niveles a pie del Capítulo I.
/// El combustible se aplica al instante al tanque de la nave; los recursos se guardan en Cap1SessionState.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public sealed class Cap1GroundPickup : MonoBehaviour
{
    [SerializeField] Cap1PickupKind kind = Cap1PickupKind.Resource;
    [SerializeField] ResourceDefinition resourceDefinition;
    [SerializeField] int amount = 1;
    [SerializeField] float fuelAmount = 25f;
    [SerializeField] int creditAmount = 25;
    [SerializeField] string customLabel;

    Vector3 basePos;
    bool collected;

    public static event Action<string> OnAnyPickupCollected;

    void Awake()
    {
        basePos = transform.position;
        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        if (col.radius < 0.8f)
            col.radius = 1.0f;
    }

    public void ConfigureFuel(ResourceDefinition fuelDef, float fuel)
    {
        kind = Cap1PickupKind.FuelInstant;
        resourceDefinition = fuelDef;
        fuelAmount = fuel;
    }

    public void ConfigureResource(ResourceDefinition def, int qty)
    {
        kind = Cap1PickupKind.Resource;
        resourceDefinition = def;
        amount = Mathf.Max(1, qty);
    }

    public void ConfigureCredits(int cr)
    {
        kind = Cap1PickupKind.Credits;
        creditAmount = Mathf.Max(1, cr);
    }

    void Update()
    {
        if (collected) return;
        float bob = Mathf.Sin(Time.time * 2.6f + basePos.x) * 0.14f;
        transform.position = basePos + Vector3.up * bob;
        transform.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || other == null) return;
        if (other.GetComponentInParent<Cap1GroundPlayerController>() == null) return;

        var mgr = Cap1RunManager.Instance;
        if (mgr == null) return;
        var session = mgr.Session;

        collected = true;
        string msg;

        switch (kind)
        {
            case Cap1PickupKind.FuelInstant:
                session.AddFuel(fuelAmount);
                msg = $"+{fuelAmount:0} Combustible aplicado al tanque de la nave";
                break;

            case Cap1PickupKind.Credits:
                session.AddCredits(creditAmount);
                msg = $"+{creditAmount} Créditos (CR)";
                break;

            default:
                if (resourceDefinition != null)
                {
                    session.AddResource(resourceDefinition, amount);
                    string label = !string.IsNullOrWhiteSpace(resourceDefinition.nombre)
                        ? resourceDefinition.nombre
                        : resourceDefinition.name;
                    msg = $"+{amount} {label}";
                }
                else
                {
                    string key = string.IsNullOrWhiteSpace(customLabel) ? "Chatarra" : customLabel;
                    session.AddResource(key, amount);
                    msg = $"+{amount} {key}";
                }
                break;
        }

        Cap1FlightVfx.SpawnSparkBurst(transform.position, new Color(0.28f, 0.9f, 0.6f), 6);
        OnAnyPickupCollected?.Invoke(msg);
        Destroy(gameObject);
    }
}
