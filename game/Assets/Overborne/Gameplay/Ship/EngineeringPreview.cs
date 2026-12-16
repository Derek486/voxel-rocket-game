using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public sealed class EngineeringPreview : IDisposable
{
    const int LightingLayer = 1 << 7;
    readonly int layer = LayerMask.NameToLayer("Engineering Preview");
    readonly GameObject stage, platform, shipTurntable, belTurntable;
    readonly Camera camera;
    readonly Material platformMaterial, lampMaterial;
    readonly ShipUpgradeCatalog catalog;
    readonly ShipVisualAssembler shipModel;
    GameObject belRig, backpack;
    Transform backpackMount;
    PistolVisual pistol;
    bool showingBel, backpackSide;
    int pistolTier, backpackTier;
    float shipYaw = 29, belYaw, belSpin;
    double lastRender = double.NegativeInfinity;

    public RenderTexture Texture { get; }

    public EngineeringPreview(ShipUpgradeCatalog catalog)
    {
        this.catalog = catalog;
        stage = new GameObject("Estudio de ingeniería");
        stage.transform.position = new Vector3(0, 1500, 0);
        var view = Group("Cámara de ingeniería");
        camera = view.AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.028f, .043f, .055f);
        camera.cullingMask = 1 << layer;
        camera.orthographic = true;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 24;
        camera.allowHDR = false;
        camera.GetUniversalAdditionalCameraData().renderShadows = false;
        Texture = new RenderTexture(624, 600, 24) { name = "Estudio de ingeniería", antiAliasing = 4 };
        camera.targetTexture = Texture;

        KeyLight(new Vector3(-3, 4, -3), new Color(1, .87f, .74f), 17);
        KeyLight(new Vector3(3, 2.5f, -3), new Color(.63f, .83f, 1), 9);
        KeyLight(new Vector3(1, 4, 3), new Color(.48f, .83f, 1), 20);

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        platformMaterial = new Material(shader) { color = new Color(.12f, .18f, .22f) };
        platformMaterial.SetFloat("_Smoothness", .22f);
        lampMaterial = new Material(shader) { color = new Color(.16f, .54f, .59f) };
        lampMaterial.EnableKeyword("_EMISSION");
        lampMaterial.SetColor("_EmissionColor", new Color(.095f, .34f, .38f));
        platform = Group("Plataforma de exhibición");
        PlatformPiece(PrimitiveType.Cylinder, new Vector3(0, -.18f, 0), new Vector3(1, .12f, 1), platformMaterial);
        PlatformPiece(PrimitiveType.Cylinder, new Vector3(0, -.065f, 0), new Vector3(.96f, .065f, .96f), platformMaterial);
        for (int i = 0; i < 12; i++)
        {
            var orbit = Quaternion.Euler(0, 30 * i, 0);
            var segment = PlatformPiece(PrimitiveType.Cube, orbit * new Vector3(0, .005f, .425f),
                new Vector3(.138f, .012f, .026f), lampMaterial);
            segment.localRotation = orbit;
        }
        Isolate(platform);

        shipTurntable = Group("Soporte de la nave");
        belTurntable = Group("Soporte de Bel");
        belTurntable.SetActive(false);
        shipModel = Object.Instantiate(catalog.PreviewPrefab, shipTurntable.transform, false);
    }

    public void ShowShip(ShipUpgradeState levels)
    {
        showingBel = false;
        belTurntable.SetActive(false);
        shipTurntable.SetActive(true);
        shipTurntable.transform.localRotation = Quaternion.identity;
        shipModel.AssembleDisplay(catalog, levels, true);
        Isolate(shipModel.gameObject);
        CenterModel(shipModel.transform, .73f, 4.08f, upright: false);
        platform.transform.localScale = new Vector3(3.6f, 1, 3.6f);
        SetCamera(27, 1.02f, 2.23f);
        Rotate(0);
    }

    internal void ShowBel(CrewSession crew, int weaponLevel, int bagLevel, bool showBackpack)
    {
        showingBel = true;
        if (backpackSide != showBackpack)
        {
            backpackSide = showBackpack;
            belSpin = 0;
        }
        shipTurntable.SetActive(false);
        belTurntable.transform.localRotation = Quaternion.identity;
        belTurntable.SetActive(true);
        if (belRig == null)
        {
            belYaw = backpackSide ? 25 : 207;
            belRig = Object.Instantiate(crew.Actor.VisualRig.gameObject, belTurntable.transform, false);
            if (belRig.TryGetComponent<Animation>(out var animation)) animation.enabled = false;
            crew.Actor.SampleIdle(belRig);
            HideAttachment(CombatVisuals.FindBone(belRig.transform, PistolVisual.MountName));
            backpackMount = CombatVisuals.FindBone(belRig.transform, CrewSession.BackpackMountName);
            if (backpackMount != null)
                foreach (Transform attachment in backpackMount) HideAttachment(attachment);
            pistol = new PistolVisual(belRig.transform, belTurntable.transform, crew.Weapon.Balance);
        }
        if (pistolTier != weaponLevel)
        {
            pistolTier = weaponLevel;
            pistol.ApplyTier(weaponLevel, crew.Weapon.Balance.Weapon(weaponLevel).Pulse);
        }
        if (backpackTier != bagLevel && backpackMount != null)
        {
            backpackTier = bagLevel;
            if (backpack != null) HideAttachment(backpack.transform);
            var variant = crew.Inventory.Catalog.Get(bagLevel).Visual;
            backpack = variant != null ? Object.Instantiate(variant, backpackMount, false) : null;
        }
        Isolate(belRig);
        CenterModel(belRig.transform, 0, 3.46f, upright: true);
        platform.transform.localScale = new Vector3(2.9f, 1, 2.9f);
        SetCamera(12, 1.55f, 2.17f);
        Rotate(0);
    }

    void SetCamera(float pitch, float height, float size)
    {
        var focus = stage.transform.position + Vector3.up * height;
        camera.transform.position = focus + Quaternion.Euler(pitch, 0, 0) * (Vector3.back * 11);
        camera.transform.LookAt(focus);
        camera.orthographicSize = size;
    }

    internal void Rotate(float dt)
    {
        // La plataforma gira despacio. Reutilizar la textura entre cuadros, pero
        // dibujar cada cambio de modelo en el acto. En EditMode se captura a mano.
        if (Application.isPlaying)
        {
            double now = Time.unscaledTimeAsDouble;
            // Un cambio de pestaña puede coincidir con el giro en el mismo Update.
            if (dt == 0 || now - lastRender >= 1.0 / 30) lastRender = now;
            camera.enabled = now == lastRender;
        }
        if (showingBel)
        {
            belSpin = (belSpin + dt * 9) % 360;
            belYaw = Mathf.MoveTowardsAngle(belYaw, (backpackSide ? 25 : 207) + belSpin, dt * 150);
            belTurntable.transform.localRotation = Quaternion.Euler(0, belYaw, 0);
        }
        else
        {
            shipYaw = (shipYaw + dt * 8) % 360;
            shipTurntable.transform.localRotation = Quaternion.Euler(0, shipYaw, 0);
        }
    }

    static void CenterModel(Transform model, float clearance, float size, bool upright)
    {
        // Measure in the same pose each time so framing is independent of the turntable angle.
        model.localPosition = Vector3.zero;
        var bounds = new Bounds();
        bool hasBounds = false;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
            if (hasBounds) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; hasBounds = true; }
        }
        if (!hasBounds) return;
        float extent = upright ? bounds.size.y : new Vector2(bounds.size.x, bounds.size.z).magnitude;
        float scale = size / Mathf.Max(.01f, extent);
        model.localScale *= scale;
        var contact = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.localPosition = model.parent.InverseTransformPoint(contact) * -scale + Vector3.up * clearance;
    }

    void Isolate(GameObject root)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.renderingLayerMask = LightingLayer;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

    GameObject Group(string name)
    {
        var group = new GameObject(name) { layer = layer };
        group.transform.SetParent(stage.transform, false);
        return group;
    }

    void KeyLight(Vector3 position, Color color, float intensity)
    {
        var light = Group("Luz de estudio").AddComponent<Light>();
        light.type = LightType.Point;
        light.transform.localPosition = position;
        light.range = 13;
        light.color = color;
        light.intensity = intensity;
        light.cullingMask = 1 << layer;
        light.GetUniversalAdditionalLightData().renderingLayers = (uint)LightingLayer;
    }

    Transform PlatformPiece(PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var piece = GameObject.CreatePrimitive(type);
        var collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Release(collider);
        piece.GetComponent<Renderer>().sharedMaterial = material;
        var transform = piece.transform;
        transform.SetParent(platform.transform, false);
        transform.localPosition = position;
        transform.localScale = scale;
        return transform;
    }

    static void HideAttachment(Transform attachment)
    {
        if (attachment == null) return;
        attachment.gameObject.SetActive(false);
        Release(attachment.gameObject);
    }

    public void Dispose()
    {
        if (camera != null)
        {
            camera.enabled = false;
            camera.targetTexture = null;
        }
        if (stage != null) stage.SetActive(false);
        if (Texture != null) Texture.Release();
        Release(Texture);
        Release(platformMaterial);
        Release(lampMaterial);
        Release(stage);
    }

    static void Release(Object item)
    {
        if (item == null) return;
        if (Application.isPlaying) Object.Destroy(item);
        else Object.DestroyImmediate(item);
    }
}
