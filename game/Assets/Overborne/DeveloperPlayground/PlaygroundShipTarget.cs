using UnityEngine;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
public sealed class PlaygroundShipTarget : MonoBehaviour, IShipDamageTarget
{
    public const float MaxIntegrity = 200;
    public float Integrity { get; private set; } = MaxIntegrity;
    public float LastDamage { get; private set; }
    public int Hits { get; private set; }

    public void ReceiveShipHit(float damage, Vector3 position, Vector3 normal)
    {
        LastDamage = damage;
        Hits++;
        Integrity = Mathf.Max(0, Integrity - damage);
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", Color.Lerp(new Color(.12f, .21f, .27f), new Color(1, .58f, .29f), Integrity / MaxIntegrity));
        GetComponent<Renderer>().SetPropertyBlock(tint);
    }

    public void ResetTarget()
    {
        Integrity = MaxIntegrity;
        Hits = 0;
        LastDamage = 0;
        GetComponent<Renderer>().SetPropertyBlock(null);
    }
}
#else
public sealed class PlaygroundShipTarget : MonoBehaviour { }
#endif
