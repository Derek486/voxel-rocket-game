using UnityEngine;

public sealed class GroundProjectile : MonoBehaviour
{
    [SerializeField] float speed = 21f, life = 1.4f, radius = .09f;
    GroundWeapon source;
    ProjectileDefinition flight;
    TrailRenderer trail;
    Renderer[] pieces;
    Vector3 direction;
    float remaining;

    public float BaseSpeed => speed;
    public float BaseRadius => radius;
    public float Lifetime => life;
    public float Radius => radius * flight.Style.Size;

    public void Launch(GroundWeapon weapon, Vector3 heading, ProjectileDefinition definition, Material trailMaterial)
    {
        source = weapon;
        direction = heading;
        flight = definition;
        remaining = flight.Lifetime;
        var style = flight.Style;
        transform.localScale = new Vector3(style.Size, style.Size, style.Length);
        pieces ??= GetComponentsInChildren<Renderer>();
        for (int i = 0; i < pieces.Length; i++)
        {
            var color = flight.PlayerPulse && i == 0 ? Color.Lerp(style.Color, Color.white, .65f) : style.Color;
            CombatVisuals.Tint(pieces[i], color, style.Emission);
            var piece = pieces[i].transform;
            // Player bolts are narrow rails; hostile bolts have a broad, angular head.
            piece.localRotation = Quaternion.Euler(0, 0, flight.PlayerPulse ? 0 : 45);
        }
        if (trailMaterial != null)
        {
            if (trail == null)
            {
                trail = gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.minVertexDistance = .06f;
                trail.alignment = LineAlignment.View;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            trail.time = style.TrailTime;
            trail.startWidth = .12f * style.Size;
            trail.endWidth = flight.PlayerPulse ? 0 : .04f * style.Size;
            trail.startColor = style.Color;
            trail.endColor = new Color(style.Color.r, style.Color.g, style.Color.b, 0);
            trail.Clear();
            trail.AddPosition(transform.position);
            trail.emitting = true;
        }
    }

    void FixedUpdate()
    {
        if (source == null || remaining <= 0) { Expire(); return; }
        float step = Mathf.Min(remaining, Time.fixedDeltaTime);
        float distance = flight.Speed * step;
        if (source.ProjectileHits(transform.position, direction, Radius, distance, flight))
        {
            Expire();
            return;
        }
        transform.position += direction * distance;
        remaining -= step;
        if (remaining > 0) return;
        source.LandProjectile(transform.position, flight);
        Expire();
    }

    public void Expire()
    {
        if (!gameObject.activeSelf) return;
        if (trail != null) { trail.emitting = false; trail.Clear(); }
        gameObject.SetActive(false);
        if (source != null) source.Recycle(this);
        else Destroy(gameObject);
        source = null;
    }
}
