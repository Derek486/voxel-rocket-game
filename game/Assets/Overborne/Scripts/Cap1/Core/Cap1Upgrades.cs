using System;
using UnityEngine;

/// <summary>
/// Niveles de mejora instalados en la nave y en Bel durante la run actual del Capítulo I.
/// </summary>
[Serializable]
public sealed class Cap1Upgrades
{
    public int FuelTankLevel;
    public int HullArmorLevel;
    public int ThrusterEfficiencyLevel;
    public int BelVitalityLevel;
    public int WeaponDamageLevel;

    public float BonusMaxFuel => FuelTankLevel * 25f;
    public float BonusMaxShipIntegrity => HullArmorLevel * 25f;
    public float FuelConsumptionMultiplier => Mathf.Max(0.45f, 1f - ThrusterEfficiencyLevel * 0.1f);
    public float BonusMaxBelHealth => BelVitalityLevel * 20f;
    public float WeaponDamageMultiplier => 1f + WeaponDamageLevel * 0.15f;

    public void Reset()
    {
        FuelTankLevel = 0;
        HullArmorLevel = 0;
        ThrusterEfficiencyLevel = 0;
        BelVitalityLevel = 0;
        WeaponDamageLevel = 0;
    }
}
