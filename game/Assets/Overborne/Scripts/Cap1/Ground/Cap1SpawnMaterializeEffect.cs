using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Animación de aparición desde teletransportador: el enemigo gana opacidad de 0 a 1
/// mientras pulsa un anillo de energía, y luego restaura sus materiales originales.
/// </summary>
public sealed class Cap1SpawnMaterializeEffect : MonoBehaviour
{
    struct RendererBackup
    {
        public Renderer renderer;
        public Material[] originalMaterials;
        public Material[] fadeMaterials;
    }

    readonly List<RendererBackup> backups = new();
    GameObject beamRing;
    float duration = 0.9f;
    float elapsed;
    bool initialized;

    public void Begin(float materializeSeconds)
    {
        duration = Mathf.Max(0.25f, materializeSeconds);
        elapsed = 0f;
        initialized = true;

        var renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;

            var originals = r.sharedMaterials;
            var fades = new Material[originals.Length];
            for (int m = 0; m < originals.Length; m++)
            {
                if (originals[m] == null) continue;
                var mat = new Material(originals[m]);
                ConfigureTransparent(mat, 0.02f);
                fades[m] = mat;
            }
            r.sharedMaterials = fades;
            backups.Add(new RendererBackup { renderer = r, originalMaterials = originals, fadeMaterials = fades });
        }

        SpawnTeleporterRing();
    }

    void SpawnTeleporterRing()
    {
        beamRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beamRing.name = "Cap1_TeleportBeam";
        beamRing.transform.position = transform.position + Vector3.up * 1.1f;
        beamRing.transform.localScale = new Vector3(1.55f, 1.15f, 1.55f);
        var col = beamRing.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        Color cyan = new(0.24f, 0.85f, 1f, 0.55f);
        mat.color = cyan;
        ConfigureTransparent(mat, 0.55f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.24f, 0.85f, 1f) * 1.8f);
        }
        beamRing.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    void Update()
    {
        if (!initialized) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float alpha = Mathf.SmoothStep(0.02f, 1f, t);

        for (int i = 0; i < backups.Count; i++)
        {
            var fades = backups[i].fadeMaterials;
            for (int m = 0; m < fades.Length; m++)
                SetMaterialAlpha(fades[m], alpha);
        }

        if (beamRing != null)
        {
            float beamAlpha = (1f - t) * 0.55f;
            float radial = Mathf.Lerp(1.7f, 0.85f, t);
            beamRing.transform.localScale = new Vector3(radial, 1.15f * (1f - t * 0.4f), radial);
            var mr = beamRing.GetComponent<MeshRenderer>();
            if (mr != null) SetMaterialAlpha(mr.sharedMaterial, beamAlpha);
        }

        if (t >= 1f)
            Finish();
    }

    void Finish()
    {
        for (int i = 0; i < backups.Count; i++)
        {
            var b = backups[i];
            if (b.renderer != null)
                b.renderer.sharedMaterials = b.originalMaterials;

            for (int m = 0; m < b.fadeMaterials.Length; m++)
            {
                if (b.fadeMaterials[m] != null)
                    Destroy(b.fadeMaterials[m]);
            }
        }
        backups.Clear();

        if (beamRing != null)
            Destroy(beamRing);

        Destroy(this);
    }

    void OnDestroy()
    {
        if (beamRing != null)
            Destroy(beamRing);
    }

    static void ConfigureTransparent(Material mat, float alpha)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        SetMaterialAlpha(mat, alpha);
    }

    static void SetMaterialAlpha(Material mat, float alpha)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
        {
            Color c = mat.GetColor("_BaseColor");
            c.a = alpha;
            mat.SetColor("_BaseColor", c);
        }
        if (mat.HasProperty("_Color"))
        {
            Color c = mat.GetColor("_Color");
            c.a = alpha;
            mat.SetColor("_Color", c);
        }
    }
}
