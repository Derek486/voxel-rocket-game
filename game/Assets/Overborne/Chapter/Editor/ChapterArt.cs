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
    readonly List<ChapterBackdrop.AtmosphereSpan> atmosphericSpans = new();

    // Alturas de cámara relativas a la zona; el orden define si es ascenso o descenso.
    void Atmosphere(ChapterLocation zone, float fromCameraY, float toCameraY)
    {
        if (zone.id is not ("tierra" or "orbita" or "regreso") || Mathf.Approximately(fromCameraY, toCameraY))
            throw new System.ArgumentException($"Tramo atmosférico inválido: {zone.id} ({fromCameraY}, {toCameraY})");
        atmosphericSpans.Add(new ChapterBackdrop.AtmosphereSpan
        {
            Zone = zone, FromCameraY = fromCameraY, ToCameraY = toCameraY
        });
    }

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
        var set = Group(null, "Fondo de menú · Outcast", new Vector3(-330, 0, 0));
        var sky = BuildSky(set, "diorama", new Color(.21f,.33f,.48f), true, width: 82);
        sky[1].gameObject.SetActive(false);
        var ship = Instance(catalog.PreviewPrefab.gameObject, set, "Outcast · flotación", new Vector3(6, .6f, 0))
            .GetComponent<ShipVisualAssembler>();
        ship.transform.localScale = Vector3.one * 1.72f;
        LightAt(set, new Vector3(5, 3, -5), new Color(.76f,.83f,.93f), 22, 18);
        LightAt(set, new Vector3(-4, 2, -5), new Color(.66f,.75f,.88f), 10, 19);
        LightAt(set, new Vector3(10, 5, 3), new Color(1,.52f,.27f), 5, 12);
        var backdrop = set.gameObject.AddComponent<ChapterBackdrop>();
        Set(backdrop, "rig", rig);
        Set(backdrop, "catalog", catalog);
        Set(backdrop, "outcast", ship);
        Set(backdrop, "stars", sky[0]);
        backdrop.ConfigureAtmospheres(atmosphericSpans.ToArray());
        EditorUtility.SetDirty(backdrop);
        return backdrop;
    }

    Transform[] BuildSky(Transform parent, string id, Color glow, bool planet, float width = 160)
    {
        bool terrestrial = id is "tierra" or "regreso";
        bool stratosphere = id == "orbita";
        bool atmospheric = terrestrial || stratosphere;
        bool occupied = id is "k17" or "nox" or "ader" or "ciudadela";
        bool industrial = id is "vesper" or "k17" or "ader";
        bool citadel = id == "ciudadela";
        var far = Group(parent, "Firmamento lejano", Vector3.zero);
        var middle = Group(parent, "Siluetas de horizonte", Vector3.zero);
        int seed = id.Aggregate(734, (a, c) => a * 13 + c);
        var random = new Random(seed);
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        int farQueue = atmospheric ? 3000 : 0;
        int terrainQueue = atmospheric ? 3020 : 0;
        Color dark = new(.022f,.026f,.044f);
        Color rimTint = terrestrial ? new(.46f,.41f,.34f) : glow;
        Color profile = terrestrial ? id == "regreso" ? new(.26f,.30f,.24f) : new(.26f,.24f,.21f)
            : Color.Lerp(dark, rimTint, citadel ? .15f : .23f);
        var star = Unlit("Estrella", new Color(.56f,.70f,.83f), farQueue);
        var dimStar = Unlit("Estrella lejana", new Color(.23f,.31f,.42f), farQueue);
        var haze = Unlit($"{id}-nebulosa", Color.Lerp(dark, glow, .055f));
        var hazeLight = Unlit($"{id}-niebla", Color.Lerp(dark, glow, .088f));
        var silhouette = Unlit($"{id}-sombra", profile, terrainQueue);
        var rim = Unlit($"{id}-perfil", Color.Lerp(profile, rimTint, terrestrial ? .48f : .28f), terrainQueue);
        var farBoxes = new List<(Material, Vector3, Vector3)>();
        for (int i = 0; !atmospheric && i < 32; i++)
        {
            float x = i * width / 28 - width * .39f;
            float y = -17 + i * .73f + Range(-5, 5);
            farBoxes.Add((i % 4 == 0 ? hazeLight : haze, new(x, y, 67 + i % 4), new(Range(8,19),Range(.7f,3.5f),.1f)));
        }
        for (int i = 0; i < 245; i++)
        {
            float size = i % 16 == 0 ? .18f : Range(.065f,.13f);
            farBoxes.Add((i % 8 == 0 ? star : dimStar, new(Range(-.67f * width, .94f * width),Range(-31,64),Range(45,60)),
                new(size * (i % 23 == 0 ? 1.8f : 1), size,.1f)));
        }
        if (!terrestrial && (planet || stratosphere || id == "huida"))
        {
            Vector3 center = id switch
            {
                "diorama" => new(10.1f, -5.4f, 58),
                "orbita" => new(30, 1.5f, 58),
                "huida" => new(51, -15, 58),
                _ => new(29, -9, 58)
            };
            float diameter = id == "diorama" ? 7.8f : stratosphere ? 36 : id == "huida" ? 26 : 12;
            Color planetHue = stratosphere || id == "huida" ? new(.21f,.40f,.58f) : glow;
            Planet(farBoxes, id, planetHue, center, diameter, farQueue);
        }
        Batch(far, "Estrellas y limbo", $"{id}-firmamento", farBoxes);

        var nearBoxes = new List<(Material, Vector3, Vector3)>();
        if (terrestrial || stratosphere)
        {
            for (int i = 0; i < 44; i++)
            {
                float x = i * width / 25 - width * .63f;
                float z = 19 + i % 3 * 3;
                float baseY = -14 - (z - 19) * .22f;
                float h = 7 + Mathf.PerlinNoise(i * .27f, 3.1f) * 8;
                nearBoxes.Add((rim, new(x,baseY+h*.5f,z), new(Range(6,9),h,3.2f)));
                nearBoxes.Add((silhouette, new(x+1,baseY+h*.32f,z-5), new(Range(6,9),h*.71f,2.5f)));
            }
            if (id == "tierra")
                for (int i = 0; i < 30; i++)
                {
                    float x = -37 + i * 3.7f, z = 13 + i % 4 * 1.25f;
                    float w = Range(1.9f,3.3f), h = Range(2.4f,8.6f);
                    nearBoxes.Add((silhouette, new(x,-8+h*.5f,z), new(w,h,1.6f)));
                    if (i % 3 != 1)
                        nearBoxes.Add((silhouette, new(x-w*.35f,-8+h+.63f,z), new(w*.3f,1.3f,1.7f)));
                }
        }
        else if (industrial || occupied)
        {
            var lamps = Unlit($"{id}-luces remotas", occupied ? new(.31f,.16f,.40f) : new(.40f,.37f,.27f));
            float stride = citadel ? 25 : occupied ? 15 : 13;
            for (int i = -2; i < 11; i++)
            {
                float x = i * stride, z = 18 + Mathf.Abs(i % 3) * 3;
                float top = citadel ? 12 + Mathf.Abs(i % 4) * 4 : occupied ? 4 + Mathf.Abs(i % 3) * 2 : -1 + Mathf.Abs(i % 3);
                float w = citadel ? 17 : occupied ? 7 : 8;
                nearBoxes.Add((silhouette,new(x,top*.5f-5,z),new(w,top+10,2.6f)));
                if (occupied)
                {
                    nearBoxes.Add((rim,new(x,top-5,z-1.5f),new(w*.48f,top+4,1.1f)));
                    nearBoxes.Add((rim,new(x,top+2,z),new(w*.44f,4,2.4f)));
                    nearBoxes.Add((lamps,new(x,top-4,z-2.12f),new(citadel ? .28f : .15f,top*.5f+2,.1f)));
                }
                else
                {
                    nearBoxes.Add((rim,new(x,top-.35f,z-1.4f),new(w+.6f,.45f,1)));
                    nearBoxes.Add((silhouette,new(x+stride*.5f,top-2.5f,z),new(stride,1.65f,2)));
                    for (int j = -2; j <= 2; j++)
                        nearBoxes.Add((lamps,new(x+j*1.2f,top-1.35f,z-1.4f),new(.49f,.15f,.1f)));
                }
            }
        }
        else
        {
            for (int i = 0; i < 25; i++)
            {
                float x = i * width / 21 - width * .42f, y = Range(-15,-7), h = Range(1.3f,6.3f);
                nearBoxes.Add((silhouette, new(x,y,24+i%3*4), new(Range(4,10),h,3.1f)));
                nearBoxes.Add((rim, new(x,y+h*.44f,22+i%3*4), new(Range(1.7f,4.8f),.4f,1f)));
            }
        }
        Batch(middle, "Horizonte escalonado", $"{id}-horizonte", nearBoxes);
        if (!atmospheric) return new[] { far, middle };

        var air = Group(parent, "Banco de nubes y polvo suspendido", Vector3.zero);
        var highCloud = Unlit("Nube alta", new Color(.47f,.56f,.62f,.39f), 3010);
        Color lowTint = id == "regreso" ? new(.72f,.63f,.46f,.25f) : new(.66f,.57f,.44f,.31f);
        var lowCloud = Unlit($"{id}-polvo atmosférico", stratosphere ? new(.30f,.43f,.58f,.3f) : lowTint, 3010);
        var airBoxes = new List<(Material, Vector3, Vector3)>();
        float cloudFloor = stratosphere ? 6 : -9;
        for (int i = 0; i < 19; i++)
        {
            float x = -94 + i * 12.6f, y = cloudFloor + Range(-4, 7);
            float w = Range(9,22), h = Range(.38f,2.05f);
            airBoxes.Add((lowCloud, new(x,y,47), new(w,h,.1f)));
            airBoxes.Add((highCloud, new(x+Range(-2,4),y+h*.6f,47.2f), new(w*.62f,h*.46f,.1f)));
        }
        for (int i = 0; i < 13; i++)
            airBoxes.Add((highCloud, new(-87 + i * 18,cloudFloor+Range(12,27),50), new(Range(8,16),Range(.15f,.55f),.1f)));
        Batch(air, "Nubes en estratos", $"{id}-atmosfera", airBoxes);
        return new[] { far, middle, air };
    }

    Material EarthConcrete => Paint("Tierra - concreto viejo", new(.42f,.39f,.34f));
    Material EarthAsphalt => Paint("Tierra - asfalto cubierto de polvo", new(.27f,.25f,.22f));
    Material EarthLamp => Paint("Tierra - vidrio de lámpara", new(.74f,.60f,.39f));

    Transform EarthRock(Transform t, string name, Vector3 position, float size)
    {
        var rock = Model(t, name, "Roca_Estratificada", position, size);
        var lower = Paint("Tierra - piedra húmeda", new(.25f,.24f,.20f));
        var upper = Paint("Tierra - roca sedimentaria", new(.33f,.30f,.23f));
        var sediment = EarthConcrete;
        foreach (var renderer in rock.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material => material?.name switch
            {
                "VX_Ob_Basalt" or "VX_Ob_Metal" => lower,
                "VX_Ob_Dust" or "VX_Ob_Ivory" => sediment,
                _ => upper
            }).ToArray();
        return rock;
    }

    // Misma huella que Deck, incluido el nombre de collider que busca ReturnBridges.
    Collider EarthDeck(Transform t, float a, float b, float y)
    {
        var surface = EarthConcrete;
        var asphalt = EarthAsphalt;
        float mid = (a + b) * .5f, width = b - a;
        var floor = Cube(t, "Chapa de cubierta", new(mid,y-.33f,-2.35f), new(width,.66f,12.1f), surface, true);
        Cube(t, "Asfalto erosionado", new(mid,y+.003f,-4.1f), new(width,.012f,6.3f), asphalt);
        for (float x = a + 1.9f; x < b - .45f; x += 3.7f)
        {
            Cube(t, "Junta de dilatación", new(x,y+.013f,-2.4f), new(.048f,.011f,11.85f), asphalt);
            Cube(t, "Fractura de losa", new(x+.34f,y-.25f,-8.43f), new(.57f,.43f,.14f), asphalt);
            Cube(t, "Grava de borde", new(x+.72f,y+.02f,-7.38f), new(.26f,.04f,.55f), surface);
        }
        return floor.GetComponent<Collider>();
    }

    // Revestimiento sin colisiones, gatillos ni textos. fromX/toX son coordenadas locales.
    void DressZone(ChapterLocation zone, float fromX, float toX)
    {
        if (toX <= fromX) throw new System.ArgumentException($"Frente artístico vacío: {zone.id}");
        var set = Group(zone.transform, "Arquitectura y entorno voxel", Vector3.zero);
        switch (zone.id)
        {
            case "tierra": EarthStreets(set, fromX, toX, false); break;
            case "regreso": EarthStreets(set, fromX, toX, true); break;
            case "orbita":
            case "vesper": IndustrialModules(set, fromX, toX, false); break;
            case "k17": IndustrialModules(set, fromX, toX, true); break;
            case "nox":
            case "ader":
            case "ciudadela": PenitentStructures(set, fromX, toX, zone.id); break;
        }
    }

    void EarthStreets(Transform set, float from, float to, bool returning)
    {
        var concrete = EarthConcrete;
        var cracks = EarthAsphalt;
        var bulb = EarthLamp;
        float span = to - from;
        for (float x = from + 1; x < to; x += 7.7f)
        {
            int cell = Mathf.RoundToInt((x - from) / 7.7f);
            var rock = EarthRock(set, "Roca y grava erosionadas",
                new(x, -.85f, 6.7f + cell % 2 * 1.1f), 2.8f + cell % 3 * .75f);
            rock.localRotation = Quaternion.Euler(4 * cell, cell * 32, 0);
            if (returning && cell % 3 != 2)
            {
                var scrub = Paint("Tierra - matorral seco", new(.34f,.35f,.23f));
                for (int j = 0; j < 5; j++)
                    Cube(set, "Herbazal", new(x-.95f+j*.39f,.10f+.042f*j,4.12f+j%2*.24f),
                        new(.13f,.24f+.095f*(j%3),.13f), scrub);
                continue;
            }
            var bay = Group(set, "Muro de concreto agrietado", new(x,0,4.6f));
            float top = cell % 3 == 1 ? 2.1f : 3.8f;
            Cube(bay, "Machón", new(-1.25f,top*.5f,0), new(.83f,top,.76f), concrete);
            Cube(bay, "Antepecho quebrado", new(.37f,.68f,.14f), new(3.48f,1.36f,.73f), concrete);
            Cube(bay, "Hueco de acero corrugado", new(.83f,1.54f,.36f), new(2.5f,1.65f,.16f), cracks);
            for (int j = 0; j < 5; j++)
                Cube(bay, "Corruga irregular", new(-.14f+j*.48f,1.52f,.21f), new(.12f,1.46f-(j%3)*.24f,.18f), rust);
            if (cell % 3 != 1)
            {
                Cube(bay, "Dintel de concreto fracturado", new(-.05f,3.59f,0), new(2.85f,.47f,.85f), concrete);
                for (int j = 0; j < 2; j++)
                {
                    var bar = Cube(bay, "Armado expuesto", new(1.58f,3.51f+j*.22f,.15f), new(.8f,.055f,.07f), rust);
                    bar.transform.localRotation = Quaternion.Euler(0,0,j * 23 - 7);
                }
            }
            Cube(bay, "Losa desprendida", new(.15f,.16f,-1.25f), new(1.42f,.32f,.7f), concrete)
                .transform.localRotation = Quaternion.Euler(5,31 + cell * 12,4);
        }
        for (int i = 0; i < 2; i++)
        {
            float x = from + span * (i == 0 ? .19f : .68f);
            var post = Group(set, "Farola reaprovechada", new(x,0,3.12f));
            Cube(post, "Tubo oxidado", new(0,1.67f,0), new(.13f,3.34f,.16f), rust);
            Cube(post, "Brazo de farola", new(.43f,3.29f,-.06f), new(.93f,.13f,.15f), rust);
            Cube(post, "Pantalla metálica", new(.83f,3.22f,-.15f), new(.44f,.16f,.36f), cracks);
            Cube(post, "Vidrio cálido", new(.83f,3.13f,-.16f), new(.30f,.055f,.24f), bulb);
            LightAt(post, new(.83f,2.97f,-.45f), new Color(1,.77f,.48f), 3.7f, 4.1f);
        }
        var dust = returning ? Unlit("Polvo de la ladera", new(.57f,.49f,.34f))
            : Unlit("Polvo del distrito", new(.50f,.43f,.32f));
        Dust(set, new Vector3(span, 2.4f, 8), dust, returning ? 4 : 12, new((from+to)*.5f, 1.2f, -.6f));
    }

    void IndustrialModules(Transform set, float from, float to, bool occupied)
    {
        var workLight = Paint("Órbita - blanco de trabajo", new(.58f,.64f,.62f), .34f);
        for (float x = from + 2; x < to; x += 11.2f)
        {
            int i = Mathf.RoundToInt((x - from) / 11.2f);
            float y = 5.4f + (i % 2) * .68f;
            var bay = Group(set, "Módulo de servicio prefabricado", new(x,y,4.5f));
            Cube(bay, "Cassette de conductos", Vector3.zero, new(7.9f,1.36f,1.75f), trim);
            Cube(bay, "Revestimiento reemplazable", new(-.6f,.11f,-.94f), new(5.84f,.91f,.28f), steel);
            Cube(bay, "Costilla de soporte", new(-3.48f,-.57f,-.14f), new(.62f,2.45f,2.35f), steel);
            Cube(bay, "Costilla de soporte", new(3.49f,-.57f,-.14f), new(.62f,2.45f,2.35f), steel);
            Cube(bay, "Tubo exterior", new(.16f,.79f,0), new(9.2f,.19f,.42f), rust);
            for (int j = 0; j < 4; j++)
                Cube(bay, "Rejilla", new(-1.9f + j * .74f,.11f,-1.12f), new(.52f,.26f,.13f), trim);
            Cube(bay, "Luminaria embutida", new(1.15f,-.57f,-.99f), new(1.44f,.10f,.13f), occupied ? amber : workLight);
            if (occupied && i % 2 == 1)
            {
                var clamp = Group(bay, "Injerto penitente sobre acero humano", new(2.73f,-.65f,-.94f));
                Cube(clamp,"Carcasa de basalto",new(0,.04f,0),new(1.17f,2.95f,.8f),basalt);
                Cube(clamp,"Mordaza",new(.23f,-1.36f,-.18f),new(.99f,.72f,.81f),ash);
                Cube(clamp,"Corte de energía",new(-.11f,-.12f,-.42f),new(.18f,1.79f,.08f),violet);
                LightAt(clamp,new(0,-1.2f,-.8f),new Color(.66f,.30f,.88f),2.4f,4.6f);
            }
        }
    }

    void PenitentStructures(Transform set, float from, float to, string id)
    {
        bool citadel = id == "ciudadela";
        bool blockade = id == "nox";
        var obsidian = Paint("Penitentes - obsidiana mate", new(.071f,.058f,.094f));
        var bevel = Paint("Penitentes - canto mineral", new(.17f,.117f,.20f));
        float span = to - from;
        int count = citadel ? 5 : 4;
        for (int i = 0; i < count; i++)
        {
            float step = (i + .5f) / count;
            float x = from + step * span, z = blockade ? 10.5f : 7.8f;
            float h = citadel ? 9 + step * 10 : blockade ? 13 + i % 2 * 3 : 6 + step * 5;
            float w = citadel ? 4.8f + step * 3 : 3.4f;
            var pylon = Group(set, "Contrafuerte escalonado", new(x,-1.4f,z));
            for (int tier = 0; tier < 4; tier++)
            {
                float breadth = w * (1 - tier * .13f);
                float y = h * (tier + .5f) / 4;
                float bend = tier * (i % 2 == 0 ? .42f : -.42f);
                Cube(pylon,"Bloque monolítico",new(bend,y,tier*.34f),new(breadth,h*.251f,3.25f),obsidian);
                Cube(pylon,"Nervio tallado",new(bend+.25f,y,-1.82f+tier*.34f),new(breadth*.40f,h*.25f,.63f),bevel);
                if (tier is 1 or 2)
                    Cube(pylon,"Veta activa",new(bend+.43f,y,-2.2f+tier*.34f),new(citadel ? .19f : .095f,h*.21f,.13f),violet);
            }
            if (citadel)
                Cube(pylon,"Entablamento suspendido",new(0,h*.57f,2.16f),new(span/count*.94f,2.35f,2.44f),obsidian);
            if (i % 2 == 1 || citadel && i == 4)
                LightAt(pylon, new(.26f,h*.42f,-3.3f), new Color(.62f,.26f,.89f), citadel ? 5.5f : 2.8f, citadel ? 12 : 7.5f);
        }
    }

    void Planet(List<(Material, Vector3, Vector3)> boxes, string id, Color color, Vector3 center, float diameter, int queue)
    {
        Color shade = new(.045f,.076f,.14f);
        var dark = Unlit($"{id}-cara oscura", Color.Lerp(shade, color, .38f), queue);
        var light = Unlit($"{id}-cara visible", Color.Lerp(shade, color, .74f), queue);
        var edge = Unlit($"{id}-limbo", Color.Lerp(color, new Color(.66f,.79f,.94f), .3f), queue);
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

    Material Unlit(string name, Color color, int transparentQueue = 0)
    {
        if (transparentQueue > 0) name += " - velo";
        string path = $"{ArtPath}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && existing.color == color &&
            (transparentQueue == 0 || existing.renderQueue == transparentQueue)) return existing;
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = color };
        if (transparentQueue > 0)
        {
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetShaderPassEnabled("DepthOnly", false);
            material.renderQueue = transparentQueue;
        }
        return Save(material, path);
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
