using UnityEngine;

internal sealed class PistolVisual
{
    readonly Renderer[] emitters;
    readonly GameObject[] modules;
    readonly Renderer flash;
    readonly Transform mount;
    readonly Quaternion restingRotation;
    ProjectileStyle pulse;
    Quaternion aim;
    float flashUntil, aimUntil;

    public PistolVisual(GroundActor actor, CombatBalance balance)
    {
        var rig = actor.VisualRig;
        var hand = CombatVisuals.FindBone(rig, "hand.R", "hand_R");
        var glove = CombatVisuals.FindBone(rig, "Guante.R", "Guante_R");
        var root = actor.transform;
        var position = glove != null && glove.TryGetComponent<Renderer>(out var renderer)
            ? renderer.bounds.center : hand != null ? hand.position : root.TransformPoint(.3f, .82f, .28f);
        mount = CombatVisuals.Anchor(hand != null ? hand : rig, "Pistola energética", position, root.rotation);
        restingRotation = mount.localRotation;
        var armor = balance.ArmorMaterial;
        var energy = balance.EnergyMaterial;
        CombatVisuals.Voxel(mount, "Empuñadura", new Vector3(0, 0, .015f), new Vector3(.10f, .21f, .11f), armor);
        CombatVisuals.Voxel(mount, "Armazón", new Vector3(0, .11f, .09f), new Vector3(.15f, .14f, .31f), armor);
        CombatVisuals.Voxel(mount, "Boca del cañón", new Vector3(0, .11f, .264f), new Vector3(.10f, .10f, .08f), armor);
        modules = new[]
        {
            CombatVisuals.Voxel(mount, "Cañón reforzado", new Vector3(0, .11f, .226f), new Vector3(.18f, .16f, .11f), armor).gameObject,
            CombatVisuals.Voxel(mount, "Alojamiento del núcleo", new Vector3(0, .195f, .05f), new Vector3(.13f, .07f, .14f), armor).gameObject,
            CombatVisuals.Voxel(mount, "Disipador tecnológico", new Vector3(0, .055f, .15f), new Vector3(.2f, .06f, .14f), armor).gameObject,
            CombatVisuals.Voxel(mount, "Acoplamiento híbrido", new Vector3(0, .152f, .25f), new Vector3(.12f, .085f, .12f), armor).gameObject
        };
        emitters = new[]
        {
            CombatVisuals.Voxel(mount, "Canal izquierdo", new Vector3(-.078f, .12f, .053f), new Vector3(.016f, .04f, .17f), energy),
            CombatVisuals.Voxel(mount, "Canal derecho", new Vector3(.078f, .12f, .053f), new Vector3(.016f, .04f, .17f), energy),
            CombatVisuals.Voxel(modules[1].transform, "Núcleo activo", new Vector3(0, .51f, 0), new Vector3(.58f, .22f, .63f), energy),
            CombatVisuals.Voxel(modules[3].transform, "Celdilla alienígena", new Vector3(0, .55f, 0), new Vector3(.55f, .30f, .50f), energy)
        };
        flash = CombatVisuals.Voxel(mount, "Destello", new Vector3(0, .11f, .37f), new Vector3(.075f, .075f, .14f), energy);
        flash.enabled = false;
    }

    public void ApplyTier(int tier, ProjectileStyle style)
    {
        pulse = style;
        for (int i = 0; i < modules.Length; i++) modules[i].SetActive(tier >= i + 2);
        foreach (var emitter in emitters) CombatVisuals.Tint(emitter, pulse.Color, pulse.Emission);
    }

    public void Flash(Vector3 direction)
    {
        aim = Quaternion.LookRotation(direction);
        aimUntil = Time.time + .28f;
        flash.enabled = true;
        flashUntil = Time.time + .08f;
        CombatVisuals.Tint(flash, Color.Lerp(pulse.Color, Color.white, .4f), pulse.Emission * 2);
    }

    public void Tick()
    {
        if (Time.time < aimUntil) mount.rotation = aim;
        else mount.localRotation = restingRotation;
        if (flash.enabled && Time.time >= flashUntil) flash.enabled = false;
    }
}
