using UnityEngine;

/// <summary>Tags compartidos por los colliders del nivel y la raiz fisica de la nave.</summary>
public static class RocketRouteTags
{
    public const string Player = "Player";
    public const string Checkpoint = "RouteCheckpoint";
    public const string Fuel = "FuelPickup";
    public const string Obstacle = "Obstacle";
    public const string Launch = "LaunchPad";
    public const string Finish = "Finish";

    public static NaveController FindShip(Collider other)
    {
        if (other == null || other.attachedRigidbody == null) return null;
        var body = other.attachedRigidbody;
        return body.CompareTag(Player) ? body.GetComponent<NaveController>() : null;
    }
}
