using System;
using UnityEngine;

public enum ChapterAction { Radio, Interact, Clear, Defend, Fly, Board, Eject, Land }

[Serializable]
public sealed class ChapterBeat
{
    public string id, objective;
    public ChapterAction action;
    public Transform target;
    [Min(0)] public float seconds;
    [TextArea] public string[] lines = Array.Empty<string>();
    public AudioClip[] voices = Array.Empty<AudioClip>();
}

public sealed class ChapterLocation : MonoBehaviour
{
    [Serializable]
    public struct Encounter
    {
        public string Id, Beat;
        public GroundEnemy Enemy;
        public GameObject Salvage;
        public float Delay;
    }

    public string id, title;
    public Vector2 chartPosition;
    public Transform entry, safeFoot;
    public Collider landingDeck;
    public Encounter[] encounters = Array.Empty<Encounter>();
    public ChapterBeat[] beats = Array.Empty<ChapterBeat>();
    public bool startOnFoot, flightOnly;
    public Transform[] beacons = Array.Empty<Transform>();
    [Serializable]
    public struct Change
    {
        public string Beat, Until;
        public GameObject Object;
        public bool VisibleAfter;
    }
    public Change[] changes = Array.Empty<Change>();
    public ChapterInterceptor[] interceptors = Array.Empty<ChapterInterceptor>();
    public GameObject distress;
    public Transform passenger, capsule, shipment, abduction, transports;
    public string sceneryScene;
    public Transform[] parallaxLayers;
    internal Vector3 Origin => transform.position;
    internal string LastBeat => beats[^1].id;
    internal ChapterBeat Pending(ChapterProgress progress)
    {
        foreach (var beat in beats)
            if (!progress.Has(beat.id)) return beat;
        return null;
    }
}
