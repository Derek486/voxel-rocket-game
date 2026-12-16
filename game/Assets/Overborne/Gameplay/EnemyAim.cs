using System;
using UnityEngine;

[Serializable]
public struct EnemyAimProfile
{
    const float MaxLead = .94f;
    const float MinSpread = .75f;
    [Range(0, MaxLead)] public float Lead;
    [Range(MinSpread, 15)] public float SpreadDegrees;

    internal EnemyAimProfile ForRank(EnemyArchetype type, EnemyRank rank, float skill)
    {
        var profile = SpreadDegrees > 0 ? this : Reference(type);
        skill = Mathf.Clamp01(skill > 0 ? skill : RankSkill(rank));
        return new EnemyAimProfile
        {
            Lead = Mathf.Lerp(Mathf.Clamp(profile.Lead, 0, MaxLead), MaxLead, skill),
            SpreadDegrees = Mathf.Max(MinSpread, profile.SpreadDegrees * Mathf.Lerp(1, .38f, skill))
        };
    }

    public static float RankSkill(EnemyRank rank) => rank switch
    {
        EnemyRank.Veteran => .28f,
        EnemyRank.Elite => .56f,
        EnemyRank.Commander => .83f,
        _ => 0
    };

    public static EnemyAimProfile Reference(EnemyArchetype type) => type switch
    {
        EnemyArchetype.Watcher => new() { Lead = .68f, SpreadDegrees = 3.2f },
        EnemyArchetype.Censer => new() { Lead = .54f, SpreadDegrees = 4.2f },
        EnemyArchetype.Archon => new() { Lead = .78f, SpreadDegrees = 2.7f },
        EnemyArchetype.Sentinel => new() { Lead = .62f, SpreadDegrees = 3.6f },
        _ => new() { Lead = .60f, SpreadDegrees = 3.8f }
    };
}

internal static class EnemyAim
{
    const float MaxLookAhead = 1;

    internal static Vector3 Intercept(GroundActor target, GroundWeapon observer, Vector3 muzzle,
        float speed, float lifetime, float lead)
    {
        float limit = Mathf.Min(lifetime, MaxLookAhead);
        if (speed <= 0 || limit <= 0 || lead <= 0) return target.CombatCenter;

        // Bracket the first possible contact, including when a falling target passes
        // through the pulse's reach before the end of the prediction window.
        float low = 0, high = limit;
        const int samples = 8;
        for (int i = 1; i <= samples; i++)
        {
            high = limit * i / samples;
            if (CanReach(high)) break;
            low = high;
        }
        if (low == high) return target.CombatCenter;
        for (int i = 0; i < 6 && high > low; i++)
        {
            float time = (low + high) * .5f;
            if (CanReach(time)) high = time;
            else low = time;
        }
        return target.PredictCombatCenter(high * lead, observer);

        bool CanReach(float time)
        {
            float reach = speed * time;
            return (target.PredictCombatCenter(time, observer) - muzzle).sqrMagnitude <= reach * reach;
        }
    }

    internal static Vector3 WithSpread(Vector3 muzzle, Vector3 point, float degrees, Vector2 sample)
    {
        Vector3 offset = point - muzzle;
        if (offset.sqrMagnitude < .0001f) return point;
        Quaternion frame = Quaternion.LookRotation(offset);
        float radius = Mathf.Tan(degrees * Mathf.Deg2Rad) * offset.magnitude;
        return point + frame * new Vector3(sample.x * radius, sample.y * radius, 0);
    }
}
