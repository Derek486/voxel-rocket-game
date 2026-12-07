using System;
using UnityEngine;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
public sealed class GroundEnemy : MonoBehaviour
{
    const float ResumeTelegraphDuration = .25f;
    static readonly EnemyRank[] UnitRank = { EnemyRank.Unit };
    [SerializeField] EnemyDefinition definition;
    [SerializeField] EnemyRank initialRank = EnemyRank.Unit;
    [SerializeField] bool ranged;
    [SerializeField] float detection = 8, leash = 9;
    [SerializeField] float rangedReach = 5.4f, attackContact, patrolDistance, supportRadius;
    [SerializeField] int supportHealing;
    GroundActor actor;
    GroundWeapon weapon;
    EnemyCombatVisual visual;
    CommanderBehaviour commander;
    CrewSession target;
    Vector3 home, windupDirection;
    Quaternion homeRotation;
    float windupStart, strikingAt, recoveryUntil, telegraphedDamage;
    float resumeWindupAt, windupAnimationTime, windupAnimationSpeed;
    float? windupPausedAt;
    float accumulatedPoise, recoverPoiseAt, poiseCheckedAt, stunUntil, immunityUntil;
    int patrolSide = 1;

    public bool AIEnabled { get; private set; } = true;
    public GroundActor Actor => actor;
    public bool UsesProjectiles => ranged;
    public string TypeName => string.IsNullOrEmpty(definition?.Name) ? gameObject.name : definition.Name;
    public EnemyRank[] AvailableRanks => definition?.AvailableRanks is { Length: > 0 } ranks ? ranks : UnitRank;
    public EnemyRank Rank { get; private set; }
    public EnemyStats Stats { get; private set; }
    public PoiseStats Poise { get; private set; }
    public bool Stunned => Time.time < stunUntil;
    public bool UnderCommand => AIEnabled && actor.Alive && CommanderBehaviour.TryGetOrder(this, target, out _);
    public float EffectiveDamage => Stats.Damage * (UnderCommand ? CommanderBehaviour.DamageMultiplier : 1);
    public float AttackWindup => weapon.Balance != null ? weapon.Balance.Windup(Stats.AttackWindup, EffectiveDamage) : Stats.AttackWindup;
    float WindupProgress => strikingAt > 0 ? Mathf.InverseLerp(windupStart, strikingAt, windupPausedAt ?? Time.time) : 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public float DebugPoise => accumulatedPoise;
    public float DebugRecoveryDelay => Mathf.Max(0, recoverPoiseAt - Time.time);
    public float DebugStunRemaining => Mathf.Max(0, stunUntil - Time.time);
    public float DebugImmunityRemaining => Stunned ? 0 : Mathf.Max(0, immunityUntil - Time.time);
    public float DebugWindupProgress => WindupProgress;
    public bool DebugPreparing => strikingAt > 0;
    public bool DebugResumeCue => resumeWindupAt > 0;
    public float DebugCooldown => weapon.DebugCooldown;
    public float DebugAttackRecovery => !DebugPreparing ? Mathf.Max(0, recoveryUntil - Time.time) : 0;
    public int DebugAttacks { get; private set; }
    public int DebugStaggers { get; private set; }
#endif

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        weapon = GetComponent<GroundWeapon>();
        home = transform.position;
        homeRotation = transform.rotation;
        if (definition == null || definition.Stats.MaxHealth <= 0)
        {
            // Legacy encounter prefabs keep their authored timings and load as units.
            definition = new EnemyDefinition
            {
                Name = gameObject.name,
                Stats = new EnemyStats
                {
                    MaxHealth = actor.MaxHealth, Damage = weapon.BaseDamage(ranged), MovementSpeed = actor.MovementSpeed,
                    DetectionRange = detection, AttackRange = supportRadius > 0 ? supportRadius : ranged ? rangedReach : weapon.BaseMeleeReach,
                    AttackCooldown = weapon.BaseCooldown, ProjectileSpeed = ranged ? weapon.BaseProjectileSpeed : 0,
                    AttackWindup = attackContact > 0 ? attackContact : .36f
                }
            };
        }
        visual = new EnemyCombatVisual(actor, weapon);
        if (weapon.Balance != null) commander = new CommanderBehaviour(this, weapon.Balance);
        actor.Died += OnDeath;
        SetRank(Array.IndexOf(AvailableRanks, initialRank) >= 0 ? initialRank : AvailableRanks[0]);
    }

    void Start()
    {
        if (target == null) target = FindAnyObjectByType<CrewSession>();
    }

    void OnEnable()
    {
        if (Rank == EnemyRank.Commander) commander?.Enable();
    }

    void OnDisable()
    {
        commander?.Disable();
        ClearOrders();
    }

    void OnDestroy()
    {
        if (actor != null) actor.Died -= OnDeath;
    }

    public void SetTarget(CrewSession crew) => target = crew;

    public bool SetRank(EnemyRank rank)
    {
        if (Array.IndexOf(AvailableRanks, rank) < 0) return false;
        if (Rank == rank) return true;
        Rank = rank;
        var balance = weapon.Balance;
        var rankDefinition = balance != null ? balance.Rank(rank) : default;
        Stats = balance != null ? EnemyStatsCalculator.Calculate(definition.Stats, rankDefinition) : definition.Stats;
        var poise = rankDefinition.Poise.PoiseThreshold > 0 ? rankDefinition.Poise : PoiseStats.Reference(rank);
        float naturalThreshold = definition.NaturalPoiseThreshold > 0 ? definition.NaturalPoiseThreshold : PoiseStats.UnitThreshold;
        poise.PoiseThreshold = Mathf.Max(.01f, poise.PoiseThreshold * naturalThreshold / PoiseStats.UnitThreshold);
        poise.PoiseRecoveryRate = Mathf.Max(0, poise.PoiseRecoveryRate);
        poise.StunDuration = Mathf.Max(.01f, poise.StunDuration);
        poise.StunImmunityDuration = Mathf.Max(.01f, poise.StunImmunityDuration);
        Poise = poise;
        actor.ConfigureEnemy(Stats.MaxHealth, Stats.MovementSpeed);
        if (balance != null) visual.SetRank(rankDefinition);
        ResetEnemy();
        commander?.Disable();
        if (rank == EnemyRank.Commander && isActiveAndEnabled) commander?.Enable();
        return true;
    }

    public void SetAI(bool active)
    {
        AIEnabled = active;
        ClearOrders();
    }

    public void ResetEnemy()
    {
        actor.Heal();
        actor.Place(home, homeRotation);
        weapon.ResetWeapon();
        ClearOrders();
        ResetPoise();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugAttacks = DebugStaggers = 0;
#endif
        patrolSide = 1;
    }

    internal void ReceiveImpact(float poiseDamage)
    {
        if (!isActiveAndEnabled) return;
        visual.Flash();
        float now = Time.time;
        if (now < immunityUntil) return;

        RecoverPoise(now);
        recoverPoiseAt = now + Mathf.Max(0, weapon.Balance != null
            ? weapon.Balance.PoiseRecoveryDelay : CombatBalance.DefaultPoiseRecoveryDelay);
        accumulatedPoise += poiseDamage;
        if (accumulatedPoise >= Poise.PoiseThreshold) Stagger(now);
    }

    void RecoverPoise(float now)
    {
        float elapsed = Mathf.Max(0, now - Mathf.Max(recoverPoiseAt, poiseCheckedAt));
        accumulatedPoise = Mathf.Max(0, accumulatedPoise - elapsed * Poise.PoiseRecoveryRate);
        poiseCheckedAt = now;
    }

    void Stagger(float now)
    {
        accumulatedPoise = recoverPoiseAt = 0;
        stunUntil = now + Poise.StunDuration;
        immunityUntil = stunUntil + Poise.StunImmunityDuration;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugStaggers++;
#endif
        if (strikingAt > 0)
        {
            if (!windupPausedAt.HasValue)
            {
                windupPausedAt = now;
                windupAnimationTime = actor.GestureTime("Ataque");
            }
            resumeWindupAt = 0;
        }
        actor.Gesture("Impacto", Poise.StunDuration,
            Mathf.Max(1, actor.ClipLength("Impacto") / Poise.StunDuration));
        visual.SetCharge(0, default);
        weapon.StaggerFeedback();
    }

    void OnDeath()
    {
        ClearOrders();
        ResetPoise();
    }

    void ResetPoise()
    {
        accumulatedPoise = recoverPoiseAt = stunUntil = immunityUntil = 0;
        poiseCheckedAt = Time.time;
    }

    void ClearOrders()
    {
        commander?.Clear();
        visual?.Clear();
        CancelWindup();
        recoveryUntil = 0;
    }

    void CancelWindup()
    {
        strikingAt = resumeWindupAt = 0;
        windupPausedAt = null;
    }

    void Update()
    {
        if (!actor.Alive || Time.timeScale <= 0) return;
        RecoverPoise(Time.time);
        Vector3 movement = Vector3.zero, face = transform.forward;
        if (AIEnabled && !Stunned)
        {
            if (TryTrack(out var delta, out bool seen, out bool sight))
                Track(delta, seen, sight, ref movement, ref face);
            else
            {
                CancelWindup();
                if (Time.time >= recoveryUntil)
                {
                    var goal = home + homeRotation * Vector3.right * (patrolDistance * patrolSide);
                    var offset = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
                    if (offset.sqrMagnitude > .16f) face = movement = offset.normalized;
                    else patrolSide = -patrolSide;
                }
            }
        }
        visual.SetCharge(Stunned ? 0 : WindupProgress, ChargeStyle(), resumeWindupAt > 0);
        visual.Tick();
        actor.Move(movement, false, false, face, Time.deltaTime);
    }

    void Track(Vector3 delta, bool seen, bool sight, ref Vector3 movement, ref Vector3 face)
    {
        if (delta.sqrMagnitude > .001f) face = delta.normalized;
        float now = Time.time;
        bool canCommand = Rank == EnemyRank.Commander && seen && commander != null;
        if (canCommand) commander.Observe(target);
        bool inRange = sight && delta.sqrMagnitude <= Stats.AttackRange * Stats.AttackRange;
        if (strikingAt > 0)
        {
            face = windupDirection;
            if (windupPausedAt is float pausedAt)
            {
                if (resumeWindupAt == 0) resumeWindupAt = now + ResumeTelegraphDuration;
                if (now < resumeWindupAt) return;

                // Shift the pending attack as a unit once its resume cue has been shown.
                float pause = now - pausedAt;
                windupStart += pause;
                strikingAt += pause;
                recoveryUntil += pause;
                windupPausedAt = null;
                resumeWindupAt = 0;
                actor.Gesture("Ataque", Mathf.Max(0, recoveryUntil - now), windupAnimationSpeed, windupAnimationTime);
            }
            if (now >= strikingAt)
            {
                strikingAt = 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                DebugAttacks++;
#endif
                actor.SetGestureSpeed("Ataque", 1);
                if (supportRadius > 0) weapon.Support(Stats.AttackRange, supportHealing, Stats.AttackCooldown);
                else
                {
                    float damage = Mathf.Min(telegraphedDamage, EffectiveDamage);
                    weapon.EnemyAttack(windupDirection, ranged, Stats, damage, definition.ProjectileLifetime);
                }
            }
            return;
        }
        if (now < recoveryUntil) return;
        if (canCommand && commander.TryIssue(target))
        {
            const float gestureTime = .55f;
            actor.Gesture("Ataque", gestureTime, Mathf.Max(1, actor.ClipLength("Ataque") / gestureTime));
            visual.OrderPulse(weapon.Balance.Rank(Rank).Insignia);
            weapon.Charge(gestureTime, .85f);
            recoveryUntil = now + gestureTime;
            return;
        }
        if (inRange && weapon.Ready)
        {
            windupDirection = face;
            telegraphedDamage = EffectiveDamage;
            windupStart = now;
            float windup = AttackWindup;
            strikingAt = now + windup;
            float baseWindup = Mathf.Max(.05f, Stats.AttackWindup);
            float duration = windup + Mathf.Max(.15f, actor.ClipLength("Ataque") - baseWindup);
            recoveryUntil = now + duration;
            windupAnimationSpeed = baseWindup / windup;
            actor.Gesture("Ataque", duration, windupAnimationSpeed);
            weapon.Charge(windup, ChargeStyle().Pitch);
        }
        else if (!inRange) movement = face;
    }

    ProjectileStyle ChargeStyle()
    {
        var style = weapon.EnemyStyle(telegraphedDamage);
        if (supportRadius > 0) style.Color = new Color(.66f, .36f, 1);
        return style;
    }

    bool TryTrack(out Vector3 delta, out bool seen, out bool sight)
    {
        delta = Vector3.zero;
        seen = sight = false;
        if (target == null || !target.CanExplore) return false;
        Vector3 position = target.transform.position;
        Vector3 offset = position - transform.position;
        bool onPlane = Mathf.Abs(offset.y) <= 1.7f && (position - home).sqrMagnitude <= leash * leash;
        bool close = offset.sqrMagnitude <= Stats.DetectionRange * Stats.DetectionRange;
        bool ordered = CommanderBehaviour.TryGetOrder(this, target, out Vector3 shared);
        if (onPlane && (close || ordered))
        {
            var aim = position + Vector3.up * .82f - weapon.Origin;
            sight = weapon.Trace(weapon.Origin, aim.normalized, .04f, aim.magnitude + .3f, out var contact, actor.Faction) &&
                contact.collider.GetComponentInParent<GroundActor>() == target.Actor;
            seen = sight && close;
            if (sight)
            {
                delta = Vector3.ProjectOnPlane(offset, Vector3.up);
                return true;
            }
        }
        if (ordered && (shared - home).sqrMagnitude <= leash * leash)
        {
            delta = Vector3.ProjectOnPlane(shared - transform.position, Vector3.up);
            return true;
        }
        return strikingAt > 0 && onPlane;
    }
}
