using UnityEngine;
using UnityEngine.Rendering;

internal static class CombatVisuals
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    static readonly MaterialPropertyBlock Properties = new();

    public static void Tint(Renderer renderer, Color color, float emission)
    {
        renderer.GetPropertyBlock(Properties);
        Properties.SetColor(BaseColor, color);
        Properties.SetColor(EmissionColor, color * emission);
        renderer.SetPropertyBlock(Properties);
    }

    public static Renderer Voxel(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        var collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = size;
        var renderer = piece.GetComponent<Renderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return renderer;
    }

    public static Transform Anchor(Transform parent, string name, Vector3 point, Quaternion rotation)
    {
        var mount = new GameObject(name).transform;
        mount.SetPositionAndRotation(point, rotation);
        mount.SetParent(parent, true);
        return mount;
    }

    public static Transform FindBone(Transform rig, params string[] names)
    {
        var bones = rig.GetComponentsInChildren<Transform>(true);
        foreach (string name in names)
            foreach (var bone in bones)
                if (bone.name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return bone;
        return null;
    }
}
