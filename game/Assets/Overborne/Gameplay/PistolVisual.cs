using UnityEngine;

internal sealed class PistolVisual
{
    readonly Renderer[] emitters;
    readonly GameObject[] modules;
    readonly Renderer flash;
    readonly Transform mount, upperArm, forearm, hand;
    readonly Quaternion restingRotation;
    ProjectileStyle pulse;
    Quaternion upperPose, forearmPose;
    Vector3 aimPoint;
    bool armAdjusted;
    float flashUntil, recoilUntil, aimWeight;

    public Vector3 Muzzle => mount.TransformPoint(0, 0, .304f);
    public Vector3 Forward => mount.forward;

    internal const string MountName = "Eje del cañón";

    public PistolVisual(Transform rig, Transform root, CombatBalance balance)
    {
        hand = CombatVisuals.FindBone(rig, "hand.R", "hand_R");
        forearm = CombatVisuals.FindBone(rig, "forearm.R", "forearm_R");
        upperArm = CombatVisuals.FindBone(rig, "upper_arm.R", "upper_arm_R");
        var glove = CombatVisuals.FindBone(rig, "Guante.R", "Guante_R");
        var position = glove != null && glove.TryGetComponent<Renderer>(out var renderer)
            ? renderer.bounds.center : hand != null ? hand.position : root.TransformPoint(.3f, .82f, .28f);
        mount = CombatVisuals.Anchor(hand != null ? hand : rig, MountName, position + Vector3.up * .11f, root.rotation);
        restingRotation = mount.localRotation;
        var model = new GameObject("Pistola energética").transform;
        model.SetParent(mount, false);
        model.localPosition = Vector3.down * .11f;
        var armor = balance.ArmorMaterial;
        var energy = balance.EnergyMaterial;
        CombatVisuals.Voxel(model, "Empuñadura", new Vector3(0, 0, .015f), new Vector3(.10f, .21f, .11f), armor);
        CombatVisuals.Voxel(model, "Armazón", new Vector3(0, .11f, .09f), new Vector3(.15f, .14f, .31f), armor);
        CombatVisuals.Voxel(model, "Boca del cañón", new Vector3(0, .11f, .264f), new Vector3(.10f, .10f, .08f), armor);
        modules = new[]
        {
            CombatVisuals.Voxel(model, "Cañón reforzado", new Vector3(0, .11f, .226f), new Vector3(.18f, .16f, .11f), armor).gameObject,
            CombatVisuals.Voxel(model, "Alojamiento del núcleo", new Vector3(0, .195f, .05f), new Vector3(.13f, .07f, .14f), armor).gameObject,
            CombatVisuals.Voxel(model, "Disipador tecnológico", new Vector3(0, .055f, .15f), new Vector3(.2f, .06f, .14f), armor).gameObject,
            CombatVisuals.Voxel(model, "Acoplamiento híbrido", new Vector3(0, .152f, .25f), new Vector3(.12f, .085f, .12f), armor).gameObject
        };
        emitters = new[]
        {
            CombatVisuals.Voxel(model, "Canal izquierdo", new Vector3(-.078f, .12f, .053f), new Vector3(.016f, .04f, .17f), energy),
            CombatVisuals.Voxel(model, "Canal derecho", new Vector3(.078f, .12f, .053f), new Vector3(.016f, .04f, .17f), energy),
            CombatVisuals.Voxel(modules[1].transform, "Núcleo activo", new Vector3(0, .51f, 0), new Vector3(.58f, .22f, .63f), energy),
            CombatVisuals.Voxel(modules[3].transform, "Celdilla alienígena", new Vector3(0, .55f, 0), new Vector3(.55f, .30f, .50f), energy)
        };
        flash = CombatVisuals.Voxel(model, "Destello", new Vector3(0, .11f, .37f), new Vector3(.075f, .075f, .14f), energy);
        flash.enabled = false;
    }

    public void ApplyTier(int tier, ProjectileStyle style)
    {
        pulse = style;
        for (int i = 0; i < modules.Length; i++) modules[i].SetActive(tier >= i + 2);
        foreach (var emitter in emitters) CombatVisuals.Tint(emitter, pulse.Color, pulse.Emission);
    }

    public void Flash()
    {
        flash.enabled = true;
        flashUntil = Time.time + .08f;
        recoilUntil = Time.time + .14f;
        CombatVisuals.Tint(flash, Color.Lerp(pulse.Color, Color.white, .4f), pulse.Emission * 2);
    }

    internal void Restore()
    {
        if (!armAdjusted) return;
        upperArm.localRotation = upperPose;
        forearm.localRotation = forearmPose;
        armAdjusted = false;
    }

    internal void Reset()
    {
        Restore();
        aimWeight = flashUntil = recoilUntil = 0;
        flash.enabled = false;
        mount.localRotation = restingRotation;
    }

    internal void Aim(Vector3? target, Transform body, float dt)
    {
        Restore();
        mount.localRotation = restingRotation;
        if (flash.enabled && Time.time >= flashUntil) flash.enabled = false;
        if (target.HasValue) aimPoint = target.Value;
        aimWeight = Mathf.MoveTowards(aimWeight, target.HasValue ? 1 : 0, dt / .11f);
        if (aimWeight <= 0) return;

        if (upperArm != null && forearm != null && hand != null)
        {
            upperPose = upperArm.localRotation;
            forearmPose = forearm.localRotation;
            armAdjusted = true;
            // Limit shoulder twist while the body turns. Only the weapon needs exact XYZ alignment.
            Vector3 aim = Vector3.RotateTowards(body.forward, (aimPoint - upperArm.position).normalized,
                100 * Mathf.Deg2Rad, 0);
            float recoil = .16f * Mathf.Clamp01((recoilUntil - Time.time) / .14f);
            PointAlong(upperArm, forearm, aim + body.right * .22f + Vector3.up * (recoil - .26f));
            PointAlong(forearm, hand, Vector3.RotateTowards(aim, (aimPoint - forearm.position).normalized,
                45 * Mathf.Deg2Rad, 0));
            upperArm.localRotation = Quaternion.Slerp(upperPose, upperArm.localRotation, aimWeight);
            forearm.localRotation = Quaternion.Slerp(forearmPose, forearm.localRotation, aimWeight);
        }
        mount.rotation = Quaternion.Slerp(mount.rotation, BarrelRotation(aimPoint, body), aimWeight);
    }

    internal void AlignBarrel(Vector3 point, Transform body) => mount.rotation = BarrelRotation(point, body);

    Quaternion BarrelRotation(Vector3 point, Transform body)
    {
        Vector3 direction = point - mount.position;
        if (direction.sqrMagnitude < .0001f) return mount.rotation;
        Vector3 up = Vector3.Cross(direction, body.right);
        if (up.sqrMagnitude < .0001f || (Vector3.Dot(direction, body.forward) < 0 &&
            Vector3.ProjectOnPlane(direction, Vector3.up).sqrMagnitude > direction.sqrMagnitude * .05f))
            up = body.up;
        return Quaternion.LookRotation(direction, up);
    }

    static void PointAlong(Transform joint, Transform child, Vector3 direction) =>
        joint.rotation = Quaternion.FromToRotation(child.position - joint.position, direction) * joint.rotation;
}
