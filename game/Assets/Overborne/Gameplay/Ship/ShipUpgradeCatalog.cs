using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShipUpgradeCategory { Propulsion, Reactor, Hull, Cargo, Weaponry }

[Serializable]
public struct ShipStats
{
    public float MaxSpeed, Acceleration, RotationSpeed, BoostMultiplier, AutoLevelTime, AutoDeceleration;
    public float MaxFuel, FuelEfficiencyMultiplier, BoostFuelReduction;
    public float MaxIntegrity, DamageReduction, ShieldCapacity, ShieldRecovery, ShieldDelay;
    public int CargoCapacity;
    public float BaseDamage, FireRate, AttackRangeMultiplier;

    public float FuelConsumption(float baseRate, float boostExtra, float boost) =>
        baseRate / FuelEfficiencyMultiplier * (1 + boostExtra * boost * (1 - BoostFuelReduction));

    public IEnumerable<(string name, float value, string unit)> Readout(ShipUpgradeCategory category)
    {
        switch (category)
        {
            case ShipUpgradeCategory.Propulsion:
                yield return ("Velocidad máxima", MaxSpeed, "m/s");
                yield return ("Aceleración", Acceleration, "m/s²");
                yield return ("Giro máximo", RotationSpeed, "°/s");
                yield return ("Multiplicador boost", BoostMultiplier, "×");
                yield return ("Tiempo de autoalineación", AutoLevelTime, "s");
                yield return ("Desaceleración", AutoDeceleration, "m/s²");
                break;
            case ShipUpgradeCategory.Reactor:
                yield return ("Combustible máximo", MaxFuel, "u");
                yield return ("Eficiencia", FuelEfficiencyMultiplier, "×");
                yield return ("Ahorro adicional en boost", BoostFuelReduction * 100, "%");
                yield return ("Recarga de escudo", ShieldRecovery, "/s");
                yield return ("Demora", ShieldDelay, "s");
                break;
            case ShipUpgradeCategory.Hull:
                yield return ("Integridad máxima", MaxIntegrity, "u");
                yield return ("Reducción de daño", DamageReduction * 100, "%");
                yield return ("Escudo", ShieldCapacity, "u");
                break;
            case ShipUpgradeCategory.Cargo:
                yield return ("Capacidad", CargoCapacity, "espacios");
                break;
            case ShipUpgradeCategory.Weaponry:
                yield return ("Daño base", BaseDamage, "u");
                yield return ("Cadencia", FireRate, "disp/s");
                yield return ("Multiplicador de alcance", AttackRangeMultiplier, "×");
                break;
        }
    }
}

[Serializable]
public struct ShipUpgradeCost
{
    public ResourceDefinition Resource;
    [Min(1)] public int Amount;
}

[Serializable]
public sealed class ShipUpgradeDefinition
{
    public string Id, Name;
    [TextArea] public string Description;
    public ShipUpgradeCategory Category;
    [Range(1, 5)] public int Tier;
    [Range(0, 4)] public int RequiredTier;
    public string Unlock;
    public ShipStats Stats;
    public ShipUpgradeCost[] Costs;
    public ShipModuleVisual Exterior;
    public string Socket;
}

[CreateAssetMenu(menuName = "Overborne/Nave/Catálogo modular")]
public sealed class ShipUpgradeCatalog : ScriptableObject
{
    public const int MaxTier = 5;
    public static readonly ShipUpgradeCategory[] Categories = (ShipUpgradeCategory[])Enum.GetValues(typeof(ShipUpgradeCategory));
    public static readonly string[] TierNames = { "Outcast", "Nomad", "Drifter", "Revenant", "Overborne" };
    public static readonly string[] CategoryNames = { "Propulsión", "Reactor", "Integridad", "Carga", "Armamento" };
    public ShipUpgradeDefinition[] Definitions;
    public ResourceDefinition[] Resources;
    public BackpackCatalog Backpacks;
    public Texture2D[] Icons;
    public ShipVisualAssembler PreviewPrefab;
    public float[] ShieldCapacity = { 50, 70, 95, 125, 160 };
    public float[] ShieldRecovery = { 8, 10, 13, 16, 20 };
    public float[] ShieldDelay = { 5, 4.5f, 4, 3.5f, 3 };

    public ShipUpgradeDefinition Find(ShipUpgradeCategory category, int tier)
    {
        foreach (var definition in Definitions)
            if (definition.Category == category && definition.Tier == tier) return definition;
        return null;
    }

    public ShipStats Calculate(ShipUpgradeState state)
    {
        var propulsion = Find(ShipUpgradeCategory.Propulsion, state[ShipUpgradeCategory.Propulsion]).Stats;
        var reactor = Find(ShipUpgradeCategory.Reactor, state[ShipUpgradeCategory.Reactor]).Stats;
        var hull = Find(ShipUpgradeCategory.Hull, state[ShipUpgradeCategory.Hull]).Stats;
        var cargo = Find(ShipUpgradeCategory.Cargo, state[ShipUpgradeCategory.Cargo]).Stats;
        var weapons = Find(ShipUpgradeCategory.Weaponry, state[ShipUpgradeCategory.Weaponry]).Stats;
        return new ShipStats
        {
            MaxSpeed = propulsion.MaxSpeed, Acceleration = propulsion.Acceleration, RotationSpeed = propulsion.RotationSpeed,
            BoostMultiplier = propulsion.BoostMultiplier, AutoLevelTime = propulsion.AutoLevelTime, AutoDeceleration = propulsion.AutoDeceleration,
            MaxFuel = reactor.MaxFuel, FuelEfficiencyMultiplier = reactor.FuelEfficiencyMultiplier, BoostFuelReduction = reactor.BoostFuelReduction,
            MaxIntegrity = hull.MaxIntegrity, DamageReduction = hull.DamageReduction, CargoCapacity = cargo.CargoCapacity,
            ShieldCapacity = ShieldCapacity[state[ShipUpgradeCategory.Hull] - 1],
            ShieldRecovery = ShieldRecovery[state[ShipUpgradeCategory.Reactor] - 1],
            ShieldDelay = ShieldDelay[state[ShipUpgradeCategory.Reactor] - 1],
            BaseDamage = weapons.BaseDamage, FireRate = weapons.FireRate, AttackRangeMultiplier = weapons.AttackRangeMultiplier
        };
    }
}

[Serializable]
public sealed class ShipUpgradeState
{
    [SerializeField] int propulsion = 1, reactor = 1, hull = 1, cargo = 1, weaponry = 1;

    public int GeneralTier => (propulsion + reactor + hull + cargo + weaponry) / ShipUpgradeCatalog.Categories.Length;
    public int this[ShipUpgradeCategory category] => category switch
    {
        ShipUpgradeCategory.Propulsion => propulsion,
        ShipUpgradeCategory.Reactor => reactor,
        ShipUpgradeCategory.Hull => hull,
        ShipUpgradeCategory.Cargo => cargo,
        ShipUpgradeCategory.Weaponry => weaponry,
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };

    public bool Valid
    {
        get
        {
            foreach (var category in ShipUpgradeCatalog.Categories)
                if (this[category] < 1 || this[category] > ShipUpgradeCatalog.MaxTier) return false;
            return true;
        }
    }

    public ShipUpgradeState With(ShipUpgradeCategory category, int tier)
    {
        var copy = (ShipUpgradeState)MemberwiseClone();
        switch (category)
        {
            case ShipUpgradeCategory.Propulsion: copy.propulsion = tier; break;
            case ShipUpgradeCategory.Reactor: copy.reactor = tier; break;
            case ShipUpgradeCategory.Hull: copy.hull = tier; break;
            case ShipUpgradeCategory.Cargo: copy.cargo = tier; break;
            case ShipUpgradeCategory.Weaponry: copy.weaponry = tier; break;
            default: throw new ArgumentOutOfRangeException(nameof(category));
        }
        return copy;
    }
}
