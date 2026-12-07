using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Mochila")]
public sealed class BackpackCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Upgrade
    {
        public string Name;
        [Min(1)] public int Columns, Rows;
        public ShipUpgradeCost[] Costs;
        public GameObject Visual;
    }

    public Upgrade[] Tiers;
    public Upgrade Get(int tier) => tier >= 1 && tier <= Tiers.Length ? Tiers[tier - 1] : null;
}
