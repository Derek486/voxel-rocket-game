using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class ShipSaveData
{
    public int Version = 1;
    public string ShipId;
    public ShipUpgradeState Levels;
    public float Fuel, Integrity;
    public List<Stack> Cargo = new();

    [Serializable]
    public struct Stack
    {
        public string Resource;
        public int Amount;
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
