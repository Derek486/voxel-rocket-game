using System;
using UnityEngine;

public sealed class ShipVisualAssembler : MonoBehaviour
{
    [SerializeField] Transform[] sockets;
    [SerializeField] Transform[] collisionSockets;
    [SerializeField] Transform[] landingFeet;
    [SerializeField] Transform ramp;
    [SerializeField] Renderer[] wearPanels;
    [SerializeField] ParticleSystem impact;
    [SerializeField] AudioSource effects;
    readonly Installed[] installed = new Installed[5];
    MaterialPropertyBlock properties;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    float damageFlash, recoil, rampUntil, gear;
    int muzzleIndex;

    public sealed class Installed
    {
        internal ShipUpgradeDefinition Definition;
        internal ShipModuleVisual Exterior;
        internal GameObject Interior, Collision;
        internal Vector3[] RestRecoil;
        internal Renderer[] InteriorLights;
    }

    public string ActiveName(ShipUpgradeCategory category) => installed[(int)category]?.Exterior.name ?? "—";

    internal Installed Stage(ShipUpgradeDefinition definition, Transform interiorSocket, bool physical)
    {
        int index = (int)definition.Category;
        var socket = sockets[index];
        if (socket.name != definition.Socket) throw new InvalidOperationException($"Anclaje inválido: {definition.Socket}");
        var part = new Installed { Definition = definition };
        try
        {
            part.Exterior = Instantiate(definition.Exterior, socket, false);
            part.Exterior.name = definition.Id;
            part.Exterior.gameObject.SetActive(false);
            part.RestRecoil = Array.ConvertAll(part.Exterior.Recoil, t => t.localPosition);
            if (definition.Interior != null && interiorSocket != null)
            {
                part.Interior = Instantiate(definition.Interior, interiorSocket, false);
                part.Interior.SetActive(false);
                part.InteriorLights = part.Interior.GetComponentsInChildren<Renderer>(true);
            }
            if (physical && part.Exterior.Collision.Length > 0)
            {
                part.Collision = new GameObject(definition.Id);
                part.Collision.SetActive(false);
                part.Collision.transform.SetParent(collisionSockets[index], false);
                foreach (var shape in part.Exterior.Collision)
                {
                    var box = part.Collision.AddComponent<BoxCollider>();
                    box.center = shape.center;
                    box.size = shape.size;
                }
            }
            return part;
        }
        catch
        {
            Release(part);
            throw;
        }
    }

    internal void Install(Installed part)
    {
        int index = (int)part.Definition.Category;
        Release(installed[index]);
        installed[index] = part;
        SetActive(part, true);
        if (part.Definition.Category == ShipUpgradeCategory.Weaponry) muzzleIndex = 0;
    }

    internal static void Release(Installed part)
    {
        if (part == null) return;
        SetActive(part, false);
        DestroyPart(part.Exterior != null ? part.Exterior.gameObject : null);
        DestroyPart(part.Interior);
        DestroyPart(part.Collision);
    }

    static void DestroyPart(GameObject part)
    {
        if (part == null) return;
        if (Application.isPlaying) Destroy(part);
        else DestroyImmediate(part);
    }

    static void SetActive(Installed part, bool active)
    {
        if (part.Exterior != null) part.Exterior.gameObject.SetActive(active);
        if (part.Interior != null) part.Interior.SetActive(active);
        if (part.Collision != null) part.Collision.SetActive(active);
    }

    public void AssembleDisplay(ShipUpgradeCatalog catalog, ShipUpgradeState state, bool running = false)
    {
        foreach (var category in ShipUpgradeCatalog.Categories)
        {
            var definition = catalog.Find(category, state[category]);
            if (installed[(int)category]?.Definition != definition) Install(Stage(definition, null, false));
        }
        Animate(0, !running, false, 1, 1, running ? .2f : 0, 0, 0);
    }

    public void Animate(float dt, bool grounded, bool cargoOpen, float fuel, float health, float thrust,
        float correction, float boost, bool braking = false)
    {
        var propulsion = installed[(int)ShipUpgradeCategory.Propulsion]?.Exterior;
        if (propulsion != null)
        {
            foreach (var plume in propulsion.Exhaust) ScalePlume(plume, thrust);
            for (int i = 0; i < propulsion.Verniers.Length; i++)
            {
                float steering = Mathf.Max(0, correction * (i % 2 == 0 ? -1 : 1));
                ScalePlume(propulsion.Verniers[i], steering * .48f + boost * .25f + (braking ? .26f : 0));
            }
        }
        var reactor = installed[(int)ShipUpgradeCategory.Reactor];
        if (reactor != null)
        {
            float pulse = .65f + .22f * Mathf.Sin(Time.time * (fuel < .15f ? 14 : 3)) + thrust;
            Color glow = (fuel < .15f ? new Color(1, .17f, .04f) : reactor.Exterior.Signal) * pulse;
            foreach (var lamp in reactor.Exterior.Energy) Paint(lamp, Emission, glow);
            if (reactor.InteriorLights != null)
                foreach (var lamp in reactor.InteriorLights) Paint(lamp, Emission, glow);
        }
        var cargo = installed[(int)ShipUpgradeCategory.Cargo]?.Exterior;
        if (cargo != null && cargo.CargoDoor != null)
        {
            var door = cargo.CargoDoor;
            door.localPosition = Vector3.MoveTowards(door.localPosition, Vector3.up * (cargoOpen ? .35f : 0), dt * 1.5f);
        }
        var weapons = installed[(int)ShipUpgradeCategory.Weaponry];
        recoil = Mathf.MoveTowards(recoil, 0, dt * 5);
        if (weapons != null)
            for (int i = 0; i < weapons.RestRecoil.Length; i++)
                weapons.Exterior.Recoil[i].localPosition = weapons.RestRecoil[i] - Vector3.right * (recoil * .19f);

        gear = dt > 0 ? Mathf.MoveTowards(gear, grounded ? 1 : 0, dt * 2.4f) : grounded ? 1 : 0;
        foreach (var foot in landingFeet) foot.localRotation = Quaternion.Euler(0, 0, (1 - gear) * 84);
        if (ramp != null)
        {
            float angle = grounded && Time.time < rampUntil ? -102 : 0;
            ramp.localRotation = Quaternion.RotateTowards(ramp.localRotation, Quaternion.Euler(angle, 0, 0), dt * 115);
        }
        damageFlash = Mathf.MoveTowards(damageFlash, 0, dt * 3);
        var wear = Color.Lerp(new Color(.29f, .17f, .15f), Color.white, Mathf.Clamp01(health * 1.35f));
        foreach (var renderer in wearPanels) Paint(renderer, BaseColor, Color.Lerp(wear, new Color(1, .26f, .12f), damageFlash));
    }

    void Paint(Renderer target, int property, Color color)
    {
        properties ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(properties);
        properties.SetColor(property, color);
        target.SetPropertyBlock(properties);
    }

    static void ScalePlume(Transform plume, float power)
    {
        plume.gameObject.SetActive(power > .018f);
        plume.localScale = new Vector3(Mathf.Min(power, 1.8f) * (1 + .12f * Mathf.Sin(Time.time * 48)), 1, 1);
    }

    public void OpenRamp()
    {
        rampUntil = Time.time + 1.7f;
        if (effects != null && effects.clip != null) effects.PlayOneShot(effects.clip);
    }

    public void Impact(Vector3 point, Vector3 normal, AudioClip sound)
    {
        damageFlash = 1;
        if (impact != null) Instantiate(impact, point, Quaternion.LookRotation(normal));
        if (effects != null && sound != null) effects.PlayOneShot(sound);
    }

    public bool Shoot(out Vector3 origin, out Color color)
    {
        var part = installed[(int)ShipUpgradeCategory.Weaponry]?.Exterior;
        origin = default;
        color = default;
        if (part == null || part.Muzzles.Length == 0) return false;
        origin = part.Muzzles[muzzleIndex++ % part.Muzzles.Length].position;
        color = part.Signal;
        recoil = 1;
        if (effects != null && part.Sound != null) effects.PlayOneShot(part.Sound);
        return true;
    }
}
