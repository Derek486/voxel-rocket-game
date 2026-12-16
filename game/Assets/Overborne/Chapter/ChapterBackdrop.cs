using UnityEngine;

[DefaultExecutionOrder(30)]
public sealed class ChapterBackdrop : MonoBehaviour
{
    [SerializeField] CameraController rig;
    [SerializeField] ShipUpgradeCatalog catalog;
    [SerializeField] ShipVisualAssembler outcast;
    [SerializeField] Transform skyline, stars, beyond, pursuers, gateway;
    Camera cameraView;
    ChapterLocation location;
    Vector3[] layerOrigins;
    bool reduced;

    void Awake() => cameraView = rig.GetComponent<Camera>();
    internal void SetReducedMotion(bool quiet) => reduced = quiet;

    internal void Stage(ChapterSession.Screen screen, ShipUpgradeState levels)
    {
        gameObject.SetActive(true);
        location = null;
        rig.enabled = false;
        outcast.gameObject.SetActive(true);
        stars.gameObject.SetActive(true);
        outcast.AssembleDisplay(catalog, levels, true);
        Tick(screen, 0, reduced);
    }

    internal void Tick(ChapterSession.Screen screen, float t, bool quiet)
    {
        reduced = quiet;
        bool intro = screen == ChapterSession.Screen.Intro;
        bool ending = screen == ChapterSession.Screen.End;
        outcast.gameObject.SetActive(!ending);
        stars.gameObject.SetActive(!ending);
        beyond.gameObject.SetActive(ending);
        skyline.gameObject.SetActive(intro && t < 10);
        pursuers.gameObject.SetActive(intro && t < 11);
        gateway.gameObject.SetActive(false);
        float drift = quiet ? 0 : Mathf.Sin(Time.unscaledTime * .34f);
        Vector3 shipPosition, focus;
        float scale, roll, thrust;
        if (intro)
        {
            if (t < 5.5f)
            {
                shipPosition = new(-13 + t * 2.9f, -3.5f + t * .24f, 0);
                focus = shipPosition + new Vector3(3, 1.2f, 0);
                scale = 8.4f;
                roll = 8;
                thrust = .42f;
            }
            else
            {
                float climb = t - 5.5f;
                shipPosition = new(3 + climb * .7f, Mathf.Min(18, -2 + Mathf.Min(5, climb) * 2.9f + Mathf.Max(0, climb - 5) * 2), 0);
                focus = shipPosition + new Vector3(-1.9f, -.25f, 0);
                scale = climb < 4 ? 8f : 9.6f;
                roll = climb < 5 ? 31 : 13;
                thrust = .79f;
            }
            pursuers.localPosition = shipPosition + new Vector3(-8.2f - Mathf.Max(0, t - 5), .45f, 1.1f);
        }
        else if (ending)
        {
            float travel = screen == ChapterSession.Screen.End ? 1 : Mathf.Clamp01(t / 10);
            shipPosition = new(-8 + travel * 17.7f, .3f + travel * 4, 0);
            focus = new(4.5f + travel * 2, 2.1f, 0);
            scale = 8.6f;
            roll = 15;
            thrust = .52f + travel * .28f;
        }
        else
        {
            shipPosition = new(6.5f, .6f + drift * .34f, 0);
            focus = new(0, .4f, 0);
            scale = 8.2f;
            roll = -3 + drift * 2;
            thrust = .22f + drift * .06f;
        }
        if (quiet) roll = 0;
        outcast.transform.localPosition = shipPosition;
        outcast.transform.localRotation = Quaternion.Euler(14, -18, roll);
        outcast.Animate(Time.unscaledDeltaTime, false, false, 1, 1, thrust, 0, 0);
        (ending ? beyond : stars).localPosition = new Vector3(drift * .7f, 0, 0) + focus * .16f;
        cameraView.orthographicSize = scale;
        cameraView.backgroundColor = intro && t < 10 ? new Color(.086f, .12f, .19f) : new Color(.018f, .027f, .068f);
        Vector3 direction = new(0, .15f, -1);
        cameraView.transform.SetPositionAndRotation(transform.TransformPoint(focus) + direction * 24,
            Quaternion.LookRotation(-direction, Vector3.up));
    }

    internal void Frame(Vector3 focus, float size, float t)
    {
        var direction = new Vector3(0, .24f, -1);
        cameraView.orthographicSize = size + (reduced ? 0 : .28f * Mathf.Exp(-t));
        cameraView.transform.SetPositionAndRotation(focus + direction * 15, Quaternion.LookRotation(-direction));
        rig.Snap();
    }

    internal void Follow(ChapterLocation next)
    {
        if (location != null)
            for (int i = 0; i < location.parallaxLayers.Length; i++)
                location.parallaxLayers[i].localPosition = layerOrigins[i];
        location = next;
        layerOrigins = System.Array.ConvertAll(next.parallaxLayers, layer => layer.localPosition);
        rig.enabled = true;
        cameraView.backgroundColor = new Color(.019f, .029f, .058f);
        // Backdrop is offset from all gameplay locations; keep this director alive for parallax.
        outcast.gameObject.SetActive(false);
        skyline.gameObject.SetActive(false);
        stars.gameObject.SetActive(false);
        beyond.gameObject.SetActive(false);
        pursuers.gameObject.SetActive(false);
        gateway.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (location == null || Time.timeScale == 0) return;
        Vector3 travel = cameraView.transform.position - location.Origin;
        if (Mathf.Abs(travel.x) > 160) return; // Cutaway interior has its own set.
        for (int i = 0; i < location.parallaxLayers.Length; i++)
        {
            float depth = reduced ? 0 : .22f + i * .15f;
            location.parallaxLayers[i].localPosition = layerOrigins[i] + new Vector3(travel.x * depth, travel.y * depth, 0);
        }
    }
}
