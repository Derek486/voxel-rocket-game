using System;
using UnityEngine;

public readonly struct PlayerStats
{
    public readonly int MaxHealth, CurrentHealth;
    public readonly float DamageReduction, MovementSpeed;

    public PlayerStats(int maxHealth, int health, float reduction, float movement)
    {
        MaxHealth = maxHealth;
        CurrentHealth = health;
        DamageReduction = reduction;
        MovementSpeed = movement;
    }
}

[Serializable]
public struct WeaponStats
{
    [Min(1)] public int Damage, MagazineCapacity;
    [Min(.01f)] public float FireRate, ProjectileSpeed, ReloadTime;

    public override string ToString() =>
        $"{Damage} daño · {FireRate:0.##} disp/s · {ProjectileSpeed:0.##} m/s · {MagazineCapacity} cargas · {ReloadTime:0.##} s recarga";
}

[Serializable]
public sealed class WeaponUpgradeDefinition
{
    public string Name;
    public WeaponStats Stats;
    [Min(0)] public float PoiseDamageMultiplier = 1;
    public ProjectileStyle Pulse;
    public ShipUpgradeCost[] Costs = Array.Empty<ShipUpgradeCost>();
}

public enum EnemyRank { Unit = 1, Veteran, Elite, Commander }

[Serializable]
public struct PoiseStats
{
    public const float UnitThreshold = 15;
    [Min(.01f)] public float PoiseThreshold;
    [Min(0)] public float PoiseRecoveryRate;
    [Min(.01f)] public float StunDuration, StunImmunityDuration;

    public static PoiseStats Reference(EnemyRank rank) => rank switch
    {
        EnemyRank.Veteran => new(30, 6, .45f, 1.2f),
        EnemyRank.Elite => new(50, 8, .30f, 1.6f),
        EnemyRank.Commander => new(80, 12, .20f, 2),
        _ => new(UnitThreshold, 4, .60f, .8f)
    };

    PoiseStats(float threshold, float recovery, float stun, float immunity)
    {
        PoiseThreshold = threshold;
        PoiseRecoveryRate = recovery;
        StunDuration = stun;
        StunImmunityDuration = immunity;
    }
}

[Serializable]
public struct EnemyRankDefinition
{
    public EnemyRank Rank;
    public string Name;
    [Min(.01f)] public float Health, Damage, AttackSpeed, ProjectileSpeed;
    [ColorUsage(false, true)] public Color Insignia;
    public PoiseStats Poise;
}

[Serializable]
public struct EnemyStats
{
    [Min(1)] public int MaxHealth;
    [Min(0)] public float Damage, MovementSpeed, DetectionRange, AttackRange, AttackCooldown, ProjectileSpeed, AttackWindup;
}

[Serializable]
public sealed class EnemyDefinition
{
    public string Name;
    public EnemyStats Stats;
    public EnemyRank[] AvailableRanks = { EnemyRank.Unit };
    [Min(.1f)] public float ProjectileLifetime = 1.4f;
    [Min(.01f)] public float NaturalPoiseThreshold = PoiseStats.UnitThreshold;
}

public static class EnemyStatsCalculator
{
    public static EnemyStats Calculate(EnemyStats stats, EnemyRankDefinition rank)
    {
        stats.MaxHealth = Mathf.Max(1, Mathf.RoundToInt(stats.MaxHealth * rank.Health));
        stats.Damage *= rank.Damage;
        stats.ProjectileSpeed *= rank.ProjectileSpeed;
        stats.AttackCooldown /= Mathf.Max(.01f, rank.AttackSpeed);
        return stats;
    }
}

[Serializable]
public struct ProjectileStyle
{
    public Color Color;
    [Min(.01f)] public float Size, Length, Emission, TrailTime, Pitch, ImpactScale;
    public AudioClip Shot, Hit;
    public ParticleSystem Impact;
}

public readonly struct ProjectileDefinition
{
    public readonly float Damage, Speed, Lifetime, PoiseDamageMultiplier;
    public readonly int Faction;
    public readonly ProjectileStyle Style;
    public readonly bool PlayerPulse;

    public ProjectileDefinition(float damage, float speed, float lifetime, int faction, ProjectileStyle style, bool playerPulse,
        float poiseDamageMultiplier = 1)
    {
        Damage = damage;
        Speed = speed;
        Lifetime = lifetime;
        Faction = faction;
        Style = style;
        PlayerPulse = playerPulse;
        PoiseDamageMultiplier = poiseDamageMultiplier;
    }
}

[CreateAssetMenu(menuName = "Overborne/Combate/Balance")]
public sealed class CombatBalance : ScriptableObject
{
    public const int MaxWeaponTier = 5;
    public const float DefaultPoiseRecoveryDelay = .75f;
    public WeaponUpgradeDefinition[] WeaponTiers;
    public EnemyRankDefinition[] Ranks;
    public ProjectileStyle[] EnemyPulses;
    [Min(0)] public float ModerateDamage = 14, HighDamage = 22, CriticalDamage = 32;
    [Min(0)] public float HighDamageWindup = .7f, CriticalDamageWindup = .95f;
    [Min(.1f)] public float PlayerProjectileLifetime = 1.4f;
    [Min(.1f)] public float CommandRadius = 6.5f, CommandInterval = 2.8f;
    [Min(0)] public float PoiseRecoveryDelay = DefaultPoiseRecoveryDelay;
    public AudioClip ChargeSound, StaggerSound;
    public Material EnergyMaterial, TrailMaterial, ArmorMaterial;

    public WeaponUpgradeDefinition Weapon(int tier) =>
        tier >= 1 && tier <= MaxWeaponTier && tier <= WeaponTiers.Length ? WeaponTiers[tier - 1] : null;

    public EnemyRankDefinition Rank(EnemyRank rank) => Array.Find(Ranks, item => item.Rank == rank);

    public ProjectileStyle EnemyPulse(float damage) =>
        EnemyPulses[damage >= CriticalDamage ? 3 : damage >= HighDamage ? 2 : damage >= ModerateDamage ? 1 : 0];

    public float Windup(float baseTime, float damage)
    {
        float minimum = damage >= CriticalDamage ? CriticalDamageWindup : damage >= HighDamage ? HighDamageWindup : 0;
        return Mathf.Max(baseTime, minimum, .05f);
    }
}
