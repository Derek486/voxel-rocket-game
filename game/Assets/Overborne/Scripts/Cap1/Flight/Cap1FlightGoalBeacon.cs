using System;
using UnityEngine;

/// <summary>
/// Zona de llegada (Punto B) en los niveles de vuelo A -> B del Capítulo I.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class Cap1FlightGoalBeacon : MonoBehaviour
{
    bool reached;

    public event Action OnGoalReached;

    void Awake()
    {
        var col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        if (col.size.sqrMagnitude < 1f)
            col.size = new Vector3(5f, 24f, 6f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (reached || other == null) return;
        var ship = other.GetComponentInParent<Cap1ShipFlightController>();
        if (ship == null) return;

        reached = true;
        ship.SetFlightActive(false);

        if (Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.CompleteCurrentNode();

        OnGoalReached?.Invoke();
    }
}
