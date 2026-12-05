using System;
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
    internal AnimationClip[] ActorClips, DoorClips;

    internal void Prepare()
    {
        foreach (string path in new[] { Content + "/Movimiento", Content + "/Compuerta", Lab + "/Assets/Escotilla" })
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
        ActorClips = MakeActorClips();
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

    internal void AddWeapon(Transform root, int melee, int ranged)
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
    }

    internal GameObject MakeActor(string name, Material body, Material optic, bool enemy = false, bool ranged = false)
    {
        var root = Group(null, name, Vector3.zero);
        var rig = Group(root, "Rig voxel", Vector3.zero);
        var pose = Group(rig, "Pose", new Vector3(0, .84f, 0));
        float width = ranged ? .75f : enemy ? .64f : .52f;
        Cube(pose, "Carcasa segmentada", new Vector3(0, .11f, 0), new Vector3(width, .56f, .38f), body);
        Cube(pose, "Núcleo", new Vector3(0, .09f, .2f), new Vector3(.21f, .2f, .06f), optic);
        Cube(pose, "Cintura", new Vector3(0, -.22f, 0), new Vector3(width * .8f, .13f, .33f), Steel);
        Cube(pose, "Módulo dorsal", new Vector3(0, .08f, -.27f), new Vector3(width * .78f, .4f, .18f), Steel);
        Cube(pose, "Ranura dorsal", new Vector3(0, .08f, -.37f), new Vector3(.19f, .10f, .045f), optic);
        var head = Group(pose, "Cabeza", new Vector3(0, .56f, 0));
        Cube(head, "Casco", Vector3.zero, new Vector3(enemy ? .53f : .42f, .34f, .4f), body);
        Cube(head, "Visor", new Vector3(0, .01f, .215f), new Vector3(enemy ? .47f : .36f, .12f, .045f), Steel);
        foreach (int side in new[] { -1, 1 })
        {
            string id = side < 0 ? "I" : "D";
            Cube(head, "Óptica " + id, new Vector3(side * .095f, .015f, .245f), new Vector3(.085f, .06f, .04f), optic);
            var arm = Group(pose, "Brazo_" + id, new Vector3(side * (width * .5f + .085f), .30f, 0));
            Cube(arm, "Hombrera", Vector3.zero, new Vector3(.25f, .2f, .39f), body);
            Cube(arm, "Antebrazo", new Vector3(0, -.22f, 0), new Vector3(.17f, .3f, .22f), Steel);
            Cube(arm, "Guante", new Vector3(0, -.39f, .025f), new Vector3(.19f, .13f, .23f), body);
            if (side > 0 && (!enemy || ranged))
            {
                Cube(arm, "Módulo de pulso", new Vector3(0, -.36f, .25f), new Vector3(.19f, .16f, .48f), Steel);
                Cube(arm, "Emisor", new Vector3(0, -.36f, .5f), new Vector3(.13f, .11f, .05f), optic);
            }
            var leg = Group(pose, "Pierna_" + id, new Vector3(side * (width * .28f), -.23f, 0));
            Cube(leg, "Muslo", new Vector3(0, -.12f, 0), new Vector3(.22f, .23f, .28f), body);
            Cube(leg, "Canilla", new Vector3(0, -.35f, -.01f), new Vector3(.19f, .25f, .23f), Steel);
            Cube(leg, "Bota", new Vector3(0, -.53f, .065f), new Vector3(.26f, .15f, .38f), body);
        }
        if (ranged)
            Cube(head, "Antena", new Vector3(.21f, .23f, -.11f), new Vector3(.08f, .3f, .08f), optic);

        var controller = root.gameObject.AddComponent<CharacterController>();
        controller.height = 1.61f;
        controller.radius = enemy ? .44f : .34f;
        controller.center = Up * .805f;
        controller.stepOffset = .34f;
        controller.skinWidth = .035f;
        var actor = root.gameObject.AddComponent<GroundActor>();
        Set(actor, "rig", AddAnimation(rig, ActorClips));
        Set(actor, "faction", enemy ? 1 : 0);
        Set(actor, "maxHealth", enemy ? ranged ? 90 : 60 : 100);
        AddWeapon(root, enemy ? 14 : 28, enemy ? 12 : 18);
        if (enemy)
        {
            var brain = root.gameObject.AddComponent<GroundEnemy>();
            Set(brain, "ranged", ranged);
            Set(actor, "walkSpeed", ranged ? 2.1f : 2.9f);
        }
        else root.gameObject.AddComponent<ResourceInventory>();
        return Prefab(root, $"{Content}/{name}.prefab");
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

    AnimationClip[] MakeActorClips()
    {
        var specs = new (string name, float length, WrapMode wrap, float stride, float left, float right, float tilt, float drop)[]
        {
            ("Reposo", 1.2f, WrapMode.Loop, 0, 0, 0, 0, .025f),
            ("Marcha", .72f, WrapMode.Loop, 32, 0, 0, 5, .065f),
            ("Carrera", .48f, WrapMode.Loop, 50, 0, 0, 12, .085f),
            ("Salto", .30f, WrapMode.ClampForever, 0, -50, -30, 13, .14f),
            ("Caida", .38f, WrapMode.ClampForever, 0, -75, -75, -10, .065f),
            ("Golpe", .37f, WrapMode.ClampForever, 0, 22, -118, 13, .015f),
            ("Disparo", .36f, WrapMode.ClampForever, 0, -38, -95, -12, 0),
            ("Impacto", .26f, WrapMode.ClampForever, 0, -30, -30, -25, -.10f),
            ("Caida final", .58f, WrapMode.ClampForever, 0, -25, -35, -90, -.59f),
            ("Alerta", .36f, WrapMode.ClampForever, 0, 48, 52, -17, -.11f)
        };
        var clips = new AnimationClip[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var clip = new AnimationClip { name = s.name, legacy = true, wrapMode = s.wrap };
            bool loop = s.wrap == WrapMode.Loop;
            bool hold = s.name == "Caida final" || s.name == "Caida" || s.name == "Alerta" || s.name == "Salto";
            float length = s.length;
            const string rot = "localEulerAnglesRaw.x";
            Curve(clip, "Pose", rot, 0, 0, length * .48f, hold ? s.tilt * .55f : s.tilt, length, hold || loop ? s.tilt : 0);
            Curve(clip, "Pose", "m_LocalPosition.y", 0, .84f, length * .5f, .84f + (hold ? s.drop * .55f : s.drop),
                length, hold ? .84f + s.drop : .84f);
            foreach (int side in new[] { -1, 1 })
            {
                string id = side < 0 ? "I" : "D";
                float arm = side < 0 ? s.left : s.right;
                float leg = side * s.stride;
                Curve(clip, "Pose/Pierna_" + id, rot, 0, 0, length * .25f, leg, length * .75f, -leg, length, 0);
                Curve(clip, "Pose/Brazo_" + id, rot, 0, 0, length * .25f, arm - leg * .65f,
                    length * .75f, arm + leg * .65f, length, hold ? arm : 0);
            }
            clips[i] = Save(clip, $"{Content}/Movimiento/{s.name}.anim");
        }
        return clips;
    }
}
