using System.Collections.Generic;
using UnityEngine;

internal sealed class EnemyCombatVisual
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    static readonly int LegacyColor = Shader.PropertyToID("_Color");
    static readonly int LegacyMap = Shader.PropertyToID("_MainTex");
    static readonly MaterialPropertyBlock FlashProperties = new();
    readonly List<(Renderer renderer, int index, int color, int map)> flashSurfaces = new();
    readonly GroundActor actor;
    readonly CombatBalance balance;
    readonly Renderer charge, chargeCore;
    readonly LineRenderer pulse;
    Transform insignia;
    float pulseUntil, flashUntil;
    Color pulseColor;

    public EnemyCombatVisual(GroundActor actor, GroundWeapon weapon)
    {
        this.actor = actor;
        balance = weapon.Balance;
        var root = actor.transform;
        var rig = actor.VisualRig;
        foreach (var renderer in rig.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material == null) continue;
                int color = material.HasProperty(BaseColor) ? BaseColor : LegacyColor;
                int map = material.HasProperty(BaseMap) ? BaseMap : LegacyMap;
                if (material.HasProperty(color)) flashSurfaces.Add((renderer, i, color, map));
            }
        }

        var core = CombatVisuals.FindBone(rig, "Command Core", "Levitation Core", "Lantern Core");
        var hand = CombatVisuals.FindBone(rig, "hand.R", "hand_R", "hand");
        var bone = core != null ? core : hand;
        Vector3 emitterPosition = bone != null ? bone.position : weapon.Origin;
        var equipment = CombatVisuals.Anchor(bone != null ? bone : rig, "Emisor penitente",
            emitterPosition + root.forward * (core != null ? .28f : .17f), root.rotation);
        charge = CombatVisuals.Voxel(equipment, "Acumulación", Vector3.zero, Vector3.one, balance?.EnergyMaterial);
        chargeCore = CombatVisuals.Voxel(equipment, "Núcleo de carga", Vector3.zero, Vector3.one, balance?.EnergyMaterial);
        SetCharge(0, default);

        var ring = new GameObject("Pulso de autoridad");
        ring.transform.SetParent(rig, false);
        pulse = ring.AddComponent<LineRenderer>();
        pulse.sharedMaterial = balance?.TrailMaterial;
        pulse.loop = true;
        pulse.useWorldSpace = true;
        pulse.positionCount = 32;
        pulse.widthMultiplier = .09f;
        pulse.enabled = false;
    }

    public void SetRank(EnemyRankDefinition rank)
    {
        if (insignia != null)
        {
            insignia.gameObject.SetActive(false);
            Object.Destroy(insignia.gameObject);
        }
        if (rank.Rank == EnemyRank.Unit) return;

        var root = actor.transform;
        var body = actor.GetComponent<CharacterController>();
        var rig = actor.VisualRig;
        var torso = CombatVisuals.FindBone(rig, "chest", "torso", "body", "core", "spine", "root");
        insignia = CombatVisuals.Anchor(torso != null ? torso : rig, "Insignia penitente",
            root.TransformPoint(0, body.height * .77f, 0), root.rotation);
        int level = (int)rank.Rank;
        bool commander = rank.Rank == EnemyRank.Commander;
        for (int side = -1; side <= 1; side += 2)
        {
            var plate = CombatVisuals.Voxel(insignia, "Blindaje de rango", new Vector3(side * body.radius, 0, 0),
                new Vector3(.13f + level * .04f, .12f + level * .035f, .33f), balance.ArmorMaterial);
            CombatVisuals.Tint(plate, Color.Lerp(new Color(.23f, .29f, .34f), rank.Insignia, .22f), 0);
            if (commander)
            {
                var crest = CombatVisuals.Voxel(insignia, "Aleta de mando", new Vector3(side * (body.radius + .10f), .21f, -.08f),
                    new Vector3(.13f, .44f, .18f), balance.EnergyMaterial);
                crest.transform.localRotation = Quaternion.Euler(0, 0, -side * 19);
                CombatVisuals.Tint(crest, rank.Insignia, 2.6f);
            }
            for (int i = 0; i < level; i++)
            {
                float y = i * .067f - .07f;
                var stripe = CombatVisuals.Voxel(insignia, "Brazo de chevrón",
                    new Vector3(side * .073f, y, body.radius + .055f), new Vector3(.16f, .04f, .05f), balance.EnergyMaterial);
                stripe.transform.localRotation = Quaternion.Euler(0, 0, side * (commander ? -27 : 27));
                CombatVisuals.Tint(stripe, rank.Insignia, 1 + level * .42f);
            }
        }
    }

    public void SetCharge(float progress, ProjectileStyle style, bool resuming = false)
    {
        if (resuming)
        {
            progress = Mathf.Max(progress, .45f);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 40);
            style.Color = Color.Lerp(style.Color, Color.white, Mathf.Lerp(.45f, .85f, pulse));
            style.Emission *= 1.75f;
        }
        charge.enabled = chargeCore.enabled = progress > 0;
        if (progress <= 0) return;
        float size = Mathf.Lerp(.13f, .39f, progress) * Mathf.Sqrt(style.Size);
        charge.transform.localScale = Vector3.one * size;
        charge.transform.Rotate(120 * Time.deltaTime, 170 * Time.deltaTime, 0);
        chargeCore.transform.localScale = Vector3.one * size * .66f;
        chargeCore.transform.localRotation = Quaternion.Inverse(charge.transform.localRotation);
        CombatVisuals.Tint(charge, style.Color, Mathf.Lerp(.4f, style.Emission * 1.8f, progress));
        CombatVisuals.Tint(chargeCore, Color.Lerp(style.Color, Color.white, progress * .45f), progress * 2.6f);
    }

    public void Flash()
    {
        if (flashUntil == 0)
        {
            foreach (var (renderer, index, color, map) in flashSurfaces)
            {
                if (renderer == null) continue;
                FlashProperties.Clear();
                FlashProperties.SetColor(color, new Color(.77f, .94f, 1));
                FlashProperties.SetTexture(map, Texture2D.whiteTexture);
                renderer.SetPropertyBlock(FlashProperties, index);
            }
        }
        flashUntil = Time.time + .085f;
    }

    void ClearFlash()
    {
        if (flashUntil == 0) return;
        foreach (var (renderer, index, _, _) in flashSurfaces)
            if (renderer != null) renderer.SetPropertyBlock(null, index);
        flashUntil = 0;
    }

    public void OrderPulse(Color color)
    {
        pulseUntil = Time.time + .5f;
        pulseColor = color;
    }

    public void Tick()
    {
        if (Time.time >= flashUntil) ClearFlash();
        pulse.enabled = Time.time < pulseUntil;
        if (!pulse.enabled) return;
        float t = 1 - (pulseUntil - Time.time) * 2;
        var color = pulseColor;
        color.a = 1 - t;
        pulse.startColor = pulse.endColor = color;
        pulse.widthMultiplier = Mathf.Lerp(.105f, .025f, t);
        float radius = Mathf.Lerp(.3f, balance.CommandRadius, t);
        var origin = actor.transform.position + Vector3.up * .27f;
        for (int i = 0; i < pulse.positionCount; i++)
        {
            float angle = i * (2 * Mathf.PI / pulse.positionCount);
            pulse.SetPosition(i, origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
        }
    }

    public void Clear()
    {
        ClearFlash();
        SetCharge(0, default);
        pulseUntil = 0;
        pulse.enabled = false;
    }
}
