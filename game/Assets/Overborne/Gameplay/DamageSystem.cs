using UnityEngine;

public static class DamageSystem
{
    public static bool Apply(GroundActor target, float damage, int? sourceFaction = null, float poiseDamageMultiplier = 1) =>
        ApplyImpact(target, damage, sourceFaction, poiseDamageMultiplier).damaged;

    internal static (bool damaged, bool stunned) ApplyImpact(GroundActor target, float damage,
        int? sourceFaction, float poiseDamageMultiplier)
    {
        if (target == null || !target.Alive || !float.IsFinite(damage) || damage <= 0 || target.Faction == sourceFaction)
            return default;
        int amount = Mathf.RoundToInt(Mathf.Clamp(damage * (1 - target.DamageReduction), 0, target.Health));
        if (amount > 0) target.ApplyDamage(amount);
        bool stunned = false;
        if (target.Alive)
        {
            float poiseDamage = float.IsFinite(poiseDamageMultiplier) ? damage * Mathf.Max(0, poiseDamageMultiplier) : 0;
            stunned = target.ReceiveImpact(poiseDamage, amount > 0);
        }
        return (amount > 0, stunned);
    }
}
