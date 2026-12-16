using System;
using UnityEngine;

[DefaultExecutionOrder(30)]
public sealed class ChapterBackdrop : MonoBehaviour
{
    [Serializable]
    public struct AtmosphereSpan
    {
        public ChapterLocation Zone;
        public float FromCameraY, ToCameraY;
    }

    [SerializeField] CameraController rig;
    [SerializeField] ShipUpgradeCatalog catalog;
    [SerializeField] ShipVisualAssembler outcast;
    [SerializeField] Transform stars;
    [SerializeField] AtmosphereSpan[] atmospheres = Array.Empty<AtmosphereSpan>();

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly Color HighAir = new(.14f, .22f, .31f);
    static readonly Color Orbit = new(.017f, .025f, .048f);
    Camera cameraView;
    ChapterLocation location;
    Vector3[] layerOrigins;
    AtmosphereSpan span;
    MaterialPropertyBlock tint;
    (MeshRenderer Renderer, Color[] Colors)[] atmosphericLayers;
    float lastMix;
    bool reduced;

    void Awake()
    {
        cameraView = rig.GetComponent<Camera>();
        tint = new MaterialPropertyBlock();
    }
    internal void SetReducedMotion(bool quiet) => reduced = quiet;

#if UNITY_EDITOR
    public void ConfigureAtmospheres(AtmosphereSpan[] configured) => atmospheres = configured;
#endif

    internal void Stage(ChapterSession.Screen screen, ShipUpgradeState levels)
    {
        RestoreParallax();
        gameObject.SetActive(true);
        location = null;
        span = default;
        rig.enabled = false;
        outcast.AssembleDisplay(catalog, levels, true);
        Tick(screen, 0, reduced);
    }

    internal void Tick(ChapterSession.Screen screen, float t, bool quiet)
    {
        reduced = quiet;
        bool ending = screen == ChapterSession.Screen.End;
        outcast.gameObject.SetActive(!ending);
        stars.gameObject.SetActive(true);
        float drift = quiet ? 0 : Mathf.Sin(t * .34f);
        outcast.transform.localPosition = new Vector3(6.5f, .6f + drift * .34f, 0);
        outcast.transform.localRotation = Quaternion.Euler(14, -18, quiet ? 0 : -3 + drift * 2);
        if (!ending) outcast.Animate(Time.unscaledDeltaTime, false, false, 1, 1, .22f + drift * .06f, 0, 0);
        Vector3 focus = ending ? new(4.5f, 2.1f, 0) : new(0, .4f, 0);
        stars.localPosition = new Vector3(drift * .7f, 0, 0) + focus * .16f;
        cameraView.orthographicSize = ending ? 8.6f : 8.2f;
        cameraView.backgroundColor = Orbit;
        Vector3 direction = new(0, .15f, -1);
        cameraView.transform.SetPositionAndRotation(transform.TransformPoint(focus) + direction * 24,
            Quaternion.LookRotation(-direction, Vector3.up));
    }

    internal void Follow(ChapterLocation next)
    {
        RestoreParallax();
        location = next;
        layerOrigins = Array.ConvertAll(next.parallaxLayers, layer => layer.localPosition);
        span = Array.Find(atmospheres, entry => entry.Zone == next);
        lastMix = -1;
        atmosphericLayers = null;
        if (span.Zone != null && next.parallaxLayers.Length >= 3)
        {
            atmosphericLayers = new (MeshRenderer, Color[])[3];
            for (int i = 0; i < atmosphericLayers.Length; i++)
            {
                var renderer = next.parallaxLayers[i].GetComponentInChildren<MeshRenderer>();
                atmosphericLayers[i] = (renderer, Array.ConvertAll(renderer.sharedMaterials, material => material.color));
            }
        }
        rig.enabled = true;
        cameraView.backgroundColor = ClearColor(next.id);
        outcast.gameObject.SetActive(false);
        stars.gameObject.SetActive(false);
    }

    void RestoreParallax()
    {
        if (location == null) return;
        for (int i = 0; i < layerOrigins.Length; i++)
            location.parallaxLayers[i].localPosition = layerOrigins[i];
    }

    static Color ClearColor(string id) => id switch
    {
        "tierra" => new(.34f, .32f, .29f),
        "regreso" => new(.42f, .43f, .39f),
        "orbita" => HighAir,
        "nox" => new(.044f, .037f, .066f),
        "ader" => new(.044f, .035f, .050f),
        "ciudadela" => new(.030f, .020f, .045f),
        "neral" => new(.071f, .047f, .044f),
        "eryon" => new(.028f, .062f, .064f),
        _ => Orbit
    };

    void MixLayer(int index, float opacity)
    {
        var (renderer, colors) = atmosphericLayers[index];
        renderer.enabled = opacity > .003f;
        if (!renderer.enabled) return;
        for (int i = 0; i < colors.Length; i++)
        {
            var color = colors[i];
            color.a *= opacity;
            tint.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(tint, i);
        }
    }

    void LateUpdate()
    {
        if (location == null || Time.timeScale == 0) return;
        Vector3 travel = location.transform.InverseTransformPoint(cameraView.transform.position);
        if (Mathf.Abs(travel.x) > 175) return;
        float mix = 0;
        if (atmosphericLayers != null)
        {
            mix = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(span.FromCameraY, span.ToCameraY, travel.y));
            if (Mathf.Abs(mix - lastMix) > .001f || (mix != lastMix && (mix == 0 || mix == 1)))
            {
                bool ascent = location.id == "orbita";
                float ground = location.id == "regreso" ? mix : 1 - mix;
                float upperAir = ascent ? 1 - mix : 1 - ground * .65f;
                cameraView.backgroundColor = ascent ? Color.Lerp(HighAir, Orbit, mix)
                    : Color.Lerp(HighAir, ClearColor(location.id), ground);
                MixLayer(0, ascent ? mix : (1 - ground) * .20f);
                MixLayer(1, ascent ? 0 : ground);
                MixLayer(2, upperAir);
                lastMix = mix;
            }
        }
        for (int i = 0; i < layerOrigins.Length; i++)
        {
            float ground = location.id == "regreso" ? mix : 1 - mix;
            float depth = reduced ? 0 : i == 0 ? .2f : i == 1 ? .42f : Mathf.Lerp(.18f, .36f, ground);
            location.parallaxLayers[i].localPosition = layerOrigins[i] + new Vector3(travel.x * depth, travel.y * depth, 0);
        }
    }
}
