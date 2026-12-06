using UnityEngine;

public sealed class ShipBoarding : WorldInteraction
{
    [SerializeField] NaveController ship;
    [SerializeField] ResourceInventory cargo;
    [SerializeField] Transform cabinArrival;
    [SerializeField] Animation hatch;
    [SerializeField] Transform exitPoint;

    public NaveController Ship => ship;
    public ResourceInventory Cargo => cargo;
    public Transform CabinArrival => cabinArrival;
    public ShipSystems Systems => ship.GetComponent<ShipSystems>();
    public bool Parked => ship.Estado == NaveController.NavigationState.Grounded && ship.EnSuelo &&
                          ship.Body.linearVelocity.sqrMagnitude < .75f && ship.Body.angularVelocity.sqrMagnitude < .5f;

    public override string Prompt(CrewSession crew) => Parked ? "Embarcar · tomar mandos" : "Nave sin aterrizaje seguro";
    public override void Use(CrewSession crew) => crew.Board(this);

    public void AnimateBoarding()
    {
        Systems?.Visuals.OpenRamp();
        if (hatch != null) hatch.Play("Embarque");
    }

    public void AnimateExit()
    {
        Systems?.Visuals.OpenRamp();
        if (hatch != null) hatch.Play("Abrir");
    }

    public void ResetHatch()
    {
        if (hatch == null) return;
        hatch.Stop();
        hatch.GetClip("Abrir").SampleAnimation(hatch.gameObject, 0);
    }

    public bool TryExit(GroundActor actor, out Vector3 position)
    {
        position = default;
        if (!Parked) return false;
        var capsule = actor.GetComponent<CharacterController>();
        Vector3 offset = exitPoint != null ? exitPoint.position : ship.Body.position + Vector3.back * 2.1f;
        if (!Physics.Raycast(offset + Vector3.up * .65f, Vector3.down, out var floor, 4f, ~0, QueryTriggerInteraction.Ignore) ||
            floor.normal.y < .65f) return false;
        position = floor.point + Vector3.up * .08f;
        Vector3 center = position + capsule.center;
        float segment = capsule.height * .5f - capsule.radius;
        foreach (var obstacle in Physics.OverlapCapsule(center - Vector3.up * segment, center + Vector3.up * segment,
                     capsule.radius - .03f, ~0, QueryTriggerInteraction.Ignore))
            if (obstacle != capsule) return false;
        return true;
    }
}
