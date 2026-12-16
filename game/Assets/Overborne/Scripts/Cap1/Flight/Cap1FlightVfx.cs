using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos visuales voxel ligeros e intangibles para el nivel de vuelo A -> B:
/// cubos de humo/escombros al destruir obstáculos/enemigos y chispas del color del disparo.
/// </summary>
public sealed class Cap1FlightVfx : MonoBehaviour
{
    static readonly Dictionary<Color32, Material> MaterialCache = new();

    Vector3 velocity;
    Vector3 spin;
    Vector3 initialScale;
    float duration;
    float elapsed;

    public static void SpawnDebrisBurst(Vector3 pos, Color color, int count = 12, float baseSize = 0.28f)
    {
        var mat = GetMaterial(color, 1.15f);
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.z *= 0.4f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.up;

            float size = baseSize * Random.Range(0.55f, 1.35f);
            float speed = Random.Range(2.5f, 7.5f);
            float life = Random.Range(0.45f, 0.85f);
            SpawnCube(pos + dir * 0.35f, dir.normalized * speed, size, life, mat);
        }
    }

    public static void SpawnSparkBurst(Vector3 pos, Color color, int count = 7)
    {
        var mat = GetMaterial(color, 2.2f);
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.z *= 0.35f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.left;

            float size = Random.Range(0.09f, 0.17f);
            float speed = Random.Range(6f, 14f);
            float life = Random.Range(0.18f, 0.36f);
            SpawnCube(pos, dir.normalized * speed, size, life, mat);
        }
    }

    static void SpawnCube(Vector3 pos, Vector3 vel, float size, float life, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Cap1_VfxCube";
        go.transform.position = pos;
        go.transform.rotation = Random.rotation;
        go.transform.localScale = Vector3.one * size;

        // Completamente intangible
        var col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        var vfx = go.AddComponent<Cap1FlightVfx>();
        vfx.velocity = vel;
        vfx.spin = new Vector3(
            Random.Range(-180f, 180f),
            Random.Range(-180f, 180f),
            Random.Range(-180f, 180f));
        vfx.initialScale = Vector3.one * size;
        vfx.duration = life;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

        velocity = Vector3.Lerp(velocity, Vector3.zero, Time.deltaTime * 3.5f);
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime, Space.Self);
        transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t * t);

        if (elapsed >= duration)
            Destroy(gameObject);
    }

    static Material GetMaterial(Color color, float emissionMult)
    {
        Color32 key = color;
        if (MaterialCache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { color = color };
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionMult);
        }
        MaterialCache[key] = mat;
        return mat;
    }
}
