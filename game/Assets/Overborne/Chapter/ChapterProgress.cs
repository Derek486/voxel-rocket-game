using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ChapterProgress
{
    public string Location;
    public bool Finished;
    public List<string> Visited = new();
    public List<string> Signals = new();
    public List<string> Cleared = new();
}

[Serializable]
public struct ChapterRoute
{
    public ChapterLocation From, To;
    [Min(1)] public float Fuel;

    public bool Connects(ChapterLocation a, ChapterLocation b) => (From == a && To == b) || (From == b && To == a);
}
