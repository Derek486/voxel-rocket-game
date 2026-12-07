using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(GroundActor))]
public sealed class GroundWeapon : MonoBehaviour
{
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
    GroundActor actor;
    PistolVisual pistol;
    float readyAt, meleeReadyAt, reloadAt;

    public CombatBalance Balance => balance;
    public int Tier { get; private set; } = 1;
    public WeaponStats Stats => balance.Weapon(Tier).Stats;
    public int Charges { get; private set; }
    public bool Reloading => reloadAt > 0;
    public float ReloadRemaining => Mathf.Max(0, reloadAt - Time.time);
    public Vector3 Origin => transform.position + Vector3.up * originHeight;
    public bool Ready => Time.time >= readyAt;
    internal float BaseCooldown => cooldown;
    internal float BaseMeleeReach => meleeReach;
    internal float BaseDamage(bool ranged) => ranged ? rangedDamage : meleeDamage;
    internal float BaseProjectileSpeed => projectile != null ? projectile.BaseSpeed : 0;
    public event Action TierChanged;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public float DebugCooldown => Mathf.Max(0, readyAt - Time.time);
    public Vector3 LastMeleeOrigin { get; private set; }
    public Vector3 LastMeleeDirection { get; private set; }
    public float LastMeleeUntil { get; private set; }
    public float MeleeReach { get; private set; }
    public const float MeleeRadius = .38f;
#else
    const float MeleeRadius = .38f;
#endif

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        if (balance != null && actor.Faction == 0) Refill();
    }

    void Start()
    {
        if (balance != null && actor.Faction == 0)
        {
            pistol = new PistolVisual(actor, balance);
            pistol.ApplyTier(Tier, balance.Weapon(Tier).Pulse);
        }
    }

    void Update()
    {
        if (Reloading && Time.time >= reloadAt && actor.Alive) Refill();
    }

    void LateUpdate() => pistol?.Tick();

    internal bool SetTier(int tier)
    {
        if (balance == null || balance.Weapon(tier) == null) return false;
        if (Tier == tier) return true;
        Tier = tier;
        Refill();
        pistol?.ApplyTier(tier, balance.Weapon(tier).Pulse);
        TierChanged?.Invoke();
        return true;
    }

    public void Reload()
    {
        if (!actor.Alive || Reloading || Charges >= Stats.MagazineCapacity) return;
        reloadAt = Time.time + Stats.ReloadTime;
        Play(balance.ChargeSound, .8f);
    }

    public bool FirePistol(Vector3 direction)
    {
        if (!actor.Alive || !Ready || Reloading || Charges <= 0 || projectile == null || direction.sqrMagnitude < .01f)
            return false;
        var upgrade = balance.Weapon(Tier);
        var stats = upgrade.Stats;
        readyAt = Time.time + 1 / Mathf.Max(.01f, stats.FireRate);
        actor.Gesture("Disparo", Mathf.Min(Mathf.Max(.25f, actor.ClipLength("Disparo")), readyAt - Time.time));
        direction.Normalize();
        Shoot(direction, new ProjectileDefinition(stats.Damage, stats.ProjectileSpeed,
            balance.PlayerProjectileLifetime, actor.Faction, upgrade.Pulse, true, upgrade.PoiseDamageMultiplier));
        pistol?.Flash(direction);
        if (--Charges == 0) Reload();
        return true;
    }

    internal void EnemyAttack(Vector3 direction, bool ranged, EnemyStats stats, float damage, float lifetime)
    {
        if (!actor.Alive || !Ready) return;
        readyAt = Time.time + stats.AttackCooldown;
        var style = EnemyStyle(damage);
        var attack = new ProjectileDefinition(damage, stats.ProjectileSpeed, lifetime, actor.Faction, style, false);
        if (ranged && projectile != null) Shoot(direction, attack);
        else if (!ranged) StrikeMelee(direction, stats.AttackRange, attack);
    }

    public void Melee(Vector3 direction)
    {
        if (!actor.Alive || Time.time < meleeReadyAt || direction.sqrMagnitude < .01f) return;
        meleeReadyAt = Time.time + cooldown;
        actor.Gesture("Golpe", Mathf.Max(.35f, actor.ClipLength("Golpe")));
        StrikeMelee(direction.normalized, meleeReach,
            new ProjectileDefinition(meleeDamage, 0, 0, actor.Faction, PlayerMeleeImpact, false));
    }

    void StrikeMelee(Vector3 direction, float reach, ProjectileDefinition attack)
    {
        Play(swing, attack.Style.Pitch);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LastMeleeOrigin = Origin;
        LastMeleeDirection = direction;
        LastMeleeUntil = Time.time + .35f;
        MeleeReach = reach;
#endif
        if (Trace(Origin, direction, MeleeRadius, reach, out var contact, actor.Faction))
            Hit(contact, attack);
    }

    internal ProjectileStyle EnemyStyle(float damage) => balance != null ? balance.EnemyPulse(damage) :
        new ProjectileStyle { Color = Color.yellow, Size = 1, Length = 1, Emission = 1, Pitch = 1, ImpactScale = 1 };

    internal void Support(float radius, int amount, float interval)
    {
        if (!actor.Alive || !Ready) return;
        readyAt = Time.time + interval;
        Play(shot, 1);
        foreach (var contact in Physics.OverlapSphere(Origin, radius, ~0, QueryTriggerInteraction.Ignore))
            if (contact.TryGetComponent<GroundActor>(out var ally) && ally != actor && ally.Faction == actor.Faction)
                ally.RestoreHealth(amount);
    }

    void Shoot(Vector3 direction, ProjectileDefinition flight)
    {
        var rotation = Quaternion.LookRotation(direction);
        GroundProjectile bolt = pool.Count > 0 ? pool.Pop() : Instantiate(projectile);
        if (bolt.gameObject.scene != gameObject.scene) SceneManager.MoveGameObjectToScene(bolt.gameObject, gameObject.scene);
        bolt.transform.SetPositionAndRotation(Origin, rotation);
        activeShots.Add(bolt);
        bolt.gameObject.SetActive(true);
        bolt.Launch(this, direction, flight, balance != null ? balance.TrailMaterial : null);
        Play(flight.Style.Shot != null ? flight.Style.Shot : shot, flight.Style.Pitch);
    }

    internal bool Trace(Vector3 origin, Vector3 direction, float radius, float distance, out RaycastHit contact,
        int? ignoreFaction = null)
    {
        contact = default;
        float nearest = float.PositiveInfinity;
        foreach (var candidate in Physics.SphereCastAll(origin, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (candidate.collider.transform.IsChildOf(transform) || candidate.distance >= nearest) continue;
            if (ignoreFaction.HasValue && candidate.collider.GetComponentInParent<GroundActor>() is GroundActor other &&
                other.Faction == ignoreFaction.Value) continue;
            nearest = candidate.distance;
            contact = candidate;
        }
        return contact.collider != null;
    }

    internal void Hit(RaycastHit contact, ProjectileDefinition flight)
    {
        DamageSystem.Apply(contact.collider.GetComponentInParent<GroundActor>(), flight.Damage, flight.Faction, flight.PoiseDamageMultiplier);
        PlayImpact(contact.point, contact.normal, flight.Style);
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
        DamageSystem.Apply(target, upgrade.Stats.Damage, actor.Faction, upgrade.PoiseDamageMultiplier);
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
        if (balance != null && actor != null && actor.Faction == 0) Refill();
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

    void Refill()
    {
        Charges = Stats.MagazineCapacity;
        reloadAt = 0;
    }

    void OnDestroy()
    {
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
