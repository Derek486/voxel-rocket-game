using System;
using UnityEngine;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
[DefaultExecutionOrder(20)]
public sealed class GroundEnemy : MonoBehaviour, IShipDamageTarget
{
    const float ResumeTelegraphDuration = .25f;
    static readonly EnemyRank[] UnitRank = { EnemyRank.Unit };
    [SerializeField] EnemyDefinition definition;
    [SerializeField] EnemyRank initialRank = EnemyRank.Unit;
    [SerializeField] float leash = 9, attackContact, patrolDistance;
    [SerializeField, HideInInspector] bool ranged;
    [SerializeField, HideInInspector] float detection = 8, rangedReach = 5.4f, supportRadius;
    [SerializeField, HideInInspector] int supportHealing;
    GroundActor actor;
    GroundWeapon weapon;
    EnemyCombatVisual visual;
    PenitentBehaviour behaviour;
    CommanderBehaviour commander;
    CrewSession target;
    Vector3 home, windupDirection, lockedAim;
    Quaternion homeRotation;
    float windupStart, strikingAt, recoveryUntil, telegraphedDamage;
    float resumeWindupAt, windupAnimationTime, windupAnimationSpeed, dashProgress;
    float? windupPausedAt;
    float accumulatedPoise, recoverPoiseAt, poiseCheckedAt, stunUntil, immunityUntil;
    int patrolSide = 1;
    int contacts, attacks;
    bool overloadCuePlayed;
    EnemyAttack pattern;

    public bool AIEnabled { get; private set; } = true;
    public GroundActor Actor => actor;
    public EnemyArchetype Archetype => definition?.Archetype ?? EnemyArchetype.Legacy;
    public bool UsesProjectiles => Archetype switch
    {
        EnemyArchetype.Legacy => ranged,
        EnemyArchetype.Watcher or EnemyArchetype.Censer or EnemyArchetype.Archon or EnemyArchetype.Sentinel => true,
        _ => false
    };
    public string TypeName => string.IsNullOrEmpty(definition?.Name) ? gameObject.name : definition.Name;
    public EnemyRank[] AvailableRanks => definition?.AvailableRanks is { Length: > 0 } ranks ? ranks : UnitRank;
    public EnemyRank Rank { get; private set; }
    public EnemyStats Stats { get; private set; }
    public PoiseStats Poise { get; private set; }
    internal EnemyAimProfile AimProfile { get; private set; }
    public bool Stunned => Time.time < stunUntil;
    internal PenitentBehaviour Behaviour => behaviour;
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
    public bool DebugOverload => DebugPreparing && pattern == EnemyAttack.Overload;
    public bool DebugResumeCue => resumeWindupAt > 0;
    public float DebugCooldown => weapon.DebugCooldown;
    public float DebugAttackRecovery => !DebugPreparing ? Mathf.Max(0, recoveryUntil - Time.time) : 0;
    public int DebugAttacks { get; private set; }
    public int DebugStaggers { get; private set; }
    internal (Vector3 origin, Vector3 observed, Vector3 predicted, Vector3 shot, float until) DebugLastShot { get; private set; }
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
                AvailableRanks = UnitRank,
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
        behaviour = new PenitentBehaviour(definition, this, weapon, visual);
        if (behaviour.Archon && weapon.Balance != null) commander = new CommanderBehaviour(this, weapon.Balance);
        actor.Died += OnDeath;
        SetRank(Array.IndexOf(AvailableRanks, initialRank) >= 0 ? initialRank : AvailableRanks[0]);
    }

    void Start()
    {
        if (target == null) target = FindAnyObjectByType<CrewSession>();
    }

    public void ReceiveShipHit(float damage, Vector3 position, Vector3 normal)
    {
        if (!actor.Alive) return;
        actor.TakeDamage(Mathf.RoundToInt(damage));
    }

    void OnEnable() => commander?.Enable();

    void OnDisable()
    {
        commander?.Disable();
        ClearOrders();
        behaviour?.ResetHealing();
        weapon?.ResetWeapon();
    }

    void OnDestroy()
    {
        if (actor != null) actor.Died -= OnDeath;
    }

    public void SetTarget(CrewSession crew) => target = crew;

    public bool SetRank(EnemyRank rank)
    {
        if (Array.IndexOf(AvailableRanks, rank) < 0 || rank == EnemyRank.Commander && !behaviour.Archon) return false;
        if (Rank == rank) return true;
        Rank = rank;
        var balance = weapon.Balance;
        var rankDefinition = balance != null ? balance.Rank(rank) : default;
        Stats = rankDefinition.Rank == rank ? EnemyStatsCalculator.Calculate(definition.Stats, rankDefinition) : definition.Stats;
        AimProfile = definition.Aim.ForRank(Archetype, rank, rankDefinition.AimSkill);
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
        behaviour.ResetHealing();
        attacks = 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugAttacks = DebugStaggers = 0;
#endif
        patrolSide = 1;
    }

    internal bool ReceiveImpact(float poiseDamage)
    {
        if (!isActiveAndEnabled) return false;
        visual.Flash();
        float now = Time.time;
        if (now < immunityUntil) return false;

        RecoverPoise(now);
        recoverPoiseAt = now + Mathf.Max(0, weapon.Balance != null
            ? weapon.Balance.PoiseRecoveryDelay : CombatBalance.DefaultPoiseRecoveryDelay);
        accumulatedPoise += poiseDamage;
        if (accumulatedPoise < Poise.PoiseThreshold) return false;
        Stagger(now);
        return true;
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
        behaviour.ResetHealing();

        var ship = FindAnyObjectByType<ShipSystems>();
        if (ship != null)
        {
            int reward = Rank switch
            {
                EnemyRank.Unit => 150,
                EnemyRank.Veteran => 250,
                EnemyRank.Commander => 400,
                EnemyRank.Elite => 600,
                _ => 200
            };
            ship.AddCredits(reward);
            ship.Flight?.RestaurarCombustible(25f);
            ship.RestoreIntegrity(15f);
        }

        // Make dead enemy intangible to bullets and movement
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        // Despawn renderers after a delay so ChapterSession registers death first
        StartCoroutine(DespawnRoutine());
    }

    System.Collections.IEnumerator DespawnRoutine()
    {
        yield return new WaitForSeconds(3.5f);
        if (gameObject != null)
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
                r.enabled = false;
        }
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugLastShot = default;
#endif
    }

    void CancelWindup()
    {
        strikingAt = resumeWindupAt = dashProgress = 0;
        windupPausedAt = null;
        contacts = 0;
    }

    void Update()
    {
        if (!actor.Alive || Time.timeScale <= 0) return;
        RecoverPoise(Time.time);
        behaviour.TickHealing();
        Vector3 movement = Vector3.zero, face = transform.forward;
        float speedMultiplier = 1;
        if (AIEnabled && !Stunned)
        {
            bool tracking = TryTrack(out var aim, out bool seen, out bool sight);
            if (target == null || !target.CanExplore)
            {
                if (pattern != EnemyAttack.Overload) CancelWindup();
            }
            if (strikingAt > 0)
            {
                if (sight && UsesProjectiles && pattern is (EnemyAttack.Basic or EnemyAttack.Orb or EnemyAttack.Burst))
                {
                    lockedAim = aim;
                    Vector3 horizontal = Vector3.ProjectOnPlane(aim - weapon.Origin, Vector3.up);
                    if (horizontal.sqrMagnitude > .001f) windupDirection = horizontal.normalized;
                }
                face = windupDirection;
                AdvanceWindup(ref movement, ref speedMultiplier);
            }
            else if (behaviour.Overloading)
            {
                pattern = EnemyAttack.Overload;
                BeginAttack(weapon.Origin, Mathf.Max(1, definition.OverloadWindup));
            }
            else if (tracking) Track(aim, seen, sight, ref movement, ref face);
            else if (Time.time >= recoveryUntil)
            {
                var goal = home + homeRotation * Vector3.right * (patrolDistance * patrolSide);
                var offset = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
                if (offset.sqrMagnitude > .16f) face = movement = offset.normalized;
                else patrolSide = -patrolSide;
                if (behaviour.Flying) movement = behaviour.Move(goal - transform.position, home, false, .5f);
            }
        }
        if (!actor.Alive) return;
        var style = ChargeStyle();
        visual.SetCharge(Stunned ? 0 : WindupProgress, style, resumeWindupAt > 0);
        bool warning = strikingAt > 0 && (pattern is EnemyAttack.Slam or EnemyAttack.Overload);
        visual.SetWarning(warning, pattern == EnemyAttack.Overload ? definition.OverloadRadius : definition.AreaRadius,
            WindupProgress, style.Color, pattern == EnemyAttack.Overload);
        visual.Tick();
        visual.SetCommand(commander != null && commander.Active);
        actor.Move(movement, false, false, face, Time.deltaTime, behaviour.Flying, speedMultiplier);
    }

    void Track(Vector3 aim, bool seen, bool sight, ref Vector3 movement, ref Vector3 face)
    {
        Vector3 delta = aim - weapon.Origin;
        var horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
        if (horizontal.sqrMagnitude > .001f) face = horizontal.normalized;
        float now = Time.time;
        bool canCommand = seen && commander != null;
        if (canCommand) commander.Observe(target);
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
        pattern = definition.Archetype == EnemyArchetype.Legacy && supportRadius > 0
            ? EnemyAttack.LegacySupport : behaviour.SelectAttack(attacks);
        float range = behaviour.StartRange(pattern, Stats.AttackRange);
        bool inRange = sight && delta.sqrMagnitude <= range * range;
        float windup = Mathf.Max(.05f, AttackWindup);
        bool hasTime = definition.Archetype == EnemyArchetype.Legacy
            ? weapon.Ready : weapon.CooldownRemaining <= windup;
        if (inRange && hasTime)
        {
            windupDirection = face;
            BeginAttack(aim, windup);
        }
        else movement = behaviour.Move(delta, home, sight, range);
    }

    void BeginAttack(Vector3 aim, float windup)
    {
        lockedAim = aim;
        contacts = 0;
        dashProgress = 0;
        overloadCuePlayed = false;
        telegraphedDamage = EffectiveDamage;
        if (pattern == EnemyAttack.Overload) windupDirection = transform.forward;
        StartWindup(windup, contactPose: false);
    }

    void StartWindup(float duration, bool contactPose)
    {
        windupStart = Time.time;
        strikingAt = windupStart + duration;
        float baseWindup = Mathf.Max(.05f, attackContact > 0 ? attackContact : Stats.AttackWindup);
        float clipLength = actor.ClipLength("Ataque");
        float remainingClip = Mathf.Max(.15f, clipLength - baseWindup);
        float clipStart = contactPose ? Mathf.Max(0, baseWindup - duration) : 0;
        windupAnimationSpeed = (baseWindup - clipStart) / duration;
        actor.Gesture("Ataque", duration + remainingClip, windupAnimationSpeed, clipStart);
        weapon.Charge(duration, ChargeStyle().Pitch);
    }

    void AdvanceWindup(ref Vector3 movement, ref float speedMultiplier)
    {
        float now = Time.time;
        if (windupPausedAt is float pausedAt)
        {
            if (resumeWindupAt == 0)
            {
                resumeWindupAt = now + ResumeTelegraphDuration;
                weapon.Charge(ResumeTelegraphDuration, ChargeStyle().Pitch);
            }
            if (now < resumeWindupAt) return;

            float pause = now - pausedAt;
            windupStart += pause;
            strikingAt += pause;
            windupPausedAt = null;
            resumeWindupAt = 0;
            actor.Gesture("Ataque", Mathf.Max(.15f, strikingAt - now + .15f), windupAnimationSpeed, windupAnimationTime);
        }

        if (pattern == EnemyAttack.DoubleLash && contacts == 0)
        {
            float progress = Mathf.InverseLerp(.52f, 1, WindupProgress);
            float distance = (progress - dashProgress) * definition.DashDistance;
            dashProgress = progress;
            float space = Vector3.Dot(lockedAim - weapon.Origin, windupDirection) - Stats.AttackRange * .6f;
            if (distance > .001f && space > 0)
            {
                movement = windupDirection;
                speedMultiplier = Mathf.Min(distance, space) / Mathf.Max(.001f, Stats.MovementSpeed * Time.deltaTime);
                // Apply the last part of the dash before checking the whip's reach.
                return;
            }
        }
        if (pattern == EnemyAttack.Overload && !overloadCuePlayed && WindupProgress >= .6f)
        {
            overloadCuePlayed = true;
            weapon.Charge(.3f, .75f);
        }
        if (now < strikingAt || contacts == 0 && pattern != EnemyAttack.Overload && !weapon.Ready) return;

        if (contacts == 0)
        {
            weapon.StartEnemyCooldown(Stats.AttackCooldown);
            attacks++;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugAttacks++;
#endif
        actor.SetGestureSpeed("Ataque", 1);
        behaviour.Execute(pattern, contacts++, lockedAim, windupDirection, Mathf.Min(telegraphedDamage, EffectiveDamage));
        if (!actor.Alive) return;
        if (contacts < behaviour.Contacts(pattern))
        {
            StartWindup(Mathf.Max(.12f, definition.FollowUpInterval), contactPose: true);
            return;
        }
        CancelWindup();
        recoveryUntil = now + (definition.AttackRecovery > 0 ? definition.AttackRecovery :
            Mathf.Max(.15f, actor.ClipLength("Ataque") - Stats.AttackWindup));
    }

    ProjectileStyle ChargeStyle()
    {
        var style = weapon.EnemyStyle(telegraphedDamage);
        if (pattern == EnemyAttack.LegacySupport) style.Color = new Color(.66f, .36f, 1);
        if (pattern == EnemyAttack.Overload) style.Emission *= 2 + .7f * Mathf.Sin(Time.time * 20);
        return style;
    }

    internal void LegacySupport() => weapon.Support(Stats.AttackRange, supportHealing);

    internal Vector3 ResolveProjectileAim(Vector3 muzzle, Vector3 preparedAim)
    {
        Vector3 observed = preparedAim, predicted = preparedAim;
        if (TryTrack(out var current, out _, out bool sight) && sight)
        {
            observed = current;
            predicted = EnemyAim.Intercept(target.Actor, weapon, muzzle,
                Stats.ProjectileSpeed, definition.ProjectileLifetime, AimProfile.Lead);
        }
        Vector3 shot = EnemyAim.WithSpread(muzzle, predicted, AimProfile.SpreadDegrees, UnityEngine.Random.insideUnitCircle);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugLastShot = (muzzle, observed, predicted, shot, Time.time + .8f);
#endif
        return shot;
    }

    bool TryTrack(out Vector3 aim, out bool seen, out bool sight)
    {
        aim = default;
        seen = sight = false;
        if (target == null) return false;
        bool piloting = target.Mode == CrewSession.TravelMode.Pilot && Archetype == EnemyArchetype.Sentinel;
        if (!target.CanExplore && !piloting) return false;

        Vector3 position = piloting && target.CurrentShip?.Ship != null ?
            target.CurrentShip.Ship.transform.position : target.Actor.CombatCenter;

        Vector3 offset = position - weapon.Origin;
        bool withinLeash = (position - home).sqrMagnitude <= leash * leash || piloting;
        bool close = offset.sqrMagnitude <= (piloting ? 250f : Stats.DetectionRange) * (piloting ? 250f : Stats.DetectionRange);
        bool ordered = CommanderBehaviour.TryGetOrder(this, target, out Vector3 shared);
        if (withinLeash && (close || ordered || piloting))
        {
            sight = weapon.Trace(weapon.Origin, offset.normalized, 0, offset.magnitude + .15f, out var contact, actor.Faction) &&
                (piloting || contact.collider.GetComponentInParent<GroundActor>() == target.Actor || contact.collider.GetComponentInParent<ShipSystems>() != null);
            seen = sight && close;
            if (sight || piloting)
            {
                aim = position;
                return true;
            }
        }
        if (ordered && (shared - home).sqrMagnitude <= leash * leash)
        {
            aim = shared;
            return true;
        }
        return false;
    }
}
