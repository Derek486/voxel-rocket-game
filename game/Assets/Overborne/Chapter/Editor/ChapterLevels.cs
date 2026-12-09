using UnityEngine;
using static PlaygroundFactory;

internal sealed partial class ChapterBuilder
{
    void Orbit(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        for (int i = 0; i < 4; i++)
        {
            float x = i * 9 - 9;
            Cube(t, "Baliza de la red anterior", new Vector3(x, 5 + i * 1.7f, 1.6f), new Vector3(.22f,.32f,.12f), cyan);
        }
        Model(t, "Velas de comunicaciones", "Satelite_Chatarra", new Vector3(12, 4, 9), 5.4f);
        Model(t, "Reflector fuera de servicio", "Satelite_Chatarra", new Vector3(-25, 12, 13), 3.1f);
        Supply(zone, "archivo", "fuel", 2, 0, 1);
        TradingStations.OrbitCache(t, steel, amber);
    }

    void Vesper(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        Deck(t, 5, 21, 0);
        Deck(t, 23.2f, 35, .6f);
        Deck(t, 36.9f, 52, 1.35f);
        Deck(t, 54, 70, 1.35f);
        Bulkheads(t, 4, 69, 8, 5.1f, trim, cyan);
        Model(t, "Antena de aduanas", "Satelite_Chatarra", new Vector3(1.2f, -.3f, 17), 8.5f);
        for (int i = 0; i < 5; i++)
        {
            float x = 9 + i * 12.1f;
            Cube(t, "Registro técnico del mamparo", new Vector3(x, 1.38f, 2.72f), new Vector3(2.8f, 1.15f, .16f), i % 2 == 0 ? steel : rust);
            for (int bar = 0; bar < 3; bar++)
                Cube(t, "Lama del respiradero", new Vector3(x, 1.11f + bar * .22f, 2.58f), new Vector3(1.9f, .075f, .24f), trim);
        }
        Crates(t, (8, 0), (19, 0), (30, .6f), (48, 1.35f), (58, 1.35f));
        Rail(t, 12, 22.5f, -8, 0, trim);
        Rail(t, 40, 51, -8, 1.35f, trim);
        Sign(t, "V E S P E R   /   ADUANA ORBITAL", 8, 3.3f, 2.68f, cyan);
        Sign(t, "CUBIERTA DE CARGA     →", 39, 3.8f, 2.68f, cyan);
        TradingStations.Vesper(t, steel, trim, cyan, amber);
        Supply(zone, "salvamento", "scrap", 24, 10, 0);
        Supply(zone, "repuesto", "repair", 2, 14, 0);
        Supply(zone, "suministros", "medkit", 2, 17.5f, 0);
        Supply(zone, "recarga", "fuel", 2, 24.5f, .6f);
        Supply(zone, "escáner", "scanner", 1, 32, .6f);
        Checkpoint(t, 39, 1.35f);
        Supply(zone, "circuitos", "electronics", 8, 44, 1.35f);
        Supply(zone, "calibración", "ore", 7, 56, 1.35f);
        Supply(zone, "consola", "basalt", 8, 63, 1.35f);
        Relay(zone, 67, 1.35f, "VESPER · Para cruzar el Umbral, triangule dos ecos de la red exterior. El registro local está incompleto.");
    }

    void Kael(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -13, 0);
        StoneShelf(t, -4, 16, 0, basalt);
        TradingStations.Kael(t);
        StoneShelf(t, 18, 30, .65f, ash);
        StoneShelf(t, 32, 46, 1.4f, basalt);
        StoneShelf(t, 48, 62, 1.4f, ash);
        var positions = new[]
        {
            new Vector3(-27,7,0), new Vector3(-21,14,4), new Vector3(-8,16,0), new Vector3(6,14,1),
            new Vector3(14,8,1), new Vector3(25,17,5), new Vector3(34,12,1), new Vector3(48,18,3),
            new Vector3(53,7,4), new Vector3(63,11,0), new Vector3(76,1,6), new Vector3(-34,-2,10)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var rock = Model(t, "Fragmento del cinturón", "Asteroide_Mineral", positions[i], 3.2f + i % 4);
            rock.localRotation = Quaternion.Euler(13 * i, 24 * i, 32 * i);
            if (i % 2 == 0) rock.gameObject.AddComponent<BoxCollider>().size = new Vector3(.65f,.65f,.63f);
        }
        var deposit = Group(t, "Veta suspendida", new Vector3(-1, 8, 0));
        var body = Group(deposit, "Veta sin fracturar", Vector3.zero);
        Cube(body, "Corte expuesto", new Vector3(0, .31f, 0), new Vector3(1.55f, 2.28f, 1.5f), basalt, true);
        Model(body, "Cristales expuestos", "Asteroide_Mineral", new Vector3(0, -.66f, -.29f), 1.9f);
        Cube(body, "Grieta luminosa", new Vector3(-.31f, .52f, -.77f), new Vector3(.17f, 1.48f, .13f), amber);
        LightAt(body, new Vector3(-1.1f, .1f, -.85f), new Color(1,.61f,.31f), 4, 5);
        var fall = Group(deposit, "Mineral desprendido", new Vector3(0, -8, 0));
        Supply(zone, "veta", "ore", 18, 3, 0, Walkway, fall);
        fall.gameObject.SetActive(false);
        var depositAction = deposit.gameObject.AddComponent<ChapterDeposit>();
        Set(depositAction, "chapter", session);
        Set(depositAction, "depositId", "kael-veta");
        Set(depositAction, "vein", body.gameObject);
        Set(depositAction, "minerals", fall.gameObject);

        Hazard(t, "Nube de fragmentos", new Vector3(19, 7.4f, 0), new Vector3(5.7f, 2.3f, 3.4f), amber, false, 11);
        Supply(zone, "escombro", "scrap", 16, -4, 0);
        Supply(zone, "roca", "basalt", 16, 12, 0);
        Supply(zone, "almacén-minero", "fuel", 2, 23, .65f);
        Supply(zone, "equipamiento", "repair", 1, 27, .65f);
        Checkpoint(t, 33, 1.4f);
        Supply(zone, "carga-abandonada", "electronics", 7, 42, 1.4f);
        Supply(zone, "almacén", "ore", 6, 53, 1.4f);
        Sign(t, "KAEL   /   REFUGIO MINERO 07", 57, 3.15f, 1.7f, amber);
        Relay(zone, 60, 1.4f, "REGISTRO MINERO · La carga automática partió hacia Vesper. Los depósitos se pueden abrir con un pulso de casco.");
    }

    void Neral(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        StoneShelf(t, 4, 18, 0, ash);
        StoneShelf(t, 20, 31, .65f, ash);
        StoneShelf(t, 33, 48, 1.35f, ash);
        StoneShelf(t, 50, 66, 2, ash);
        StoneShelf(t, 68.25f, 90, 2.65f, ash);
        for (int i = 0; i < 9; i++)
        {
            Model(t, "Basalto erosionado", "Roca_Estratificada", new Vector3(7 + i * 9.7f, -.7f + i * .35f, 4 + i % 2), 6 + i % 3);
            if (i % 2 == 1) Model(t, "Ruina de señal", "Columna_Fragmentada", new Vector3(6 + i * 10, .2f + i * .26f, 2.2f), 3.5f);
        }
        Arch(t, 76, 2.65f, amber, false);
        Arch(t, 88, 2.65f, amber, false);
        Supply(zone, "casco-caído", "scrap", 14, 8, 0);
        Supply(zone, "botiquín", "medkit", 2, 23, .65f);
        Supply(zone, "muestra", "basalt", 16, 37, 1.35f);
        Checkpoint(t, 51, 2);
        Supply(zone, "estación", "fuel", 2, 53, 2);
        Supply(zone, "circuito", "electronics", 8, 69.6f, 2.65f);
        Enemy(zone, "vigía-inferior", "Penitent_Watcher", 14, 0, EnemyRank.Unit);
        Enemy(zone, "vigía-terraza", "Penitent_Watcher", 27, .65f, EnemyRank.Veteran);
        Enemy(zone, "flagelante", "Penitent_Flagellant", 44, 1.35f, EnemyRank.Unit);
        Enemy(zone, "vigía-observatorio", "Penitent_Watcher", 62, 2, EnemyRank.Unit);
        Enemy(zone, "flotante", "Floating_Sentinel", 80, 2.65f, EnemyRank.Unit);
        Relay(zone, 87, 2.65f, "ECO DE NERAL · En coordenadas de Nox, la orden «resguardar a los nuestros» sigue activa. ¿Quiénes eran los suyos?", true);
    }

    void K17(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        Deck(t, 5, 18, 0);
        Deck(t, 20.2f, 34, .45f);
        Deck(t, 36.4f, 47, .45f);
        Deck(t, 48.5f, 64, 1.2f);
        Deck(t, 66.2f, 89, 1.2f);
        Bulkheads(t, 5, 90, 7.4f, 5.5f, rust, amber);
        for (int i = 0; i < 9; i++)
            Cube(t, "Conducto de emergencia", new Vector3(7 + i * 9.7f, 2.4f + .4f * (i % 2), 2.05f),
                new Vector3(10, .23f, .4f), i % 3 == 0 ? amber : rust);
        Crates(t, (12, 0), (22, .45f), (39, .45f), (54, 1.2f), (68, 1.2f), (84, 1.2f));
        Sign(t, "K–17   //   EVACUACIÓN", 12, 3.15f, 2.65f, amber);
        Sign(t, "ARCHIVO DE INCIDENTES   →", 69, 3.45f, 2.65f, amber);
        Hazard(t, "Cables en arco", new Vector3(30, .85f, -4), new Vector3(2.9f, .65f, 4.2f), amber, true, 20);
        Hazard(t, "Fuga de reactor", new Vector3(60, 1.6f, -4), new Vector3(2.15f, .55f, 4.3f), amber, true, 20);
        Supply(zone, "placas", "scrap", 22, 9, 0);
        Supply(zone, "torno", "electronics", 13, 23, .45f);
        Supply(zone, "enfermería", "medkit", 2, 40, .45f);
        Checkpoint(t, 50.3f, 1.2f);
        Supply(zone, "reserva", "fuel", 2, 52, 1.2f);
        Supply(zone, "resguardo", "repair", 2, 70, 1.2f);
        Supply(zone, "reactor", "ore", 9, 78, 1.2f);
        Enemy(zone, "patrulla", "Penitent_Flagellant", 15, 0, EnemyRank.Unit);
        Enemy(zone, "incensario", "Penitent_Censer", 29, .45f, EnemyRank.Unit);
        Enemy(zone, "apoyo", "Penitent_Watcher", 31.5f, .45f, EnemyRank.Veteran, -2.5f);
        Enemy(zone, "mártir", "Mechanical_Martyr", 58, 1.2f, EnemyRank.Unit);
        Enemy(zone, "flotante", "Floating_Sentinel", 79, 1.2f, EnemyRank.Veteran);
        Relay(zone, 86, 1.2f, "ARCHIVO K-17 · No aprendieron nuestras órdenes. Las reconocieron. La autorización de Nox es anterior a la colonia.", true);
    }

    void Eryon(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        StoneShelf(t, 4, 18, 0, basalt);
        StoneShelf(t, 20.1f, 31, .55f, basalt);
        StoneShelf(t, 33.1f, 50, 1.25f, basalt);
        StoneShelf(t, 52.4f, 66, 1.85f, basalt);
        StoneShelf(t, 68.4f, 91, 2.5f, basalt);
        for (int i = 0; i < 8; i++)
        {
            float x = 8 + i * 11;
            Model(t, "Geoda axial", "Cristales_Voxel", new Vector3(x, .31f * i, 3.5f), 3.5f + i % 3);
            Arch(t, x + 3, .35f * i, emerald, false);
        }
        Hazard(t, "Descarga de la geoda", new Vector3(15, .43f, -4), new Vector3(2, .64f, 4.2f), emerald, true, 22);
        Hazard(t, "Emisión del santuario", new Vector3(43, 1.66f, -3.1f), new Vector3(3.6f, .65f, 6), emerald, true, 22);
        Hazard(t, "Emisión del archivo", new Vector3(77, 2.96f, -4.1f), new Vector3(4, .69f, 5.2f), emerald, true, 22);
        Supply(zone, "cartucho", "fuel", 2, 10, 0);
        Supply(zone, "geoda", "ore", 13, 24, .55f);
        Supply(zone, "enclave", "crystal", 5, 37, 1.25f);
        Checkpoint(t, 54.5f, 1.85f);
        Supply(zone, "restos", "scrap", 12, 59, 1.85f);
        Supply(zone, "veta-antigua", "crystal", 7, 81, 2.5f);
        Enemy(zone, "custodio", "Floating_Sentinel", 29, .55f, EnemyRank.Unit);
        Enemy(zone, "flagelante", "Penitent_Flagellant", 85, 2.5f, EnemyRank.Veteran);
        Relay(zone, 89, 2.5f, "ARCHIVO ERYON · «Penitencia» no era un castigo. Era el nombre del pacto que mantenía cerrada la ruta de Nox.", true);
    }

    void Nox(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        Deck(t, 5, 17, 0);
        StoneShelf(t, 19.2f, 29, .6f, basalt);
        StoneShelf(t, 31.3f, 46, 1.25f, basalt);
        StoneShelf(t, 48.5f, 61, 1.95f, basalt);
        Deck(t, 63, 96, 2.6f);
        for (int i = 0; i < 7; i++)
            Arch(t, 12 + 12.5f * i, i * .44f, violet, i is 4 or 6);
        Rail(t, 68, 78, -8, 2.6f, trim);
        Rail(t, 86, 97, -8, 2.6f, trim);
        Model(t, "Borde del Umbral", "Portal_Ascenso", new Vector3(90, 2.5f, 3.4f), 5.7f);
        Hazard(t, "Frente iónico de entrada", new Vector3(16, 6, .2f), new Vector3(5.6f, 3.2f, 3.8f), violet, true, 14);
        Hazard(t, "Pulso del puente", new Vector3(39, 1.63f, -3.8f), new Vector3(2.1f, .55f, 4.1f), violet, true, 20);
        Supply(zone, "reserva", "fuel", 2, 4, 0);
        Supply(zone, "sellador", "repair", 1, 8, 0);
        Supply(zone, "enfermería", "medkit", 3, 26, .6f);
        Enemy(zone, "vigía-del-dique", "Penitent_Watcher", 14, 0, EnemyRank.Veteran);
        Enemy(zone, "flotante-del-puente", "Floating_Sentinel", 38, 1.25f, EnemyRank.Veteran);
        Enemy(zone, "mártir-del-portal", "Mechanical_Martyr", 58, 1.95f, EnemyRank.Veteran);
        Checkpoint(t, 66, 2.6f);
        Supply(zone, "última-guardia", "medkit", 2, 67.55f, 2.6f);
        Enemy(zone, "flagelante-de-guardia", "Penitent_Flagellant", 77, 2.6f, EnemyRank.Veteran);
        Enemy(zone, "incensario-de-guardia", "Penitent_Censer", 81.5f, 2.6f, EnemyRank.Unit, -2.5f);
        Enemy(zone, "arconte", "Penitent_Archon", 86.2f, 2.6f, EnemyRank.Commander);
        Relay(zone, 93, 2.6f, "", final: true);
    }

    void Supply(ChapterLocation zone, string id, string item, int amount, float x, float y, float z = Walkway, Transform parent = null)
    {
        var resource = resources[item];
        var pickup = Group(parent ?? zone.transform, resource.nombre, zone.transform.position + new Vector3(x, y + .58f, z) -
            (parent ?? zone.transform).position);
        Trigger(pickup, new Vector3(1.2f, 1.35f, 1.2f));
        var action = pickup.gameObject.AddComponent<ResourcePickup>();
        Set(action, "resource", resource);
        Set(action, "amount", amount);
        Set(action, "saveId", $"{zone.id}-{id}");
        var visual = Group(pickup, "Suministro", Vector3.down * .58f);
        switch (item)
        {
            case "ore": Model(visual, "Mineral", "Asteroide_Mineral", Vector3.zero, .8f); break;
            case "scrap": Model(visual, "Chatarra", "Satelite_Chatarra", Vector3.zero, .82f); break;
            case "basalt": Model(visual, "Basalto", "Roca_Estratificada", Vector3.zero, .78f); break;
            case "crystal": Model(visual, "Cristales", "Cristales_Voxel", Vector3.zero, .94f); break;
            case "medkit":
            case "scanner":
                Instance(Load<GameObject>($"Gameplay/Content/Inventario/{resource.nombre}.prefab"), visual, resource.nombre, Vector3.zero);
                break;
            default:
                bool fuel = item == "fuel";
                Cube(visual, "Contenedor", new Vector3(0,.3f,0), new Vector3(.58f,fuel ? .64f : .46f,.52f), fuel ? amber : steel);
                Cube(visual, "Tapa", new Vector3(0,fuel ? .62f : .49f,0), new Vector3(.65f,.10f,.57f), ivory);
                Cube(visual, "Indicador", new Vector3(0,.31f,-.267f), new Vector3(.44f,.11f,.035f), fuel ? rust : item == "repair" ? emerald : cyan);
                break;
        }
        Cube(visual, "Marcador de recogida", new Vector3(0,.77f,0), new Vector3(.10f,.10f,.10f), cyan);
    }

    void Checkpoint(Transform t, float x, float y)
    {
        var checkpoint = Group(t, "Baliza de retorno", new Vector3(x, y + .05f, Walkway));
        Trigger(checkpoint, new Vector3(1.25f, 2.3f, 8), Vector3.up * .6f);
        var action = checkpoint.gameObject.AddComponent<GroundCheckpoint>();
        Set(action, "arrival", checkpoint);
        var indicator = Cube(checkpoint, "Luz de retorno", new Vector3(0,.12f,3.2f), new Vector3(.28f,.22f,.28f), amber);
        Set(action, "indicator", indicator.GetComponent<Renderer>());
        Set(action, "idle", amber);
        Set(action, "reached", cyan);
    }

    void Hazard(Transform t, string name, Vector3 point, Vector3 span, Material emission, bool pulsing, int damage)
    {
        var root = Group(t, name, point);
        Trigger(root, span);
        var effect = Cube(root, "Plano luminoso", Vector3.zero, new Vector3(span.x, .09f, span.z), emission);
        var hazard = root.gameObject.AddComponent<ChapterHazard>();
        Set(hazard, "pulsing", pulsing);
        Set(hazard, "damage", damage);
        Set(hazard, "warning", effect.GetComponent<Renderer>());
        Set(hazard, "glow", LightAt(root, Vector3.up, emission.color, 3, 5));
        if (!pulsing) Dust(root, span, emission, 10);
        else
        {
            for (int side = -1; side <= 1; side += 2)
                Cube(root, "Aislador", new Vector3(side * span.x * .49f, -.24f, 0), new Vector3(.13f,.08f,span.z), trim);
        }
    }

    void Dock(ChapterLocation zone, float x, float y)
    {
        var t = zone.transform;
        zone.landingDeck = Deck(t, x - 8.5f, x + 9, y);
        for (int i = 0; i < 7; i++)
        {
            Cube(t, "Guía de aproximación", new Vector3(x - 3.8f + i * 1.24f, y + .026f, -2.75f),
                new Vector3(.75f,.05f,.15f), cyan);
            Cube(t, "Marcador exterior", new Vector3(x - 3.8f + i * 1.24f, y + .025f, 2.34f), new Vector3(.75f,.05f,.13f), cyan);
        }
        Rail(t, x - 8, x + 8.5f, -8.6f, y, trim);
        LightAt(t, new Vector3(x - 5.5f, y + 1.3f, -1.1f), Color.cyan, 4, 6);
        LightAt(t, new Vector3(x + 6, y + 1.3f, -1.1f), Color.cyan, 4, 6);
    }

    Collider Deck(Transform t, float a, float b, float y)
    {
        float x = (a + b) * .5f, width = b - a;
        var floor = Cube(t, "Chapa de cubierta", new Vector3(x, y - .33f, -2.35f), new Vector3(width,.66f,12.1f), deck, true);
        Cube(t, "Viga frontal", new Vector3(x,y - .46f,-8.44f), new Vector3(width,.36f,.25f), steel);
        Cube(t, "Costura de cubierta", new Vector3(x,y + .018f,-6.36f), new Vector3(width,.033f,.055f), trim);
        for (float rail = a + .65f; rail < b; rail += 2.65f)
            Cube(t, "Grapa amarilla", new Vector3(rail,y - .20f,-8.61f), new Vector3(.65f,.13f,.105f), amber);
        return floor.GetComponent<Collider>();
    }

    void StoneShelf(Transform t, float a, float b, float y, Material surface)
    {
        float x = (a + b) * .5f, width = b - a;
        Cube(t, "Terraza de roca", new Vector3(x,y - .67f,-2.95f), new Vector3(width,1.34f,11.5f), surface, true);
        Cube(t, "Manto quebrado", new Vector3(x - .3f,y - 2,-2.6f), new Vector3(width - 1.2f,2.1f,10.2f), basalt);
        for (int i = 0; i < Mathf.FloorToInt(width / 2.25f); i++)
            Cube(t, "Estrato fracturado", new Vector3(a + 1.5f + i * 2.25f,y - 1.15f - .38f * (i % 3),-8.72f + .3f * (i % 2)),
                new Vector3(2.15f,1.35f + .71f * (i % 3),.92f + .23f * (i % 2)), i % 3 == 0 ? ash : basalt);
    }

    void Rail(Transform t, float a, float b, float z, float y, Material metal)
    {
        Cube(t, "Pasamanos de borde", new Vector3((a+b)*.5f, y + .57f, z), new Vector3(b-a,.11f,.13f), metal);
        for (float x = a + .25f; x < b; x += 2.8f)
            Cube(t, "Poste de pasamanos", new Vector3(x, y + .29f, z), new Vector3(.12f,.58f,.12f), metal);
    }

    void Crates(Transform t, params (float X, float Floor)[] stacks)
    {
        foreach (var (x, floor) in stacks)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = floor + .37f + i * .74f;
                Cube(t, "Bulto de carga", new Vector3(x + i * .27f, y, .36f + i * .23f),
                    new Vector3(2.3f - i * .43f, .74f, 1.46f), i == 0 ? rust : trim, true);
            }
        }
    }

    void Bulkheads(Transform t, float start, float stop, float spacing, float ceiling, Material metal, Material signal)
    {
        Cube(t, "Cerramiento posterior", new Vector3((start+stop)*.5f,ceiling*.59f,3.28f), new Vector3(stop-start,ceiling,1.04f), steel);
        Cube(t, "Carril aéreo", new Vector3((start+stop)*.5f,ceiling,1.8f), new Vector3(stop-start,.32f,3.6f), metal);
        for (float x = start; x < stop; x += spacing)
        {
            Cube(t, "Nervio del mamparo", new Vector3(x,ceiling*.58f,2.53f), new Vector3(.42f,ceiling,.58f), metal);
            Cube(t, "Luminaria de pasillo", new Vector3(x + 1.25f,ceiling*.82f,2.59f), new Vector3(2.65f,.13f,.13f), signal);
            if (Mathf.RoundToInt((x - start) / spacing) % 2 == 0)
                LightAt(t, new Vector3(x + 1.25f,ceiling*.82f,1.3f), signal.color, 4, 8);
        }
    }

    void Sign(Transform t, string text, float x, float y, float z, Material signal)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var label = new PlaygroundFactory { Font = font }.Text(t, text, new Vector3(x, y, z - .17f), .43f, signal.color);
        label.fontStyle = FontStyle.Bold;
    }

    void Arch(Transform t, float x, float y, Material signal, bool immense)
    {
        float height = immense ? 11 : 6.5f;
        for (int i = 0; i < 5; i++)
        {
            float w = 3.1f - i * .42f;
            Cube(t, "Pilar monolítico", new Vector3(x + i * .37f,y + height * (i + .5f) / 5,2.7f + i * .18f),
                new Vector3(w,height / 5 + .03f,2.2f), i % 3 == 0 ? ash : basalt);
            Cube(t, "Inscripción encendida", new Vector3(x + i*.43f-.2f,y + height * (i + .53f) / 5,1.56f + i * .18f),
                new Vector3(w * .57f,.13f,.11f), signal);
        }
    }

    static Transform Model(Transform t, string name, string prefab, Vector3 p, float size)
    {
        var asset = Load<GameObject>($"Ambiente/Obstaculos/Prefabs/{prefab}.prefab");
        var model = Instance(asset, t, name, p).transform;
        model.localScale *= size / 2;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var obstacle in model.GetComponentsInChildren<RocketRouteObstacle>(true)) obstacle.enabled = false;
        return model;
    }
}
