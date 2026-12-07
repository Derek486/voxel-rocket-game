using UnityEngine;

public sealed class ChapterDeposit : MonoBehaviour, IShipDamageTarget
{
    [SerializeField] ChapterSession chapter;
    [SerializeField] string depositId;
    [SerializeField, Min(1)] float integrity = 20;
    [SerializeField] GameObject vein, minerals;
    float damageTaken;

    internal void Restore()
    {
        bool extracted = chapter.Cleared(depositId);
        vein.SetActive(!extracted);
        minerals.SetActive(extracted);
    }

    public void ReceiveShipHit(float damage, Vector3 position, Vector3 normal)
    {
        if (chapter.Cleared(depositId)) return;
        damageTaken += damage;
        if (damageTaken < integrity) return;
        chapter.Extract(depositId);
        Restore();
    }
}
