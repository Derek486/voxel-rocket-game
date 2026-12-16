using System.Linq;
using UnityEngine;
using static PlaygroundFactory;

internal sealed partial class ChapterBuilder
{
    partial void Populate(ref ChapterLocation[] nodes)
    {
        var earth = Location(7, "tierra", "Lo que queda", new(.10f,.76f), new(-4,4,0));
        var ascent = Location(0, "orbita", "Ascenso", new(.29f,.68f), new(-18,20,0));
        var neral = Location(3, "neral", "Neral", new(.87f,.54f), new(-33,11,0));
        var eryon = Location(5, "eryon", "Eryon", new(.63f,.49f), new(-32,13,0));
        var relay = Location(4, "k17", "Ecos de K-17", new(.36f,.46f), new(-35,12,0));
        var nox = Location(6, "nox", "Umbral de Nox", new(.13f,.41f), new(-4,9,0));
        var ader = Location(8, "ader", "Ader", new(.24f,.21f), new(-30,12,0));
        var fortress = Location(9, "ciudadela", "La Ciudadela", new(.49f,.23f), new(-39,17,0));
        var escape = Location(10, "huida", "Última trayectoria", new(.70f,.18f), new(-4,9,0));
        var home = Location(11, "regreso", "Donde empieza todo", new(.88f,.31f), new(-38,36,0));
        nodes = new[] { earth, ascent, nodes[0], nodes[1], neral, eryon, relay, nox, ader, fortress, escape, home };
        Workshop(earth);
        Orbit(ascent);
        Neral(neral);
        Eryon(eryon);
        K17(relay);
        Blockade(nox);
        Factory(ader);
        Citadel(fortress);
        Escape(escape);
        Home(home);
        Atmosphere(earth, 5, 27);
        Atmosphere(ascent, 23, 43);
        Atmosphere(home, 36, 4);
        foreach (var zone in nodes) DressZone(zone, zone.id == "ciudadela" ? -52 : -18, zone.id == "tierra" ? 48 : 98);
        Transit(earth, new(29,22,0), "VENN · RADIO|Tienes altura. No sueltes la proa hasta ver el borde de las nubes.");
        Transit(ascent, new(68,40,0), "BEL|Veo Vesper. Las luces frías del muelle dan al corredor.");
        Transit(nodes[2], new(65,17,0), "SERA · RADIO|Los restos de Kael están al otro lado de las antenas. Busca el dique bajo el cinturón.");
        Transit(nodes[3], new(73,20,0), "BEL|El censo apunta a Neral. Buscaré una cubierta despejada.");
        var neralDeparture = Transit(neral, new(87,19,0),
            "SERA · RADIO|Ven hacia el brillo de las geodas. Las familias están en el refugio.");
        Patrol(neral, neralDeparture, new(55,16,0), 20, 7);
        Transit(eryon, new(93,21,0), "SERA · RADIO|Ya cruzaron. Las antenas que ves delante son K-17.");
        var relayDeparture = Transit(relay, new(90,19,0), "BEL|Frecuencias cargadas. Voy hacia el bloqueo.");
        Patrol(relay, relayDeparture, new(47,16,0), 22, 8);
        Transit(nox, new(91,9,0));
        Transit(ader, new(86,21,0), "BEL|Pase confirmado. Salgo de Ader hacia el hangar de mantenimiento.");
        var fortressDeparture = Transit(fortress, new(93,21,0),
            "REN|Las naves de los prisioneros ya están saliendo. Vamos detrás.");
        Patrol(fortress, fortressDeparture, new(34,14,0), 25, 9);
        Patrol(fortress, fortressDeparture, new(62,18,0), 30, 10);
        Shipment(nodes[3],"registro",140,40,45,20,0);
        Shipment(neral,"traslado",230,85,60,40,5);
        Shipment(eryon,"combate",110,60,50,35,15);
        Shipment(relay,"frecuencias",130,60,75,40,10);
        Shipment(ader,"ruta",390,190,180,110,55);
        ReturnBridges(earth,"combate");
        // La pasarela de detención se abre al rescatar a Ren para que pueda cruzar al archivo.
        ReturnBridges(fortress,"ren");
        foreach (var zone in nodes.Skip(2).Take(7))
            if (!zone.flightOnly) ReturnBridges(zone,zone.beats.Last(b => b.action is ChapterAction.Interact or ChapterAction.Defend).id.Split('.')[1]);
        Cover(neral.transform,55,2,-4.85f);
        Cover(eryon.transform,80,2.5f,-3.7f);
        Cover(relay.transform,69,1.2f,-4.5f);
        Cover(ader.transform,58,1.25f,-3.6f);
        Cover(fortress.transform,77,2.6f,-5.4f);
        Cover(fortress.transform,84,2.6f,-3);
    }

    ChapterBeat Transit(ChapterLocation zone, Vector3 p, params string[] lines)
    {
        Vector3 from = zone.beats[^1].action == ChapterAction.Fly
            ? zone.beats[^1].target.localPosition
            : new Vector3(zone.safeFoot.localPosition.x, 5, 0);
        var connection = Flight(zone, "travesia", p, "Sigue el corredor de salida", lines);
        int count = Mathf.CeilToInt(Vector2.Distance(from, p) / 13);
        for (int i = 1; i < count; i++)
        {
            var position = Vector3.Lerp(from, p, (float)i / count) + new Vector3(0, -2.4f, 4.8f);
            var fixture = Group(connection.target, "Transpondedor de ruta", position - p);
            Cube(fixture, "Montura", Vector3.zero, new(.62f,.85f,.65f), steel);
            Cube(fixture, "Reflector", new(0,.18f,-.35f), new(.46f,.33f,.19f),
                zone.id is "nox" or "ciudadela" or "ader" ? violet : cyan);
        }
        return connection;
    }

    void Workshop(ChapterLocation zone)
    {
        zone.startOnFoot = true;
        var t = zone.transform;
        Dock(zone, -4, 0);
        EarthDeck(t, 5, 17, 0);
        EarthDeck(t, 18.4f, 44, .4f);
        Bulkheads(t, 4, 43, 6, 5.5f, rust, amber);
        Crates(t, (6,0), (19,.4f), (40,.4f));
        Capsule(t, new Vector3(6, .65f, -2.4f));
        var gantry = Group(t, "Andamio del reactor", new(-6,0,1.5f));
        Cube(gantry, "Grúa", new(0,2,0), new(.47f,4,.42f), rust);
        Cube(gantry, "Puente", new(1,4,0), new(4,.42f,.42f), trim);
        Cube(gantry, "Cable", new(2.5f,3,0), new(.1f,2,.1f), amber);
        Change(zone, gantry.gameObject, "venn", false);
        Supply(zone, "tuercas", "scrap", 8, 3, 0);
        Supply(zone, "primeros-auxilios", "medkit", 2, 12, 0);
        Supply(zone, "conector", "electronics", 4, 21, .4f);
        Checkpoint(t, 22, .4f);
        var brother = Civilian(t,"Ren", new(26,.4f,-3.2f), rust);
        Change(zone, brother.gameObject, "captura", false);
        var shuttle = Model(t, "Lanzadera de detención", "Satelite_Chatarra", new(32,2,1.9f), 5);
        zone.abduction = shuttle;
        Change(zone, shuttle.gameObject, "captura", true, "combate");
        Beat(zone, "taller", ChapterAction.Radio, "Revisa el taller.",
            "TIERRA · DISTRITO SUR|Hace diecisiete años que llegaron de las estrellas. Controlan las comunicaciones y sus androides, los Penitentes, patrullan las calles.",
            "BEL|Otro día de trabajo y el Outcast vuela. Si encuentro las piezas del reactor…",
            "REN · RADIO|Vale. Antes de enfadarte, ven a ver lo que he hecho. Estoy en la antena del barrio.",
            "TALLER|Camina con WASD. E recoge suministros. I o Tab abre la mochila. Corre con Mayús y salta con Espacio.");
        Relay(zone, 9, 0, "capsula", "Comprobar el seguro de la cápsula →",
            "BEL|Una sola plaza. Y aún no funciona el piloto automático.",
            "REN · RADIO|Entonces habrá que volver juntos en la nave. Date prisa.");
        Relay(zone, 25,.4f,"captura","Encontrar a Ren al otro lado del corte →",
            "BEL|¿Usaste los acopladores del reactor para un transmisor?",
            "REN|La gente del norte lleva tres días sin poder avisar a sus familias.",
            "BEL|No podemos hacernos cargo de todos.",
            "REN|No estoy hablando de todos. Estoy hablando de alguien.",
            "REN|Espera. He interceptado una lista. Nombres de prisioneros, canales de control… Bel, están rastreando el enlace.",
            "PENITENTE|Técnico localizado. Traslado autorizado.",
            "BEL|¡Ren! ¡Suéltalo!",
            "REN|¡El receptor, Bel! ¡No dejes que se lo lleven!");
        Enemy(zone, "vigia", "Penitent_Watcher", 33,.4f, EnemyRank.Unit);
        Enemy(zone, "refuerzo", "Penitent_Watcher", 39,.4f, EnemyRank.Unit, -5.6f);
        Beat(zone, "combate", ChapterAction.Clear, "Clic: golpe · mantén clic derecho y dispara con izquierdo.",
            "BEL|¡La lanzadera…! No puedo alcanzarla.",
            "VENN|Estás herida. Apóyate en mí. Todavía podemos terminar la nave.");
        Change(zone, Civilian(t,"Venn", new(7,0,-3),trim).gameObject,"combate",true);
        Relay(zone, 7,0,"venn","Volver al taller con Venn ←",
            "VENN|He sacado los acopladores de mi generador. El reactor ya responde.",
            "BEL|¿Y cómo vas a mantener el taller?",
            "VENN|Los vecinos me han tendido un cable. Toma el receptor de Ren. En Vesper hay alguien que puede leer esos datos.",
            "BEL|Voy a traerlo a casa.");
        Beat(zone, "salida", ChapterAction.Board, "Vuelve al centro de la nave y pulsa E para embarcar ←",
            "VENN · RADIO|Despega con W. Sigue el corredor por encima de las grúas. Si te alcanzan, continúa el ascenso.");
    }

    void Blockade(ChapterLocation zone)
    {
        var t = zone.transform;
        zone.flightOnly = true;
        Dock(zone, -4, 0);
        Flight(zone,"permiso",new(12,11,0),"Cruza la primera baliza",
            "CONTROL DE NOX|Frecuencia de K-17 verificada. Mantenga el rumbo.",
            "CONTROL DE NOX|Discrepancia de tripulación. Identificación revocada.",
            "SERA · RADIO|¡Te han visto! Hay una entrada de servicio debajo del anillo.");
        var crossing = Flight(zone,"bloqueo",new(62,7,0),"Cruza la salida de mantenimiento",
            "BEL|La antena exterior se ha partido. Casco y propulsión responden.",
            "SERA · RADIO|Te recibo a saltos. Ve al taller de Ader. No intentes cruzar otra vez sin revisar el enlace.");
        Patrol(zone,crossing,new(24,14,0),25,10);
        Patrol(zone,crossing,new(42,7,0),30,11);
        Patrol(zone,crossing,new(55,16,0),20,8);
        for (int i = 0; i < 4; i++)
        {
            float x = 17 + i * 12;
            Arch(t,x,0,violet,true);
            Hazard(t,"Barrera pulsante",new(x, i % 2 == 0 ? 6 : 13,0), new(1.3f,7,4),violet,true,12);
            Cube(t,"Soporte del bloqueo",new(x, i % 2 == 0 ? 1 : 21,0),new(2,6,3),basalt,true);
        }
        Model(t, "Anillo de mantenimiento", "Portal_Ascenso", new(62,7,6), 9);
    }

    void Factory(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone,-4,0);
        Deck(t,5,22,0);
        Deck(t,24,53,.65f);
        Deck(t,55,81,1.25f);
        Bulkheads(t,5,80,5,7,steel,violet);
        TradingStations.Ader(t, steel, trim, cyan, amber);
        Supply(zone,"enfermeria","medkit",4,11,0);
        Supply(zone,"carga","ore",15,17,0);
        Supply(zone,"placas","scrap",26,26,.65f);
        Supply(zone,"placas-logicas","electronics",10,47,.65f);
        Supply(zone,"resonadores","crystal",6,69,1.25f);
        for (int i = 0; i < 7; i++)
        {
            float x = 23 + i * 6;
            Cube(t,"Pistón suspendido",new(x,5.6f,.9f),new(.44f,3,.44f),trim);
            Cube(t,"Molde de torso",new(x,3.65f,.9f),new(1.4f,1.2f,.72f),steel);
            Cube(t,"Visor sin activar",new(x,3.92f,.51f),new(.72f,.14f,.09f),violet);
        }
        for (int i = 0; i < 4; i++)
            Change(zone, Civilian(t,"Operario",new(65 + i*1.5f,1.25f,-1), i % 2 == 0 ? trim : rust).gameObject,"ruta",false);
        Hazard(t,"Fundición",new(31,1,-4),new(2,.65f,5.4f),amber,true,16);
        Hazard(t,"Prensa",new(51,1,-4),new(1.5f,.65f,6),amber,true,17);
        Enemy(zone,"seguridad","Penitent_Watcher",19,0,EnemyRank.Veteran);
        Enemy(zone,"martir","Mechanical_Martyr",43,.65f,EnemyRank.Veteran);
        Enemy(zone,"guardia","Penitent_Flagellant",64,1.25f,EnemyRank.Veteran);
        Checkpoint(t,35,.65f);
        Relay(zone,14,0,"turno","Contactar con la cuadrilla del turno →",
            "OPERARIA|Nos obligan a fabricar a nuestros propios carceleros. Puedo darte un código de la Ciudadela.",
            "BEL|¿Dónde está el bloqueo de los trabajadores?",
            "OPERARIA|Al fondo. Si abres la ruta de mantenimiento podremos salir todos.");
        Beat(zone,"combate",ChapterAction.Clear,"Despeja la fábrica. Aléjate cuando crezca la franja luminosa.");
        var bars = Cube(t,"Reja del túnel",new(75,2.85f,.5f),new(3,3.2f,.4f),trim);
        Change(zone,bars,"ruta",false);
        Relay(zone,74,1.25f,"ruta","Liberar la ruta de los trabajadores →",
            "SISTEMA|Cierres desactivados. Ruta de mantenimiento libre.",
            "OPERARIA|Toma mi pase. La puerta del hangar también responde a esta clave.",
            "BEL|Sera, van hacia ti. Cuida de ellos.",
            "SERA · RADIO|Te estaremos esperando.",
            "ADER|Último puerto de servicio. Prepara la nave antes de entrar en la Ciudadela.");
    }

    void Escape(ChapterLocation zone)
    {
        zone.flightOnly = true;
        var t = zone.transform;
        Dock(zone,-4,0);
        zone.capsule = Capsule(t,new(0,0,0));
        zone.capsule.gameObject.SetActive(false);
        var flight = Flight(zone,"corredor",new(47,15,0),"Cruza la brecha superior",
            "REN|Las otras naves ya están fuera. Llevamos los archivos.",
            "BEL|Aguanta un poco más. Ahí está la Tierra.");
        Patrol(zone,flight,new(9,10,0),25,9);
        Patrol(zone,flight,new(27,16,0),30,12);
        Patrol(zone,flight,new(39,9,0),25,11);
        Hazard(t,"Cortina de salida",new(19,12,0),new(2,7,4),violet,true,14);
        Hazard(t,"Cortina de salida",new(33,6,0),new(2,6,4),violet,true,16);
        for (int i = 0; i < 8; i++)
            Model(t,"Restos de la flotilla","Satelite_Chatarra",new(i*9, i % 2 == 0 ? 3 : 22,6),3.6f);
        var last = Flight(zone,"trayectoria",new(51,10,0),"Entra en la trayectoria terrestre",
            "OUTCAST · ALERTA|Impacto en el estabilizador. Control automático perdido. Impulso desconectado.",
            "REN|Puedo puentearlo, si me das unos minutos.",
            "BEL|No los tenemos. Lleva los archivos a la cápsula. Yo mantendré el rumbo.");
        Patrol(zone,last,new(60,12,0),35,12);
        var eject = Flight(zone,"expulsion",new(68,10,0),"Alinea el Outcast con el corredor de la cápsula",
            "REN|Solo hay una plaza. Dijiste que volveríamos juntos.",
            "BEL|Lo sé.",
            "BEL|No dejes que termine aquí.",
            "REN|No sé qué voy a hacer sin ti.",
            "BEL|Lo mismo que has hecho siempre. Ayudar a alguien.",
            "BEL|Te quiero, pequeño.");
        eject.action = ChapterAction.Eject;
        Hazard(t,"Fragmentos en reentrada",new(78,12.5f,0),new(5,3.6f,4),amber,false,12);
        Flight(zone,"separacion",new(98,4,0),"Mantén el Outcast dentro de la trayectoria",
            "REN · RADIO|Bel, por favor… Sigue hablando.",
            "BEL|Es bonita desde aquí.",
            "BEL|Ya puedes volver a casa.",
            "ÓRBITA TERRESTRE|El Outcast se desintegra al entrar en la atmósfera. Bel muere a los mandos. La cápsula sigue su descenso.");
    }

    void Home(ChapterLocation zone)
    {
        var t = zone.transform;
        zone.landingDeck = EarthDeck(t,-12.5f,5,0);
        EarthDeck(t,5,46,0);
        zone.capsule = Capsule(t,new(-6,.68f,0));
        Flight(zone,"descenso",new(-15,13,0),"Desciende hacia la costa",
            "REN · RADIO|Bel… Tengo el receptor. Estoy entrando en la atmósfera. ¿Sera, me recibes?",
            "SERA · RADIO|Te recibo. Busca la explanada bajo la señal. Frena antes de aterrizar.");
        Beat(zone,"aterrizaje",ChapterAction.Land,"Aterriza y sal de la cápsula");
        LightAt(t,new(-10,1.4f,0),new(1,.73f,.44f),5,8);
        LightAt(t,new(2,1.4f,0),new(1,.73f,.44f),5,8);
        for (int i = 0; i < 12; i++)
        {
            float x = -11 + i * 1.75f;
            Cube(t, "Restos de la caída", new(x,.06f,-1 - .42f * (i % 4)),
                new(.7f + .35f * (i % 3), .12f, .45f), i % 4 == 0 ? rust : ash);
        }
        LightAt(t,new(-4,2.75f,-4.5f),new(1,.64f,.4f),7,6);
        zone.passenger = Civilian(t,"Ren",new(-4,0,-4),rust);
        AnimateCivilian(zone.passenger);
        for (int i = 0; i < 8; i++) EarthRock(t,"Ladera",new(i * 7 - 6,-1,5),5 + i % 4);
        Model(t,"Antena de emergencia","Satelite_Chatarra",new(12,1.6f,0),3);
        Change(zone,Civilian(t,"Sera",new(14,0,-3),trim).gameObject,"senal",true);
        Beat(zone,"despertar",ChapterAction.Radio,"Salir de la cápsula",
            "TIERRA · AMANECER|La costa vuelve a estar en silencio. Al este parpadea la luz de una antena.",
            "REN|¿Sera? ¿Me oyes? Tengo que llegar a esa señal.");
        Relay(zone,12,0,"senal","Activar la señal de rescate","REN|Aquí Ren. Tengo los archivos. Vengo… Vengo solo.");
        Beat(zone,"entrega",ChapterAction.Radio,"Entregar los archivos a Sera",
            "SERA|Te tengo. Ya estás en casa.",
            "REN|Ella quería que llegaran a todos. Aquí está el dispositivo.",
            "SERA|Vamos a buscarlos. Pero hoy no tienes que hacer nada más. Vamos a descansar.",
            "SEIS MESES DESPUÉS|Los datos permitieron localizar prisioneros y liberar varios asentamientos. La invasión continúa. En el sur, la red vecinal vuelve a funcionar.");
        var town = Group(t,"Taller comunitario",Vector3.zero);
        Bulkheads(town,19,45,6,5,trim,amber);
        Civilian(town,"Niña",new(28,0,-3),trim,.68f);
        Cube(town,"Marco de la foto",new(40,1.5f,-1),new(1.65f,2,.18f),ivory);
        Cube(town,"Retrato",new(40,1.5f,-1.14f),new(1.43f,1.8f,.1f),steel);
        var portrait = Group(town, "Foto de Bel", new(40,.68f,-1.34f));
        portrait.localRotation = Quaternion.Euler(0,180,0);
        portrait.localScale = new(.94f,.94f,.16f);
        new PlaygroundFactory().InstantiateModel("Piloto_Rebelde", portrait, "Bel", reuseMaterials: true);
        LightAt(town,new(40,2.3f,-2.5f),new(1,.79f,.57f),4,3);
        Cube(town,"Repisa",new(40,.44f,-1.14f),new(3,.12f,.7f),trim);
        for (int i = 0; i < 3; i++)
        {
            float x = i == 0 ? 38.83f : 40.98f + .25f * (i - 1);
            float h = .16f + .07f * i;
            Cube(town,"Vela",new(x,.5f+h*.5f,-1.32f),new(.15f,h,.15f),ivory);
            Cube(town,"Llama",new(x,.58f+h,-1.32f),new(.08f,.12f,.08f),amber);
        }
        Cube(town,"Banco de radio",new(29,.76f,-2.23f),new(2.5f,.15f,1),trim);
        Cube(town,"Transmisor",new(29,1.14f,-2.4f),new(.76f,.62f,.45f),rust);
        Change(zone,Cube(town,"Canal norte",new(29,1.21f,-2.64f),new(.53f,.15f,.08f),cyan),"reparar",true);
        Change(zone,town.gameObject,"entrega",true);
        Relay(zone,28,0,"reparar","Reparar el transmisor de la niña",
            "NIÑA|Se me cayó. Mi mamá está en el norte y no puedo llamarla.",
            "REN|Mira, este cable se había soltado. Prueba ahora.",
            "NIÑA|¡Funciona! Pero… No tengo nada para pagarte.",
            "REN|No hace falta.");
        Relay(zone,40,0,"foto","Mirar la foto de Bel",
            "REN|Hoy sí ha llegado la señal hasta el norte, Bel.",
            "OVERBORNE|No siempre podremos cambiar el mundo. Pero siempre podemos hacer algo para mejorar la vida de alguien más.");
    }
}
