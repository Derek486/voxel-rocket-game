using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ShipSystems
{
    TradeSaveData trade = new();

    public int Credits => trade.Credits;
    public bool HasCreditReward(string id) => trade.Rewards.Contains(id);

    internal static float ServiceUnits(TradeKind kind, ResourceDefinition item)
    {
        if (item == null) return 1;
        return kind switch
        {
            TradeKind.Fuel when item.id == "ore" => 10,
            TradeKind.Fuel => item.combustiblePorUnidad,
            TradeKind.Repair when item.id == "scrap" => 5,
            TradeKind.Repair => item.integrityPerUnit,
            _ => 0
        };
    }

    internal int TradePrice(Merchant merchant, TradeKind kind, ResourceDefinition item)
    {
        if (kind is TradeKind.Fuel or TradeKind.Repair) return merchant.Catalog.GetService(kind)?.Price ?? 0;
        var product = merchant.Catalog.Find(item);
        if (product?.IsValid != true || Array.IndexOf(Catalog.Resources, item) < 0) return 0;
        return kind == TradeKind.Buy && product.Offered ? product.BuyPrice :
            kind == TradeKind.Sell && product.Accepted && item.CanSell ? product.SellPrice : 0;
    }

    internal int TradeAvailability(Merchant merchant, TradeKind kind, ResourceDefinition item)
    {
        if (kind == TradeKind.Buy) return trade.Remaining(merchant.Catalog.Id, merchant.Catalog.Find(item));
        if (kind == TradeKind.Sell) return backpack.Count(item);
        if (!merchant.CanService(this) || TradePrice(merchant, kind, item) <= 0) return 0;
        float missing = kind == TradeKind.Fuel ? Stats.MaxFuel - Flight.CombustibleActual : Stats.MaxIntegrity - Integrity;
        float units = ServiceUnits(kind, item);
        if (units <= 0 || missing <= 0) return 0;
        int limit = Mathf.CeilToInt(missing / units);
        return item == null ? limit : Mathf.Min(limit, Cargo.Count(item));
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
                _ => "La cantidad supera la reparación necesaria."
            };
            return false;
        }

        bool materials = service && item != null;
        long total = materials ? 0 : (long)price * quantity;
        long balance = Credits + (kind == TradeKind.Sell ? total : -total);
        if (balance < 0 || balance > int.MaxValue)
        {
            message = balance < 0 ? "Créditos insuficientes." : "El saldo supera el máximo admitido.";
            return false;
        }
        var stagedBag = service ? null : backpack.StageTrade(item, quantity, kind == TradeKind.Sell);
        if (!service && stagedBag == null)
        {
            message = kind == TradeKind.Buy ? "No hay espacio en la mochila para esa cantidad." :
                "No tienes esa cantidad en la mochila.";
            return false;
        }

        var next = trade.Copy();
        next.Credits = (int)balance;
        if (kind == TradeKind.Buy) next.SetRemaining(merchant.Catalog.Id, item.id, available - quantity);
        float fuel = Flight.CombustibleActual, hull = Integrity;
        Dictionary<ResourceDefinition, int> cargo = null;
        if (materials)
        {
            cargo = new(Cargo.Items);
            if ((cargo[item] -= quantity) == 0) cargo.Remove(item);
        }
        if (kind == TradeKind.Fuel) fuel = Mathf.Min(Stats.MaxFuel, fuel + quantity * ServiceUnits(kind, item));
        if (kind == TradeKind.Repair) hull = Mathf.Min(Stats.MaxIntegrity, hull + quantity * ServiceUnits(kind, item));
        if (!CommitTrade(next, stagedBag, fuel, hull, service, out message, cargo)) return false;
        if (materials)
        {
            message = $"Servicio completado · −{quantity} {item.nombre} del baúl.";
            return true;
        }
        message = kind switch
        {
            TradeKind.Sell => $"Venta confirmada · +{total} CR",
            TradeKind.Fuel => $"Combustible · {fuel:0.##}/{Stats.MaxFuel:0.##} · −{total} CR",
            TradeKind.Repair => $"Integridad · {hull:0.##}/{Stats.MaxIntegrity:0.##} · −{total} CR",
            _ => $"Compra confirmada · −{total} CR"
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
        message = $"Créditos recibidos · +{amount} CR";
        return true;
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
