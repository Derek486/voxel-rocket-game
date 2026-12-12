using System;
using System.Collections.Generic;
using System.IO;

[Serializable]
public sealed class TradeSaveData
{
    [Serializable]
    public struct Stock
    {
        public string Merchant, Item;
        public int Remaining;
    }

    public int Credits;
    public List<Stock> Stocks = new();
    public List<string> Rewards = new();

    internal int Remaining(string merchant, MerchantCatalog.Product product)
    {
        int index = IndexOf(merchant, product.Item.id);
        return index < 0 ? product.InitialStock : Stocks[index].Remaining;
    }

    internal void SetRemaining(string merchant, string item, int remaining)
    {
        int index = IndexOf(merchant, item);
        var stock = new Stock { Merchant = merchant, Item = item, Remaining = remaining };
        if (index < 0) Stocks.Add(stock);
        else Stocks[index] = stock;
    }

    int IndexOf(string merchant, string item) => Stocks.FindIndex(stock => stock.Merchant == merchant && stock.Item == item);

    internal TradeSaveData Copy() => new() { Credits = Credits, Stocks = new(Stocks), Rewards = new(Rewards) };

    internal static TradeSaveData Read(TradeSaveData data)
    {
        if (data == null) return new();
        if (data.Credits < 0 || data.Stocks == null || data.Rewards == null)
            throw new InvalidDataException("Estado comercial guardado inválido.");
        data.Stocks.RemoveAll(stock => ResourceDefinition.IsRetiredId(stock.Item));
        var products = new HashSet<(string, string)>();
        foreach (var stock in data.Stocks)
            if (string.IsNullOrWhiteSpace(stock.Merchant) || string.IsNullOrWhiteSpace(stock.Item) ||
                stock.Remaining < 0 || !products.Add((stock.Merchant, stock.Item)))
                throw new InvalidDataException("Existencias guardadas inválidas.");
        var claims = new HashSet<string>();
        foreach (var reward in data.Rewards)
            if (string.IsNullOrWhiteSpace(reward) || !claims.Add(reward))
                throw new InvalidDataException("Recompensa guardada inválida.");
        return data;
    }
}
