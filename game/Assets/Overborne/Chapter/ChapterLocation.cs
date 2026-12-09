using System;
using UnityEngine;

public sealed class ChapterLocation : MonoBehaviour
{
    [Serializable]
    public struct Encounter
    {
        public string Id;
        public GroundEnemy Enemy;
    }

    public string id, title;
    [TextArea] public string arrival, objective;
    public Vector2 chartPosition;
    public Texture2D chartBody;
    public Transform entry, safeFoot;
    public Collider landingDeck;
    public Encounter[] encounters = Array.Empty<Encounter>();
    public bool signal, final;
    public Transform[] parallaxLayers;
    internal Vector3 Origin => transform.position;
}
