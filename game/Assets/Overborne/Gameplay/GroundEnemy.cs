using UnityEngine;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
public sealed class GroundEnemy : MonoBehaviour
{
    [SerializeField] bool ranged;
    [SerializeField] float detection = 8, leash = 9;
    GroundActor actor;
    GroundWeapon weapon;
    CrewSession target;
    Vector3 home, windupDirection;
    Quaternion homeRotation;
    float strikingAt;

    public bool AIEnabled { get; private set; } = true;
    public GroundActor Actor => actor;

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        weapon = GetComponent<GroundWeapon>();
        home = transform.position;
        homeRotation = transform.rotation;
    }

    public void SetTarget(CrewSession crew) => target = crew;

    public void SetAI(bool active)
    {
        AIEnabled = active;
        strikingAt = 0;
    }

    public void ResetEnemy()
    {
        actor.Heal();
        actor.Place(home, homeRotation);
        weapon.ResetWeapon();
        strikingAt = 0;
    }

    void Update()
    {
        if (!actor.Alive) return;
        Vector3 movement = Vector3.zero, face = transform.forward;
        if (AIEnabled && HasTarget(out Vector3 delta))
        {
            face = delta.normalized;
            float reach = ranged ? 5.4f : weapon.MeleeReach;
            bool inRange = delta.sqrMagnitude <= reach * reach;
            if (strikingAt > 0 && Time.time >= strikingAt)
            {
                weapon.Attack(windupDirection, ranged);
                strikingAt = 0;
            }
            else if (strikingAt == 0 && inRange && weapon.Ready)
            {
                windupDirection = face;
                strikingAt = Time.time + .36f;
                actor.Gesture("Alerta", .36f);
            }
            if (!inRange && strikingAt == 0) movement = face;
        }
        else
        {
            strikingAt = 0;
            var offset = Vector3.ProjectOnPlane(home - transform.position, Vector3.up);
            if (AIEnabled && offset.sqrMagnitude > .16f) face = movement = offset.normalized;
        }
        actor.Move(movement, false, false, face, Time.deltaTime);
    }

    bool HasTarget(out Vector3 delta)
    {
        delta = Vector3.zero;
        if (target == null || !target.CanSetCheckpoint) return false;
        Vector3 offset = target.transform.position - transform.position;
        delta = Vector3.ProjectOnPlane(offset, Vector3.up);
        if (offset.sqrMagnitude > detection * detection || (target.transform.position - home).sqrMagnitude > leash * leash ||
            Mathf.Abs(offset.y) > 1.7f) return false;
        var aim = target.transform.position + Vector3.up * .82f - weapon.Origin;
        return weapon.Trace(weapon.Origin, aim.normalized, .04f, aim.magnitude + .3f, out var contact) &&
               contact.collider.GetComponentInParent<GroundActor>() == target.Actor;
    }
}
