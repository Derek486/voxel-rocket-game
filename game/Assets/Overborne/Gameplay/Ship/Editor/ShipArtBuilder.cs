using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static PlaygroundFactory;

internal sealed class ShipArtBuilder
{
    internal const string Art = Content + "/Nave";
    internal static readonly string[] SocketNames =
        { "Propulsion_Socket", "Reactor_Socket", "Hull_Socket", "Cargo_Socket", "Weaponry_Socket" };
    // Ship coordinate system: +X bow, +Y deck, -Z camera side. Voxel grid: 0.05 m.
    static readonly Vector3[] Anchors =
    {
        new(-2.63f, 0, 0), new(-.5f, .67f, 0), new(.1f, .28f, 0),
        new(-.78f, .10f, -2.10f), new(1.02f, .50f, 1.08f)
    };
    readonly Material ivory, bone, graphite, iron, soot, orange, bronze, cyan, amber, violet, magenta, glass, pulse;
    readonly PlaygroundFactory factory;
    readonly List<Mesh> meshes = new();
    public Material Pulse => pulse;

    public ShipArtBuilder(PlaygroundFactory factory)
    {
        this.factory = factory;
        Directory.CreateDirectory(Art + "/Materiales");
        AssetDatabase.Refresh();
        var atlas = Atlas();
        ivory = Paint("Marfil ahumado", 0xc6a986, atlas);
        bone = Paint("Marfil claro", 0xe8d2ac, atlas);
        graphite = Paint("Grafito", 0x434249, atlas);
        iron = Paint("Acero meteorizado", 0x73666a, atlas);
        soot = Paint("Grafito oscuro", 0x272830, atlas);
        orange = Paint("Naranja óxido", 0xc96c3e, atlas);
        bronze = Paint("Bronce", 0x956348, atlas);
        glass = Paint("Cristal de cabina", 0x24637a, atlas, .23f);
        cyan = Paint("Descarga cian", 0x55defa, null, 1.35f);
        amber = Paint("Baliza ámbar", 0xff9b32, null, .95f);
        violet = Paint("Aleación penitente", 0x5e4774, atlas);
        magenta = Paint("Descarga penitente", 0xd871ff, null, 1.35f);
        pulse = Save(new Material(Shader.Find("Sprites/Default")) { name = "Pulso modular" }, Art + "/Materiales/Pulso.mat");
    }

    static Texture2D Atlas()
    {
        string path = Art + "/Materiales/Desgaste.png";
        var texture = new Texture2D(12, 12, TextureFormat.RGB24, false);
        var random = new System.Random(58);
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
            {
                double noise = random.NextDouble();
                float shade = noise > .84 ? .70f : noise > .59 ? .85f : noise < .1 ? 1 : .94f;
                texture.SetPixel(x, y, new Color(shade, shade * .98f, shade * .96f));
            }
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Paint(string name, uint rgb, Texture atlas, float emission = 0)
    {
        var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        material.SetTexture("_BaseMap", atlas);
        material.SetFloat("_Metallic", .12f);
        material.SetFloat("_Smoothness", .18f);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", (Color)color * emission);
        }
        return Save(material, $"{Art}/Materiales/{name}.mat");
    }

    internal static Texture2D[] Icons()
    {
        string folder = Art + "/Iconos";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        string[][] rows =
        {
            new[] { "...##..", "..###..", ".#####.", "#####..", ".##.#..", "##...#.", "#......" },
            new[] { "..###..", ".#...#.", "#..#..#", "#.###.#", "#..#..#", ".#...#.", "..###.." },
            new[] { ".#####.", "##...##", "##.####", "##.####", ".#.###.", "..###..", "...#..." },
            new[] { "..###..", "##.#.##", "#######", "#..#..#", "#..#..#", "##.#.##", "..###.." },
            new[] { ".....#.", "....###", "..####.", ".####..", "####...", "###....", ".#....." }
        };
        var result = new Texture2D[rows.Length];
        for (int n = 0; n < rows.Length; n++)
        {
            string path = $"{folder}/{(ShipUpgradeCategory)n}.png";
            var icon = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            icon.SetPixels(new Color[64]);
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                    if (rows[n][y][x] == '#') icon.SetPixel(x, 7 - y, Color.white);
            icon.Apply();
            File.WriteAllBytes(path, icon.EncodeToPNG());
            Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            result[n] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return result;
    }

    GameObject SavePart(Transform root, string path)
    {
        ShipVoxelMesh.SaveMeshes(path + "_Mesh.asset", meshes, root);
        meshes.Clear();
        return Prefab(root, path + ".prefab");
    }

    public ShipVisualAssembler Exterior()
    {
        var root = Group(null, "Exterior", Vector3.zero);
        var assembler = root.gameObject.AddComponent<ShipVisualAssembler>();
        var sockets = new Transform[SocketNames.Length];
        for (int i = 0; i < sockets.Length; i++) sockets[i] = Group(root, SocketNames[i], Anchors[i]);
        Set(assembler, "sockets", sockets);
        var core = Group(root, "Core_Hull", Vector3.zero);
        var hull = new ShipVoxelMesh();
        // Continuous stepped saucer, dark lower keel and broken ivory deck panels above it.
        int[] bands = { 20, 31, 39, 42, 43, 41, 37, 30, 23 };
        for (int i = 0; i < bands.Length; i++)
        {
            float x = -2.55f + i * .55f;
            float width = bands[i] * .10f;
            hull.Box(soot, x, -.33f, 0, .55f, .50f, width - .40f);
            hull.Box(graphite, x, -.055f, 0, .55f, .56f, width);
            hull.Box(iron, x, .21f, 0, .55f, .22f, width - .18f);
            hull.Box(i % 4 == 0 ? ivory : bone, x, .39f, 0, .50f, .20f, width - .43f);
            if (i < 8)
                for (int side = -1; side <= 1; side += 2)
                    hull.Box(i % 3 == 0 ? orange : ivory, x, .53f, side * (width / 2 - .78f), .48f, .11f, .83f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            // Two stubby freight prongs; camera-side one carries the offset cockpit.
            hull.Box(graphite, 2.35f, -.12f, side * .67f, 1.56f, .55f, .75f);
            hull.Box(ivory, 2.40f, .18f, side * .67f, 1.38f, .15f, .66f);
            hull.Box(soot, 2.98f, -.06f, side * .66f, .37f, .42f, .66f);
            hull.Box(amber, 3.175f, -.08f, side * .66f, .05f, .10f, .19f);
            hull.Box(orange, 1.98f, .27f, side * .65f, .28f, .06f, .66f);
            for (int j = 0; j < 6; j++)
            {
                hull.Box(j % 3 == 0 ? bronze : graphite, -.8f + j * .35f, .50f, side * .59f, .12f, .08f, .28f);
                hull.Box(iron, -1.55f + j * .42f, -.51f, side * 1.14f, .19f, .18f, .36f);
            }
        }
        hull.Box(soot, 2.06f, .15f, -1.26f, 1.84f, .56f, .94f);
        hull.Box(ivory, 1.98f, .43f, -1.26f, 1.55f, .23f, .95f);
        hull.Box(graphite, 2.37f, .48f, -1.27f, 1.1f, .32f, 1f);
        hull.Box(glass, 2.52f, .51f, -1.27f, .88f, .24f, 1.025f);
        hull.Box(glass, 2.91f, .39f, -1.27f, .30f, .23f, .84f);
        for (int j = 0; j < 3; j++)
        {
            hull.Box(cyan, 2.21f + j * .25f, .45f, -1.788f, .16f, .105f, .05f);
            hull.Box(cyan, 3.085f, .39f, -1.55f + j * .28f, .055f, .12f, .17f);
            hull.Box(soot, 2.16f + j * .25f, .59f, -1.27f, .06f, .05f, 1.025f);
        }
        hull.Box(orange, 1.96f, .36f, -1.755f, .22f, .12f, .09f);
        hull.Box(iron, -1.33f, .585f, 1.36f, .54f, .20f, .39f);
        hull.Box(graphite, -1.47f, .82f, 1.36f, .22f, .39f, .19f);
        hull.Box(bronze, -1.47f, 1.07f, 1.36f, .08f, .30f, .08f);
        hull.Box(amber, -1.47f, 1.25f, 1.36f, .09f, .06f, .09f);
        hull.Finish(core, "Casco escalonado y visores", meshes);
        var wear = new ShipVoxelMesh();
        wear.Box(ivory, -.35f, .53f, -.94f, .40f, .05f, .26f);
        wear.Box(bone, .55f, .53f, .88f, .51f, .05f, .28f);
        Set(assembler, "wearPanels", new[] { wear.Finish(core, "Paneles de impacto", meshes) });

        var gear = Group(root, "Landing_Gear", Vector3.zero);
        var feet = new List<Transform>();
        for (int i = 0; i < 4; i++)
        {
            var foot = Group(gear, $"Pata {i + 1}", new Vector3(i > 1 ? 1.15f : -1.55f, -.43f, i % 2 == 0 ? -.9f : .9f));
            var steel = new ShipVoxelMesh();
            steel.Box(iron, 0, -.12f, 0, .2f, .28f, .25f);
            steel.Box(bronze, 0, -.18f, 0, .12f, .22f, .12f);
            steel.Box(soot, -.02f, -.36f, 0, .55f, .15f, .48f);
            steel.Box(orange, -.02f, -.33f, -.24f, .36f, .07f, .05f);
            steel.Finish(foot, $"Zapato {i + 1}", meshes);
            feet.Add(foot);
        }
        var ramp = Group(root, "Boarding_Ramp", new Vector3(.78f, -.42f, -1.98f));
        var access = new ShipVoxelMesh();
        access.Box(graphite, 0, .25f, -.03f, .88f, .54f, .13f);
        for (int i = 0; i < 3; i++) access.Box(i == 2 ? amber : bronze, 0, .09f + i * .15f, -.105f, .70f, .05f, .04f);
        access.Finish(ramp, "Esclusa abatible", meshes);
        Set(assembler, "landingFeet", feet.ToArray());
        Set(assembler, "ramp", ramp);
        Set(assembler, "impact", Load<GameObject>("Gameplay/Content/Impacto.prefab").GetComponent<ParticleSystem>());
        Set(assembler, "effects", factory.Speaker(root, factory.Servo));
        return SavePart(root, Art + "/Exterior").GetComponent<ShipVisualAssembler>();
    }

    public ShipModuleVisual Module(ShipUpgradeCategory category, int tier)
    {
        string folder = $"{Art}/{category}";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var root = Group(null, $"T{tier} {category}", Vector3.zero);
        var module = root.gameObject.AddComponent<ShipModuleVisual>();
        var body = new ShipVoxelMesh();
        var energy = tier == 5 ? magenta : cyan;
        var metal = tier == 5 ? violet : tier < 3 ? iron : graphite;
        module.Signal = energy.color;
        switch (category)
        {
            case ShipUpgradeCategory.Propulsion: Engines(root, body, module, tier, metal, energy); break;
            case ShipUpgradeCategory.Reactor: Reactor(root, body, module, tier, metal, energy); break;
            case ShipUpgradeCategory.Hull: Armor(body, module, tier, metal, energy); break;
            case ShipUpgradeCategory.Cargo: Cargo(root, body, module, tier, metal, energy); break;
            case ShipUpgradeCategory.Weaponry: Weapons(root, body, module, tier, metal, energy); break;
        }
        body.Finish(root, "Piezas estructurales", meshes);
        return SavePart(root, $"{folder}/T{tier}").GetComponent<ShipModuleVisual>();
    }

    void Engines(Transform root, ShipVoxelMesh body, ShipModuleVisual module, int tier, Material metal, Material energy)
    {
        var exhaust = new List<Transform>();
        var verniers = new List<Transform>();
        int count = tier < 3 ? 2 : tier == 4 ? 3 : 4;
        float size = tier < 3 ? .47f + tier * .10f : tier == 4 ? .86f : .69f;
        float span = tier < 3 ? 1.1f : 2.46f;
        body.Box(soot, -.06f, -.09f, 0, .79f, .56f, span + .49f);
        body.Box(orange, -.13f, .24f, 0, .61f, .10f, span + .55f);
        for (int i = 0; i < count; i++)
        {
            float z = Mathf.Lerp(-span / 2, span / 2, i / (count - 1f));
            float x = -.43f - tier * .105f + Mathf.Abs(z) * .13f;
            body.Box(metal, x + .17f, .02f, z, 1.04f + tier * .075f, size, size + .18f);
            body.Box(tier == 1 ? bronze : ivory, x - .31f, .05f, z, .28f, size + .06f, size + .24f);
            body.Box(soot, x - .48f, .05f, z, .12f, size * .77f, size + .07f);
            for (int row = -1; row <= 1; row++)
                body.Box(tier == 5 && i is 0 or 3 ? energy : cyan, x - .55f, .05f + row * .12f, z, .075f, .065f, size * .72f);
            body.Box(tier > 3 ? energy : bronze, x + .19f, .08f + size * .5f, z, .63f, .06f, .11f);
            exhaust.Add(Plume(root, $"Escape {i + 1}", new Vector3(x - .60f, .05f, z), size * .57f, i % 2 == 0 ? energy : cyan));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float z = side * (tier < 3 ? 1.02f : 1.66f);
            body.Box(metal, .25f, -.265f, z, .75f, .31f, .35f);
            body.Box(cyan, -.15f, -.265f, z, .08f, .12f, .19f);
            verniers.Add(Plume(root, $"Estabilizador {side}", new Vector3(-.23f, -.265f, z), .22f, cyan));
        }
        module.Exhaust = exhaust.ToArray();
        module.Verniers = verniers.ToArray();
        module.Collision = new[] { Shape(-.43f - tier * .08f, -.02f, 0, 1.15f, .67f, span + size) };
    }

    Transform Plume(Transform root, string name, Vector3 position, float size, Material material)
    {
        var pivot = Group(root, name, position);
        var glow = new ShipVoxelMesh();
        for (int j = 0; j < 6; j++)
            glow.Box(j is 0 or 4 ? cyan : material, -.10f - j * .18f, 0, 0, .18f,
                size * (1 - j * .135f), size * (1.08f - j * .15f));
        var renderer = glow.Finish(pivot, name + " · luz", meshes);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pivot.gameObject.SetActive(false);
        return pivot;
    }

    void Reactor(Transform root, ShipVoxelMesh body, ShipModuleVisual module, int tier, Material metal, Material energy)
    {
        float radius = .58f + tier * .055f;
        float height = .17f + tier * .058f;
        var glow = new ShipVoxelMesh();
        Ring(body, metal, radius + .24f, .07f, .20f);
        Ring(body, tier < 4 ? bronze : ivory, radius + .11f, .15f, .14f);
        Ring(body, soot, radius, height, .22f);
        Ring(body, tier == 5 ? violet : iron, radius * .52f, height + .135f, .17f);
        for (int side = -1; side <= 1; side += 2)
        {
            body.Box(bronze, -.33f, -.02f, side * (radius + .35f), .66f, .11f, .47f);
            for (int i = 0; i < tier + 1; i++)
                glow.Box(tier < 3 ? amber : energy, -.45f + i * .18f, height + .035f, side * (radius - .04f), .10f, .08f, .13f);
            if (tier >= 4)
            {
                body.Box(metal, -.51f, .39f, side * .63f, .18f, .56f, .19f);
                glow.Box(energy, -.51f, .68f, side * .63f, .11f, .13f, .13f);
            }
        }
        glow.Box(tier < 3 ? amber : energy, 0, height + .235f, 0, .26f + tier * .035f, .075f, .26f);
        module.Energy = new[] { glow.Finish(root, "Circuito pulsante", meshes) };
        module.Signal = (tier < 3 ? amber : energy).color;
        module.Collision = new[] { Shape(0, height * .55f, 0, radius * 1.8f, height + .40f, radius * 1.8f) };
    }

    static void Ring(ShipVoxelMesh body, Material material, float radius, float y, float height)
    {
        float band = radius * .4f;
        for (int j = -2; j <= 2; j++)
            body.Box(material, j * band, y, 0, band, height, (2 - Mathf.Abs(j) * .31f) * radius);
    }

    void Armor(ShipVoxelMesh body, ShipModuleVisual module, int tier, Material metal, Material energy)
    {
        float depth = .26f + tier * .055f;
        for (int side = -1; side <= 1; side += 2)
            for (int j = 0; j < 4; j++)
            {
                float x = -1.64f + j * .65f;
                float z = side * (j == 0 ? 1.94f : j == 3 ? 1.87f : 2.04f);
                bool rusty = tier == 1 && (j + side) % 2 == 0;
                body.Box(metal, x, -.33f, z, .55f, .59f, depth + .13f);
                body.Box(rusty ? bronze : ivory, x, -.035f, z, .49f, .14f, depth + .15f);
                body.Box(j == 1 || rusty ? orange : bone, x + .05f, .075f, z - side * .12f,
                    .38f, .095f + tier * .045f, .42f + tier * .045f);
                body.Box(soot, x, -.28f, z + side * (depth * .5f + .075f), .33f, .25f, .09f);
                body.Box(tier > 3 ? energy : amber, x - .055f, -.27f, z + side * (depth * .5f + .13f), .135f, .09f, .045f);
                if (tier >= 3)
                    body.Box(metal, x - .24f, .175f, z - side * .25f, .11f, .15f, .71f);
            }
        module.Collision = new[]
        {
            Shape(-.55f, -.26f, -2.03f, 2.5f, .69f + tier * .04f, depth + .22f),
            Shape(-.55f, -.26f, 2.03f, 2.5f, .69f + tier * .04f, depth + .22f)
        };
    }

    void Cargo(Transform root, ShipVoxelMesh body, ShipModuleVisual module, int tier, Material metal, Material energy)
    {
        float depth = .24f + tier * .095f;
        float width = .37f + tier * .043f;
        float y = .27f + tier * .045f;
        var door = new ShipVoxelMesh();
        float z = -.31f - depth * .5f;
        // Fixed side hatch behind the cabin; from T3 independent freight pods sit over it.
        body.Box(soot, 0, -.19f, -.16f, 1.32f, .68f, .59f);
        body.Box(metal, 0, -.03f, z + .065f, 1.41f, .64f, depth);
        door.Box(tier == 1 ? bronze : orange, 0, -.04f, z - .08f, .86f, .43f, .13f);
        door.Box(soot, 0, -.03f, z - .16f, .64f, .26f, .05f);
        for (int i = 0; i < tier; i++)
            door.Box(tier >= 4 ? energy : amber, (i - (tier - 1) / 2f) * .105f, -.035f, z - .20f, .06f, .10f, .05f);
        module.CargoDoor = Group(root, "Compuerta de carga", Vector3.zero);
        door.Finish(module.CargoDoor, "Hoja de carga", meshes);
        for (int i = 0; i < tier - 1; i++)
        {
            float x = -.72f + i * width;
            float podZ = i % 2 == 0 ? .31f : .56f;
            body.Box(metal, x, y, podZ, width, .34f + tier * .083f, .62f);
            body.Box(i % 3 == 0 ? orange : ivory, x, y + .22f + tier * .04f, podZ, width * .87f, .105f, .59f);
            body.Box(iron, x, y, podZ - .32f, width * .75f, .32f, .07f);
            body.Box(tier < 4 ? amber : energy, x, y + .04f, podZ - .37f, .11f, .105f, .06f);
        }
        module.Collision = new[] { Shape(0, .04f, -.31f, 1.43f, .83f + tier * .11f, .70f + depth) };
    }

    void Weapons(Transform root, ShipVoxelMesh body, ShipModuleVisual module, int tier, Material metal, Material energy)
    {
        int count = tier >= 3 ? 2 : 1;
        var mounts = new List<Transform>();
        var muzzles = new List<Transform>();
        for (int i = 0; i < count; i++)
        {
            float z = i * -.64f;
            float x = i * .31f;
            body.Box(soot, x, .09f, z, .51f, .19f, .48f);
            body.Box(bronze, x, .18f, z, .37f, .13f, .35f);
            var mount = Group(root, $"Montaje {i + 1}", new Vector3(x, .21f, z));
            var turret = new ShipVoxelMesh();
            turret.Box(metal, -.10f, .13f, 0, .46f, .27f, .38f);
            turret.Box(tier == 5 ? violet : ivory, -.125f, .28f, 0, .32f, .09f, .32f);
            float reach = .30f + tier * .10f;
            turret.Box(graphite, reach * .5f, .13f, 0, reach, .14f, .17f + tier * .018f);
            turret.Box(tier < 4 ? bronze : energy, reach * .63f, .215f, 0, reach * .56f, .06f, .105f);
            turret.Box(soot, reach, .13f, 0, .135f, .18f, .26f);
            turret.Box(energy, reach + .074f, .13f, 0, .05f, .08f, .10f);
            turret.Finish(mount, $"Cañón {i + 1}", meshes);
            mounts.Add(mount);
            muzzles.Add(Group(mount, $"Emisor {i + 1}", new Vector3(reach + .11f, .13f, 0)));
        }
        module.Recoil = mounts.ToArray();
        module.Muzzles = muzzles.ToArray();
        module.Sound = factory.Shot;
    }

    public GameObject Interior(ShipUpgradeCategory category, int tier)
    {
        if (category is not (ShipUpgradeCategory.Reactor or ShipUpgradeCategory.Cargo)) return null;
        var t = Group(null, $"{category} Interior T{tier}", Vector3.zero);
        var body = new ShipVoxelMesh();
        var light = tier == 5 ? magenta : tier >= 3 ? cyan : amber;
        if (category == ShipUpgradeCategory.Reactor)
        {
            Ring(body, graphite, .55f, .12f, .24f);
            Ring(body, iron, .40f, .5f, .65f);
            Ring(body, light, .33f, .81f + tier * .14f, .38f + tier * .2f);
            Ring(body, graphitic(tier), .49f, 1.14f + tier * .21f, .25f);
            for (int i = 0; i < tier + 1; i++)
            {
                float x = -.45f + i % 3 * .45f;
                float z = i < 3 ? -.4f : .4f;
                body.Box(bronze, x, .72f, z, .12f, 1.19f, .12f);
                body.Box(orange, x, .31f, z, .19f, .23f, .19f);
            }
        }
        else
        {
            body.Box(graphite, .4f, .48f, .22f, 2.7f, .93f, .46f);
            for (int i = 0; i < tier + 1; i++)
            {
                float x = -.7f + i % 4 * .70f;
                float y = .37f + i / 4 * .73f;
                body.Box(i % 2 == 0 ? ivory : orange, x, y, -.07f, .64f, .61f, .62f);
                body.Box(graphite, x, y, -.40f, .47f, .38f, .07f);
                body.Box(light, x, y + .04f, -.45f, .25f, .075f, .05f);
            }
        }
        body.Finish(t, "Módulo de camarote", meshes);
        return SavePart(t, $"{Art}/{category}/T{tier}_Interior");
    }

    Material graphitic(int tier) => tier == 5 ? violet : graphite;
    internal static Bounds Shape(float x, float y, float z, float sx, float sy, float sz) =>
        new(new Vector3(x, y, z), new Vector3(sx, sy, sz));

    public void BuildCabinFurniture(Transform parent)
    {
        var t = Group(null, "Taller y camarote", Vector3.zero);
        var body = new ShipVoxelMesh();
        // Rear wall only: cutaway keeps the forward-facing side and roof open to the gameplay camera.
        body.Box(soot, 0, 1.46f, 2.73f, 10.8f, 2.92f, .23f);
        for (int i = -4; i <= 4; i++)
        {
            body.Box(i % 3 == 0 ? orange : graphite, i * 1.18f, 1.66f, 2.54f, 1.05f, 1.93f, .20f);
            body.Box(iron, i * 1.18f - .57f, 1.41f, 2.39f, .12f, 2.72f, .33f);
            body.Box(cyan, i * 1.18f, 2.62f, 2.408f, .55f, .10f, .05f);
            body.Box(orange, i * 1.18f, .018f, -2.54f, .73f, .035f, .055f);
        }
        body.Box(graphite, -3.84f, .39f, .54f, 1.63f, .75f, .88f);
        body.Box(bronze, -3.84f, .82f, .54f, 1.67f, .16f, .95f);
        for (int i = 0; i < 4; i++)
            body.Box(i % 2 == 0 ? orange : iron, -4.35f + i * .29f, .96f, .67f, .17f, .12f, .26f);
        body.Box(graphite, 4.28f, .24f, .39f, 1.73f, .44f, .91f);
        body.Box(orange, 4.28f, .51f, .39f, 1.67f, .12f, .84f);
        body.Box(ivory, 4.84f, .62f, .39f, .49f, .105f, .63f);
        body.Box(soot, 4.33f, 1.58f, 2.33f, .95f, .66f, .17f);
        body.Box(cyan, 4.33f, 1.58f, 2.22f, .77f, .42f, .05f);
        body.Box(graphite, 3.02f, .43f, .84f, .63f, .79f, .59f);
        body.Box(bronze, 3.02f, .86f, 1.05f, .67f, .55f, .19f);
        body.Finish(t, "Interior de carguero", meshes);
        Instance(SavePart(t, Art + "/Camarote"), parent, "Core_Interior", Vector3.zero);
    }
}
