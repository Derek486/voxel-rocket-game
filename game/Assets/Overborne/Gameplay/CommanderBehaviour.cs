using System.Collections.Generic;
using UnityEngine;

internal sealed class CommanderBehaviour
{
    public const float DamageMultiplier = 1.15f;
    static readonly HashSet<CommanderBehaviour> Commanders = new();
    readonly GroundEnemy owner;
    readonly CombatBalance balance;
    Vector3 lastSeen;
    CrewSession orderTarget;
    float nextOrder, orderUntil;
    public bool Active => orderTarget != null && orderTarget.CanExplore && Time.time < orderUntil;

    public CommanderBehaviour(GroundEnemy owner, CombatBalance balance)
    {
        this.owner = owner;
        this.balance = balance;
    }

    public void Enable() => Commanders.Add(this);

    public void Disable()
    {
        Commanders.Remove(this);
        Clear();
    }

    public void Clear()
    {
        orderTarget = null;
        nextOrder = orderUntil = 0;
    }

    public void Observe(CrewSession target)
    {
        lastSeen = target.Actor.CombatCenter;
        if (orderTarget == target) orderUntil = Time.time + balance.CommandInterval;
    }

    public bool TryIssue(CrewSession target)
    {
        if (Time.time < nextOrder) return false;
        orderTarget = target;
        nextOrder = Time.time + balance.CommandInterval;
        orderUntil = nextOrder;
        return true;
    }

    public static bool TryGetOrder(GroundEnemy ally, CrewSession target, out Vector3 position)
    {
        position = default;
        if (target == null || !target.CanExplore || ally.Behaviour.Archon) return false;
        CommanderBehaviour best = null;
        float closest = float.PositiveInfinity;
        foreach (var commander in Commanders)
        {
            var officer = commander.owner;
            if (!officer.Actor.Alive || !officer.AIEnabled ||
                officer.Actor.Faction != ally.Actor.Faction || commander.orderTarget != target ||
                Time.time >= commander.orderUntil) continue;
            float distance = (officer.transform.position - ally.transform.position).sqrMagnitude;
            float radius = commander.balance.CommandRadius;
            if (distance > radius * radius || distance >= closest) continue;
            best = commander;
            closest = distance;
        }
        if (best == null) return false;
        position = best.lastSeen;
        return true;
    }
}
