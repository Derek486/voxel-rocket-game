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
    internal const string CombatSign = "MANTÉN CLIC DER. · APUNTAR 3D\nMANTÉN CLIC IZQ. · DISPARO CONTINUO\nSIN APUNTAR: CLIC IZQ. · GOLPE\nH · CURAR / R · REAPARECER";
    static readonly string[] Models =
    {
        "Penitent_Watcher", "Penitent_Censer", "Penitent_Flagellant", "Penitent_Archon", "Floating_Sentinel", "Mechanical_Martyr"
    };
    static readonly EnemyDefinition[] Enemies =
    {
        new() { Name = "Vigía", Archetype = EnemyArchetype.Watcher, NaturalPoiseThreshold = 15,
            Stats = Stats(40, 8, 3, 9, 6, 1.8f, 15, .40f), PreferredDistance = 3.5f, AttackRecovery = .24f },
        new() { Name = "Incensario", Archetype = EnemyArchetype.Censer, NaturalPoiseThreshold = 25,
            Stats = Stats(55, 12, 1.8f, 9, 6.2f, 3, 6, .85f), PreferredDistance = 4.6f, AttackRecovery = .35f,
            AreaRadius = 1.65f, HealRadius = 4.5f, HealPerTick = 2 },
        new() { Name = "Flagelante", Archetype = EnemyArchetype.Flagellant, NaturalPoiseThreshold = 20,
            Stats = Stats(50, 14, 5.5f, 10, 2.15f, 1.65f, 0, .45f), AttackRecovery = .48f,
            FollowUpInterval = .32f, DashDistance = 1.45f },
        new() { Name = "Arconte", Archetype = EnemyArchetype.Archon, NaturalPoiseThreshold = 65,
            Stats = Stats(130, 22, 2, 10, 7, 2.5f, 11, .85f), PreferredDistance = 3.6f, AttackRecovery = .36f,
            FollowUpInterval = .26f, AvailableRanks = new[] { EnemyRank.Unit, EnemyRank.Veteran, EnemyRank.Elite, EnemyRank.Commander } },
        new() { Name = "Flotante", Archetype = EnemyArchetype.Sentinel, NaturalPoiseThreshold = 12,
            Stats = Stats(35, 7, 4.5f, 11, 7, 1, 25, .28f), PreferredDistance = 4.8f, AttackRecovery = .16f },
        new() { Name = "Mártir Mecánico", Archetype = EnemyArchetype.Martyr, NaturalPoiseThreshold = 90,
            Stats = Stats(160, 30, 1.2f, 9, 2.25f, 2.6f, 0, 1.05f), AttackRecovery = .65f, AreaRadius = 3.5f,
            OverloadHealth = .25f, OverloadWindup = 1.85f, OverloadRadius = 4.4f }
    };

    static EnemyStats Stats(int health, float damage, float movement, float detection, float range, float interval,
        float projectile, float windup) => new()
    {
        MaxHealth = health, Damage = damage, MovementSpeed = movement, DetectionRange = detection, AttackRange = range,
        AttackCooldown = interval, ProjectileSpeed = projectile, AttackWindup = windup
    };

    // Installs combat changes on the current shipped layouts without regenerating either scene.
    public static void Install()
    {
        var catalog = Load<ShipUpgradeCatalog>("Gameplay/Content/Nave/Catalogo.asset");
        var resources = catalog.Resources.Where(item => item != null && !item.IsRetired).ToArray();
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
                if (pickup.Item != null && pickup.Item.IsRetired) Object.DestroyImmediate(pickup.gameObject);
            foreach (var sign in Object.FindObjectsByType<TextMesh>())
            {
                if (!sign.text.StartsWith("CLIC IZQ. ·", StringComparison.Ordinal) &&
                    !sign.text.StartsWith("MANTÉN CLIC DER. ·", StringComparison.Ordinal)) continue;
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
        WeaponUpgradeDefinition Tier(string name, int damage, float interval, float speed,
            ProjectileStyle appearance, params ShipUpgradeCost[] costs) => new()
            {
                Name = name,
                Stats = new WeaponStats { Damage = damage, ShotInterval = interval, ProjectileSpeed = speed },
                Pulse = appearance,
                Costs = costs
            };
        balance.WeaponTiers = new[]
        {
            Tier("Recuperada", 10, 1.2f, 20, Pulse(new Color(.12f, .92f, 1), .73f, 1.05f, 1.6f, .08f, 1.15f, .8f)),
            Tier("Cañón reforzado", 13, 1.05f, 23, Pulse(new Color(.07f, .79f, 1), .83f, 1.17f, 1.9f, .095f, 1.08f, 1),
                Cost("scrap", 10), Cost("ore", 4)),
            Tier("Núcleo avanzado", 17, .9f, 26, Pulse(new Color(.16f, .38f, 1), .9f, 1.28f, 2.25f, .11f, 1, 1.17f),
                Cost("scrap", 15), Cost("electronics", 5)),
            Tier("Tecnología de precisión", 22, .75f, 30, Pulse(new Color(.52f, .22f, 1), 1, 1.39f, 2.65f, .13f, .94f, 1.35f),
                Cost("ore", 10), Cost("electronics", 8), Cost("crystal", 3)),
            Tier("Acoplamiento híbrido", 28, .6f, 35, Pulse(new Color(1, .1f, .77f), 1.1f, 1.53f, 3.15f, .145f, .85f, 1.6f),
                Cost("scrap", 20), Cost("electronics", 12), Cost("crystal", 6))
        };
        SurvivalUpgradeDefinition Survival(int health, float resistance, float healing, params ShipUpgradeCost[] costs) =>
            new() { ExtraHealth = health, ExtraResistance = resistance, ExtraHealing = healing, Costs = costs };
        balance.SurvivalTiers = new[]
        {
            Survival(0, 0, 0),
            Survival(10, .04f, .1f, Cost("scrap", 10), Cost("ore", 4)),
            Survival(20, .08f, .2f, Cost("scrap", 15), Cost("electronics", 5)),
            Survival(30, .12f, .3f, Cost("ore", 10), Cost("electronics", 8), Cost("crystal", 3)),
            Survival(40, .16f, .4f, Cost("scrap", 20), Cost("electronics", 12), Cost("crystal", 6))
        };

        EnemyRankDefinition Rank(EnemyRank rank, string name, float health, float damage, float cadence, float speed,
            float movement, Color insignia) =>
            new()
            {
                Rank = rank, Name = name, Health = health, Damage = damage, AttackSpeed = cadence,
                ProjectileSpeed = speed, MovementSpeed = movement, Insignia = insignia, Poise = PoiseStats.Reference(rank),
                AimSkill = EnemyAimProfile.RankSkill(rank)
            };
        balance.Ranks = new[]
        {
            Rank(EnemyRank.Unit, "Unidad", 1, 1, 1, 1, 1, new Color(.55f, .68f, .71f)),
            Rank(EnemyRank.Veteran, "Veterano", 1.3f, 1.25f, 1.1f, 1.15f, 1.03f, new Color(.25f, .94f, .81f)),
            Rank(EnemyRank.Elite, "Élite", 1.7f, 1.5f, 1.2f, 1.3f, 1.06f, new Color(.88f, .44f, 1)),
            Rank(EnemyRank.Commander, "Comandante", 2.2f, 1.8f, 1.25f, 1.4f, 1.08f, new Color(1, .73f, .24f))
        };
        Save(balance, $"{Root}/{BalancePath}");
    }

    internal static void ConfigureEnemy(GameObject root, string model)
    {
        var brain = new SerializedObject(root.GetComponent<GroundEnemy>());
        var weapon = root.GetComponent<GroundWeapon>();
        Set(weapon, "balance", Load<CombatBalance>(BalancePath));
        var definition = brain.FindProperty("definition");
        var data = (EnemyDefinition)definition.boxedValue;

        var previous = AssetDatabase.LoadAssetAtPath<GameObject>($"{Content}/{model}.prefab");
        if (previous != null && previous != root)
        {
            var source = new SerializedObject(previous.GetComponent<GroundEnemy>());
            data = (EnemyDefinition)source.FindProperty("definition").boxedValue;
            brain.CopyFromSerializedProperty(source.FindProperty("initialRank"));
        }
        if (data == null || data.Archetype == EnemyArchetype.Legacy) data = Enemies[Array.IndexOf(Models, model)];
        if (data.Stats.ProjectileSpeed > 0 && data.Aim.SpreadDegrees <= 0)
            data.Aim = EnemyAimProfile.Reference(data.Archetype);
        definition.boxedValue = data;
        brain.FindProperty("leash").floatValue = data.Stats.DetectionRange + 1;
        brain.ApplyModifiedPropertiesWithoutUndo();
        var actor = root.GetComponent<GroundActor>();
        Set(actor, "maxHealth", data.Stats.MaxHealth);
        Set(actor, "walkSpeed", data.Stats.MovementSpeed);
        Set(weapon, "cooldown", data.Stats.AttackCooldown);
    }
}
