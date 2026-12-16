using System.Linq;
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
        TradingStations.OrbitCache(t, steel, amber, physicalPresentation: true);
        Flight(zone,"ascenso",new(4,31,0),"Gana altura entre las nubes",
            "VENN · RADIO|Suelta los mandos para estabilizarte. Mayús da impulso, pero consume más combustible. Espacio frena.",
            "BEL|Veo una patrulla. Intentaré perderla.",
            "VENN · RADIO|Apunta con el ratón. Clic izquierdo o G dispara. Si te alcanzan, evita el siguiente pulso para recargar el escudo.");
        var pursuit = Flight(zone,"persecucion",new(41,34,0),"Sal de la atmósfera",
            "VENN · RADIO|Ya casi… Sera sabrá…",
            "RECEPTOR|Señal perdida.",
            "BEL|Así que eso es la Tierra. Desde aquí ni siquiera se ven las alambradas.",
            "O V E R B O R N E|Vesper al alcance.");
        Patrol(zone,pursuit,new(15,36,0),20,6);
        Patrol(zone,pursuit,new(28,32,0),15,7);
        Hazard(t,"Turbulencia",new(21,40,0),new(4,2,3),amber,false,6);
        Model(t,"Restos de antena","Satelite_Chatarra",new(21,40,1),3);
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
        Model(t, "Antena de aduanas", "Satelite_Chatarra", new Vector3(5, 4.8f, 17), 8.5f);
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
        TradingStations.Vesper(t, steel, trim, cyan, amber);
        Supply(zone, "salvamento", "scrap", 24, 10, 0);
        Supply(zone, "repuesto", "repair", 2, 14, 0);
        Supply(zone, "suministros", "medkit", 2, 17.5f, 0);
        Supply(zone, "recarga", "fuel", 2, 24.5f, .6f);
        Checkpoint(t, 39, 1.35f);
        Supply(zone, "circuitos", "electronics", 8, 44, 1.35f);
        Supply(zone, "calibración", "ore", 7, 56, 1.35f);
        Supply(zone, "consola", "basalt", 8, 63, 1.35f);
        Civilian(t,"Comerciante",new(16.6f,0,-2.85f),trim);
        Civilian(t,"Estibadora",new(13,0,-3),rust);
        Cube(t, "Mesa de reparto", new(15,.82f,-2), new(5,.15f,1.2f), ivory);
        for (int i = 0; i < 6; i++)
            Cube(t, "Ración para llevar", new(13 + i * .7f,1,-2), new(.45f,.2f,.35f), i % 2 == 0 ? amber : rust);
        Relay(zone, 15.5f, 0, "comedor", "Hablar con el comerciante junto al comedor →",
            "COMERCIANTE|¿Vas a sentarte? Acaban de traer otra olla.",
            "BEL|¿Cuánto cuesta un plato?",
            "COMERCIANTE|Los que pueden, aportan. Los que no, ayudan de otra manera.",
            "BEL|¿Y el que no puede hacer ninguna de las dos cosas?",
            "COMERCIANTE|Come igual.",
            "COMERCIANTE|Tienes cara de llevar dos turnos sin dormir. Come. El repetidor está al fondo de la galería.");
        Relay(zone, 67, 1.35f, "sera", "Conectar el receptor al final de la galería →",
            "SERA · RADIO|¿Venn? Esa frecuencia llevaba años en silencio.",
            "BEL|Me llamo Bel. Los Penitentes se llevaron a mi hermano. Es técnico de comunicaciones.",
            "SERA · RADIO|Los transportes aún registran sus escalas en Kael. Te envío la ruta.",
            "BEL|Gracias. No creí que alguien fuera a contestar.",
            "SERA · RADIO|Déjalo encendido. En el muelle puedes depositar materiales en el baúl y mejorar tu equipo en Ingeniería.");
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
            float size = 3.2f + i % 4;
            var rock = Model(t, "Fragmento del cinturón", "Asteroide_Mineral", positions[i], size);
            rock.localRotation = Quaternion.Euler(13 * i, 24 * i, 32 * i);
            if (i % 2 == 0) rock.gameObject.AddComponent<SphereCollider>().radius = size * .37f;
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
        var sweep = Flight(zone,"dique",new(-13,5,0),"Vuelve sobre las luces del dique",
            "TRANSPORTE · SOCORRO|Perdimos un depósito al cruzar el cinturón. ¿Alguien puede cedernos combustible?",
            "BEL|Sera, si me detengo y el convoy sale…",
            "SERA · RADIO|Si puedes hacer algo, hazlo. Si no, pasaré el aviso.");
        Patrol(zone,sweep,new(-5,10,0),20,8);
        Enemy(zone,"vigilante","Penitent_Watcher",24,.65f,EnemyRank.Unit);
        Enemy(zone,"incensario","Penitent_Censer",40,1.4f,EnemyRank.Unit);
        Enemy(zone,"flotante","Floating_Sentinel",53,1.4f,EnemyRank.Unit);
        Beat(zone,"combate",ChapterAction.Clear,"Despeja el dique minero. La ayuda al transporte es opcional.");
        var sos = Group(t, "Transporte a la deriva", Vector3.zero);
        zone.distress = sos.gameObject;
        Model(sos,"Transporte averiado","Satelite_Chatarra",new(11,1.7f,4),4);
        Relay(zone,9,0,"auxilio","Auxiliar al transporte · 8 de combustible (opcional)");
        Relay(zone,60,1.4f,"registro","Consultar el registro de traslados →",
            "REGISTRO|Convoy de prisioneros. Escala técnica: colonia de Neral.",
            "BEL|Aquí está su código de receptor. Ren iba a bordo.");
    }

    void Neral(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        TradingStations.Neral(t, steel, trim, cyan, amber);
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
        Supply(zone, "casco-caído", "scrap", 14, 11, 0);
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
        for (int i = 0; i < 3; i++)
        {
            float x = 7 + i*3.5f;
            Cube(t,"Vivienda vacía",new(x,1.65f,1),new(3.3f,3.3f,1.2f),trim);
            Cube(t,"Puerta abierta",new(x,1.07f,.35f),new(1.16f,2.14f,.15f),steel);
            Cube(t,"Foto de familia",new(x+1,1.47f,.25f),new(.45f,.57f,.09f),ivory);
        }
        Cube(t,"Camión de juguete",new(7,.15f,-2.9f),new(.58f,.27f,.23f),rust);
        Cube(t,"Cabina de juguete",new(7.16f,.35f,-2.9f),new(.23f,.25f,.23f),amber);
        Supply(zone,"trastienda","electronics",5,16,0,-.7f);
        Relay(zone,8,0,"recuerdo","Examinar las casas vacías →",
            "ORDEN DE REUBICACIÓN|Abandonen las viviendas. Solo se permite lo que quepa en una mano.",
            "BEL|Ese camión… Ren tenía uno igual.",
            "RECUERDO · BEL|¡Era tu última ración! ¿Y mañana qué vas a comer?",
            "RECUERDO · REN|Él no tiene suficiente para hoy.",
            "RECUERDO · BEL|Toma la mitad de la mía. Y deja de mirarme así.");
        Beat(zone, "combate", ChapterAction.Clear, "Despeja las terrazas de Neral.");
        Relay(zone,87,2.65f,"traslado","Buscar a Ren entre los prisioneros →",
            "CENSO|Ren · comunicaciones. Estado: vivo. Asignación forzosa: archivo de control.",
            "BEL|¡Sera, está vivo! Tengo su número, pero la dirección está cortada.",
            "SERA · RADIO|Ven a Eryon. Aquí tengo el resto del índice.");
    }

    void K17(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);
        TradingStations.K17(t, steel, trim, violet, amber);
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
        Enemy(zone, "arconte", "Penitent_Archon", 72, 1.2f, EnemyRank.Elite);
        Enemy(zone, "flotante", "Floating_Sentinel", 79, 1.2f, EnemyRank.Veteran);
        Relay(zone,8,0,"interrogatorio","Usar el módulo de Sera en el primer enlace →",
            "ARCHIVO · INTERROGATORIO|Tu trabajo mantendrá el orden. Todo será más fácil.",
            "REN · GRABACIÓN|¿Para quién?",
            "ARCHIVO|Sujeto transferido al sector de detención de la Ciudadela.");
        Beat(zone, "combate", ChapterAction.Clear, "Neutraliza la guardia de K-17.");
        Relay(zone,86,1.2f,"frecuencias","Copiar las frecuencias del bloqueo →",
            "BEL|Celda 14. Y aquí están las frecuencias de paso por Nox…",
            "BEL|Sera, te estoy enviando algo más. Son los registros de los otros prisioneros. Hay direcciones completas.",
            "SERA · RADIO|Recibido. Ya podemos empezar a buscarlos.");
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
        Supply(zone, "cartucho", "fuel", 2, 10, 0);
        Supply(zone, "geoda", "ore", 13, 24, .55f);
        Supply(zone, "enclave", "crystal", 5, 37, 1.25f);
        Checkpoint(t, 54.5f, 1.85f);
        Supply(zone, "restos", "scrap", 12, 59, 1.85f);
        Supply(zone, "veta-antigua", "crystal", 7, 81, 2.5f);
        Supply(zone,"dispensario","medkit",3,64,1.85f);
        Checkpoint(t,70,2.5f);
        Civilian(t,"Sera",new(77,2.5f,-2.65f),trim);
        for (int i = 0; i < 5; i++)
            Change(zone,Civilian(t,"Refugiado",new(79 + i*1.8f,2.5f,-1),i % 2 == 0 ? rust : ivory).gameObject,"combate",false);
        var meeting = Relay(zone,77,2.5f,"sera","Llegar al refugio de Sera →",
            "SERA|Ren encontró los enlaces entre las cárceles y las fábricas de los invasores. Necesitamos los archivos que faltan.",
            "BEL|Necesito a mi hermano.",
            "SERA|Y te ayudaré a encontrarlo. Espera… ¡Están sobre el refugio!",
            "BEL|Saca a las familias. Yo cubro la compuerta.");
        Enemy(zone,"incursion","Penitent_Flagellant",85,2.5f,EnemyRank.Unit);
        Enemy(zone,"segunda-linea","Penitent_Watcher",70,2.5f,EnemyRank.Veteran,-5,delay:6);
        Enemy(zone,"flagelante","Penitent_Flagellant",86,2.5f,EnemyRank.Veteran,delay:13);
        Defend(zone,meeting,"Protege la evacuación cerca de Sera",20,
            "SERA|Las familias están a bordo. Las naves esperan bajo la cubierta del refugio.",
            "BEL|Vuelvo al Outcast. Las acompañaré hasta que crucen.",
            "BEL|¿Por qué me ayudas? Ni siquiera me conocías.",
            "SERA|Porque si nadie ayuda a nadie, ellos ya ganaron.");
        var escort = Flight(zone,"espacio",new(78,21,0),"Escolta a los transportes civiles",
            "SERA · RADIO|Transportes a salvo. Ya tienes el módulo que abre el relé K-17.");
        Patrol(zone,escort,new(34,19,0),20,8);
        Patrol(zone,escort,new(57,16,0),25,9);
        zone.transports = Group(t, "Transportes de evacuación", new(26,9,3));
        for (int i = 0; i < 2; i++)
        {
            var shuttle = Group(zone.transports, "Transporte civil", new(-i*6, -i*2.5f, 0));
            Cube(shuttle,"Bodega presurizada",Vector3.zero,new(3.9f,1.4f,1.6f),trim);
            Cube(shuttle,"Cabina",new(1.65f,.3f,-.25f),new(1.6f,.86f,1.6f),ivory);
            Cube(shuttle,"Ventanilla",new(1.68f,.32f,-1.08f),new(.8f,.38f,.15f),cyan);
            Cube(shuttle,"Motor auxiliar",new(-2.09f,0,0),new(.6f,.57f,1.4f),amber);
        }
        zone.transports.gameObject.SetActive(false);
        Change(zone,Cube(t,"Restos del ataque",new(82,2.84f,-1),new(4,.68f,1.4f),ash),"combate",true);
    }

    void Citadel(ChapterLocation zone)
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
        Deck(t,16,33,.3f);
        Cube(t,"Pasarela de mantenimiento",new(40,.98f,-7),new(18,.5f,1.75f),trim,true);
        Hazard(t, "Pulso del puente", new Vector3(39, 1.63f, -3.8f), new Vector3(2.1f, .55f, 4.1f), violet, true, 20);
        Supply(zone, "reserva", "fuel", 2, 4, 0);
        Supply(zone, "sellador", "repair", 1, 8, 0);
        Supply(zone, "enfermería", "medkit", 3, 26, .6f);
        var approach = Flight(zone,"aproximacion",new(-16,7,0),"Entra por el corredor de mantenimiento",
            "REN · GRABACIÓN|La puerta de mantenimiento usa una frecuencia de servicio. Si alcanza a alguien, es por abajo.",
            "BEL|Veo el muelle bajo la estructura. Voy a bajar.");
        Patrol(zone,approach,new(-26,16,0),27,10);
        Enemy(zone,"vigía-del-dique","Penitent_Watcher",14,0,EnemyRank.Veteran,beat:"ciudadela.acceso");
        Enemy(zone,"flotante-del-puente","Floating_Sentinel",36,1.25f,EnemyRank.Veteran,beat:"ciudadela.acceso");
        Beat(zone,"acceso",ChapterAction.Clear,"Entra por mantenimiento. Neutraliza a los dos guardias.");
        var cell = Group(t,"Celda 14",new(44,1.25f,-2));
        for (int i = -2; i <= 2; i++)
            Cube(cell,"Barrote",new(i*.54f,1.5f,0),new(.13f,3,.15f),trim);
        Change(zone,cell.gameObject,"ren",false);
        var ren = Civilian(t,"Ren",new(44,1.25f,-2.8f),rust);
        Change(zone,ren.gameObject,"ren",false);
        Relay(zone,44,1.25f,"ren","Liberar a Ren en la celda 14 →",
            "BEL|Ren…",
            "REN|¿Bel?",
            "BEL|Eres un idiota.",
            "REN|Supongo que encontraste un reactor.",
            "REN|El archivo central tiene las claves. Sin ellas no sabrán adónde llevan a los demás.",
            "BEL|Bien. Vamos juntos.");
        var atArchive = Civilian(t,"Ren",new(81,2.6f,-2.8f),rust);
        AnimateCivilian(atArchive, ren.localPosition, new(46,1.25f,-2.6f), new(48.5f,1.95f,-2.6f),
            new(61,1.95f,-2.6f), new(63,2.6f,-2.6f));
        Change(zone,atArchive.gameObject,"ren",true,"celdas");
        var hangar = Civilian(t,"Ren",new(1,0,-3),rust);
        AnimateCivilian(hangar, atArchive.localPosition, new(63,2.6f,-2.6f), new(61,1.95f,-2.6f),
            new(48.5f,1.95f,-2.6f), new(46,1.25f,-2.6f), new(42,1.25f,-1.1f),
            new(31.3f,1.25f,-1.1f), new(29,.6f,-2.6f), new(19.2f,.6f,-2.6f), new(17,0,-2.6f));
        Change(zone,hangar.gameObject,"celdas",true,"salida");
        Checkpoint(t, 66, 2.6f);
        Supply(zone, "última-guardia", "medkit", 2, 67.55f, 2.6f);
        var terminal = Relay(zone,81,2.6f,"archivo","Iniciar la descarga junto a Ren →",
            "REN|Solo necesito un poco de tiempo. Voy a copiar también los nombres que borraron del índice.",
            "BEL|Hazlo. Yo me encargo de la guardia.");
        Enemy(zone,"arconte","Penitent_Archon",90,2.6f,EnemyRank.Commander);
        Enemy(zone,"guardia","Penitent_Watcher",72,2.6f,EnemyRank.Veteran,-5.5f,delay:9);
        Defend(zone,terminal,"Cubre a Ren durante la descarga",18,
            "REN|Ya está. Tengo las claves. Bel, desde aquí puedo abrir las otras celdas.",
            "BEL|Ábrelas. Que salgan por mantenimiento.");
        for (int i = 0; i < 3; i++)
            Change(zone,Civilian(t,"Prisionera",new(84+i*2,2.6f,-1),trim).gameObject,"celdas",false);
        Relay(zone,85,2.6f,"celdas","Abrir todas las celdas →",
            "CONTROL|Bloque de detención abierto. Ruta al hangar habilitada.",
            "REN|Llevo el dispositivo. Te espero en la nave.");
        Beat(zone,"salida",ChapterAction.Board,"Regresa al hangar con Ren y embarca ←",
            "REN|Archivos a salvo. Estoy contigo.",
            "BEL|Vamos a casa. Sujeta el dispositivo; cruzaremos por encima del hangar.");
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
        Set(action, "physicalPresentation", true);
        var visual = Group(pickup, "Suministro", Vector3.down * .58f);
        switch (item)
        {
            case "ore": Model(visual, "Mineral", "Asteroide_Mineral", Vector3.zero, .8f); break;
            case "scrap": Model(visual, "Chatarra", "Satelite_Chatarra", Vector3.zero, .82f); break;
            case "basalt": Model(visual, "Basalto", "Roca_Estratificada", Vector3.zero, .78f); break;
            case "crystal": Model(visual, "Cristales", "Cristales_Voxel", Vector3.zero, .94f); break;
            case "medkit":
                Instance(Load<GameObject>($"Gameplay/Content/Inventario/{resource.nombre}.prefab"), visual, resource.nombre, Vector3.zero);
                break;
            default:
                bool fuel = item == "fuel";
                Cube(visual, "Contenedor", new Vector3(0,.3f,0), new Vector3(.58f,fuel ? .64f : .46f,.52f), fuel ? amber : steel);
                Cube(visual, "Tapa", new Vector3(0,fuel ? .62f : .49f,0), new Vector3(.65f,.10f,.57f), ivory);
                Cube(visual, "Indicador", new Vector3(0,.31f,-.267f), new Vector3(.44f,.11f,.035f), fuel ? rust : item == "repair" ? emerald : cyan);
                break;
        }
    }

    void Checkpoint(Transform t, float x, float y)
    {
        var zone = t.GetComponent<ChapterLocation>();
        var checkpoint = Group(t, $"{zone.id}.baliza-{zone.beacons.Length + 1}", new Vector3(x, y + .05f, Walkway));
        zone.beacons = zone.beacons.Append(checkpoint).ToArray();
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
        bool curtain = pulsing && span.y > span.x;
        var effect = Cube(root, "Plano luminoso", Vector3.zero,
            curtain ? new Vector3(.14f, span.y, span.z) : new Vector3(span.x, .09f, span.z), emission);
        var hazard = root.gameObject.AddComponent<ChapterHazard>();
        Set(hazard, "pulsing", pulsing);
        Set(hazard, "damage", damage);
        Set(hazard, "warning", effect.GetComponent<Renderer>());
        Set(hazard, "glow", LightAt(root, Vector3.up, emission.color, 3, 5));
        if (!pulsing) Dust(root, span, emission, 10);
        else if (curtain)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Cube(root, "Emisor", new(0, side * span.y * .5f, 0), new(span.x, .38f, span.z), trim);
                Cube(root, "Límite de campo", new(0, side * span.y * .5f, -span.z * .51f), new(span.x * .75f, .15f, .1f), emission);
            }
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
                Cube(root, "Aislador", new Vector3(side * span.x * .49f, -.24f, 0), new Vector3(.13f,.08f,span.z), trim);
        }
    }

    void Dock(ChapterLocation zone, float x, float y)
    {
        var t = zone.transform;
        zone.landingDeck = zone.id == "tierra" ? EarthDeck(t, x - 8.5f, x + 9, y) : Deck(t, x - 8.5f, x + 9, y);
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
        for (float seam = a + 3; seam < b; seam += 3)
            Cube(t, "Junta de placas", new(seam, y + .006f, -2.35f), new(.045f,.012f,12.06f), steel);
        if (a > 5) Cube(t, "Borde de salto", new(a+.09f,y+.016f,-3.9f),new(.18f,.03f,5),amber);
        if (b > 5) Cube(t, "Borde de salto", new(b-.09f,y+.016f,-3.9f),new(.18f,.03f,5),amber);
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
        for (int side = -1; side <= 1; side += 2)
            for (int n = 0; n < 3; n++)
                Cube(t, "Marca de senda", new(x + side*(width*.5f-.22f), y+.018f, -3.3f-n*.72f), new(.22f,.04f,.42f), amber);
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
        var pivot = Group(t, name, p);
        var model = Instance(asset, pivot, prefab, Vector3.zero).transform;
        // Los prefabs de la ruta de vuelo usan distintas escalas y orígenes de Blender.
        var meshes = model.GetComponentsInChildren<MeshRenderer>();
        if (meshes.Length == 0) throw new System.InvalidOperationException($"No hay mallas activas en {prefab}.");
        Bounds bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (!float.IsFinite(extent) || extent <= 0) throw new System.InvalidOperationException($"Escala inválida en {prefab}.");
        float factor = size / extent;
        Vector3 center = bounds.center;
        if (size <= 1) center.y = bounds.min.y;
        model.localPosition = -pivot.InverseTransformPoint(center) * factor;
        model.localScale *= factor;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var obstacle in model.GetComponentsInChildren<RocketRouteObstacle>(true)) obstacle.enabled = false;
        return pivot;
    }
}
