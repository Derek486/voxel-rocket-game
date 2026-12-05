using UnityEngine;

public sealed class GroundProjectile : MonoBehaviour
{
    [SerializeField] float speed = 21f, life = 1.4f, radius = .09f;
    GroundWeapon source;
    Vector3 direction;
    int damage;
    float remaining;

    public float Radius => radius;

    public void Launch(GroundWeapon weapon, Vector3 heading, int strength)
    {
        source = weapon;
        direction = heading;
        damage = strength;
        remaining = life;
    }

    void FixedUpdate()
    {
        if (source == null || remaining <= 0) { Expire(); return; }
        float step = Mathf.Min(remaining, Time.fixedDeltaTime);
        float distance = speed * step;
        if (source.Trace(transform.position, direction, radius, distance, out var contact))
        {
            source.Hit(contact, damage);
            Expire();
            return;
        }
        transform.position += direction * distance;
        remaining -= step;
    }

    public void Expire()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
