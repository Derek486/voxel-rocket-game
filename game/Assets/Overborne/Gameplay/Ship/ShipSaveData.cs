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
    public float Fuel, Integrity;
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
    public int WeaponTier, Health;
}

[Serializable]
public sealed class BackpackSaveData
{
    public int Tier;
    public string Equipped;
    public string[] Shortcuts;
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
    public bool Exists => File.Exists(path);

    public ShipSaveData Read() => JsonUtility.FromJson<ShipSaveData>(File.ReadAllText(path));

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
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }
}
