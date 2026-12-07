using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static PlaygroundFactory;
using Object = UnityEngine.Object;

public static class CombatContent
{
    internal const string BalancePath = "Gameplay/Content/Balance de combate.asset";
    internal const string CombatSign = "CLIC IZQ. · GOLPE  /  CLIC DER. · PISTOLA\nR · RECARGAR O REAPARECER";
    static readonly string[] Models =
    {
        "Penitent_Watcher", "Penitent_Censer", "Penitent_Flagellant", "Penitent_Archon", "Floating_Sentinel", "Mechanical_Martyr"
    };
    static readonly string[] Names = { "Vigía", "Incensario", "Flagelante", "Arconte", "Flotante", "Mártir Mecánico" };
    static readonly float[] NaturalPoiseThresholds = { 15, 21, 12, 24, 18, 30 };

    // Installs combat changes on the current shipped layouts without regenerating either scene.
    public static void Install()
    {
        var catalog = Load<ShipUpgradeCatalog>("Gameplay/Content/Nave/Catalogo.asset");
        var resources = catalog.Resources.Where(item => item != null && !item.IsRetiredWeapon).ToArray();
        Ensure(resources);
        catalog.Resources = resources;
        EditorUtility.SetDirty(catalog);

        using (var scope = new PrefabUtility.EditPrefabContentsScope($"{Content}/Exploradora.prefab"))
            Set(scope.prefabContentsRoot.GetComponent<GroundWeapon>(), "balance", Load<CombatBalance>(BalancePath));

        foreach (var model in Models)
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope($"{Content}/{model}.prefab");
            ConfigureEnemy(scope.prefabContentsRoot, model);
        }
        AssetDatabase.SaveAssets();

        foreach (string path in new[] { Root + "/Escenas/Overborne.unity", PlaygroundBuilder.ScenePath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var pickup in Object.FindObjectsByType<ResourcePickup>(FindObjectsInactive.Include))
                if (pickup.Item != null && pickup.Item.IsRetiredWeapon) Object.DestroyImmediate(pickup.gameObject);
            foreach (var sign in Object.FindObjectsByType<TextMesh>())
            {
                if (!sign.text.StartsWith("CLIC IZQ. ·", StringComparison.Ordinal)) continue;
                sign.text = CombatSign;
                sign.name = CombatSign.Split('\n')[0];
            }
            var debug = Object.FindAnyObjectByType<PlaygroundDebug>();
            if (debug != null) Set(debug, "resources", resources);
            EditorSceneManager.SaveScene(scene);
        }
    }

    internal static void Ensure(ResourceDefinition[] resources)
    {
        if (AssetDatabase.LoadAssetAtPath<CombatBalance>($"{Root}/{BalancePath}") != null) return;
        var balance = ScriptableObject.CreateInstance<CombatBalance>();
        balance.EnergyMaterial = Load<Material>("DeveloperPlayground/Assets/Descarga luminosa.mat");
        balance.ArmorMaterial = Load<Material>("Ruta/Materiales/Metal_Oscuro.mat");
        balance.TrailMaterial = Save(new Material(Shader.Find("Sprites/Default")) { name = "Estela energética" },
            $"{Content}/Estela energética.mat");
        balance.ChargeSound = Load<AudioClip>("Gameplay/Content/Servo.wav");
        balance.StaggerSound = Load<AudioClip>("Gameplay/Content/Corte.wav");
        var shot = Load<AudioClip>("Gameplay/Content/Pulso.wav");
        var hit = Load<AudioClip>("Gameplay/Content/Impacto.wav");
        var impact = Load<GameObject>("Gameplay/Content/Impacto.prefab").GetComponent<ParticleSystem>();

        ProjectileStyle Pulse(Color color, float size, float length, float emission, float trail, float pitch, float burst) =>
            new()
            {
                Color = color, Size = size, Length = length, Emission = emission, TrailTime = trail,
                Pitch = pitch, ImpactScale = burst, Shot = shot, Hit = hit, Impact = impact
            };

        balance.EnemyPulses = new[]
        {
            Pulse(new Color(1, .71f, .18f), .86f, .68f, 1.25f, .11f, 1.05f, .9f),
            Pulse(new Color(1, .38f, .085f), 1.08f, .74f, 1.7f, .14f, .88f, 1.15f),
            Pulse(new Color(1, .115f, .09f), 1.35f, .78f, 2.1f, .19f, .75f, 1.4f),
            Pulse(new Color(1, .075f, .58f), 1.68f, .83f, 2.85f, .25f, .59f, 1.75f)
        };
        ShipUpgradeCost Cost(string id, int count) => new() { Resource = resources.Single(item => item.id == id), Amount = count };
        WeaponUpgradeDefinition Tier(string name, int damage, float rate, float speed, int capacity, float reload,
            ProjectileStyle appearance, params ShipUpgradeCost[] costs) => new()
            {
                Name = name,
                Stats = new WeaponStats { Damage = damage, FireRate = rate, ProjectileSpeed = speed, MagazineCapacity = capacity, ReloadTime = reload },
                Pulse = appearance,
                Costs = costs
            };
        balance.WeaponTiers = new[]
        {
            Tier("Recuperada", 10, 2f, 20, 8, 1.8f, Pulse(new Color(.12f, .92f, 1), .73f, 1.05f, 1.6f, .08f, 1.15f, .8f)),
            Tier("Cañón reforzado", 13, 2.2f, 23, 10, 1.7f, Pulse(new Color(.07f, .79f, 1), .83f, 1.17f, 1.9f, .095f, 1.08f, 1),
                Cost("scrap", 10), Cost("ore", 4)),
            Tier("Núcleo avanzado", 17, 2.5f, 26, 12, 1.5f, Pulse(new Color(.16f, .38f, 1), .9f, 1.28f, 2.25f, .11f, 1, 1.17f),
                Cost("scrap", 15), Cost("electronics", 5)),
            Tier("Tecnología de precisión", 22, 2.8f, 30, 14, 1.3f, Pulse(new Color(.52f, .22f, 1), 1, 1.39f, 2.65f, .13f, .94f, 1.35f),
                Cost("ore", 10), Cost("electronics", 8), Cost("crystal", 3)),
            Tier("Acoplamiento híbrido", 28, 3f, 35, 16, 1.1f, Pulse(new Color(1, .1f, .77f), 1.1f, 1.53f, 3.15f, .145f, .85f, 1.6f),
                Cost("scrap", 20), Cost("electronics", 12), Cost("crystal", 6))
        };

        EnemyRankDefinition Rank(EnemyRank rank, string name, float health, float damage, float cadence, float speed, Color insignia) =>
            new()
            {
                Rank = rank, Name = name, Health = health, Damage = damage, AttackSpeed = cadence,
                ProjectileSpeed = speed, Insignia = insignia, Poise = PoiseStats.Reference(rank)
            };
        balance.Ranks = new[]
        {
            Rank(EnemyRank.Unit, "Unidad", 1, 1, 1, 1, new Color(.55f, .68f, .71f)),
            Rank(EnemyRank.Veteran, "Veterano", 1.3f, 1.25f, 1.1f, 1.15f, new Color(.25f, .94f, .81f)),
            Rank(EnemyRank.Elite, "Élite", 1.7f, 1.5f, 1.2f, 1.3f, new Color(.88f, .44f, 1)),
            Rank(EnemyRank.Commander, "Comandante", 2.2f, 1.8f, 1.25f, 1.4f, new Color(1, .73f, .24f))
        };
        Save(balance, $"{Root}/{BalancePath}");
    }

    internal static void ConfigureEnemy(GameObject root, string model)
    {
        var brain = new SerializedObject(root.GetComponent<GroundEnemy>());
        var weapon = root.GetComponent<GroundWeapon>();
        Set(weapon, "balance", Load<CombatBalance>(BalancePath));
        var definition = brain.FindProperty("definition");
        var stats = definition.FindPropertyRelative("Stats");
        if (stats.FindPropertyRelative("MaxHealth").intValue > 0) return;

        var previous = AssetDatabase.LoadAssetAtPath<GameObject>($"{Content}/{model}.prefab");
        if (previous != null && previous != root)
        {
            var source = new SerializedObject(previous.GetComponent<GroundEnemy>());
            var data = source.FindProperty("definition");
            if (data.FindPropertyRelative("Stats").FindPropertyRelative("MaxHealth").intValue > 0)
            {
                brain.CopyFromSerializedProperty(data);
                brain.CopyFromSerializedProperty(source.FindProperty("initialRank"));
                brain.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        }

        var body = new SerializedObject(root.GetComponent<GroundActor>());
        var attack = new SerializedObject(weapon);
        bool ranged = brain.FindProperty("ranged").boolValue;
        float support = brain.FindProperty("supportRadius").floatValue;
        float reach = support > 0 ? support : ranged ? brain.FindProperty("rangedReach").floatValue : attack.FindProperty("meleeReach").floatValue;
        int count = model == "Penitent_Archon" ? 4 : model == "Penitent_Watcher" ? 2 : 3;

        int modelIndex = Array.IndexOf(Models, model);
        definition.FindPropertyRelative("Name").stringValue = Names[modelIndex];
        definition.FindPropertyRelative("NaturalPoiseThreshold").floatValue = NaturalPoiseThresholds[modelIndex];
        var ranks = definition.FindPropertyRelative("AvailableRanks");
        ranks.arraySize = count;
        for (int i = 0; i < count; i++) ranks.GetArrayElementAtIndex(i).intValue = i + 1;
        definition.FindPropertyRelative("ProjectileLifetime").floatValue = 1.4f;
        stats.FindPropertyRelative("MaxHealth").intValue = body.FindProperty("maxHealth").intValue;
        stats.FindPropertyRelative("MovementSpeed").floatValue = body.FindProperty("walkSpeed").floatValue;
        stats.FindPropertyRelative("Damage").floatValue = attack.FindProperty(ranged ? "rangedDamage" : "meleeDamage").intValue;
        stats.FindPropertyRelative("DetectionRange").floatValue = brain.FindProperty("detection").floatValue;
        stats.FindPropertyRelative("AttackRange").floatValue = reach;
        stats.FindPropertyRelative("AttackCooldown").floatValue = attack.FindProperty("cooldown").floatValue;
        stats.FindPropertyRelative("ProjectileSpeed").floatValue = ranged ? (model == "Penitent_Archon" ? 11 : 21) : 0;
        stats.FindPropertyRelative("AttackWindup").floatValue = Mathf.Max(.05f, brain.FindProperty("attackContact").floatValue);
        brain.ApplyModifiedPropertiesWithoutUndo();
    }
}
