using System.Collections.Generic;
using UnityEngine;

internal sealed class GroundAttackArea
{
    internal enum Mode { Zone, Wave, Explosion }

    readonly GroundWeapon source;
    readonly int faction;
    readonly Vector3 center, visualCenter;
    readonly Color color;
    readonly float radius, damage, start;
    readonly LineRenderer ring;
    readonly HashSet<GroundActor> struck = new();
    float previousRadius;
    int ticks;

    internal Mode Kind { get; }

    internal GroundAttackArea(GroundWeapon source, Mode mode, Vector3 center, float radius, float damage, ProjectileStyle style)
    {
        this.source = source;
        this.center = center;
        this.radius = radius;
        this.damage = damage;
        faction = source.GetComponent<GroundActor>().Faction;
        color = style.Color;
        Kind = mode;
        visualCenter = mode == Mode.Explosion && source.TryFindFloor(center, out var floor) ? floor : center;
        start = Time.time;
        ring = CreateRing(source.transform, source.Balance?.TrailMaterial, mode.ToString());
        if (Kind == Mode.Explosion) Apply(radius);
        Draw(ring, visualCenter, Kind == Mode.Zone ? radius : .1f, color, .09f);
    }

    internal bool Tick()
    {
        float elapsed = Time.time - start;
        switch (Kind)
        {
            case Mode.Zone:
                if (ticks < 3 && elapsed >= (ticks + 1) * .65f)
                {
                    struck.Clear();
                    Apply(radius);
                    ticks++;
                }
                Draw(ring, center, radius, color, .06f + .06f * Mathf.Abs(Mathf.Sin(elapsed * 9)));
                return elapsed < 2.25f;
            case Mode.Wave:
                float edge = radius * Mathf.Clamp01(elapsed / .48f);
                Apply(edge);
                previousRadius = edge;
                Draw(ring, center, edge, color, .16f);
                return elapsed < .48f;
            default:
                float progress = Mathf.Clamp01(elapsed / .38f);
                var fade = color;
                fade.a = 1 - progress;
                Draw(ring, visualCenter, Mathf.Lerp(.2f, radius, progress), fade, .22f);
                return elapsed < .38f;
        }
    }

    void Apply(float edge)
    {
        foreach (var collider in Physics.OverlapSphere(center, edge + 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!collider.TryGetComponent<GroundActor>(out var victim) || victim.Faction == faction ||
                !victim.Alive || struck.Contains(victim)) continue;
            Vector3 offset = victim.CombatCenter - center;
            float distance = Kind == Mode.Explosion ? offset.magnitude : Vector3.ProjectOnPlane(offset, Vector3.up).magnitude;
            if (distance < previousRadius || distance > edge ||
                Kind != Mode.Explosion && Mathf.Abs(collider.bounds.min.y - center.y) > .62f) continue;
            Vector3 from = Kind == Mode.Explosion ? center : center + Vector3.up * .18f;
            Vector3 sight = victim.CombatCenter - from;
            if (source.Trace(from, sight.normalized, 0, sight.magnitude, out var obstacle, faction) &&
                obstacle.collider.GetComponentInParent<GroundActor>() != victim) continue;
            if (DamageSystem.Apply(victim, damage, faction)) struck.Add(victim);
        }
    }

    internal void Dispose()
    {
        if (ring != null) { ring.enabled = false; Object.Destroy(ring.gameObject); }
    }

    internal static LineRenderer CreateRing(Transform parent, Material material, string name)
    {
        var ring = new GameObject(name).AddComponent<LineRenderer>();
        ring.transform.SetParent(parent, false);
        if (material != null) ring.sharedMaterial = material;
        ring.loop = true;
        ring.useWorldSpace = true;
        ring.positionCount = 24;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.enabled = false;
        return ring;
    }

    internal static void Draw(LineRenderer ring, Vector3 center, float radius, Color color, float width)
    {
        ring.enabled = true;
        ring.startColor = ring.endColor = color;
        ring.widthMultiplier = width;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * (2 * Mathf.PI / ring.positionCount);
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, .055f, Mathf.Sin(angle) * radius));
        }
    }
}
