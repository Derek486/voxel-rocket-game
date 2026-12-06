using UnityEngine;

public sealed class ShipModuleVisual : MonoBehaviour
{
    public Bounds[] Collision = System.Array.Empty<Bounds>();
    public Transform[] Exhaust = System.Array.Empty<Transform>();
    public Transform[] Verniers = System.Array.Empty<Transform>();
    public Transform[] Muzzles = System.Array.Empty<Transform>();
    public Transform[] Recoil = System.Array.Empty<Transform>();
    public Renderer[] Energy = System.Array.Empty<Renderer>();
    public Color Signal = Color.cyan;
    public AudioClip Sound;
    public Transform CargoDoor;
}
