using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static PlaygroundFactory;
using static ShipArtBuilder;

internal sealed class ShipBuilder
{
    const string CatalogPath = Art + "/Catalogo.asset";
    const string ShipPath = Art + "/Ship_Root.prefab";
    internal const float ParkedHeight = .88f;
    readonly PlaygroundFactory factory;
    readonly ResourceDefinition[] resources;
    public ShipUpgradeCatalog Catalog { get; }
    public GameObject PrefabAsset { get; }

    internal ShipBuilder(PlaygroundFactory factory, ResourceDefinition[] resources)
    {
        this.factory = factory;
        this.resources = resources;
        Catalog = AssetDatabase.LoadAssetAtPath<ShipUpgradeCatalog>(CatalogPath);
        PrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ShipPath);
        if (Catalog != null && PrefabAsset != null)
        {
            EnsureIcons(Catalog);
            var definitions = Catalog.Resources.Concat(resources).Distinct().ToArray();
            var backpacks = AssetDatabase.LoadAssetAtPath<BackpackCatalog>(PlaygroundBuilder.BackpackPath);
            if (definitions.Length != Catalog.Resources.Length || Catalog.Backpacks != backpacks)
            {
                Catalog.Resources = definitions;
                Catalog.Backpacks = backpacks;
                EditorUtility.SetDirty(Catalog);
            }
            return;
        }
        var art = new ShipArtBuilder(factory);
        var exterior = art.Exterior();
        Catalog = BuildCatalog(art, exterior);
        PrefabAsset = BuildPrefab(exterior, art.Pulse);
        var furniture = Group(null, "Interior de referencia", Vector3.zero);
        art.BuildCabinFurniture(furniture);
        UnityEngine.Object.DestroyImmediate(furniture.gameObject);
    }

    internal static void EnsureIcons(ShipUpgradeCatalog catalog)
    {
        if (catalog.Icons?.Length == ShipUpgradeCatalog.Categories.Length) return;
        catalog.Icons = Icons();
        EditorUtility.SetDirty(catalog);
    }

    static readonly string[,] PartNames =
    {
        { "Toberas recuperadas", "Impulso industrial", "Tren de propulsión dual", "Impulsor de plasma", "Motores penitentes" },
        { "Núcleo reciclado", "Cámara reforzada", "Reactor industrial", "Corona de alta capacidad", "Reactor de fase penitente" },
        { "Parche de desguace", "Placas remachadas", "Placas compuestas", "Escamas de asedio", "Aleación penitente" },
        { "Bodega interna", "Compartimento lateral", "Pañol industrial", "Bodega modular", "Celdas penitentes" },
        { "Pulso compacto", "Cañón reforzado", "Torretas gemelas", "Lanzas de plasma", "Emisores penitentes" }
    };

    static readonly string[,] PartDescriptions =
    {
        { "Dos toberas de chatarra con estabilizadores expuestos.", "Toberas industriales sobredimensionadas y carcasa de marfil.",
          "Dos pares de escapes dedicados a vuelo y maniobra.", "Tres cámaras de plasma con conductos de potencia.",
          "Cuatro cámaras híbridas: escape cian central y violeta exterior." },
        { "Núcleo bajo con testigos ámbar y conductos de bronce.", "Carcasa reforzada y nuevas celdas de reserva.",
          "Corona industrial con canalización cian.", "Corona ampliada y dos bornes exteriores de potencia.",
          "Canalización de energía magenta y aleación recuperada." },
        { "Reparaciones de emergencia con placas de procedencias distintas.", "Blindaje modular de marfil sobre una estructura de acero.",
          "Refuerzos entre paneles y cubiertas de material compuesto.", "Paneles más gruesos y sensores empotrados de impacto.",
          "Placas violetas de aleación penitente conservan los paneles de marfil." },
        { "Compuerta baja y bastidor básico para carga interna.", "Un contenedor naranja refuerza el almacenamiento lateral.",
          "Contenedores industriales externos y bastidor interior ampliado.", "Módulos apilados con cierres monitorizados.",
          "Celdas de alta densidad con cierres de fase magenta." },
        { "Emisor individual ligero para pruebas de pulso.", "Cañón largo con forro de bronce.",
          "Dos torretas compactas disparan alternadamente.", "Emisión de plasma con riel cian.",
          "Emisores dobles con conductos de fase penitente." }
    };

    // Rows: T1→T2, T2→T3, T3→T4, T4→T5. Columns: chatarra, componentes, mineral, basalto, cristal.
    static readonly int[,,] Costs =
    {
        { {20,8,5,0,0}, {34,14,10,4,0}, {55,21,18,8,3}, {82,33,27,12,7} },
        { {10,8,20,0,0}, {18,15,32,0,0}, {26,24,46,6,4}, {40,37,68,10,9} },
        { {30,0,0,15,0}, {44,5,0,24,0}, {65,10,5,35,3}, {92,18,9,48,8} },
        { {25,4,0,5,0}, {37,9,4,10,0}, {54,16,8,17,3}, {76,26,14,27,6} },
        { {15,12,8,0,0}, {24,19,14,0,0}, {34,30,23,5,4}, {51,45,35,8,9} }
    };

    static readonly ShipStats[][] TierStats =
    {
        new[]
        {
            Propulsion(18,10,270,1.5f,1.2f,9), Propulsion(22,12,300,1.6f,1.1f,11), Propulsion(26,15,330,1.8f,1,14),
            Propulsion(30,19,380,2,.9f,18), Propulsion(36,24,440,2.2f,.7f,24)
        },
        new[] { Reactor(100,1,0), Reactor(130,1.1f,.05f), Reactor(170,1.25f,.10f), Reactor(220,1.45f,.15f), Reactor(300,1.7f,.25f) },
        new[] { Hull(100,0), Hull(140,.05f), Hull(190,.10f), Hull(250,.15f), Hull(330,.20f) },
        new[] { Cargo(40), Cargo(60), Cargo(90), Cargo(120), Cargo(160) },
        new[] { Weapon(10,1,1), Weapon(15,1.2f,1.15f), Weapon(22,1.4f,1.3f), Weapon(32,1.6f,1.45f), Weapon(45,2,1.6f) }
    };

    static ShipStats Propulsion(float speed, float acceleration, float turn, float boost, float settle, float drag) => new()
    {
        MaxSpeed = speed, Acceleration = acceleration, RotationSpeed = turn, BoostMultiplier = boost,
        AutoLevelTime = settle, AutoDeceleration = drag
    };
    static ShipStats Reactor(float fuel, float efficiency, float boostReduction) => new()
        { MaxFuel = fuel, FuelEfficiencyMultiplier = efficiency, BoostFuelReduction = boostReduction };
    static ShipStats Hull(float integrity, float reduction) => new() { MaxIntegrity = integrity, DamageReduction = reduction };
    static ShipStats Cargo(int slots) => new() { CargoCapacity = slots };
    static ShipStats Weapon(float damage, float fireRate, float range) => new()
        { BaseDamage = damage, FireRate = fireRate, AttackRangeMultiplier = range };

    ShipUpgradeCatalog BuildCatalog(ShipArtBuilder art, ShipVisualAssembler exterior)
    {
        var catalog = ScriptableObject.CreateInstance<ShipUpgradeCatalog>();
        catalog.Resources = resources;
        catalog.Backpacks = AssetDatabase.LoadAssetAtPath<BackpackCatalog>(PlaygroundBuilder.BackpackPath);
        catalog.PreviewPrefab = exterior;
        var definitions = new List<ShipUpgradeDefinition>();
        var materials = new[] { resources[1], resources[4], resources[0], resources[6], resources[2] };
        foreach (var category in ShipUpgradeCatalog.Categories)
        {
            int index = (int)category;
            for (int tier = 1; tier <= ShipUpgradeCatalog.MaxTier; tier++)
            {
                var costs = new List<ShipUpgradeCost>();
                if (tier > 1)
                    for (int i = 0; i < materials.Length; i++)
                    {
                        int amount = Costs[index, tier - 2, i];
                        if (amount != 0) costs.Add(new ShipUpgradeCost { Resource = materials[i], Amount = amount });
                    }
                definitions.Add(new ShipUpgradeDefinition
                {
                    Id = $"{category}_T{tier}", Name = PartNames[index, tier - 1], Category = category, Tier = tier,
                    RequiredTier = tier - 1, Description = PartDescriptions[index, tier - 1], Stats = TierStats[index][tier - 1],
                    Costs = costs.ToArray(), Exterior = art.Module(category, tier), Interior = art.Interior(category, tier),
                    Socket = SocketNames[index], Unlock = ""
                });
            }
        }
        catalog.Definitions = definitions.ToArray();
        catalog.Icons = Icons();
        return Save(catalog, CatalogPath);
    }

    GameObject BuildPrefab(ShipVisualAssembler exterior, Material pulse)
    {
        var root = Group(null, "Ship_Root", Vector3.zero);
        root.tag = RocketRouteTags.Player;
        var body = root.gameObject.AddComponent<Rigidbody>();
        body.mass = 1.5f;
        body.constraints = NaveController.RestriccionesVuelo;
        var source = factory.Speaker(root, Load<AudioClip>("Audio/freesound_community-jet-engine-startup-14537.mp3"));
        source.volume = .65f;
        var flight = root.gameObject.AddComponent<NaveController>();
        Set(flight, "acciones", Load<InputActionAsset>("Configuracion/CoheteFlight.inputactions"));
        Set(flight, "perfil", Load<RocketNavigationSettings>("Configuracion/NaveArcade.asset"));
        Set(flight, "consumoPorSegundo", 6f);
        Set(flight, "regeneracionPorSegundo", 0f);
        var presentation = Instance(exterior.gameObject, root, "Exterior", Vector3.zero).GetComponent<ShipVisualAssembler>();
        var authoringRotation = Quaternion.Euler(0, 0, 90);
        presentation.transform.localRotation = authoringRotation;
        Set(flight, "modularExterior", presentation.transform);
        var physics = Group(root, "Physics", Vector3.zero);
        physics.localRotation = authoringRotation;
        Set(flight, "modularPhysics", physics);
        foreach (var shape in new[]
        {
            Shape(-.62f,-.17f,0,3.98f,.95f,3.48f), Shape(-.29f,-.04f,0,2.63f,.94f,4.19f),
            Shape(2.29f,-.1f,0,1.70f,.68f,2.09f), Shape(2.18f,.24f,0,1.83f,.65f,3.36f),
            Shape(-1.55f,-.68f,0,.60f,.34f,2.28f), Shape(1.15f,-.68f,0,.60f,.34f,2.28f)
        })
        {
            var box = physics.gameObject.AddComponent<BoxCollider>();
            box.center = shape.center;
            box.size = shape.size;
        }
        Set(presentation, "collisionSockets", SocketNames.Select(name =>
            Group(physics, name, presentation.transform.Find(name).localPosition)).ToArray());
        var cargo = root.gameObject.AddComponent<ResourceInventory>();
        var interaction = Group(root, "Interaction_Points", Vector3.back * 3.7f);
        Trigger(interaction, new Vector3(2.1f, 2, 1.7f));
        var boarding = interaction.gameObject.AddComponent<ShipBoarding>();
        Set(boarding, "ship", flight);
        Set(boarding, "cargo", cargo);
        Set(boarding, "exitPoint", interaction);
        var systems = root.gameObject.AddComponent<ShipSystems>();
        Set(systems, "catalog", Catalog);
        Set(systems, "visuals", presentation);
        Set(systems, "impactSound", factory.ImpactSound);
        Set(root.gameObject.AddComponent<ShipWeaponMount>(), "pulseMaterial", pulse);
        root.localRotation = Quaternion.Euler(0, 0, -90);
        return Prefab(root, ShipPath);
    }

    internal ShipBoarding PlaceShip(Transform parent, Vector3 position, bool autoSave)
    {
        var go = Instance(PrefabAsset, parent, "Carguero modular", position + Up * ParkedHeight);
        if (!autoSave) Set(go.GetComponent<ShipSystems>(), "autoSave", false);
        return go.GetComponentInChildren<ShipBoarding>();
    }

    internal void BuildCabin(Transform parent, ShipBoarding boarding)
    {
        var cabin = parent.gameObject.AddComponent<ShipCabin>();
        var arrival = Group(parent, "Llegada", new Vector3(0, .08f, -1.75f));
        Set(cabin, "arrival", arrival);
        Set(cabin, "reactorSocket", Group(parent, "Reactor_Interior_Socket", new Vector3(-2.37f, 0, 1.63f)));
        Set(cabin, "cargoSocket", Group(parent, "Cargo_Interior_Socket", new Vector3(.15f, 0, 1.93f)));
        Set(boarding, "cabinArrival", arrival);
        Set(boarding.Systems, "cabin", cabin);
        Instance(Load<GameObject>("Gameplay/Content/Nave/Camarote.prefab"), parent, "Core_Interior", Vector3.zero);
        Cube(parent, "Cubierta antideslizante", new Vector3(0, -.24f, 0), new Vector3(11.1f, .48f, 5.6f), factory.Deck, true);
        Cube(parent, "Muro posterior", new Vector3(0, 1.38f, 2.72f), new Vector3(11, 2.76f, .25f), factory.Deck, true);
        Cube(parent, "Remate de corte", new Vector3(0, -.10f, -2.81f), new Vector3(11, .29f, .12f), factory.Orange);
        foreach (int side in new[] { -1, 1 })
            Cube(parent, "Mamparo lateral", new Vector3(side * 5.44f, .41f, .28f), new Vector3(.18f, .82f, 4.9f), factory.Steel, true);
        var engineering = Console(parent, "INGENIERÍA", new Vector3(-2.45f, 0, -.42f), factory.Cyan);
        Set(engineering.gameObject.AddComponent<ShipUpgradeTerminal>(), "boarding", boarding);
        Terminal("BODEGA", new Vector3(.10f, 0, .14f), CabinTerminal.Function.Cargo, factory.Lime);
        Terminal("MANDOS", new Vector3(2.58f, 0, -.22f), CabinTerminal.Function.Cockpit, factory.Cyan);
        Terminal("ESCLUSA", new Vector3(4.35f, 0, -1.84f), CabinTerminal.Function.Exit, factory.Orange);
        var chair = Group(parent, "Asiento de piloto", new Vector3(2.58f, 0, .71f));
        Cube(chair, "Asiento", new Vector3(0, .4f, 0), new Vector3(.54f, .18f, .62f), factory.Steel);
        Cube(chair, "Respaldo", new Vector3(0, .81f, .28f), new Vector3(.49f, .78f, .14f), factory.Orange);
        void Terminal(string name, Vector3 position, CabinTerminal.Function function, Material tint)
        {
            var terminal = Console(parent, name, position, tint).gameObject.AddComponent<CabinTerminal>();
            Set(terminal, "boarding", boarding);
            Set(terminal, "function", function);
        }
    }

    Transform Console(Transform parent, string name, Vector3 position, Material tint)
    {
        var console = Group(parent, name, position + Up * .92f);
        Cube(console, "Zócalo", new Vector3(0, -.49f, .11f), new Vector3(.62f, .85f, .38f), factory.Steel, true);
        Cube(console, "Panel angulado", new Vector3(0, .12f, .10f), new Vector3(1.06f, .31f, .58f), factory.Trim, true);
        Cube(console, "Pantalla", new Vector3(0, .13f, -.205f), new Vector3(.82f, .17f, .05f), tint);
        Trigger(console, new Vector3(1.2f, 1.16f, 1.25f));
        factory.Text(console, name, new Vector3(0, .56f, -.13f), .28f, new Color(.67f, .96f, 1));
        return console;
    }
}
