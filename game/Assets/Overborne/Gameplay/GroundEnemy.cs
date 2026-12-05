using UnityEngine;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
public sealed class GroundEnemy : MonoBehaviour
{
    [SerializeField] bool ranged;
    [SerializeField] float detection = 8, leash = 9;
    [SerializeField] float rangedReach = 5.4f, attackContact, patrolDistance, supportRadius;
    [SerializeField] int supportHealing;
    GroundActor actor;
    GroundWeapon weapon;
    CrewSession target;
    Vector3 home, windupDirection;
    Quaternion homeRotation;
    float strikingAt, recoveryUntil;
    int patrolSide = 1;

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
        strikingAt = recoveryUntil = 0;
    }

    public void ResetEnemy()
    {
        actor.Heal();
        actor.Place(home, homeRotation);
        weapon.ResetWeapon();
        strikingAt = recoveryUntil = 0;
        patrolSide = 1;
    }

    void Update()
    {
        if (!actor.Alive) return;
        Vector3 movement = Vector3.zero, face = transform.forward;
        if (AIEnabled && HasTarget(out Vector3 delta))
        {
            face = delta.normalized;
            float reach = supportRadius > 0 ? supportRadius : ranged ? rangedReach : weapon.MeleeReach;
            bool inRange = delta.sqrMagnitude <= reach * reach;
            if (attackContact > 0 && actor.Pose == "Impacto" && strikingAt > 0)
                strikingAt = 0;
            if (strikingAt > 0 && Time.time >= strikingAt)
            {
                if (supportRadius > 0) weapon.Support(supportRadius, supportHealing);
                else weapon.Attack(windupDirection, ranged, attackContact <= 0);
                strikingAt = 0;
            }
            else if (strikingAt == 0 && Time.time >= recoveryUntil && inRange && weapon.Ready)
            {
                windupDirection = face;
                if (attackContact > 0)
                {
                    float duration = actor.ClipLength("Ataque");
                    strikingAt = Time.time + attackContact;
                    recoveryUntil = Time.time + duration;
                    actor.Gesture("Ataque", duration);
                }
                else
                {
                    strikingAt = Time.time + .36f;
                    actor.Gesture("Alerta", .36f);
                }
            }
            if (!inRange && strikingAt == 0 && Time.time >= recoveryUntil) movement = face;
        }
        else
        {
            strikingAt = 0;
            if (AIEnabled && Time.time >= recoveryUntil)
            {
                Vector3 goal = home + homeRotation * Vector3.right * (patrolDistance * patrolSide);
                var offset = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
                if (offset.sqrMagnitude > .16f) face = movement = offset.normalized;
                else patrolSide = -patrolSide;
            }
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
