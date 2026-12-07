using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class PlaygroundFactory
{
    internal const string Root = "Assets/Overborne";
    internal const string Lab = Root + "/DeveloperPlayground";
    internal const string Content = Root + "/Gameplay/Content";
    internal static readonly Vector3 Up = Vector3.up;
    internal Material Deck, Trim, Steel, Ivory, Orange, Cyan, Lime, Crystal, Ore, Stone, Soil, Rust, Fuel, ImpactMaterial;
    internal AudioClip Swing, Shot, ImpactSound, Servo;
    internal Font Font;
    internal AnimationClip[] DoorClips;
    readonly Dictionary<string, Material> voxelMaterials = new();
    const string CastMaterials = Lab + "/Assets/MaterialesVoxel";

    internal void Prepare()
    {
        foreach (string path in new[] { Content + "/Compuerta", Lab + "/Assets/Escotilla", CastMaterials })
            Directory.CreateDirectory(path);
        AssetDatabase.Refresh();
        Deck = Paint("Cubierta antracita", new Color(.115f, .17f, .23f));
        Trim = Paint("Junta azul acero", new Color(.25f, .36f, .42f));
        Soil = Paint("Arcilla contaminada", new Color(.32f, .37f, .16f));
        Rust = Paint("Acero oxidado", new Color(.52f, .25f, .14f));
        Fuel = Paint("Cápsula ámbar", new Color(.93f, .56f, .12f), .25f);
        ImpactMaterial = Paint("Descarga luminosa", new Color(.25f, .98f, 1), 1.6f);
        Steel = Load<Material>("Ruta/Materiales/Metal_Oscuro.mat");
        Ivory = Load<Material>("Ruta/Materiales/Panel_Marfil.mat");
        Orange = Load<Material>("Ambiente/Obstaculos/Materiales/VX_Ob_Orange.mat");
        Cyan = Load<Material>("Ruta/Materiales/Baliza_Cian.mat");
        Lime = Load<Material>("Ruta/Materiales/Energia_Lima.mat");
        Crystal = Load<Material>("Ambiente/Obstaculos/Materiales/VX_Ob_Crystal.mat");
        Ore = Load<Material>("Ambiente/Obstaculos/Materiales/VX_Ob_Ore.mat");
        Stone = Load<Material>("Ambiente/Obstaculos/Materiales/VX_Ob_Basalt.mat");
        Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Swing = Sound("Corte", .16f, 480, 130);
        Shot = Sound("Pulso", .21f, 930, 290);
        ImpactSound = Sound("Impacto", .14f, 170, 76);
        Servo = Sound("Servo", .28f, 230, 310);
        DoorClips = MakeDoorClips();
        MakeBolt();
        MakeBurst();
    }

    internal static T Load<T>(string path) where T : Object
    {
        var result = AssetDatabase.LoadAssetAtPath<T>($"{Root}/{path}");
        if (result == null) throw new FileNotFoundException(path);
        return result;
    }

    internal static T Save<T>(T asset, string path) where T : Object
    {
        var saved = AssetDatabase.LoadAssetAtPath<T>(path);
        if (saved == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
        EditorUtility.CopySerialized(asset, saved);
        Object.DestroyImmediate(asset);
        return saved;
    }

    internal static void Set(Object target, string field, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field) ??
            throw new ArgumentException($"{field} no existe en {target.GetType().Name}");
        switch (value)
        {
            case Object reference when reference != null: property.objectReferenceValue = reference; break;
            case Object[] references:
                property.arraySize = references.Length;
                for (int i = 0; i < references.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                break;
            case string text: property.stringValue = text; break;
            case bool flag: property.boolValue = flag; break;
            case Enum option: property.enumValueIndex = Convert.ToInt32(option); break;
            case int integer: property.intValue = integer; break;
            case float number: property.floatValue = number; break;
            case Vector3 vector: property.vector3Value = vector; break;
            default: throw new ArgumentException($"Valor inválido para {field} en {target.name}");
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static Transform Group(Transform parent, string name, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    internal static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    internal static BoxCollider Trigger(Transform parent, Vector3 size, Vector3 center = default)
    {
        var trigger = parent.gameObject.AddComponent<BoxCollider>();
        trigger.size = size;
        trigger.center = center;
        trigger.isTrigger = true;
        return trigger;
    }

    internal static GameObject Instance(GameObject prefab, Transform parent, string name, Vector3 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = position;
        return go;
    }

    internal static GameObject Prefab(Transform root, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
        Object.DestroyImmediate(root.gameObject);
        return prefab != null ? prefab : throw new InvalidOperationException(path);
    }

    internal TextMesh Text(Transform parent, string text, Vector3 position, float height, Color color, float tilt = 0)
    {
        var t = Group(parent, text.Split('\n')[0], position);
        t.localRotation = Quaternion.Euler(tilt, 0, 0);
        var label = t.gameObject.AddComponent<TextMesh>();
        label.text = text;
        label.font = Font;
        label.fontSize = 64;
        label.characterSize = height / 6.4f;
        label.color = color;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Font.material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return label;
    }

    internal Animation AddAnimation(Transform root, AnimationClip[] clips)
    {
        var animation = root.gameObject.AddComponent<Animation>();
        animation.playAutomatically = false;
        foreach (var clip in clips) animation.AddClip(clip, clip.name);
        return animation;
    }

    internal AudioSource Speaker(Transform owner, AudioClip clip = null)
    {
        var audio = owner.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = .78f;
        audio.volume = .55f;
        audio.minDistance = 2;
        audio.clip = clip;
        return audio;
    }

    GroundWeapon AddWeapon(Transform root, int melee, int ranged)
    {
        var weapon = root.gameObject.AddComponent<GroundWeapon>();
        Set(weapon, "projectile", Load<GameObject>("Gameplay/Content/Proyectil.prefab").GetComponent<GroundProjectile>());
        Set(weapon, "impact", Load<GameObject>("Gameplay/Content/Impacto.prefab").GetComponent<ParticleSystem>());
        Set(weapon, "audioSource", Speaker(root));
        Set(weapon, "swing", Swing);
        Set(weapon, "shot", Shot);
        Set(weapon, "hit", ImpactSound);
        Set(weapon, "meleeDamage", melee);
        Set(weapon, "rangedDamage", ranged);
        Set(weapon, "cooldown", melee == 28 ? .43f : .82f);
        return weapon;
    }

    internal struct EnemySpec
    {
        internal float Height, Radius, Speed, Reach, Cooldown, Origin, Patrol;
        internal int Health, Damage, ContactFrame, Healing;
        internal bool Ranged;
    }

    internal GameObject MakePlayer()
    {
        var (root, actor, rig, clips) = MakeActor("Exploradora", "Piloto_Rebelde", 1.61f, .34f);
        Bind(actor, rig, clips, ("Reposo", "Idle"), ("Marcha", "Walk"), ("Carrera", "Run"),
            ("Salto", "Jump"), ("Caida", "Fall"), ("Golpe", "Combat"), ("Disparo", "Combat"),
            ("Impacto", "Hit"), ("Caida final", "Destroy"));
        var weapon = AddWeapon(root, 28, 18);
        Set(weapon, "balance", Load<CombatBalance>(CombatContent.BalancePath));
        return Prefab(root, $"{Content}/Exploradora.prefab");
    }

    internal GameObject MakeEnemy(string name, string model, EnemySpec spec)
    {
        var (root, actor, rig, clips) = MakeActor(name, model, spec.Height, spec.Radius);
        Bind(actor, rig, clips, ("Reposo", "Idle"), ("Marcha", "Move"), ("Caida", "Move"),
            ("Ataque", "Attack"), ("Impacto", "Hit"), ("Caida final", "Destroy"));
        Set(actor, "faction", 1);
        Set(actor, "maxHealth", spec.Health);
        Set(actor, "walkSpeed", spec.Speed);
        var weapon = AddWeapon(root, spec.Damage, spec.Damage);
        Set(weapon, "cooldown", spec.Cooldown);
        Set(weapon, "originHeight", spec.Origin > 0 ? spec.Origin : .8f);
        var brain = root.gameObject.AddComponent<GroundEnemy>();
        Set(brain, "ranged", spec.Ranged);
        Set(brain, "attackContact", (spec.ContactFrame - 1) / 24f);
        Set(brain, "patrolDistance", spec.Patrol);
        if (spec.Healing > 0)
        {
            Set(brain, "supportRadius", spec.Reach);
            Set(brain, "supportHealing", spec.Healing);
        }
        else if (spec.Ranged) Set(brain, "rangedReach", spec.Reach);
        else Set(weapon, "meleeReach", spec.Reach);
        CombatContent.ConfigureEnemy(root.gameObject, model);
        return Prefab(root, $"{Content}/{model}.prefab");
    }

    (Transform root, GroundActor actor, Animation rig, AnimationClip[] clips) MakeActor(
        string name, string model, float height, float radius)
    {
        var root = Group(null, name, Vector3.zero);
        var body = InstantiateModel(model, root, "Rig voxel");
        var rig = body.GetComponent<Animation>();
        var clips = AssetDatabase.LoadAllAssetsAtPath($"{PlaygroundModelImporter.Models}/{model}.fbx")
            .OfType<AnimationClip>().Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        if (rig == null) rig = AddAnimation(body.transform, clips);
        rig.playAutomatically = false;
        var controller = root.gameObject.AddComponent<CharacterController>();
        controller.height = height;
        controller.radius = radius;
        controller.center = Up * (height * .5f);
        controller.stepOffset = .34f;
        controller.skinWidth = .035f;
        var actor = root.gameObject.AddComponent<GroundActor>();
        return (root, actor, rig, clips);
    }

    static void Bind(GroundActor actor, Animation rig, AnimationClip[] clips, params (string pose, string clip)[] bindings)
    {
        var byName = clips.ToDictionary(clip => clip.name);
        actor.BindAnimation(rig, bindings.Select(pair => new GroundActor.ClipBinding
        {
            pose = pair.pose,
            clip = byName[pair.clip]
        }).ToArray());
        byName["Idle"].SampleAnimation(rig.gameObject, 0);
    }

    internal GameObject InstantiateModel(string name, Transform parent, string visualName)
    {
        var model = Instance(Load<GameObject>($"DeveloperPlayground/Modelos/{name}.fbx"), parent, visualName, Vector3.zero);
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material => VoxelMaterial(name, material.name)).ToArray();
        return model;
    }

    Material VoxelMaterial(string model, string sourceName)
    {
        string key = model == "Cohete_Expedicion" ? "Expedición_" + sourceName
            : model == "Piloto_Rebelde" ? "Piloto_Rebelde" : sourceName;
        if (voxelMaterials.TryGetValue(key, out var existing)) return existing;
        bool pilot = model == "Piloto_Rebelde", ship = model == "Cohete_Expedicion";
        string atlasName = pilot ? "Piloto_Atlas" : ship ? "Expedicion_Atlas" : "Penitent_Atlas";
        Texture2D Atlas(string id) => Load<Texture2D>($"DeveloperPlayground/Modelos/{id}.png");
        var atlas = Atlas(atlasName);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key };
        material.SetTexture("_BaseMap", atlas);
        material.SetFloat("_Smoothness", ship && sourceName == "VX_Glass" ? .32f : .17f);
        material.SetFloat("_Metallic", ship ? .24f : .12f);
        float emission = sourceName.Split(new[] { "__" }, StringSplitOptions.None).Last() switch
        {
            "Cyan" => 1.75f, "Magenta" => 2, "Purple" => 1.55f, "VX_Light" => 1.15f, _ => pilot ? 1.2f : 0
        };
        if (emission > 0)
        {
            material.SetTexture("_EmissionMap", pilot ? Atlas("Piloto_Emision") : atlas);
            material.SetColor("_EmissionColor", Color.white * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.EnableKeyword("_EMISSION");
        }
        var stored = Save(material, $"{CastMaterials}/{key}.mat");
        voxelMaterials.Add(key, stored);
        return stored;
    }

    Material Paint(string name, Color color, float emission = 0)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.color = color;
        material.SetFloat("_Smoothness", .18f);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        return Save(material, $"{Lab}/Assets/{name}.mat");
    }

    AudioClip Sound(string name, float duration, float from, float to)
    {
        string path = $"{Content}/{name}.wav";
        if (!File.Exists(path))
        {
            const int rate = 22050;
            int samples = Mathf.RoundToInt(rate * duration);
            using var audio = new BinaryWriter(File.Create(path));
            void Id(string text) => audio.Write(System.Text.Encoding.ASCII.GetBytes(text));
            Id("RIFF"); audio.Write(36 + samples * 2); Id("WAVE"); Id("fmt ");
            audio.Write(16); audio.Write((short)1); audio.Write((short)1); audio.Write(rate);
            audio.Write(rate * 2); audio.Write((short)2); audio.Write((short)16);
            Id("data"); audio.Write(samples * 2);
            float phase = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                phase += Mathf.Lerp(from, to, t) * 2 * Mathf.PI / rate;
                float envelope = Mathf.Min(1, i / 90f) * (1 - t) * (1 - t);
                audio.Write((short)((Mathf.Sin(phase) + .30f * Mathf.Sin(2.08f * phase)) * envelope * 11000));
            }
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    void MakeBolt()
    {
        var root = Group(null, "Proyectil de pulso", Vector3.zero);
        Cube(root, "Núcleo de pulso", Vector3.zero, new Vector3(.13f, .13f, .38f), ImpactMaterial);
        Cube(root, "Tramo luminoso", new Vector3(0, 0, -.26f), new Vector3(.07f, .07f, .27f), Cyan);
        root.gameObject.AddComponent<GroundProjectile>();
        Prefab(root, Content + "/Proyectil.prefab");
    }

    void MakeBurst()
    {
        var root = Group(null, "Chispas voxel", Vector3.zero);
        var p = root.gameObject.AddComponent<ParticleSystem>();
        var main = p.main;
        main.duration = .3f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .26f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(.05f, .14f);
        main.gravityModifier = .6f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = p.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, 9) });
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.radius = .08f;
        shape.angle = 42;
        var render = p.GetComponent<ParticleSystemRenderer>();
        var sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
        render.renderMode = ParticleSystemRenderMode.Mesh;
        render.mesh = sample.GetComponent<MeshFilter>().sharedMesh;
        render.sharedMaterial = ImpactMaterial;
        Object.DestroyImmediate(sample);
        Prefab(root, Content + "/Impacto.prefab");
    }

    internal static void Curve(AnimationClip clip, string path, string property, params float[] values)
    {
        var keys = Enumerable.Range(0, values.Length / 2)
            .Select(i => new Keyframe(values[i * 2], values[i * 2 + 1])).ToArray();
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), new AnimationCurve(keys));
    }

    AnimationClip[] MakeDoorClips()
    {
        AnimationClip Clip(string name, float from, float to)
        {
            var clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.ClampForever };
            Curve(clip, "Hoja", "m_LocalPosition.y", 0, from, .64f, to);
            return Save(clip, $"{Content}/Compuerta/{name}.anim");
        }
        return new[] { Clip("Abrir", 0, 2.50f), Clip("Cerrar", 2.50f, 0) };
    }

}
