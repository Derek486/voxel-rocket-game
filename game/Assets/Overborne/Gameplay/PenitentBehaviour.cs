using UnityEngine;

internal enum EnemyAttack { Basic, Orb, DoubleLash, Sweep, Burst, Slam, Overload, LegacySupport }

internal sealed class PenitentBehaviour
{
    readonly EnemyDefinition definition;
    readonly GroundEnemy owner;
    readonly GroundWeapon weapon;
    readonly EnemyCombatVisual visual;
    PenitentBehaviour healer;
    float nextHeal, healLockedUntil;
    int healTicks;

    internal PenitentBehaviour(EnemyDefinition definition, GroundEnemy owner, GroundWeapon weapon, EnemyCombatVisual visual)
    {
        this.definition = definition;
        this.owner = owner;
        this.weapon = weapon;
        this.visual = visual;
    }

    internal bool Flying => definition.Archetype == EnemyArchetype.Sentinel;
    internal bool Archon => definition.Archetype == EnemyArchetype.Archon;
    internal bool Overloading => definition.Archetype == EnemyArchetype.Martyr && definition.OverloadHealth > 0 &&
        owner.Actor.Health <= owner.Actor.MaxHealth * definition.OverloadHealth;

    internal EnemyAttack SelectAttack(int attackCount) => definition.Archetype switch
    {
        EnemyArchetype.Censer => EnemyAttack.Orb,
        EnemyArchetype.Flagellant => attackCount % 2 == 0 ? EnemyAttack.DoubleLash : EnemyAttack.Sweep,
        EnemyArchetype.Archon when attackCount % 2 == 1 => EnemyAttack.Burst,
        EnemyArchetype.Martyr when attackCount % 2 == 1 => EnemyAttack.Slam,
        _ => EnemyAttack.Basic
    };

    internal float StartRange(EnemyAttack attack, float reach) => attack switch
    {
        EnemyAttack.DoubleLash => reach + definition.DashDistance,
        EnemyAttack.Slam => Mathf.Max(reach, definition.AreaRadius * .88f),
        _ => reach
    };

    internal int Contacts(EnemyAttack attack) => attack switch
    {
        EnemyAttack.DoubleLash => 2,
        EnemyAttack.Burst => 3,
        _ => 1
    };

    internal Vector3 Move(Vector3 delta, Vector3 home, bool sight, float range)
    {
        Vector3 unit = Vector3.ProjectOnPlane(delta, Vector3.up).normalized;
        float planarDistance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
        float preferred = definition.PreferredDistance;
        Vector3 motion = Vector3.zero;
        if (!sight || delta.sqrMagnitude > range * range) motion = unit;
        else if (preferred > 0 && planarDistance < preferred - .45f) motion = -unit;

        if (!Flying) return motion;
        float phase = Time.time * 1.8f + home.x * .7f;
        float height = home.y + .65f + Mathf.Sin(phase) * .56f;
        motion += Vector3.right * (Mathf.Cos(phase * .81f) * (sight ? .48f : .16f));
        motion.y = Mathf.Clamp((height - owner.transform.position.y) * 1.6f, -.8f, .8f);
        return Vector3.ClampMagnitude(motion, 1);
    }

    internal void Execute(EnemyAttack pattern, int contact, Vector3 aim, Vector3 face, float damage)
    {
        var stats = owner.Stats;
        switch (pattern)
        {
            case EnemyAttack.Orb:
                Fire(aim, damage, definition.AreaRadius, 1.5f, 1.35f);
                StartHealingAlly();
                break;
            case EnemyAttack.DoubleLash:
                int side = contact == 0 ? 1 : -1;
                visual.Lash(side);
                weapon.EnemyMelee(Quaternion.AngleAxis(side * 12, Vector3.up) * face, stats.AttackRange, damage, 24);
                break;
            case EnemyAttack.Sweep:
                visual.Lash(0);
                weapon.EnemyMelee(face, stats.AttackRange, damage, 65);
                break;
            case EnemyAttack.Slam:
                if (owner.Actor.Grounded && weapon.TryFindFloor(weapon.Origin, out var floor))
                    weapon.GroundBurst(floor, definition.AreaRadius, damage, explosion: false);
                break;
            case EnemyAttack.Overload:
                weapon.GroundBurst(weapon.Origin, definition.OverloadRadius, damage, explosion: true);
                owner.Actor.TakeDamage(int.MaxValue);
                break;
            case EnemyAttack.LegacySupport:
                owner.LegacySupport();
                break;
            default:
                if (owner.UsesProjectiles) Fire(aim, damage, size: Flying ? .75f : Archon ? 1.12f : 1);
                else weapon.EnemyMelee(face, stats.AttackRange, damage);
                break;
        }
    }

    void Fire(Vector3 point, float damage, float area = 0, float size = 1, float length = 1)
    {
        Vector3 emitter = definition.Archetype == EnemyArchetype.Legacy ? weapon.Origin : visual.Emitter;
        Vector3 aim = owner.ResolveProjectileAim(emitter, point);
        weapon.EnemyShot(emitter, aim, owner.Stats.ProjectileSpeed, damage, definition.ProjectileLifetime, area, size, length);
    }

    void StartHealingAlly()
    {
        float radius = definition.HealRadius;
        if (radius <= 0 || definition.HealPerTick <= 0) return;
        PenitentBehaviour closest = null;
        float best = radius * radius;
        foreach (var contact in Physics.OverlapSphere(weapon.Origin, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!contact.TryGetComponent<GroundEnemy>(out var ally) || ally == owner ||
                !ally.isActiveAndEnabled || ally.Actor.Faction != owner.Actor.Faction ||
                !ally.Actor.Alive || ally.Actor.Health >= ally.Actor.MaxHealth) continue;
            var candidate = ally.Behaviour;
            if (candidate == null || Time.time < candidate.healLockedUntil) continue;
            Vector3 offset = ally.Actor.CombatCenter - weapon.Origin;
            if (offset.sqrMagnitude >= best || weapon.Trace(weapon.Origin, offset.normalized, 0, offset.magnitude,
                out _, owner.Actor.Faction)) continue;
            closest = candidate;
            best = offset.sqrMagnitude;
        }
        if (closest == null) return;
        closest.healer = this;
        closest.healTicks = 3;
        closest.nextHeal = Time.time + 1;
        closest.healLockedUntil = Time.time + 7;
        weapon.HealFeedback(closest.owner.Actor.CombatCenter);
    }

    internal void TickHealing()
    {
        if (healer == null) return;
        float radius = healer.definition.HealRadius;
        if (!healer.owner.isActiveAndEnabled || !healer.owner.AIEnabled || !healer.owner.Actor.Alive ||
            (healer.weapon.Origin - owner.Actor.CombatCenter).sqrMagnitude > radius * radius)
        {
            healer = null;
            return;
        }
        if (Time.time < nextHeal) return;
        owner.Actor.RestoreHealth(healer.definition.HealPerTick);
        nextHeal += 1;
        if (--healTicks == 0) healer = null;
    }

    internal void ResetHealing()
    {
        healer = null;
        nextHeal = healLockedUntil = 0;
        healTicks = 0;
    }
}
