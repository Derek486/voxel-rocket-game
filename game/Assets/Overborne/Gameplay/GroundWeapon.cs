using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(GroundActor))]
public sealed class GroundWeapon : MonoBehaviour
{
    internal enum AimFeedback { Neutral, Enemy, Blocked }

    static readonly ProjectileStyle PlayerMeleeImpact = new()
    {
        Color = new Color(.25f, .98f, 1), Emission = 1.6f, Pitch = 1, ImpactScale = 1
    };

    [SerializeField] CombatBalance balance;
    [SerializeField] GroundProjectile projectile;
    [SerializeField] ParticleSystem impact;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip swing, shot, hit;
    [SerializeField] int meleeDamage = 28, rangedDamage = 18;
    [SerializeField] float meleeReach = 1.45f, cooldown = .45f, originHeight = .8f;
    readonly HashSet<GroundProjectile> activeShots = new();
    readonly Stack<GroundProjectile> pool = new();
    readonly RaycastHit[] traceBuffer = new RaycastHit[16];
    readonly Collider[] overlapBuffer = new Collider[12];
    readonly List<GroundAttackArea> areas = new();
    GroundActor actor;
    PistolVisual pistol;
    float readyAt, meleeReadyAt;
    float fireRateMultiplier = 1f;
    float damageMultiplier = 1f;

    internal void ApplyFireRateBoost() => fireRateMultiplier = 2f;
    internal void ApplyDamageBoost() => damageMultiplier = 1.5f;

    public CombatBalance Balance => balance;
    public int Tier { get; private set; } = 1;
    public WeaponStats Stats => balance.Weapon(Tier).Stats;
    public Vector3 Origin => transform.position + Vector3.up * originHeight;
    public bool Ready => Time.time >= readyAt;
    internal float CooldownRemaining => Mathf.Max(0, readyAt - Time.time);
    internal float BaseCooldown => cooldown;
    internal float BaseMeleeReach => meleeReach;
    internal float BaseDamage(bool ranged) => ranged ? rangedDamage : meleeDamage;
    internal float BaseProjectileSpeed => projectile != null ? projectile.BaseSpeed : 0;
    public event Action TierChanged;
    internal event Action<bool> PistolImpactConfirmed;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public float DebugCooldown => CooldownRemaining;
    public Vector3 LastMeleeOrigin { get; private set; }
    public Vector3 LastMeleeDirection { get; private set; }
    public float LastMeleeUntil { get; private set; }
    public float MeleeReach { get; private set; }
    public const float MeleeRadius = .38f;
#else
    const float MeleeRadius = .38f;
#endif

    void Awake() => actor = GetComponent<GroundActor>();

    void Start()
    {
        if (balance != null && actor.Faction == 0)
        {
            pistol = new PistolVisual(actor.VisualRig, actor.transform, balance);
            pistol.ApplyTier(Tier, balance.Weapon(Tier).Pulse);
        }
    }

    public bool SetTier(int tier)
    {
        if (balance == null || balance.Weapon(tier) == null) return false;
        if (Tier == tier) return true;
        Tier = tier;
        pistol?.ApplyTier(tier, balance.Weapon(tier).Pulse);
        TierChanged?.Invoke();
        return true;
    }

    internal void RestorePistolPose() => pistol?.Restore();
    internal void ResetPistolPose() => pistol?.Reset();
    internal void AimPistol(Vector3? point, float dt) => pistol?.Aim(point, transform, dt);

    public bool FirePistol(Vector3 point)
    {
        if (!actor.Alive || actor.Healing || !Ready || projectile == null || balance == null) return false;
        var (muzzle, direction) = PistolTrajectory(point);
        var upgrade = balance.Weapon(Tier);
        var stats = upgrade.Stats;
        readyAt = Time.time + stats.ShotInterval / fireRateMultiplier;
        var flight = new ProjectileDefinition(stats.Damage * damageMultiplier, stats.ProjectileSpeed,
            balance.PlayerProjectileLifetime, actor.Faction, upgrade.Pulse, true);
        ShootFromMuzzle(muzzle, direction, flight);
        pistol?.Flash();
        return true;
    }

    internal AimFeedback AssessPistolAim(Vector3 point, Collider aimedCollider)
    {
        if (projectile == null || balance == null) return AimFeedback.Neutral;
        var (muzzle, direction) = PistolTrajectory(point);
        var upgrade = balance.Weapon(Tier);
        float radius = projectile.BaseRadius * upgrade.Pulse.Size;
        float distance = Mathf.Min(Vector3.Distance(muzzle, point),
            upgrade.Stats.ProjectileSpeed * balance.PlayerProjectileLifetime);
        if (!TryBarrelContact(muzzle, radius, actor.Faction, out var contact) &&
            !TryProjectileContact(muzzle, direction, radius, distance, actor.Faction, out contact))
            return AimFeedback.Neutral;

        var aimedActor = aimedCollider != null ? aimedCollider.GetComponentInParent<GroundActor>() : null;
        if (aimedActor != null && aimedActor.Alive && aimedActor.Faction != actor.Faction &&
            contact.collider.GetComponentInParent<GroundActor>() == aimedActor)
            return AimFeedback.Enemy;
        return contact.collider == aimedCollider ? AimFeedback.Neutral : AimFeedback.Blocked;
    }

    (Vector3 muzzle, Vector3 direction) PistolTrajectory(Vector3 point)
    {
        pistol?.AlignBarrel(point, transform);
        Vector3 muzzle = pistol != null ? pistol.Muzzle : Origin;
        Vector3 direction = point - muzzle;
        if (direction.sqrMagnitude < .0001f)
            direction = pistol != null ? pistol.Forward : transform.forward;
        return (muzzle, direction.normalized);
    }

    internal void StartEnemyCooldown(float duration) => readyAt = Time.time + duration;

    internal void EnemyShot(Vector3 muzzle, Vector3 point, float speed, float damage, float lifetime, float zoneRadius = 0,
        float sizeMultiplier = 1, float lengthMultiplier = 1)
    {
        Vector3 direction = point - muzzle;
        if (projectile == null || speed <= 0 || direction.sqrMagnitude < .0001f) return;
        var style = EnemyStyle(damage);
        style.Size *= sizeMultiplier;
        style.Length *= lengthMultiplier;
        var flight = new ProjectileDefinition(damage, speed, lifetime, actor.Faction, style, false, zoneRadius: zoneRadius);
        ShootFromMuzzle(muzzle, direction.normalized, flight);
    }

    internal void EnemyMelee(Vector3 direction, float reach, float damage, float sweepAngle = 0) =>
        StrikeMelee(direction, reach, new ProjectileDefinition(damage, 0, 0, actor.Faction, EnemyStyle(damage), false), sweepAngle);

    public void Melee(Vector3 direction)
    {
        direction.y = 0;
        if (!actor.Alive || actor.Healing || Time.time < meleeReadyAt || direction.sqrMagnitude < .01f) return;
        meleeReadyAt = Time.time + cooldown;
        actor.Gesture("Golpe", Mathf.Max(.35f, actor.ClipLength("Golpe")));
        StrikeMelee(direction.normalized, meleeReach,
            new ProjectileDefinition(meleeDamage, 0, 0, actor.Faction, PlayerMeleeImpact, false));
    }

    void StrikeMelee(Vector3 direction, float reach, ProjectileDefinition attack, float sweepAngle = 0)
    {
        Play(swing, attack.Style.Pitch);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LastMeleeOrigin = Origin;
        LastMeleeDirection = direction;
        LastMeleeUntil = Time.time + .35f;
        MeleeReach = reach;
#endif
        if (sweepAngle <= 0) { MeleeArcRay(direction, reach, attack, null); return; }
        var struck = new HashSet<Collider>();
        int rays = Mathf.CeilToInt(sweepAngle / 12);
        for (int i = -rays; i <= rays; i++)
            MeleeArcRay(Quaternion.AngleAxis(i * sweepAngle / rays, Vector3.up) * direction, reach, attack, struck);
    }

    void MeleeArcRay(Vector3 direction, float reach, ProjectileDefinition attack, HashSet<Collider> struck)
    {
        if (!Trace(Origin, direction, MeleeRadius, reach, out var contact, attack.Faction) ||
            (Origin - contact.point).sqrMagnitude > reach * reach) return;
        var victim = contact.collider.GetComponentInParent<GroundActor>();
        var key = victim != null ? victim.GetComponent<CharacterController>() : contact.collider;
        if (struck == null || struck.Add(key)) Hit(contact.collider, contact.point, contact.normal, attack);
    }

    internal ProjectileStyle EnemyStyle(float damage) => balance != null ? balance.EnemyPulse(damage) :
        new ProjectileStyle { Color = Color.yellow, Size = 1, Length = 1, Emission = 1, Pitch = 1, ImpactScale = 1 };

    internal void Support(float radius, int amount)
    {
        Play(shot, 1);
        foreach (var contact in Physics.OverlapSphere(Origin, radius, ~0, QueryTriggerInteraction.Ignore))
            if (contact.TryGetComponent<GroundActor>(out var ally) && ally != actor && ally.Faction == actor.Faction)
                ally.RestoreHealth(amount);
    }

    void ShootFromMuzzle(Vector3 muzzle, Vector3 direction, ProjectileDefinition flight)
    {
        PlayShot(flight);
        if (TryBarrelContact(muzzle, projectile.BaseRadius * flight.Style.Size, flight.Faction, out var contact))
        {
            Hit(contact.collider, contact.point, contact.normal, flight);
            return;
        }

        var rotation = Quaternion.LookRotation(direction);
        GroundProjectile bolt = pool.Count > 0 ? pool.Pop() : Instantiate(projectile);
        if (bolt.gameObject.scene != gameObject.scene) SceneManager.MoveGameObjectToScene(bolt.gameObject, gameObject.scene);
        bolt.transform.SetPositionAndRotation(muzzle, rotation);
        activeShots.Add(bolt);
        bolt.gameObject.SetActive(true);
        bolt.Launch(this, direction, flight, balance != null ? balance.TrailMaterial : null);
    }

    void PlayShot(ProjectileDefinition flight) => Play(flight.Style.Shot != null ? flight.Style.Shot : shot, flight.Style.Pitch);

    internal bool ProjectileHits(Vector3 origin, Vector3 direction, float radius, float distance, ProjectileDefinition flight)
    {
        if (!TryProjectileContact(origin, direction, radius, distance, flight.Faction, out var contact)) return false;
        Hit(contact.collider, contact.point, contact.normal, flight);
        return true;
    }

    bool TryBarrelContact(Vector3 muzzle, float radius, int faction, out (Collider collider, Vector3 point, Vector3 normal) contact)
    {
        Vector3 barrel = muzzle - Origin;
        contact = default;
        return barrel.sqrMagnitude > .0001f &&
            TryProjectileContact(Origin, barrel.normalized, radius, barrel.magnitude, faction, out contact);
    }

    bool TryProjectileContact(Vector3 origin, Vector3 direction, float radius, float distance, int faction,
        out (Collider collider, Vector3 point, Vector3 normal) contact)
    {
        // Sweeps miss colliders that already overlap their origin, e.g. a gun pressed against cover.
        var colliders = overlapBuffer;
        int count = Physics.OverlapSphereNonAlloc(origin, radius, colliders, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count == colliders.Length)
        {
            colliders = Physics.OverlapSphere(origin, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            count = colliders.Length;
        }
        Collider overlap = null;
        for (int i = 0; i < count; i++)
        {
            var candidate = colliders[i];
            if (candidate.transform.IsChildOf(transform)) continue;
            var other = candidate.GetComponentInParent<GroundActor>();
            if (other == null) { overlap = candidate; break; }
            if (other.Alive && other.Faction != faction) overlap = candidate;
        }
        if (overlap != null)
        {
            contact = (overlap, origin, -direction);
            return true;
        }
        bool hit = Trace(origin, direction, radius, distance, out var sweep, faction);
        contact = (sweep.collider, sweep.point, sweep.normal);
        return hit;
    }

    internal bool Trace(Vector3 origin, Vector3 direction, float radius, float distance, out RaycastHit contact,
        int? ignoreFaction = null, bool ignoreActors = false)
    {
        contact = default;
        float nearest = float.PositiveInfinity;
        int count = radius > 0
            ? Physics.SphereCastNonAlloc(origin, radius, direction, traceBuffer, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(origin, direction, traceBuffer, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        var candidates = traceBuffer;
        if (count == traceBuffer.Length)
        {
            candidates = radius > 0
                ? Physics.SphereCastAll(origin, radius, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            count = candidates.Length;
        }
        for (int i = 0; i < count; i++)
        {
            var candidate = candidates[i];
            if (candidate.collider.transform.IsChildOf(transform) || candidate.distance >= nearest) continue;
            if ((ignoreActors || ignoreFaction.HasValue) &&
                candidate.collider.GetComponentInParent<GroundActor>() is GroundActor other &&
                (ignoreActors || other.Faction == ignoreFaction.Value)) continue;
            nearest = candidate.distance;
            contact = candidate;
        }
        return contact.collider != null;
    }

    void Hit(Collider collider, Vector3 point, Vector3 normal, ProjectileDefinition flight)
    {
        var (damaged, stunned) = DamageSystem.ApplyImpact(collider.GetComponentInParent<GroundActor>(),
            flight.Damage, flight.Faction, flight.PoiseDamageMultiplier);
        if (flight.PlayerPulse && (damaged || stunned)) PistolImpactConfirmed?.Invoke(stunned);
        PlayImpact(point, normal, flight.Style);
        LandProjectile(point + normal * .08f, flight);
    }

    internal void LandProjectile(Vector3 point, ProjectileDefinition flight)
    {
        if (flight.ZoneRadius <= 0 || !actor.Alive || !isActiveAndEnabled) return;
        if (!TryFindFloor(point + Vector3.up * .12f, out var floor)) return;
        var previous = areas.FindIndex(area => area.Kind == GroundAttackArea.Mode.Zone);
        if (previous >= 0)
        {
            areas[previous].Dispose();
            areas.RemoveAt(previous);
        }
        areas.Add(new GroundAttackArea(this, GroundAttackArea.Mode.Zone, floor, flight.ZoneRadius, flight.Damage / 3, flight.Style));
    }

    internal bool TryFindFloor(Vector3 above, out Vector3 floor)
    {
        floor = default;
        if (!Trace(above, Vector3.down, 0, 8, out var hit, ignoreActors: true) || hit.normal.y < .5f) return false;
        floor = hit.point;
        return true;
    }

    internal void GroundBurst(Vector3 center, float radius, float damage, bool explosion)
    {
        var style = EnemyStyle(damage);
        PlayImpact(center, Vector3.up, style);
        areas.Add(new GroundAttackArea(this, explosion ? GroundAttackArea.Mode.Explosion : GroundAttackArea.Mode.Wave,
            center, radius, damage, style));
    }

    internal void HealFeedback(Vector3 point)
    {
        var style = EnemyStyle(0);
        style.Color = new Color(.38f, 1, .6f);
        style.ImpactScale = .65f;
        PlayImpact(point, Vector3.up, style, .2f);
    }

    void Update()
    {
        for (int i = areas.Count - 1; i >= 0; i--)
        {
            if (areas[i].Tick()) continue;
            areas[i].Dispose();
            areas.RemoveAt(i);
        }
    }

    void ClearAreas()
    {
        foreach (var area in areas) area.Dispose();
        areas.Clear();
    }

    internal void StaggerFeedback()
    {
        var style = EnemyStyle(0);
        style.Color = new Color(.76f, .35f, 1);
        style.Emission = 2.8f;
        style.ImpactScale = 1.6f;
        style.Pitch = .65f;
        style.Hit = balance != null && balance.StaggerSound != null ? balance.StaggerSound : swing;
        PlayImpact(Origin, Vector3.up, style, .7f);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void DebugImpact(GroundActor target)
    {
        var upgrade = balance.Weapon(Tier);
        DamageSystem.Apply(target, upgrade.Stats.Damage, actor.Faction);
        PlayImpact(target.transform.position + Vector3.up * .85f, -target.transform.forward, upgrade.Pulse);
    }
#endif

    void PlayImpact(Vector3 point, Vector3 normal, ProjectileStyle style, float volume = .45f)
    {
        var effect = style.Impact != null ? style.Impact : impact;
        var clip = style.Hit != null ? style.Hit : hit;
        if (effect == null)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, point, volume);
            return;
        }
        if (normal.sqrMagnitude <= .01f) normal = Vector3.up;
        var burst = Instantiate(effect, point, Quaternion.LookRotation(normal));
        var main = burst.main;
        main.startSizeMultiplier *= style.ImpactScale;
        main.startSpeedMultiplier *= Mathf.Sqrt(style.ImpactScale);
        CombatVisuals.Tint(burst.GetComponent<ParticleSystemRenderer>(), style.Color, style.Emission);
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        burst.Play();
        if (clip != null)
        {
            var audio = burst.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .9f;
            audio.pitch = style.Pitch;
            audio.PlayOneShot(clip, volume);
        }
    }

    internal void Charge(float duration, float pitch)
    {
        if (balance != null) Play(balance.ChargeSound, pitch * Mathf.Clamp(.55f / duration, .6f, 1.2f));
    }

    internal void Recycle(GroundProjectile bolt)
    {
        if (activeShots.Remove(bolt)) pool.Push(bolt);
    }

    public void ResetWeapon()
    {
        readyAt = meleeReadyAt = 0;
        ResetPistolPose();
        ClearAreas();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LastMeleeUntil = 0;
#endif
        while (activeShots.Count > 0)
        {
            var iterator = activeShots.GetEnumerator();
            iterator.MoveNext();
            var bolt = iterator.Current;
            if (bolt == null || !bolt.gameObject.activeSelf) activeShots.Remove(bolt);
            else bolt.Expire();
        }
    }

    void OnDestroy()
    {
        ClearAreas();
        foreach (var bolt in activeShots) if (bolt != null) Destroy(bolt.gameObject);
        foreach (var bolt in pool) if (bolt != null) Destroy(bolt.gameObject);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (audioSource == null || clip == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
    }
}
