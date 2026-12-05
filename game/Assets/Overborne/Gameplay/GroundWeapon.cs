using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(GroundActor))]
public sealed class GroundWeapon : MonoBehaviour
{
    [SerializeField] GroundProjectile projectile;
    [SerializeField] ParticleSystem impact;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip swing, shot, hit;
    [SerializeField] int meleeDamage = 28, rangedDamage = 18;
    [SerializeField] float meleeReach = 1.45f, cooldown = .45f, originHeight = .8f;
    readonly List<GroundProjectile> activeShots = new();
    GroundActor actor;
    float readyAt;

    public Vector3 Origin => transform.position + Vector3.up * originHeight;
    public bool Ready => Time.time >= readyAt;
    public float MeleeReach => meleeReach;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public Vector3 LastMeleeOrigin { get; private set; }
    public Vector3 LastMeleeDirection { get; private set; }
    public float LastMeleeUntil { get; private set; }
    public const float MeleeRadius = .38f;
#else
    const float MeleeRadius = .38f;
#endif

    void Awake() => actor = GetComponent<GroundActor>();

    public bool Attack(Vector3 direction, bool ranged, bool playGesture = true)
    {
        if (!actor.Alive || !Ready || direction.sqrMagnitude < .01f || (ranged && projectile == null)) return false;
        direction.Normalize();
        readyAt = Time.time + cooldown;
        if (playGesture)
        {
            string pose = ranged ? "Disparo" : "Golpe";
            actor.Gesture(pose, Mathf.Max(.35f, actor.ClipLength(pose)));
        }
        Play(ranged ? shot : swing);
        if (ranged)
        {
            activeShots.RemoveAll(p => p == null);
            var bolt = Instantiate(projectile, Origin, Quaternion.LookRotation(direction));
            bolt.Launch(this, direction, rangedDamage);
            activeShots.Add(bolt);
        }
        else
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            LastMeleeOrigin = Origin;
            LastMeleeDirection = direction;
            LastMeleeUntil = Time.time + .35f;
#endif
            if (Trace(Origin, direction, MeleeRadius, meleeReach, out var contact)) Hit(contact, meleeDamage);
        }
        return true;
    }

    public void Support(float radius, int amount)
    {
        if (!actor.Alive || !Ready) return;
        readyAt = Time.time + cooldown;
        Play(shot);
        foreach (var contact in Physics.OverlapSphere(Origin, radius, ~0, QueryTriggerInteraction.Ignore))
            if (contact.TryGetComponent<GroundActor>(out var ally) && ally != actor && ally.Faction == actor.Faction)
                ally.RestoreHealth(amount);
    }

    public bool Trace(Vector3 origin, Vector3 direction, float radius, float distance, out RaycastHit contact)
    {
        contact = default;
        float nearest = float.PositiveInfinity;
        foreach (var hitInfo in Physics.SphereCastAll(origin, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hitInfo.collider.transform.IsChildOf(transform) || hitInfo.distance >= nearest) continue;
            nearest = hitInfo.distance;
            contact = hitInfo;
        }
        return contact.collider != null;
    }

    public void Hit(RaycastHit contact, int damage)
    {
        var target = contact.collider.GetComponentInParent<GroundActor>();
        if (target != null && target.Faction != actor.Faction) target.TakeDamage(damage);
        if (impact != null) Instantiate(impact, contact.point, Quaternion.LookRotation(
            contact.normal.sqrMagnitude > .01f ? contact.normal : Vector3.up));
        if (hit != null) AudioSource.PlayClipAtPoint(hit, contact.point, .45f);
    }

    public void ResetWeapon()
    {
        readyAt = 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LastMeleeUntil = 0;
#endif
        foreach (var p in activeShots) if (p != null) p.Expire();
        activeShots.Clear();
    }

    void OnDestroy() => ResetWeapon();

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
