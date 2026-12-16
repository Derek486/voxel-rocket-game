using System.Linq;
using UnityEngine;
using static PlaygroundFactory;

internal sealed partial class ChapterBuilder
{
    static void Change(ChapterLocation zone, GameObject obj, string beat, bool show, string until = null)
    {
        zone.changes = zone.changes.Append(new ChapterLocation.Change
        {
            Beat = zone.id + "." + beat, Object = obj, VisibleAfter = show, Until = until == null ? null : zone.id + "." + until
        }).ToArray();
        obj.SetActive(!show);
    }

    // Salvamento finito para quien decida explorar y mejorar. Las pilas usan el mismo
    // inventario, límites, sobrantes e IDs de guardado que cualquier recogida.
    void Shipment(ChapterLocation zone, string key, int scrap, int electronics, int ore, int basaltUnits, int crystals)
    {
        float x = zone.safeFoot.localPosition.x + 5;
        var bay = zone.shipment = Group(zone.transform, "Salvamento del muelle", Vector3.zero);
        var resources = new[] { ("scrap", scrap), ("electronics", electronics), ("ore", ore), ("basalt", basaltUnits), ("crystal", crystals) };
        for (int i = 0; i < resources.Length; i++)
        {
            (string id, int amount) = resources[i];
            if (amount <= 0) continue;
            float pos = x + i * 2;
            Cube(bay,"Palé",new(pos,.045f,-6.65f),new(1.72f,.09f,1.4f),trim);
            Cube(bay,"Sello",new(pos,.1f,-7.26f),new(.94f,.03f,.16f),amber);
            Supply(zone,"muelle-" + id,id,amount,pos,.09f,-6.65f,bay);
        }
        Change(zone,bay.gameObject,key,true);
    }

    void ReturnBridges(ChapterLocation zone, string key)
    {
        var route = Group(zone.transform, "Pasarelas de retorno", Vector3.zero);
        Material guide = zone.id == "tierra" ? EarthLamp : zone.id == "ciudadela" ? violet : cyan;
        var floors = zone.GetComponentsInChildren<BoxCollider>().Where(c => c.name is "Terraza de roca" or "Chapa de cubierta")
            .Select(c => c.bounds).OrderBy(b => b.min.x).ToArray();
        for (int i = 1; i < floors.Length; i++)
        {
            var left = floors[i-1];
            var right = floors[i];
            if (right.min.x - left.max.x < .5f) continue;
            Vector3 a = new(left.max.x-.14f, left.max.y, -4), b = new(right.min.x+.14f, right.max.y, -4);
            var ramp = Group(route,"Rampa",zone.transform.InverseTransformPoint((a+b)*.5f));
            ramp.localRotation = Quaternion.FromToRotation(Vector3.right, b-a);
            float width = (b-a).magnitude;
            Cube(ramp,"Plancha",new(0,-.08f,0),new(width,.16f,5),trim,true);
            for (int side = -1; side <= 1; side += 2)
                Cube(ramp,"Guía",new(0,.02f,side*2.4f),new(width,.04f,.12f),guide);
        }
        Change(zone,route.gameObject,key,true);
    }

    static void AnimateCivilian(Transform actor, params Vector3[] path)
    {
        var walker = actor.gameObject.AddComponent<ChapterWalker>();
        walker.limbs = actor.GetComponentsInChildren<Transform>(true)
            .Where(b => b.name is "Brazo" or "Pierna").ToArray();
        if (path.Length > 0) walker.path = path.Append(actor.localPosition).ToArray();
    }

    void Cover(Transform t, float x, float y, float z)
    {
        var shield = Group(t, "Resguardo industrial", new(x,y,z));
        string id = t.GetComponentInParent<ChapterLocation>()?.id;
        Material body = id is "ader" or "ciudadela" ? basalt : steel;
        Cube(shield,"Chapa de protección",new(0,.83f,0),new(.72f,1.66f,1.9f),body,true);
        Cube(shield,"Borde",new(0,1.61f,0),new(.84f,.14f,1.96f),trim);
        Cube(shield,"Franja",new(0,1.3f,-.96f),new(.68f,.11f,.04f),id is "ader" or "ciudadela" ? violet : amber);
    }

    // Bloques de reparto provisionales. No alteran el rig de la piloto ni tienen IA de escolta.
    Transform Civilian(Transform t, string name, Vector3 p, Material jacket, float height = 1)
    {
        var actor = Group(t, name, p);
        actor.localScale = Vector3.one * height;
        actor.localRotation = Quaternion.Euler(0, 164, 0);
        bool ren = name == "Ren";
        string id = t.GetComponentInParent<ChapterLocation>()?.id;
        Material receiver = id is "tierra" or "regreso" ? EarthLamp : cyan;
        Cube(actor, "Chaqueta", new(0,.92f,0), new(.49f,.66f,.31f), jacket);
        Cube(actor, "Cinturón", new(0,.68f,0), new(.52f,.10f,.34f), steel);
        Cube(actor, "Cuello", new(0,1.25f,0), new(.49f,.11f,.37f), ren ? receiver : ivory);
        Cube(actor, "Rostro", new(0,1.5f,0), new(.43f,.41f,.39f), ivory);
        Cube(actor, "Cabello", new(0,1.72f,-.04f), new(.49f,.17f,.47f), steel);
        Cube(actor, "Flequillo", new(.12f,1.62f,.17f), new(.21f,.11f,.13f), steel);
        Cube(actor, "Nuca", new(0,1.52f,-.2f), new(.47f,.31f,.09f), steel);
        Cube(actor, "Cremallera", new(0,.97f,.16f), new(.035f,.47f,.02f), trim);
        Cube(actor, "Identificación", new(-.13f,1.1f,.16f), new(.135f,.07f,.03f), ren ? receiver : rust);
        if (ren)
        {
            Cube(actor, "Auricular", new(-.23f,1.48f,0), new(.09f,.22f,.21f), trim);
            Cube(actor, "Receptor", new(-.275f,1.5f,0), new(.035f,.11f,.13f), receiver);
            Cube(actor, "Bolsa de técnico", new(.1f,.8f,-.2f), new(.31f,.26f,.17f), steel);
            Cube(actor, "Banda reflectante", new(.1f,.83f,-.29f), new(.28f,.055f,.025f), EarthLamp);
        }
        else if (name == "Sera")
        {
            Cube(actor,"Pañuelo",new(0,1.72f,0),new(.52f,.13f,.51f),rust);
            Cube(actor,"Trenza",new(.23f,1.35f,-.25f),new(.14f,.76f,.15f),steel);
        }
        else if (name == "Venn")
            Cube(actor,"Barba",new(0,1.34f,.12f),new(.45f,.21f,.21f),trim);
        for (int side = -1; side <= 1; side += 2)
        {
            Cube(actor, "Ojo", new(side*.09f,1.5f,.2f), new(.05f,.07f,.03f), steel);
            var arm = Group(actor, "Brazo", new(side*.31f,1.2f,0));
            Cube(arm, "Manga", new(0,-.21f,0), new(.15f,.49f,.25f), jacket);
            Cube(arm, "Puño", new(0,-.4f,0), new(.17f,.08f,.27f), steel);
            Cube(arm, "Guante", new(0,-.51f,0), new(.15f,.15f,.23f), ash);
            var leg = Group(actor, "Pierna", new(side*.13f,.63f,0));
            Cube(leg, "Pantalón", new(0,-.27f,0), new(.21f,.54f,.25f), trim);
            Cube(leg, "Bota", new(0,-.55f,.05f), new(.23f,.16f,.37f), steel);
        }
        return actor;
    }

    Transform Capsule(Transform t, Vector3 p)
    {
        var pod = Group(t, "Cápsula de emergencia · 1 plaza", p);
        Cube(pod, "Escudo térmico", new(0,-.5f,0), new(1.56f,.23f,1.35f), steel);
        Cube(pod, "Cabina", Vector3.zero, new(1.26f,1,1.13f), ivory);
        Cube(pod, "Escotilla", new(0,.13f,-.61f), new(.79f,.45f,.14f), trim);
        Cube(pod, "Franja", new(0,-.29f,-.58f), new(1.26f,.16f,.1f), rust);
        Cube(pod, "Cúpula", new(0,.59f,0), new(.85f,.22f,.79f), trim);
        return pod;
    }

    ChapterBeat Flight(ChapterLocation zone, string key, Vector3 destination, string objective, params string[] lines)
    {
        var goal = Group(zone.transform, "Balizas físicas del corredor", destination);
        bool penitente = zone.id is "nox" or "ader" or "ciudadela";
        bool terrestres = zone.id is "tierra" or "regreso";
        Material housing = penitente ? basalt : terrestres ? rust : steel;
        Material lens = penitente ? violet : terrestres ? EarthLamp :
            Paint("Órbita - blanco de trabajo", new(.58f,.64f,.62f), .34f);
        Color tint = penitente ? new(.66f,.31f,.88f) : terrestres ? new(1,.72f,.39f) : new(.76f,.86f,.83f);
        for (int side = -1; side <= 1; side += 2)
        {
            var post = Group(goal, "Poste de alineación", new(3.15f * side, -.47f, 2.45f));
            post.localRotation = Quaternion.Euler(0, 0, side * (penitente ? -12 : 5));
            Cube(post, "Cuerpo de la baliza", Vector3.zero, new(.46f,2.54f,.62f), housing);
            Cube(post, "Aleta exterior", new(side*.38f,-.46f,0), new(.38f,1.03f,.70f), housing);
            Cube(post, "Reflector orientado al paso", new(-side*.17f,.48f,-.34f), new(.16f,.91f,.12f), lens);
            Cube(post, "Luz de extremo", new(0,1.25f,-.24f), new(.43f,.15f,.22f), lens);
            LightAt(post, new(-side*.32f,.41f,-.56f), tint, terrestres ? 2.3f : 3.4f, 3.2f);
            Cube(goal,"Referencia de alineación al fondo",new(side*2.48f,-.17f,6.3f),new(.25f,.87f,.26f),lens);
        }
        var beat = Beat(zone, key, ChapterAction.Fly, objective, lines);
        beat.target = goal;
        return beat;
    }

    void Patrol(ChapterLocation zone, ChapterBeat beat, Vector3 p, int hp, int damage)
    {
        string id = $"{zone.id}.patrulla-{zone.interceptors.Length + 1}";
        var hull = Group(zone.transform, id, p);
        var enemy = hull.gameObject.AddComponent<ChapterInterceptor>();
        enemy.id = id;
        enemy.beatId = beat.id;
        enemy.integrity = hp;
        enemy.damage = damage;
        hull.gameObject.AddComponent<BoxCollider>().size = new(2.3f,1.1f,1.4f);
        Cube(hull, "Coraza", Vector3.zero, new(1.95f,.54f,.91f), basalt);
        Cube(hull, "Visor", new(-.78f,0,-.04f), new(.68f,.22f,1), violet);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Cube(hull, "Aleta", new(.14f,sign*.42f,0), new(1.45f,.23f,1.15f), trim);
            Cube(hull, "Garra", new(-.6f,sign*.6f,0), new(1.1f,.17f,.57f), violet);
        }
        enemy.warning = hull.gameObject.AddComponent<LineRenderer>();
        enemy.warning.sharedMaterial = violet;
        enemy.warning.startWidth = enemy.warning.endWidth = .045f;
        enemy.warning.enabled = false;
        enemy.bolt = Cube(hull, "Pulso de bloqueo", Vector3.zero, Vector3.one * .38f, amber).transform;
        enemy.pulse = Load<AudioClip>("Gameplay/Content/Pulso.wav");
        enemy.impact = Load<AudioClip>("Gameplay/Content/Impacto.wav");
        enemy.sparks = Load<GameObject>("Gameplay/Content/Impacto.prefab").GetComponent<ParticleSystem>();
        zone.interceptors = zone.interceptors.Append(enemy).ToArray();
    }

    static void Defend(ChapterLocation zone, ChapterBeat terminal, string objective, float duration, params string[] lines)
    {
        var defense = Beat(zone, "combate", ChapterAction.Defend, objective, lines);
        defense.target = terminal.target;
        defense.seconds = duration;
    }
}
