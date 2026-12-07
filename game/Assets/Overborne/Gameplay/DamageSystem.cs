using UnityEngine;

public static class DamageSystem
{
    public static bool Apply(GroundActor target, float damage, int? sourceFaction = null, float poiseDamageMultiplier = 1)
    {
        if (target == null || !target.Alive || !float.IsFinite(damage) || damage <= 0 || target.Faction == sourceFaction)
            return false;
        int amount = Mathf.RoundToInt(Mathf.Clamp(damage * (1 - target.DamageReduction), 0, target.Health));
        if (amount > 0) target.ApplyDamage(amount);
        if (target.Alive)
        {
            float poiseDamage = float.IsFinite(poiseDamageMultiplier) ? damage * Mathf.Max(0, poiseDamageMultiplier) : 0;
            target.ReceiveImpact(poiseDamage, amount > 0);
        }
        return amount > 0;
    }
}
