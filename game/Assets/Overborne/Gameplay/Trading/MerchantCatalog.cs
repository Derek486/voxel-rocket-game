using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Catálogo comercial")]
public sealed class MerchantCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Product
    {
        public ResourceDefinition Item;
        public bool Offered = true, Accepted;
        [Min(1)] public int BuyPrice = 1;
        [Min(0)] public int SellPrice, InitialStock;

        internal bool IsValid => Item != null && !Item.IsRetired &&
            !string.IsNullOrWhiteSpace(Item.id) &&
            BuyPrice > 0 && InitialStock >= 0 && (!Accepted || SellPrice > 0 && SellPrice < BuyPrice);
    }

    [Serializable]
    public sealed class Service
    {
        [Min(0)] public int Price;
        public ResourceDefinition IconSource;
    }

    [SerializeField] string id, displayName;
    [SerializeField] bool engineering;
    [SerializeField] Product[] products = Array.Empty<Product>();
    [SerializeField] Service fuel = new() { Price = 15 }, repair = new() { Price = 25 };
    [SerializeField] Service boosterFireRate = new() { Price = 250 }, boosterHealth = new() { Price = 350 }, boosterDamage = new() { Price = 450 };

    public string Id => id;
    public string DisplayName => displayName;
    internal bool Engineering => engineering;
    public IReadOnlyList<Product> Products => products;
    internal bool IsConfigured => !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(displayName);

    internal Product Find(ResourceDefinition item) => Array.Find(products, product => product != null && product.Item == item);
    internal Service GetService(TradeKind kind) => kind switch
    {
        TradeKind.Fuel => fuel,
        TradeKind.Repair => repair,
        TradeKind.BoosterFireRate => boosterFireRate != null && boosterFireRate.Price > 0 ? boosterFireRate : (boosterFireRate = new Service { Price = 250 }),
        TradeKind.BoosterHealth => boosterHealth != null && boosterHealth.Price > 0 ? boosterHealth : (boosterHealth = new Service { Price = 350 }),
        TradeKind.BoosterDamage => boosterDamage != null && boosterDamage.Price > 0 ? boosterDamage : (boosterDamage = new Service { Price = 450 }),
        _ => null
    };
}

internal enum TradeKind { Buy, Sell, Fuel, Repair, BoosterFireRate, BoosterHealth, BoosterDamage }
