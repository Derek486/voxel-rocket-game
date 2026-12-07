using UnityEngine;

public sealed class CargoHatch : WorldInteraction
{
    public ShipSystems Systems { get; private set; }

    internal static CargoHatch Attach(ShipSystems systems, Transform door)
    {
        var mesh = door.GetComponentInChildren<MeshFilter>();
        var bounds = mesh.sharedMesh.bounds;
        var position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - .18f);
        var point = new GameObject("Acceso exterior al baúl");
        point.transform.SetParent(door.parent, false);
        point.transform.position = mesh.transform.TransformPoint(position);
        var trigger = point.AddComponent<BoxCollider>();
        trigger.size = new Vector3(1.15f, 1.1f, .7f);
        trigger.isTrigger = true;
        var hatch = point.AddComponent<CargoHatch>();
        hatch.Systems = systems;
        return hatch;
    }

    public override string Prompt(CrewSession crew) => crew.CanExplore && Systems.Boarding.Parked ? "Abrir baúl" : null;
    public override void Use(CrewSession crew) => crew.OpenCargo(this);
}
