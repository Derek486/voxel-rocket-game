using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ShipSystems
{
    TradeSaveData trade = new();

    public int Credits => trade.Credits;
    public bool HasCreditReward(string id) => trade.Rewards.Contains(id);

    internal int TradePrice(Merchant merchant, TradeKind kind, ResourceDefinition item)
    {
        if (kind is TradeKind.Fuel or TradeKind.Repair or TradeKind.BoosterFireRate or TradeKind.BoosterHealth or TradeKind.BoosterDamage)
            return merchant.Catalog.GetService(kind)?.Price ?? 0;
        var product = merchant.Catalog.Find(item);
        if (product?.IsValid != true || Array.IndexOf(Catalog.Resources, item) < 0) return 0;
        return kind == TradeKind.Buy && product.Offered ? product.BuyPrice :
            kind == TradeKind.Sell && product.Accepted && item.CanSell ? product.SellPrice : 0;
    }

    internal int TradeAvailability(Merchant merchant, TradeKind kind, ResourceDefinition item)
    {
        if (kind == TradeKind.Buy) return trade.Remaining(merchant.Catalog.Id, merchant.Catalog.Find(item));
        if (kind == TradeKind.Sell) return backpack.Count(item);
        if (kind is TradeKind.BoosterFireRate or TradeKind.BoosterHealth or TradeKind.BoosterDamage)
        {
            if (Chapter?.Location != null && Chapter.Location != "alpha") return 0;
            string key = "booster:" + kind.ToString();
            return trade.Rewards.Contains(key) ? 0 : 1;
        }
        if (!merchant.CanService(this)) return 0;
        float missing = kind == TradeKind.Fuel ? Stats.MaxFuel - Flight.CombustibleActual : Stats.MaxIntegrity - Integrity;
        return Mathf.Max(0, Mathf.CeilToInt(missing));
    }

    internal bool TryTrade(CrewSession crew, Merchant merchant, TradeKind kind, ResourceDefinition item, int quantity, out string message)
    {
        if (applying || crew == null || crew != crewSession || !crew.IsTradingWith(merchant))
        {
            message = "El puesto comercial no está disponible.";
            return false;
        }
        int price = TradePrice(merchant, kind, item);
        if (price <= 0 || quantity <= 0)
        {
            message = "Oferta no disponible.";
            return false;
        }

        if (kind is TradeKind.BoosterFireRate or TradeKind.BoosterHealth or TradeKind.BoosterDamage)
        {
            if (Chapter?.Location != null && Chapter.Location != "alpha")
            {
                message = "Los potenciadores solo están disponibles en Estación Alfa.";
                return false;
            }
            string key = "booster:" + kind.ToString();
            if (trade.Rewards.Contains(key))
            {
                message = "Este potenciador ya fue adquirido (Agotado).";
                return false;
            }
            long total = (long)price * quantity;
            long balance = Credits - total;
            if (balance < 0)
            {
                message = "Créditos insuficientes.";
                return false;
            }
            var next = trade.Copy();
            next.Credits = (int)balance;
            next.Rewards.Add(key);
            if (!CommitTrade(next, null, Flight.CombustibleActual, Integrity, false, out message)) return false;

            if (kind == TradeKind.BoosterFireRate) crew?.GetComponentInChildren<GroundWeapon>()?.ApplyFireRateBoost();
            if (kind == TradeKind.BoosterHealth) crew?.GetComponentInChildren<GroundActor>()?.ApplyMaxHealthBoost(50);
            if (kind == TradeKind.BoosterDamage) crew?.GetComponentInChildren<GroundWeapon>()?.ApplyDamageBoost();

            message = kind switch
            {
                TradeKind.BoosterFireRate => "Potenciador de Cadencia (2x) adquirido",
                TradeKind.BoosterHealth => "Potenciador de Hiper-Salud (+50) adquirido",
                _ => "Potenciador de Daño (1.5x) adquirido"
            };
            return true;
        }

        bool service = kind is TradeKind.Fuel or TradeKind.Repair;
        if (service && !merchant.CanService(this))
        {
            message = "La nave debe estar aterrizada en esta ubicación.";
            return false;
        }
        int available = TradeAvailability(merchant, kind, item);
        if (quantity > available)
        {
            message = kind switch
            {
                TradeKind.Buy => available == 0 ? "Producto agotado." : "Existencias insuficientes.",
                TradeKind.Sell => "No tienes esa cantidad en la mochila.",
                TradeKind.Fuel => "La cantidad supera lo que admite el tanque.",
                _ => "La cantidad supera el límite permitido."
            };
            return false;
        }

        long totalTrade = (long)price * quantity;
        long balanceTrade = Credits + (kind == TradeKind.Sell ? totalTrade : -totalTrade);
        if (balanceTrade < 0 || balanceTrade > int.MaxValue)
        {
            message = balanceTrade < 0 ? "Créditos insuficientes." : "El saldo supera el máximo admitido.";
            return false;
        }
        var stagedBag = service ? null : backpack.StageTrade(item, quantity, kind == TradeKind.Sell);
        if (!service && stagedBag == null)
        {
            message = kind == TradeKind.Buy ? "No hay espacio en la mochila para esa cantidad." :
                "No tienes esa cantidad en la mochila.";
            return false;
        }

        var nextTrade = trade.Copy();
        nextTrade.Credits = (int)balanceTrade;
        if (kind == TradeKind.Buy) nextTrade.SetRemaining(merchant.Catalog.Id, item.id, available - quantity);
        float fuel = Flight.CombustibleActual, hull = Integrity;
        if (kind == TradeKind.Fuel) fuel = Mathf.Min(Stats.MaxFuel, fuel + quantity);
        if (kind == TradeKind.Repair) hull = Mathf.Min(Stats.MaxIntegrity, hull + quantity);
        if (!CommitTrade(nextTrade, stagedBag, fuel, hull, service, out message)) return false;
        message = kind switch
        {
            TradeKind.Sell => $"Venta confirmada · +{totalTrade} CR",
            TradeKind.Fuel => $"Combustible · {fuel:0.##}/{Stats.MaxFuel:0.##} · −{totalTrade} CR",
            TradeKind.Repair => $"Integridad · {hull:0.##}/{Stats.MaxIntegrity:0.##} · −{totalTrade} CR",
            _ => $"Compra confirmada · −{totalTrade} CR"
        };
        return true;
    }

    public bool TryAwardCredits(string id, int amount, out string message)
    {
        if (applying || string.IsNullOrWhiteSpace(id) || amount <= 0 || HasCreditReward(id) || amount > int.MaxValue - Credits)
        {
            message = "Recompensa no disponible.";
            return false;
        }
        var next = trade.Copy();
        next.Credits += amount;
        next.Rewards.Add(id);
        if (!CommitTrade(next, null, Flight.CombustibleActual, Integrity, false, out message)) return false;
        message = $"Credits recibidos · +{amount} CR";
        return true;
    }

    public void AddCredits(int amount)
    {
        var next = trade.Copy();
        next.Credits = Mathf.Min(int.MaxValue, next.Credits + amount);
        CommitTrade(next, null, Flight.CombustibleActual, Integrity, false, out _);
    }

    bool CommitTrade(TradeSaveData next, Backpack stagedBag, float fuel, float hull, bool service, out string message,
        Dictionary<ResourceDefinition, int> stagedCargo = null)
    {
        applying = true;
        try
        {
            try
            {
                var data = Snapshot(Levels, fuel, hull, stagedCargo ?? Cargo.Items, stagedBag);
                data.Trade = next;
                store.Write(data);
            }
            catch (Exception error)
            {
                message = $"No se pudo guardar la operación: {error.Message}";
                return false;
            }

            trade = next;
            if (stagedBag != null) backpack.Replace(stagedBag);
            if (stagedCargo != null) Cargo.ReplaceContents(stagedCargo);
            if (service)
            {
                Flight.SetFuel(fuel);
                Integrity = hull;
            }
            try
            {
                if (stagedBag != null) backpack.NotifyChanged();
                if (stagedCargo != null) Cargo.NotifyChanged();
                if (service) Changed?.Invoke();
            }
            catch (Exception error) { Debug.LogException(error, this); }
            dirty = false;
            savedFuel = fuel;
            message = null;
            return true;
        }
        finally { applying = false; }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void DebugSetCredits(int credits, bool resetStock = false)
    {
        if (resetStock) trade.Stocks.Clear();
        trade.Credits = credits;
    }
#endif
}
