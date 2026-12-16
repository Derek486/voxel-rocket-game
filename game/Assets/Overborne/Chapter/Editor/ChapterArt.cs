using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PlaygroundFactory;
using Random = System.Random;
using Object = UnityEngine.Object;

internal sealed partial class ChapterBuilder
{
    Mesh cubeMesh;

    Mesh UnitCube
    {
        get
        {
            if (cubeMesh != null) return cubeMesh;
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            return cubeMesh;
        }
    }

    ChapterBackdrop Diorama(CameraController rig, ShipUpgradeCatalog catalog)
    {
        var set = Group(null, "Prólogo y epílogo · Diorama", new Vector3(-330, 0, 0));
        var sky = BuildSky(set, "diorama", Skies[0], true, width: 82);
        sky[1].gameObject.SetActive(false);
        var beyond = BuildSky(set, "umbral-exterior", new Color(.63f,.26f,.69f), false, width: 82);
        beyond[0].gameObject.SetActive(false);
        beyond[1].gameObject.SetActive(false);
        var ship = Instance(catalog.PreviewPrefab.gameObject, set, "Outcast · flotación", new Vector3(6, .6f, 0))
            .GetComponent<ShipVisualAssembler>();
        ship.transform.localScale = Vector3.one * 1.72f;
        LightAt(set, new Vector3(5, 3, -5), new Color(.47f,.78f,1), 25, 18);
        LightAt(set, new Vector3(-4, 2, -5), new Color(.38f,.68f,1), 12, 19);
        LightAt(set, new Vector3(10, 5, 3), new Color(1,.52f,.27f), 5, 12);
        var city = Group(set, "Cinturón industrial costero", Vector3.zero);
        var windows = Unlit("Ventanas terrestres", new Color(.85f,.43f,.23f));
        var silhouettes = Unlit("Rascacielos en sombra", new Color(.078f,.135f,.213f));
        var cityBoxes = new List<(Material, Vector3, Vector3)>();
        var random = new Random(986);
        for (int i = 0; i < 32; i++)
        {
            float x = -37f + i * 2.1f, h = 3 + random.Next(8);
            cityBoxes.Add((silhouettes, new Vector3(x, -9 + h * .5f, 7 + i % 4 * 3), new Vector3(1.9f, h, 2.5f)));
            for (float floor = -8; floor < -9 + h; floor += .7f)
                if (random.Next(5) > 1)
                    cityBoxes.Add((windows, new Vector3(x, floor, 5.68f + i % 4 * 3), new Vector3(.24f,.09f,.12f)));
        }
        Batch(city, "Ciudad costera", "ciudad-costera", cityBoxes);
        Cube(city, "Borde de la pista", new Vector3(-7, -5.9f, 1.6f), new Vector3(19,.41f,3), steel);
        for (int i = 0; i < 8; i++)
            Cube(city, "Luces de pista", new Vector3(-16 + i * 2.4f, -5.65f, .3f), new Vector3(.7f,.08f,.1f), amber);
        Dust(set, new Vector3(60, 23, 22), cyan, 11, unscaled: true);

        var pursuers = Group(set, "Patrulla terrestre", Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            var hull = Group(pursuers, "Interceptor de control", new Vector3(-2.5f * i, i % 2 == 0 ? i * 1.25f : -1.3f, i * .76f));
            Cube(hull, "Espina de patrulla", Vector3.zero, new Vector3(2.1f,.32f,.65f), trim);
            Cube(hull, "Alas rígidas", new Vector3(-.12f,.02f,0), new Vector3(.55f,.18f,1.65f), steel);
            Cube(hull, "Visera de patrulla", new Vector3(.58f,.22f,-.03f), new Vector3(.53f,.16f,.38f), ivory);
            Cube(hull, "Pulsos de persecución", new Vector3(-1.44f,0,0), new Vector3(.86f,.15f,.21f), amber);
        }
        var gate = Group(set, "Límite desconocido", new Vector3(11.5f, -1.3f, 5));
        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.PI * 2 * i / 12;
            Vector3 p = new(Mathf.Cos(angle) * 4.3f, Mathf.Sin(angle) * 6.2f, 0);
            var fragment = Cube(gate, "Piedra flotante", p, new Vector3(.53f, 1.66f, 1.1f), basalt);
            fragment.transform.localRotation = Quaternion.Euler(10, 15, angle * Mathf.Rad2Deg);
            Cube(gate, "Núcleo del arco", p + new Vector3(0,0,-.57f), new Vector3(.19f,.64f,.12f), violet);
        }
        Dust(gate, new Vector3(7,10,3), violet, 19, unscaled: true);
        var backdrop = set.gameObject.AddComponent<ChapterBackdrop>();
        Set(backdrop, "rig", rig);
        Set(backdrop, "catalog", catalog);
        Set(backdrop, "outcast", ship);
        Set(backdrop, "stars", sky[0]);
        Set(backdrop, "beyond", beyond[0]);
        Set(backdrop, "skyline", city);
        Set(backdrop, "pursuers", pursuers);
        Set(backdrop, "gateway", gate);
        return backdrop;
    }

    Transform[] BuildSky(Transform parent, string id, Color glow, bool planet, float width = 160)
    {
        var far = Group(parent, "Firmamento lejano", Vector3.zero);
        var middle = Group(parent, "Siluetas orbitales", Vector3.zero);
        int seed = id.Aggregate(734, (a, c) => a * 13 + c);
        var random = new Random(seed);
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var star = Unlit("Estrella", new Color(.56f,.70f,.88f));
        var dimStar = Unlit("Estrella lejana", new Color(.21f,.32f,.49f));
        Color sky = new(.022f,.038f,.086f);
        var haze = Unlit($"{id}-nebulosa", Color.Lerp(sky, glow, .058f));
        var hazeLight = Unlit($"{id}-niebla", Color.Lerp(sky, glow, .095f));
        var silhouette = Unlit($"{id}-sombra", Color.Lerp(sky, glow, .19f));
        var rim = Unlit($"{id}-perfil", Color.Lerp(sky, glow, .35f));
        var farBoxes = new List<(Material, Vector3, Vector3)>();
        for (int i = 0; i < 47; i++)
        {
            float x = i * width / 42 - width * .4f;
            float y = -8 + i * .33f + Range(-5, 5);
            farBoxes.Add((i % 3 == 0 ? hazeLight : haze, new Vector3(x, y, 67 + i % 4), new Vector3(Range(8,19),Range(.55f,3.2f),.1f)));
        }
        for (int i = 0; i < 280; i++)
        {
            float size = i % 14 == 0 ? .19f : Range(.065f,.13f);
            farBoxes.Add((i % 9 == 0 ? star : dimStar, new Vector3(Range(-.45f * width, .8f * width),Range(-18,49),Range(45,60)),
                new Vector3(size * (i % 23 == 0 ? 2.5f : 1), size,.1f)));
        }
        if (planet)
        {
            Vector3 center = id switch
            {
                "diorama" => new(10.1f, -5.4f, 58),
                "orbita" => new(31, -1.5f, 58),
                "huida" => new(57, -14.5f, 58),
                _ => new(29, -9, 58)
            };
            Planet(farBoxes, id, glow, center, id == "diorama" ? 7.8f : id == "huida" ? 18 : 12);
            Planet(farBoxes, $"{id}-luna", new Color(.54f,.46f,.65f),
                id == "diorama" ? new Vector3(-3.8f, -2.6f, 56) : new Vector3(56, -6, 56), 2.5f);
        }
        Batch(far, "Bandas de nebulosa y estrellas", $"{id}-firmamento", farBoxes);

        var nearBoxes = new List<(Material, Vector3, Vector3)>();
        for (int i = 0; i < 33; i++)
        {
            float x = i * width / 27 - width * .35f, y = Range(-7,-3), h = Range(1.3f,6.3f);
            if (id is "orbita" or "huida") y -= 13;
            nearBoxes.Add((silhouette, new Vector3(x,y,24+i%3*4), new Vector3(Range(5,10),h,3.1f)));
            nearBoxes.Add((rim, new Vector3(x,y+h*.48f,22+i%3*4), new Vector3(Range(1.7f,4.8f),.22f,1f)));
            if (i % 7 == 0)
                nearBoxes.Add((rim, new Vector3(x, y + h * .55f, 25 + i % 3 * 4), new Vector3(1.3f,h*1.8f,2.1f)));
        }
        if (id is "tierra" or "regreso" or "vesper" or "ciudadela" or "ader")
        {
            bool occupied = id is "ciudadela" or "ader";
            bool dawn = id == "regreso";
            var light = Unlit("Ventanas terrestres", new Color(.85f,.43f,.23f));
            for (int i = 0; i < 38; i++)
            {
                float x = -38 + i * 3.5f, z = 15 + (i % 4) * 1.5f;
                float top = occupied ? 3 + 4 * (i % 3) : Range(dawn ? -1 : 1, dawn ? 3 : 6);
                float widthAtBase = occupied ? 2.35f : Range(1.7f,3.6f);
                nearBoxes.Add((silhouette,new(x,top*.5f-4,z),new(widthAtBase,top+8,1)));
                nearBoxes.Add((rim,new(x,top,z),new(widthAtBase+.15f,.15f,1.1f)));
                if (occupied)
                {
                    nearBoxes.Add((rim,new(x,top-3,z-.58f),new(.19f,5,.1f)));
                    nearBoxes.Add((rim,new(x,top+.7f,z),new(.7f,1.4f,.52f)));
                    nearBoxes.Add((star,new(x,top+1.42f,z),new(.24f,.13f,.24f)));
                }
                else
                {
                    for (int j = 0; j < 7; j++)
                        if (random.Next(3) > 0)
                            nearBoxes.Add((j % 4 == 0 ? light : rim,
                                new(x+(j%2-.5f)*.81f,top-.55f-j*.45f,z-.54f),new(.44f,.14f,.1f)));
                    if (i % 3 == 0)
                    {
                        nearBoxes.Add((rim,new(x,top+.7f,z),new(.09f,1.4f,.15f)));
                        nearBoxes.Add((light,new(x,top+1.42f,z),new(.17f,.14f,.14f)));
                    }
                }
            }
        }
        Batch(middle, "Horizonte escalonado", $"{id}-horizonte", nearBoxes);
        if (id != "diorama") Dust(parent, new Vector3(width * .9f, 19, 13), dimStar, 11, new Vector3(width / 4, 6, 2));
        return new[] { far, middle };
    }

    void Planet(List<(Material, Vector3, Vector3)> boxes, string id, Color color, Vector3 center, float diameter)
    {
        Color shade = new(.045f,.076f,.14f);
        var dark = Unlit($"{id}-cara oscura", Color.Lerp(shade, color, .38f));
        var light = Unlit($"{id}-cara visible", Color.Lerp(shade, color, .74f));
        var edge = Unlit($"{id}-limbo", Color.Lerp(color, new Color(.66f,.79f,.94f), .3f));
        float step = diameter / 15;
        for (int y = -7; y <= 7; y++)
            for (int x = -7; x <= 7; x++)
            {
                int r = x * x + y * y;
                if (r > 55) continue;
                float z = Mathf.Sqrt(57 - r) * step * .29f;
                Material m = r > 44 && x - y < 0 ? edge : x - y + ((x + 2*y) % 4) < 3 ? light : dark;
                boxes.Add((m, center + new Vector3(x * step, y * step, -z), new Vector3(step+.014f, step+.014f, 1.9f)));
            }
    }

    Material Unlit(string name, Color color)
    {
        string path = $"{ArtPath}/{name}.mat";
        var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && existing.color == color) return existing;
        return Save(new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = color }, path);
    }

    void Batch(Transform root, string name, string id, List<(Material Material, Vector3 Center, Vector3 Extent)> blocks)
    {
        var batches = blocks.GroupBy(block => block.Material).ToArray();
        var points = new List<Vector3>(blocks.Count * 6);
        var indices = new List<List<int>>(batches.Length);
        foreach (var layer in batches)
        {
            var faces = new List<int>();
            indices.Add(faces);
            foreach (var block in layer)
            {
                var low = block.Center - block.Extent * .5f;
                var high = block.Center + block.Extent * .5f;
                int start = points.Count;
                points.Add(new Vector3(low.x, low.y, low.z));
                points.Add(new Vector3(low.x, high.y, low.z));
                points.Add(new Vector3(high.x, high.y, low.z));
                points.Add(new Vector3(high.x, low.y, low.z));
                points.Add(new Vector3(low.x, high.y, high.z));
                points.Add(new Vector3(high.x, high.y, high.z));
                faces.AddRange(new[]
                {
                    start, start + 1, start + 2, start, start + 2, start + 3,
                    start + 1, start + 4, start + 5, start + 1, start + 5, start + 2
                });
            }
        }
        var result = new Mesh { name = name, subMeshCount = batches.Length };
        result.SetVertices(points);
        for (int i = 0; i < indices.Count; i++) result.SetTriangles(indices[i], i, false);
        result.RecalculateBounds();
        MeshUtility.SetMeshCompression(result, ModelImporterMeshCompression.Medium);
        var go = Group(root, name, Vector3.zero).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh = Save(result, $"{ArtPath}/{id}.asset");
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = batches.Select(layer => layer.Key).ToArray();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Dust(Transform t, Vector3 volume, Material material, float density, Vector3 position = default, bool unscaled = false)
    {
        var system = Group(t, "Motitas voxel", position).gameObject.AddComponent<ParticleSystem>();
        var main = system.main;
        main.loop = true;
        main.prewarm = true;
        main.useUnscaledTime = unscaled;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6, 11);
        main.startSize = new ParticleSystem.MinMaxCurve(.05f, .145f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.03f, .19f);
        main.maxParticles = 240;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = volume;
        var emission = system.emission;
        emission.rateOverTime = density;
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = new ParticleSystem.MinMaxCurve(-.39f, -.2f);
        velocity.y = new ParticleSystem.MinMaxCurve(.01f, .1f);
        velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = UnitCube;
        renderer.sharedMaterial = material;
    }
}
