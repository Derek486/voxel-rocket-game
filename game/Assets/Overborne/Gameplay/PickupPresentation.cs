using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class PickupPresentation : MonoBehaviour
{
    static Material shellMaterial;
    static int shells;
    Transform bubble;
    bool hasShell;
    Vector3 rest;
    float phase, liftHeight;
    readonly List<(Transform visual, Vector3 rest)> visuals = new();

    internal static void Attach(Transform pickup, Transform model = null)
    {
        pickup.gameObject.AddComponent<PickupPresentation>().Build(model);
    }

    void Build(Transform model)
    {
        var bounds = new Bounds();
        bool found = false;
        foreach (var renderer in (model != null ? model : transform).GetComponentsInChildren<Renderer>())
        {
            if (renderer is not (MeshRenderer or SkinnedMeshRenderer)) continue;
            if (found) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; found = true; }
        }
        if (!found) return;

        if (model != null) visuals.Add((model, model.localPosition));
        else
            foreach (Transform child in transform)
                if (child.GetComponentInChildren<Renderer>() != null)
                    visuals.Add((child, child.localPosition));

        float radius = bounds.extents.magnitude + .05f;
        var center = bounds.center;
        // Put the bottom of the bubble above the pickup's original model, clear of the deck.
        liftHeight = radius - bounds.extents.y + .14f;
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Esfera de recogida";
        var collider = sphere.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        bubble = sphere.transform;
        bubble.SetPositionAndRotation(center, Quaternion.identity);
        bubble.localScale = Vector3.one * (radius * 2);
        bubble.SetParent(transform, true);
        rest = bubble.localPosition;
        phase = center.x * .7f + center.z;
        var shell = sphere.GetComponent<MeshRenderer>();
        if (shellMaterial == null)
            shellMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "Campo de recogida translúcido", color = new Color(.12f, 1, .36f, .20f)
            };
        shells++;
        hasShell = true;
        shell.sharedMaterial = shellMaterial;
        shell.shadowCastingMode = ShadowCastingMode.Off;
        shell.receiveShadows = false;
        UpdatePositions(Vector3.up * liftHeight);
    }

    void LateUpdate()
    {
        if (bubble == null) return;
        float radius = bubble.lossyScale.x * .5f;
        UpdatePositions(Vector3.up * (liftHeight + Mathf.Sin(Time.time * 2.8f + phase) * Mathf.Min(.09f, radius * .2f)));
    }

    void UpdatePositions(Vector3 lift)
    {
        bubble.localPosition = rest + transform.InverseTransformVector(lift);
        foreach (var (visual, origin) in visuals)
            visual.localPosition = origin + visual.parent.InverseTransformVector(lift);
    }

    void OnDestroy()
    {
        if (hasShell && --shells == 0)
        {
            Destroy(shellMaterial);
            shellMaterial = null;
        }
    }
}
