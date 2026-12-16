using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ChapterProgress
{
    public string Location;
    public bool Finished;
    public List<string> Visited = new();
    public List<string> Story = new();
    public List<string> Cleared = new();
    public bool OnFoot, HelpedTransport;
    public string Beacon;

    public bool Has(string id) => Story.Contains(id);

    public ChapterProgress Copy() => new()
    {
        Location = Location, Finished = Finished, OnFoot = OnFoot, Beacon = Beacon,
        HelpedTransport = HelpedTransport, Visited = new(Visited), Story = new(Story), Cleared = new(Cleared)
    };
}

[Serializable]
public struct ChapterRoute
{
    public ChapterLocation From, To;
    [Min(0)] public float Fuel;

    public bool Connects(ChapterLocation a, ChapterLocation b) => (From == a && To == b) || (From == b && To == a);
}
