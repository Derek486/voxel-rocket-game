using UnityEngine;

// Plano aislado del mundo jugable. Muestrear una línea no avanza el guion ni mueve colliders.
public sealed class ChapterTableau : MonoBehaviour
{
    public enum Scene { Capture, Memory, Reunion, Cabin }
    public Scene scene;
    public Transform bel, ren, prop;
    public Transform[] shoulders;
    Quaternion[] rest;

    void Awake()
    {
        rest = System.Array.ConvertAll(shoulders, arm => arm.localRotation);
    }

    internal bool Frame(ChapterBackdrop cameraRig, int line, float elapsed)
    {
        bool visible = scene switch
        {
            Scene.Memory => line >= 2,
            Scene.Cabin => line < 10,
            _ => true
        };
        gameObject.SetActive(visible);
        if (!visible) return false;
        float Fade(int start, float duration = 1) =>
            line < start ? 0 : line > start ? 1 : Mathf.SmoothStep(0, 1, elapsed / duration);
        float reach, focus = .9f, size = 1.85f;
        switch (scene)
        {
            case Scene.Capture:
                float grab = Fade(5, .85f);
                float rise = Fade(7, 1.9f);
                prop.localPosition = new Vector3(4.5f - grab * 2.9f, rise * 4, .2f);
                ren.localPosition = new Vector3(.85f, rise * 4, 0);
                bel.localPosition = new Vector3(-1.3f + Fade(6) * .95f, 0, -.1f);
                reach = Fade(6);
                focus += .6f * rise;
                size = 2.35f;
                break;
            case Scene.Memory:
                float share = Fade(4, 1.2f);
                prop.localPosition = new Vector3(Mathf.Lerp(-.56f,.49f,share), .72f + .1f * Mathf.Sin(share * Mathf.PI), -.19f);
                reach = Fade(3);
                size = 1.5f;
                focus = .68f;
                break;
            case Scene.Reunion:
                float embrace = Fade(4, 1.6f) - Fade(6);
                prop.localPosition = Vector3.up * (3.6f * Fade(1, 1.2f));
                bel.localPosition = new Vector3(-.93f + .77f * embrace, 0, -.1f);
                ren.localPosition = new Vector3(.76f - .56f * embrace, 0, .09f);
                reach = embrace;
                size -= embrace * .32f;
                break;
            default:
                reach = Fade(5, 1.4f);
                size = 1.72f - reach * .39f;
                focus = 1.02f;
                break;
        }
        for (int i = 0; i < shoulders.Length; i++)
        {
            Transform arm = shoulders[i];
            arm.localRotation = rest[i];
            arm.Rotate(bel.right, -88 * reach, Space.World);
        }
        float lift = scene == Scene.Cabin ? 104 : 84;
        foreach (Transform child in ren)
            if (child.name == "Brazo") child.localRotation = Quaternion.Euler(-lift * reach, 0, 0);
        cameraRig.Frame(transform.position + Vector3.up * focus, size, elapsed);
        return true;
    }
}
