using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class ShipSaveData
{
    public int Version = 3;
    public string ShipId;
    public ShipUpgradeState Levels;
    public float Fuel, Integrity, Shield, ShieldWait;
    public List<Stack> Cargo = new();
    public BackpackSaveData Backpack;
    public CrewCombatSaveData CrewCombat;
    public ChapterProgress Chapter;
    public TradeSaveData Trade;

    [Serializable]
    public struct Stack
    {
        public string Resource;
        public int Amount;
    }
}

[Serializable]
public sealed class CrewCombatSaveData
{
    public int WeaponTier, Health, SurvivalTier;
}

[Serializable]
public sealed class BackpackSaveData
{
    public int Tier;
    public Entry[] Stacks;
    public Pickup[] Pickups;

    [Serializable]
    public struct Entry
    {
        public string Id, Item;
        public int Amount;
        public Vector2Int Position;
        public bool Rotated;
    }

    [Serializable]
    public struct Pickup
    {
        public string Id;
        public int Remaining;
    }
}

public sealed class ShipSaveStore
{
    readonly string path;
    public ShipSaveStore(string path) => this.path = path;
    bool recovered;
    public bool Exists => File.Exists(path) || File.Exists(path + ".bak");

    public ShipSaveData Read() => JsonUtility.FromJson<ShipSaveData>(File.ReadAllText(path));

    // Validate the complete snapshot before touching any live state or rotating a good backup.
    internal T ReadValid<T>(Func<ShipSaveData, T> validate, out bool backup)
    {
        try
        {
            var result = validate(Read());
            recovered = backup = false;
            return result;
        }
        catch (Exception) when (File.Exists(path + ".bak"))
        {
            recovered = backup = true;
            return validate(JsonUtility.FromJson<ShipSaveData>(File.ReadAllText(path + ".bak")));
        }
    }

    public void Write(ShipSaveData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
        {
            using (var writer = new StreamWriter(stream, System.Text.Encoding.UTF8, 1024, true))
                writer.Write(JsonUtility.ToJson(data, true));
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temporary, path, recovered ? null : path + ".bak");
        else File.Move(temporary, path);
        recovered = false;
    }
}
