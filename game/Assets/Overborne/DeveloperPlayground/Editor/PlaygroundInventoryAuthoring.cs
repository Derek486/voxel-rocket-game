using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static PlaygroundFactory;
using Object = UnityEngine.Object;

public sealed partial class PlaygroundBuilder
{
    const string InventoryArt = Content + "/Inventario";
    internal const string BackpackPath = InventoryArt + "/Mochilas.asset";

    // Updates the shipped scenes without rebuilding their existing layouts or prefab instances.
    public static void InstallInventory()
    {
        var builder = new PlaygroundBuilder();
        builder.BuildCampaign();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hangar = Object.FindObjectsByType<PlaygroundStation>().Single(station => station.Title == "Hangar");
        var station = builder.AddInventoryStation(hangar.transform);
        var debug = Object.FindAnyObjectByType<PlaygroundDebug>();
        Set(debug, "inventoryStation", station);
        Set(debug, "resources", builder.resources);
        foreach (var sign in hangar.GetComponentsInChildren<TextMesh>())
            if (sign.text.Contains("I MANIFIESTO")) sign.text = sign.text.Replace(" · I MANIFIESTO", "");
        EditorSceneManager.SaveScene(scene);

        string playerPath = Content + "/Exploradora.prefab";
        using var player = new PrefabUtility.EditPrefabContentsScope(playerPath);
        if (player.prefabContentsRoot.TryGetComponent<ResourceInventory>(out var obsolete)) Object.DestroyImmediate(obsolete);
        AssetDatabase.SaveAssets();
    }

    void InstallCampaignSupplies(Scene scene)
    {
        foreach (var depot in scene.GetRootGameObjects().Where(root => root.name.StartsWith("Logística de ruta · ")))
        {
            var parent = depot.transform;
            bool first = depot.name.EndsWith("A");
            if (parent.Find("Equipo de exploración") == null)
            {
                var gear = Group(parent, "Equipo de exploración", new Vector3(0, 0, -3.45f));
                Pickup(gear, resources[7], new Vector3(2.2f, 0, 0), 2, 7);
                Pickup(gear, resources[9], new Vector3(4.5f, 0, 0), 2, 9);
                if (first)
                {
                    Pickup(gear, resources[8], new Vector3(-2.2f, 0, 0), 1, 8);
                }
            }
            foreach (var pickup in parent.GetComponentsInChildren<ResourcePickup>())
                Set(pickup, "saveId", $"{(first ? "A" : "B")}/{pickup.Item.id}");
        }
    }

    Transform AddInventoryStation(Transform hangarRoot)
    {
        var existing = hangarRoot.Find("Puesto de inventario");
        if (existing != null) return existing;
        var point = Group(hangarRoot, "Puesto de inventario", new Vector3(-3.15f, .09f, -6.05f));
        f.Text(point, "INVENTARIO / TAB MOCHILA\nE · BAÚL EXTERIOR JUNTO A LA NAVE",
            new Vector3(-1.7f, -.025f, -.63f), .27f, labelColor, 75);
        for (int i = 7; i < resources.Length; i++)
        {
            var position = new Vector3(-3.9f + (i - 7) % 2 * 1.65f, 0, .12f + (i - 7) / 2 * 1.47f);
            Cube(point, "Bandeja de equipo", position + Up * .025f, new Vector3(1.23f, .05f, 1.23f), f.Trim);
            Pickup(point, resources[i], position + Up * .065f, i is 7 or 9 ? 2 : 1, i);
        }
        Pickup(point, resources[0], new Vector3(-1.9f, 0, -1.08f), 6, 0);
        Pickup(point, resources[1], new Vector3(.6f, 0, -.97f), 8, 1);
        return point;
    }

    void EnsureInventoryCatalog()
    {
        if (AssetDatabase.LoadAssetAtPath<BackpackCatalog>(BackpackPath) != null) return;
        Directory.CreateDirectory(InventoryArt);
        AssetDatabase.Refresh();
        resources[3].height = 2;
        resources[3].stackLimit = 5;
        resources[3].material = resources[5].material = false;
        resources[3].descripcion = "Cápsula ámbar; aporta 30 unidades al tanque desde el baúl.";
        resources[5].descripcion = "Restaura 45 puntos de integridad desde el baúl.";
        EditorUtility.SetDirty(resources[3]);
        EditorUtility.SetDirty(resources[5]);

        var catalog = ScriptableObject.CreateInstance<BackpackCatalog>();
        catalog.Tiers = new[]
        {
            new BackpackCatalog.Upgrade { Name = "Mochila básica", Columns = 4, Rows = 5, Costs = new ShipUpgradeCost[0] },
            new BackpackCatalog.Upgrade
            {
                Name = "Mochila reforzada", Columns = 5, Rows = 5, Visual = BackpackModules(2),
                Costs = new[] { Cost(1, 20), Cost(4, 5) }
            },
            new BackpackCatalog.Upgrade
            {
                Name = "Mochila de expedición", Columns = 5, Rows = 6, Visual = BackpackModules(3),
                Costs = new[] { Cost(1, 40), Cost(4, 10), Cost(2, 3) }
            }
        };
        Save(catalog, BackpackPath);
    }

    ShipUpgradeCost Cost(int resource, int amount) => new() { Resource = resources[resource], Amount = amount };

    string EquipmentPath(int model) => $"{InventoryArt}/{resources[model].nombre}.prefab";

    void EnsureEquipmentModel(int model)
    {
        string path = EquipmentPath(model);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        var visual = Group(null, resources[model].nombre, Vector3.zero);
        BuildEquipmentVisual(visual, model);
        Prefab(visual, path);
    }

    GameObject BackpackModules(int tier)
    {
        var root = Group(null, $"Módulos mochila T{tier}", Vector3.zero);
        var mesh = new ShipVoxelMesh();
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Box(f.Steel, side * .24f, -.05f, -.025f, .15f, .25f, .20f);
            mesh.Box(f.Rust, side * .24f, .075f, -.055f, .15f, .05f, .20f);
            mesh.Box(f.Cyan, side * .24f, -.05f, -.135f, .05f, .05f, .05f);
        }
        if (tier == 3)
        {
            mesh.Box(f.Trim, 0, -.20f, -.065f, .40f, .15f, .24f);
            mesh.Box(f.Orange, 0, .16f, -.075f, .40f, .10f, .20f);
            foreach (int side in new[] { -1, 1 })
                mesh.Box(f.Steel, side * .12f, .16f, -.075f, .05f, .15f, .25f);
            mesh.Box(f.Cyan, 0, -.20f, -.20f, .15f, .05f, .05f);
        }
        var meshes = new List<Mesh>();
        mesh.Finish(root, "Compartimentos voxel", meshes);
        ShipVoxelMesh.SaveMeshes($"{InventoryArt}/Mochila_T{tier}_Mesh.asset", meshes, root);
        return Prefab(root, $"{InventoryArt}/Mochila_T{tier}.prefab");
    }

    [MenuItem("Overborne/Regenerar iconos de inventario")]
    public static void RenderInventoryIcons()
    {
        var author = new PlaygroundBuilder();
        author.f.Prepare();
        author.BuildResourceDefinitions();
        var preview = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        var capture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        try
        {
            var camera = Group(null, "Icon camera", Vector3.zero).gameObject.AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(camera.gameObject, preview);
            camera.scene = preview;
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(255, 0, 224, 0);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var light = Group(null, "Icon key", Vector3.zero).gameObject.AddComponent<Light>();
            SceneManager.MoveGameObjectToScene(light.gameObject, preview);
            light.type = LightType.Directional;
            light.intensity = 2.2f;
            light.transform.rotation = Quaternion.Euler(47, -24, 0);
            var fill = Group(null, "Icon fill", Vector3.zero).gameObject.AddComponent<Light>();
            SceneManager.MoveGameObjectToScene(fill.gameObject, preview);
            fill.type = LightType.Directional;
            fill.intensity = .85f;
            fill.transform.rotation = Quaternion.Euler(18, 37, 0);
            for (int i = 0; i < author.resources.Length; i++)
            {
                var item = author.resources[i];
                var model = Group(null, item.nombre, Vector3.zero);
                SceneManager.MoveGameObjectToScene(model.gameObject, preview);
                author.PickupVisual(model, i);
                var bounds = ModelBounds(model);
                var offset = new Vector3(1, .85f, -1.65f).normalized * 4;
                camera.transform.SetPositionAndRotation(bounds.center + offset, Quaternion.LookRotation(-offset));
                camera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * .69f;
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                capture.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                var pixels = capture.GetPixels32();
                for (int pixel = 0; pixel < pixels.Length; pixel++)
                    pixels[pixel].a = pixels[pixel].r > 234 && pixels[pixel].g < 15 && pixels[pixel].b > 195 ? (byte)0 : (byte)255;
                capture.SetPixels32(pixels);
                capture.Apply();
                string path = $"{InventoryArt}/{item.id}.png";
                File.WriteAllBytes(path, capture.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                item.icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                EditorUtility.SetDirty(item);
                Object.DestroyImmediate(model.gameObject);
            }
            AssetDatabase.SaveAssets();
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(capture);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }
}
