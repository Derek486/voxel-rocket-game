using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

public static class ShipValidation
{
    const string Pending = "Overborne.ShipValidation";
    const string Campaign = "Assets/Overborne/Escenas/Overborne.unity";
    static ShipSystems ship;
    static int phase;
    static float started, speedT1, speedT5;
    static double timeout;
    static readonly MethodInfo FlightDirection = typeof(NaveController).GetMethod("LeerDireccion",
        BindingFlags.Instance | BindingFlags.NonPublic);

    [MenuItem("Overborne/Validar nave modular")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Campaign);
        var campaign = Object.FindAnyObjectByType<ShipSystems>();
        Check(campaign != null && campaign.GetComponent<ShipWeaponMount>() != null,
            "Campaña cableada al carguero modular");
        Check(Object.FindAnyObjectByType<RocketRoute>().Nave == campaign.GetComponent<NaveController>(),
            "La ruta usa el carguero modular");
        Check(Object.FindObjectsByType<ResourcePickup>().Length >= 14, "Suministros reales en ambos extremos de la ruta");
        EditorSceneManager.OpenScene("Assets/Overborne/Escenas/Overborne_ChapterI.unity");
        var docks = Object.FindObjectsByType<ChapterLocation>(FindObjectsInactive.Include);
        Object.FindAnyObjectByType<ChapterSession>().ValidateGraph();
        Check(docks.Length == 12 && docks.All(zone => zone.landingDeck != null && zone.landingDeck.transform.IsChildOf(zone.transform)),
            "Todas las ubicaciones del capítulo tienen cubierta de atraque");
        EditorSceneManager.OpenScene(PlaygroundBuilder.ScenePath);
        Check(Object.FindObjectsByType<PlaygroundStation>().Any(s => s.Title == "Nave modular"), "Estación modular incluida");
        var slots = Object.FindObjectsByType<PlaygroundEnemySlot>(FindObjectsInactive.Include);
        foreach (EnemyArchetype type in Enum.GetValues(typeof(EnemyArchetype)))
            if (type != EnemyArchetype.Legacy)
                Check(slots.Any(slot => slot.Archetype == type), $"Falta un puesto de prueba para {type}");
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    public static void RenderTiers()
    {
        EditorSceneManager.OpenScene(PlaygroundBuilder.ScenePath);
        var ship = Object.FindAnyObjectByType<ShipSystems>();
        var catalog = new SerializedObject(ship).FindProperty("catalog").objectReferenceValue as ShipUpgradeCatalog;
        using var preview = new EngineeringPreview(catalog);
        var camera = Object.FindObjectsByType<Camera>().Single(value => value.targetTexture == preview.Texture);
        var destination = Environment.GetEnvironmentVariable("OVERBORNE_RENDER_DIR") ?? Path.GetTempPath();
        Directory.CreateDirectory(destination);
        for (int tier = 1; tier <= 5; tier++)
        {
            var state = new ShipUpgradeState();
            foreach (var category in ShipUpgradeCatalog.Categories) state = state.With(category, tier);
            preview.ShowShip(state);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = preview.Texture };
            RenderPipeline.SubmitRenderRequest(camera, request);
            if (tier == 1) RenderPipeline.SubmitRenderRequest(camera, request);
            var previous = RenderTexture.active;
            RenderTexture.active = preview.Texture;
            var capture = new Texture2D(preview.Texture.width, preview.Texture.height, TextureFormat.RGB24, false);
            capture.ReadPixels(new Rect(0, 0, capture.width, capture.height), 0, 0);
            File.WriteAllBytes(Path.Combine(destination, $"Overborne-T{tier}.png"), capture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.DestroyImmediate(capture);
        }
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Pending, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            phase = 0;
            timeout = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update += Step;
        };
    }

    static void Step()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup < timeout, $"Tiempo agotado en la fase {phase}");
            if (Time.time < .35f) return;
            if (phase == 0)
            {
                ship = Object.FindAnyObjectByType<ShipSystems>();
                Check(ship != null && ship.Boarding.Parked, "Despliegue sobre el tren de aterrizaje");
                var crew = Object.FindAnyObjectByType<CrewSession>();
                CheckHud(crew, false);
                CheckContinuousFire(crew);
                CheckPistolFeedback(crew);
                CheckPatrol(crew);
                EngineeringTransactions(crew);
                Transactions();
                InventoryTransactions();
                crew.Board(ship.Boarding);
                BeginFlight();
                phase = 1;
            }
            else if (phase == 1 && Time.time - started > 1.45f)
            {
                CheckHud(Object.FindAnyObjectByType<CrewSession>(), true);
                speedT1 = ship.Flight.Body.linearVelocity.magnitude;
                Check(speedT1 > 5, $"Aceleración T1: {speedT1:F2} m/s · {ship.Flight.Estado} · entrada {ship.Flight.DireccionSolicitada}");
                SetDirection(Vector2.zero);
                started = Time.time;
                phase = 2;
            }
            else if (phase == 2 && Time.time - started > 2.1f)
            {
                Check(ship.Flight.Estado == NaveController.NavigationState.Hovering, "La nave vuelve a flotación estable");
                Check(ship.Flight.Body.linearVelocity.sqrMagnitude < .001f && Mathf.Abs(ship.Flight.VelocidadAngular) < .01f &&
                    Mathf.Abs(Mathf.DeltaAngle(ship.Flight.AnguloActual, ship.Flight.AnguloReposo)) < .3f,
                    "La flotación no deriva ni gira");
                ship.Flight.Reiniciar();
                Check(ship.DebugConfigure(ship.Levels.With(ShipUpgradeCategory.Propulsion, 5), out string message), message);
                BeginFlight();
                phase = 3;
            }
            else if (phase == 3 && Time.time - started > 1.45f)
            {
                speedT5 = ship.Flight.Body.linearVelocity.magnitude;
                Check(speedT5 > speedT1 * 1.35f, $"La propulsión T5 supera T1 ({speedT5:F2} / {speedT1:F2} m/s)");
                ship.Flight.Reiniciar();
                ship.Flight.Body.position += Vector3.up * 2.4f;
                ship.Flight.Body.rotation = Quaternion.Euler(0, 0, -75);
                Physics.SyncTransforms();
                started = Time.time;
                phase = 4;
            }
            else if (phase == 4 && Time.time - started > .12f)
            {
                var crew = Object.FindAnyObjectByType<CrewSession>();
                Check(!ship.Boarding.Parked, "Prueba de recursos mientras la nave está en el aire");
                FlightResources(crew);
                Check(ship.Flight.Estado == NaveController.NavigationState.Landing, "E inicia el descenso asistido");
                started = Time.time;
                phase = 5;
            }
            else if (phase == 5 && (ship.Boarding.Parked || Time.time - started > 5))
            {
                Check(ship.Boarding.Parked, $"El atraque se completa con la nave estable · {ship.Flight.Estado}");
                var crew = Object.FindAnyObjectByType<CrewSession>();
                Check(crew.Disembark() && crew.Mode == CrewSession.TravelMode.Foot, "Desembarque después del atraque");
                EditorSceneManager.LoadSceneInPlayMode(Campaign, new LoadSceneParameters(LoadSceneMode.Single));
                started = Time.time;
                phase = 6;
            }
            else if (phase == 6 && Time.time - started > .35f)
            {
                ship = Object.FindAnyObjectByType<ShipSystems>();
                PrivateField("autoSave", typeof(ShipSystems)).SetValue(ship, false);
                var crew = Object.FindAnyObjectByType<CrewSession>();
                Check(ship.Boarding.Parked && crew.Mode == CrewSession.TravelMode.Pilot && crew.CurrentShip == ship.Boarding,
                    "Campaña empieza a bordo en la plataforma A");
                Check(crew.Disembark(), "Salida exterior en campaña");
                Check(RocketRouteTags.FindShip(ship.GetComponentInChildren<BoxCollider>()) == ship.Flight,
                    "Los colliders modulares se reconocen en las balizas y recargas");
                End(null);
            }
        }
        catch (Exception error) { End(error); }
    }

    static void CheckHud(CrewSession crew, bool pilot)
    {
        var root = crew.Panels.GetComponent<UIDocument>().rootVisualElement;
        Check(root.Q("HUD terrestre").style.display == (pilot ? DisplayStyle.None : DisplayStyle.Flex) &&
              root.Q("HUD de la nave").style.display == (pilot ? DisplayStyle.Flex : DisplayStyle.None),
            "Solo se muestra el HUD del modo activo");
    }

    static void CheckContinuousFire(CrewSession crew)
    {
        var weapon = crew.Weapon;
        var cooldown = PrivateField("readyAt", typeof(GroundWeapon));
        var visible = PrivateField("reticleVisible", typeof(CrewSession));
        var focus = PrivateField("applicationFocused", typeof(CrewSession));
        var pointer = PrivateField("reticlePosition", typeof(CrewSession));
        var camera = (Camera)PrivateField("aimCamera", typeof(CrewSession)).GetValue(crew);
        var update = typeof(CrewSession).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        var lateUpdate = typeof(CrewSession).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        bool wasFocused = (bool)focus.GetValue(crew);
        WithKeyboard(crew, _ =>
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            focus.SetValue(crew, true);
            try
            {
                Vector2 center = camera.pixelRect.center;
                var aiming = new MouseState { position = center }.WithButton(MouseButton.Right);
                Tick(aiming);
                Check((bool)visible.GetValue(crew) && weapon.Ready, "Apuntar muestra la mira sin disparar");
                var firing = aiming.WithButton(MouseButton.Left);
                Tick(firing);
                Check(Mathf.Approximately(weapon.DebugCooldown, weapon.Stats.ShotInterval) && weapon.LastMeleeUntil == 0,
                    "El disparo inicia el intervalo del nivel sin mezclar el golpe");
                float initialCooldown = (float)cooldown.GetValue(weapon);
                Tick(firing);
                Check((float)cooldown.GetValue(weapon) == initialCooldown, "El disparo sostenido respeta el intervalo");
                cooldown.SetValue(weapon, 0f);
                firing.position += new Vector2(15, 10);
                Tick(firing);
                Check(!weapon.Ready && (Vector2)pointer.GetValue(crew) == firing.position,
                    "Seguir presionando dispara de nuevo y actualiza la posición de la mira");
                crew.OpenPersonal();
                Check(!(bool)visible.GetValue(crew), "Abrir mochila oculta la mira de inmediato");
                weapon.ResetWeapon();
                Tick(new MouseState { position = center });
                Tick(firing);
                Check(weapon.Ready && weapon.LastMeleeUntil == 0 && !(bool)visible.GetValue(crew),
                    "La mochila bloquea los ataques aunque se pulsen ambos botones");
                crew.CloseInventory();
                Tick(new MouseState { position = center }.WithButton(MouseButton.Left));
                Check(!(bool)visible.GetValue(crew) && weapon.LastMeleeUntil == 0 && weapon.Ready,
                    "Soltar el apuntado sin soltar disparo no produce un golpe");
                Tick(new MouseState { position = center });
                Tick(new MouseState { position = center }.WithButton(MouseButton.Left));
                Check(weapon.LastMeleeUntil > Time.time && weapon.Ready, "Un clic nuevo sin apuntar produce solo un golpe");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                focus.SetValue(crew, wasFocused);
                weapon.ResetWeapon();
            }

            void Tick(MouseState state)
            {
                InputSystem.QueueStateEvent(mouse, state);
                InputSystem.Update();
                update.Invoke(crew, null);
                lateUpdate.Invoke(crew, null);
            }
        });
    }

    static void CheckPistolFeedback(CrewSession crew)
    {
        var weapon = crew.Weapon;
        var initialPosition = crew.transform.position;
        var initialRotation = crew.transform.rotation;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Watcher.prefab");
        var origin = initialPosition + Vector3.up * 30;
        var dummy = Object.Instantiate(prefab, origin + Vector3.forward * 5, Quaternion.identity);
        var enemy = dummy.GetComponent<GroundEnemy>();
        var target = dummy.GetComponent<CharacterController>();
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + new Vector3(0, 1, 2.5f);
        wall.transform.localScale = new Vector3(3, 3, .25f);
        var assess = typeof(GroundWeapon).GetMethod("AssessPistolAim", BindingFlags.Instance | BindingFlags.NonPublic);
        var activeShots = (System.Collections.Generic.HashSet<GroundProjectile>)PrivateField("activeShots", typeof(GroundWeapon)).GetValue(weapon);
        var cooldown = PrivateField("readyAt", typeof(GroundWeapon));
        var show = typeof(CrewSession).GetMethod("SetCrosshairVisible", BindingFlags.Instance | BindingFlags.NonPublic);
        var crosshair = PrivateField("crosshair", typeof(CrewSession)).GetValue(crew);
        var marker = PrivateField("markerUntil", crosshair.GetType());
        var stun = PrivateField("stunMarker", crosshair.GetType());
        try
        {
            crew.ReturnToFoot(origin, Quaternion.identity);
            Physics.SyncTransforms();
            show.Invoke(crew, new object[] { true });
            Vector3 point = target.bounds.center;
            Check(AimState() == "Blocked", "La cobertura interrumpe la trayectoria real");
            int health = enemy.Actor.Health;
            Shoot(point);
            Check(enemy.Actor.Health == health && (float)marker.GetValue(crosshair) == 0,
                "El impacto en cobertura no confirma daño");

            wall.SetActive(false);
            Physics.SyncTransforms();
            Check(AimState() == "Enemy", "Un enemigo alcanzable se destaca en la mira");
            Shoot(point);
            Check(enemy.Actor.Health < health && (float)marker.GetValue(crosshair) > Time.unscaledTime &&
                !(bool)stun.GetValue(crosshair), "El primer impacto confirma daño sin aturdir");
            Shoot(point);
            Check(enemy.Stunned && (bool)stun.GetValue(crosshair), "Romper el umbral de poise confirma el aturdimiento");
            marker.SetValue(crosshair, 0f);
            Shoot(point);
            Check(enemy.Stunned && (float)marker.GetValue(crosshair) > Time.unscaledTime &&
                !(bool)stun.GetValue(crosshair), "Golpear durante el aturdimiento no confirma otro aturdimiento");
            enemy.Actor.Place(origin + new Vector3(0, 2, 5), Quaternion.identity);
            Physics.SyncTransforms();
            Check(AimState() == "Enemy", "El blanco elevado no se proyecta al suelo");
            Shoot(target.bounds.center);
            Check(!enemy.Actor.Alive, "El disparo ascendente alcanza al Vigía");
        }
        finally
        {
            weapon.ResetWeapon();
            crew.ReturnToFoot(initialPosition, initialRotation);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(dummy);
        }

        string AimState() => assess.Invoke(weapon, new object[] { target.bounds.center, target }).ToString();

        void Shoot(Vector3 point)
        {
            cooldown.SetValue(weapon, 0f);
            Check(weapon.FirePistol(point), "Disparo de prueba");
            var bolt = activeShots.SingleOrDefault();
            for (int i = 0; bolt != null && bolt.gameObject.activeSelf && i < 100; i++)
                bolt.SendMessage("FixedUpdate");
            Check(activeShots.Count == 0, "El proyectil termina su recorrido");
        }
    }

    static void CheckPatrol(CrewSession crew)
    {
        Vector3 start = crew.transform.position, origin = start + 30 * Vector3.up;
        Quaternion rotation = crew.transform.rotation;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = origin - Vector3.up * .5f;
        floor.transform.localScale = new Vector3(16, 1, 16);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + new Vector3(0, 1.5f, 2.5f);
        wall.transform.localScale = new Vector3(8, 3, .25f);
        var watcher = Spawn("Watcher", 0, EnemyRank.Unit);
        var left = Spawn("Archon", -2, EnemyRank.Elite);
        var right = Spawn("Archon", 2, EnemyRank.Commander);
        try
        {
            crew.ReturnToFoot(origin, Quaternion.identity);
            Physics.SyncTransforms();
            watcher.SendMessage("Update");
            Check(!watcher.DebugPreparing && !watcher.UnderCommand, "El Vigía no ve a través de una pared");
            wall.SetActive(false);
            Physics.SyncTransforms();
            left.SendMessage("Update");
            float ordered = watcher.Stats.Damage * 1.15f;
            Check(Mathf.Approximately(watcher.EffectiveDamage, ordered), "El primer Arconte da la orden");
            right.SendMessage("Update");
            Check(Mathf.Approximately(watcher.EffectiveDamage, ordered), "Las dos auras no se suman");
            left.gameObject.SetActive(false);
            Check(Mathf.Approximately(watcher.EffectiveDamage, ordered), "La segunda orden sigue activa");
            right.gameObject.SetActive(false);
            Check(!watcher.UnderCommand && Mathf.Approximately(watcher.EffectiveDamage, watcher.Stats.Damage),
                "La bonificación termina al perder el último Arconte");

            watcher.SendMessage("Update");
            Check(watcher.DebugPreparing, "El Vigía avisa al recuperar la visión");
            PrivateField("strikingAt", typeof(GroundEnemy)).SetValue(watcher, Time.time);
            watcher.SendMessage("Update");
            var shot = Object.FindObjectsByType<GroundProjectile>().Single(p => p.transform.position.y > origin.y);
            var launch = shot.transform.position;
            var heading = shot.transform.forward;
            int health = crew.Actor.Health;
            for (int i = 0; i < 22 && shot.isActiveAndEnabled; i++)
            {
                crew.Actor.Move(Vector3.right, true, false, Vector3.forward, Time.fixedDeltaTime);
                Physics.SyncTransforms();
                shot.SendMessage("FixedUpdate");
            }
            Vector3 path = shot.transform.position - launch;
            Check(crew.Actor.Health == health && path.magnitude > 5 && Vector3.Dot(heading, path.normalized) > .9999f,
                $"Esquiva lateral: Bel {crew.transform.position-origin:F3}, vida {health}→{crew.Actor.Health}, " +
                $"salida {launch-origin:F3}, rumbo {heading:F3}, recorrido {path:F3}, activo {shot.isActiveAndEnabled}");
            Debug.Log("ShipValidation: seis tipos, cobertura, dos auras sin apilar, tiro elevado y esquiva lateral OK.");
        }
        finally
        {
            crew.ReturnToFoot(start, rotation);
            Object.DestroyImmediate(watcher.gameObject);
            Object.DestroyImmediate(left.gameObject);
            Object.DestroyImmediate(right.gameObject);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(floor);
        }

        GroundEnemy Spawn(string kind, float x, EnemyRank rank)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Overborne/Gameplay/Content/Penitent_{kind}.prefab");
            var enemy = Object.Instantiate(prefab, origin + new Vector3(x, 0, 5), Quaternion.identity).GetComponent<GroundEnemy>();
            enemy.SetTarget(crew);
            Check(enemy.SetRank(rank), $"Rango no disponible: {kind}/{rank}");
            return enemy;
        }
    }

    static void EngineeringTransactions(CrewSession crew)
    {
        var merchant = VisitMerchant(crew);
        var root = crew.Panels.GetComponent<UIDocument>().rootVisualElement;
        var terminal = root.Q("Comercio");
        var trade = PrivateField("tradeView", typeof(CrewSession)).GetValue(crew);
        PrivateField("openedFrame", trade.GetType()).SetValue(trade, -1);
        var store = PrivateField("store", typeof(ShipSystems));
        var original = store.GetValue(ship);
        string directory = Path.Combine(Path.GetTempPath(), "overborne-engineering-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "engineering.json");
        var save = new ShipSaveStore(path);
        var upgrade = crew.Weapon.Balance.Survival(2);
        try
        {
            var area = PrivateField("serviceArea", typeof(Merchant));
            var dock = area.GetValue(merchant);
            WithKeyboard(crew, Press =>
            {
                try
                {
                    area.SetValue(merchant, new Bounds(Vector3.one * 1000, Vector3.one));
                    Press(Key.D, Key.D);
                    Check(crew.ScreenMode == CrewSession.InventoryScreen.Trade && terminal.Q("ingenieria") == null,
                        "Ingeniería exige atraque en la instalación");
                }
                finally { area.SetValue(merchant, dock); }
                Press(Key.A, Key.D);
                var screen = terminal.Q("ingenieria");
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Trade && screen != null &&
                    terminal.style.display == DisplayStyle.Flex, "Ingeniería se muestra dentro de Comercio");
                var texture = screen.Q<Image>("vista-3d").image;
                var turntable = GameObject.Find("Soporte de la nave");
                Check(texture is RenderTexture && turntable != null &&
                    turntable.GetComponentInChildren<ShipVisualAssembler>().ActiveName(ShipUpgradeCategory.Propulsion) == "Propulsion_T2" &&
                    ship.Visuals.ActiveName(ShipUpgradeCategory.Propulsion) == "Propulsion_T1",
                    "Vista provisional de nave no reemplaza el propulsor instalado");
                Press(Key.D);
                var bel = GameObject.Find("Soporte de Bel");
                Check(bel != null && screen.Q<Image>("vista-3d").image == texture && crew.Weapon.Tier == 1 &&
                    bel.GetComponentsInChildren<Transform>().Any(t => t.name == "Cañón reforzado"),
                    "D muestra a Bel con la variante provisional de la pistola");
                Press(Key.R);
                Check(!bel.GetComponentsInChildren<Transform>().Any(t => t.name == "Cañón reforzado"),
                    "R recupera el arma instalada en la vista");
                foreach (var cost in upgrade.Costs) Check(ship.Cargo.Add(cost.Resource, cost.Amount), "Material de prueba en el baúl");
                Press(Key.DownArrow, Key.E);
                Check(screen.Q("confirmar-mejora") == null && crew.Actor.MaxHealth == 100,
                    "Los materiales del baúl no permiten cotizar Supervivencia");
                var material = upgrade.Costs[0];
                var row = screen.Query<Label>().Where(label => label.text == material.Resource.nombre).First().parent;
                Check(row.Query<Label>().Where(label => label.text == $"0 / {material.Amount:N0}").First() != null,
                    "Ingeniería muestra lo disponible en la mochila");
                Press(Key.S);
                string bagVariant = crew.Inventory.Catalog.Get(2).Visual.name;
                Check(screen.Query<Label>().ToList().Any(label => label.text.Contains("25 casillas")) &&
                    bel.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith(bagVariant, StringComparison.Ordinal)) &&
                    crew.Inventory.Tier == 1, "Expedición compara las casillas sin cambiar la mochila");
                Press(Key.UpArrow);
                foreach (var cost in upgrade.Costs)
                    Check(crew.Inventory.AddUpTo(cost.Resource, cost.Amount) == cost.Amount, "Material para Supervivencia en la mochila");
                Press(Key.E);
                Check(screen.Q("confirmar-mejora") != null, "E pide confirmación dentro de Ingeniería");
                Press(Key.Escape);
                Check(screen.Q("confirmar-mejora") == null && crew.Actor.MaxHealth == 100 &&
                    upgrade.Costs.All(cost => crew.Inventory.Count(cost.Resource) == cost.Amount), "Cancelar no cobra ni mejora");
                store.SetValue(ship, new ShipSaveStore(directory));
                Press(Key.E, Key.Enter);
                Check(crew.Actor.MaxHealth == 100 && upgrade.Costs.All(cost => crew.Inventory.Count(cost.Resource) == cost.Amount),
                    "Un error al guardar conserva estadísticas y materiales");
                store.SetValue(ship, save);
                Press(Key.E, Key.Enter);
                Check(crew.Actor.MaxHealth == 110 && Mathf.Approximately(crew.Actor.DamageReduction, .04f) &&
                    crew.Actor.Health == 100 && upgrade.Costs.All(cost => crew.Inventory.Count(cost.Resource) == 0 &&
                        ship.Cargo.Count(cost.Resource) == cost.Amount), "La compra de Supervivencia solo cobra de la mochila");
                Press(Key.A, Key.A);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Trade && terminal.Q("ingenieria") == null,
                    "Se vuelve a Vender desde Ingeniería sin cerrar el terminal");
                Press(Key.D);
                Check(terminal.Q("ingenieria") != null, "Se puede volver a Ingeniería");
                Press(Key.Escape);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Closed, "Escape cierra el terminal");
            });
            Check(ship.Load(out string message) && crew.Actor.MaxHealth == 110 && crew.Actor.Health == 100 &&
                upgrade.Costs.All(cost => crew.Inventory.Count(cost.Resource) == 0 &&
                    ship.Cargo.Count(cost.Resource) == cost.Amount), message);
            Check(crew.Actor.TakeDamage(31) && crew.Actor.Health == 70, "La resistencia se aplica al daño real");
            var medkit = ship.Catalog.Resources.Single(item => item.id == "medkit");
            Check(crew.Inventory.AddUpTo(medkit, 1) == 1, "Botiquín para comprobar eficiencia");
            var quickHeal = typeof(CrewSession).GetMethod("QuickHeal", BindingFlags.Instance | BindingFlags.NonPublic);
            Check((bool)quickHeal.Invoke(crew, null) && crew.Inventory.Count(medkit) == 0 &&
                crew.Actor.Health == 70 + Mathf.RoundToInt(medkit.healingPerUnit * 1.1f),
                "La eficiencia de Supervivencia aumenta la curación");
            var legacy = save.Read();
            legacy.CrewCombat.SurvivalTier = 0;
            save.Write(legacy);
            Check(ship.Load(out message) && crew.Actor.MaxHealth == 100 && crew.Actor.DamageReduction == 0, message);
            ship.Cargo.Clear();
        }
        finally
        {
            store.SetValue(ship, original);
            Directory.Delete(directory, true);
        }
    }

    static void FlightResources(CrewSession crew)
    {
        var fuel = ship.Catalog.Resources.Single(item => item.id == "fuel");
        var repair = ship.Catalog.Resources.Single(item => item.id == "repair");
        Check(ship.Cargo.Add(fuel, 1) && crew.Inventory.AddUpTo(repair, 1) == 1, "Recursos a bordo");
        ship.Flight.ApplyShipStats(ship.Stats, 40, false);
        ship.Damage(ship.Shield + 35, ship.transform.position, Vector3.back);
        float damage = ship.Integrity;
        var store = PrivateField("store", typeof(ShipSystems));
        var original = store.GetValue(ship);
        string directory = Path.Combine(Path.GetTempPath(), "overborne-flight-check-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            store.SetValue(ship, new ShipSaveStore(directory));
            WithKeyboard(crew, press => press(Key.F, Key.T));
            Check(ship.Flight.CombustibleActual == 40 && ship.Cargo.Count(fuel) == 1 &&
                ship.Integrity == damage && crew.Inventory.Count(repair) == 1, "El fallo de guardado conserva ambos consumibles");
            store.SetValue(ship, new ShipSaveStore(Path.Combine(directory, "flight.json")));
            WithKeyboard(crew, press =>
            {
                press(Key.F, Key.T);
                Check(ship.Flight.CombustibleActual == 70 && ship.Cargo.Count(fuel) == 0 &&
                    ship.Integrity > damage && crew.Inventory.Count(repair) == 0, "F usa la cápsula del baúl y T el kit de la mochila");
                press(Key.E);
            });
        }
        finally
        {
            store.SetValue(ship, original);
            Directory.Delete(directory, true);
        }
    }

    static void InventoryTransactions()
    {
        var crew = Object.FindAnyObjectByType<CrewSession>();
        var bag = crew.Inventory;
        var cargo = ship.Cargo;
        var ore = ship.Catalog.Resources.Single(item => item.id == "ore");
        var medkit = ship.Catalog.Resources.Single(item => item.id == "medkit");
        var fuel = ship.Catalog.Resources.Single(item => item.id == "fuel");
        Check(ship.Catalog.Resources.All(item => item != null && !item.IsRetired), "El catálogo no contiene objetos retirados");
        var hatch = ship.Hatch;
        var root = crew.Panels.GetComponent<UIDocument>().rootVisualElement;
        bag.Clear(resetTier: true);
        cargo.Clear();
        crew.ReturnToFoot(ship.transform.position + Vector3.back * 8, Quaternion.identity);
        crew.OpenCargo(hatch);
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Closed, "Baúl fuera de alcance");
        crew.OpenPersonal();
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Personal && bag.Layout.Columns == 4 &&
            bag.Layout.Rows == 5 && root.Q("Accesos rápidos") == null, "Mochila T1 sin barra de accesos");
        crew.CloseInventory();
        crew.Board(ship.Boarding);
        crew.OpenPersonal();
        crew.OpenCargo(hatch);
        Check(crew.Mode == CrewSession.TravelMode.Pilot && crew.ScreenMode == CrewSession.InventoryScreen.Closed,
            "Pilotaje sin mochila ni baúl");
        Check(crew.Disembark(), "Salida a pie");
        Vector3 approach = hatch.transform.position + Vector3.back * .6f;
        approach.y = crew.transform.position.y;
        crew.ReturnToFoot(approach, Quaternion.identity);
        Physics.SyncTransforms();
        Check(hatch.Prompt(crew) == "Abrir baúl" && crew.CanAccess(hatch), $"Acceso físico al baúl desde {approach}");
        hatch.Use(crew);
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Cargo && root.Q("cuadricula-mochila") != null,
            "Baúl abierto desde su compuerta");
        KeyboardInventory(crew, hatch, ore, fuel, medkit, root);

        Check(bag.AddUpTo(fuel, 1) == 1 && bag.AddUpTo(medkit, 2) == 2, "Consumibles recogidos");
        var capsule = bag.Stacks.Single(stack => stack.Item == fuel);
        var position = new Vector2Int(0, 4);
        Check(!bag.Move(capsule, Vector2Int.zero, true) && capsule.Position == Vector2Int.zero &&
            bag.Move(capsule, position, true), "Rechazo de solapamiento y rotación en última fila");
        crew.CloseInventory();
        Check(bag.AddUpTo(ore, 200) == 170 && bag.UsedCells == 20, "Límite espacial de mochila");
        Check(cargo.Add(ore, 30) && bag.Retrieve(cargo, ore, 30) == 0 && cargo.Count(ore) == 30,
            "Recuperación con mochila llena conserva la carga");
        Check(bag.DepositResources(cargo) == 170 && cargo.Count(ore) == 200 && bag.UsedCells == 3 &&
              bag.Count(fuel) == 1 && bag.Count(medkit) == 2, "El depósito en bloque conserva los consumibles");
        Check(bag.Store(cargo, capsule, 1) == 1 && bag.Retrieve(cargo, fuel, 1) == 1,
            "Los consumibles se pueden almacenar y recuperar");
        capsule = bag.Stacks.Single(stack => stack.Item == fuel);
        Check(bag.Move(capsule, position, true), "Se puede reorganizar un consumible recuperado");
        Check(bag.Retrieve(cargo, ore, 200) == 170 && cargo.Count(ore) == 30, "Recuperación parcial sin pérdidas");
        foreach (var stack in bag.Stacks.Where(stack => stack.Item == ore).ToArray())
            Check(bag.Remove(stack, stack.Amount), "Espacio para materiales de mejora");
        var capsuleId = capsule.Id;
        var merchant = VisitMerchant(crew);

        var storeField = PrivateField("store", typeof(ShipSystems));
        var originalStore = storeField.GetValue(ship);
        var directory = Path.Combine(Path.GetTempPath(), "overborne-inventory-check-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "inventory.json");
        try
        {
            for (int tier = 2; tier <= 3; tier++)
            {
                var next = bag.Catalog.Get(tier);
                Check(!ship.TryUpgradeBackpack(crew, merchant, out _), "La mejora exige materiales en la mochila");
                foreach (var cost in next.Costs)
                    Check(bag.AddUpTo(cost.Resource, cost.Amount) == cost.Amount, "Material para la mochila");
                storeField.SetValue(ship, new ShipSaveStore(directory));
                Check(!ship.TryUpgradeBackpack(crew, merchant, out _) && bag.Tier == tier - 1 &&
                    next.Costs.All(cost => bag.Count(cost.Resource) == cost.Amount), "Error de guardado no cobra ni instala");
                storeField.SetValue(ship, new ShipSaveStore(path));
                Check(ship.TryUpgradeBackpack(crew, merchant, out string message), message);
                Check(bag.Tier == tier && bag.Layout.Columns == 5 && bag.Layout.Rows == (tier == 2 ? 5 : 6) &&
                    bag.Find(capsuleId) is { Rotated: true } savedCapsule && savedCapsule.Position == position &&
                    next.Costs.All(cost => bag.Count(cost.Resource) == 0) && cargo.Count(ore) == 30,
                    "La mejora conserva posición, rotación y baúl");
                Check(crew.Actor.VisualRig.GetComponentsInChildren<Transform>().Any(part =>
                    part.parent != null && part.parent.name == "Anclaje de mochila" && part.name.StartsWith(next.Visual.name)),
                    "Módulos voxel montados en la mochila de la piloto");
            }
            crew.CloseInventory();
            Check(bag.Collect(medkit, 2, "test/supply") == 2, "Suministro recogido");
            Check(ship.Save(out string saved), saved);
            var save = new ShipSaveStore(path);
            var legacy = save.Read();
            legacy.Backpack.Stacks = legacy.Backpack.Stacks.Append(
                new BackpackSaveData.Entry { Id = "legacy-tool", Item = "scanner", Amount = 1 }).ToArray();
            legacy.Cargo.Add(new ShipSaveData.Stack { Resource = "beacon", Amount = 2 });
            legacy.Trade.Stocks.Add(new TradeSaveData.Stock { Merchant = "kael-prospector", Item = "beacon", Remaining = 1 });
            save.Write(legacy);
            bag.Clear(resetTier: true);
            cargo.Clear();
            Check(ship.Load(out string loaded), loaded);
            Check(bag.Tier == 3 && bag.Find(capsuleId) is { Rotated: true } loadedCapsule && loadedCapsule.Position == position &&
                 cargo.Count(ore) == 30 && cargo.Items.Count == 1 && bag.Find("legacy-tool") == null &&
                 bag.RemainingPickup("test/supply", 2) == 0,
                 "El guardado conserva los consumibles e ignora los objetos retirados");
            Check(ship.Save(out saved) && save.Read().Trade.Stocks.All(stock => stock.Item != "beacon"),
                "El guardado elimina las existencias comerciales de objetos retirados");
            legacy = save.Read();
            legacy.Version = 1;
            legacy.Backpack = null;
            save.Write(legacy);
            Check(ship.Load(out loaded) && bag.Tier == 1 && bag.Stacks.Count == 0 && cargo.Count(ore) == 30,
                $"Guardado v1 preserva la bodega y crea una mochila básica · {loaded}");
            crew.CloseInventory();
            var cargoTier = ShipUpgradeCategory.Cargo;
            foreach (int tier in new[] { 2, 3, 4, 5, 1 })
            {
                var oldHatch = ship.Hatch;
                var levels = ship.Levels.With(cargoTier, tier);
                Check(ship.DebugConfigure(levels, out string message), message);
                Check(ship.Hatch != oldHatch && ship.Hatch.isActiveAndEnabled && !oldHatch.isActiveAndEnabled &&
                    cargo.Capacity == ship.Catalog.Calculate(levels).CargoCapacity && cargo.Count(ore) == 30,
                    "Cargo amplía la capacidad y reemplaza el acceso físico conservando la carga");
            }
        }
        finally
        {
            storeField.SetValue(ship, originalStore);
            Directory.Delete(directory, true);
        }
        crew.Actor.Heal();
    }

    static void KeyboardInventory(CrewSession crew, CargoHatch hatch, ResourceDefinition ore,
        ResourceDefinition fuel, ResourceDefinition medkit, VisualElement root)
    {
        crew.CloseInventory();
        var bag = crew.Inventory;
        var cargo = hatch.Systems.Cargo;
        Check(bag.AddUpTo(fuel, 1) == 1 && bag.AddUpTo(medkit, 2) == 2 && cargo.Add(ore, 12), "Muestras de teclado");
        var capsule = bag.Stacks.Single(stack => stack.Item == fuel);
        var heal = (InputAction)PrivateField("healAction", typeof(CrewSession)).GetValue(crew);
        string healBinding = heal.bindings[0].overridePath;
        try
        {
            heal.ApplyBindingOverride(0, "<Keyboard>/h");
            WithKeyboard(crew, Press =>
            {
                Press(Key.I);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Closed, "I ya no abre la mochila");
                Press(Key.Tab);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Personal, $"Tab abre la mochila (estado {crew.ScreenMode})");
                Check(root.Q("Inventario").Q<Button>() == null, "La mochila no tiene botones de acción permanentes");
                var start = crew.transform.position;
                Press(Key.E);
                Check(root.Q("menu-contextual")?.Query<Label>().ToList().Any(label => label.text == "Mover") == true &&
                    !root.Q("menu-contextual").Query<Label>().ToList().Any(label => label.text is "Usar" or "Equipar"),
                    "Los recursos no tienen acciones de uso ni de equipo");
                Press(Key.Enter, Key.R, Key.RightArrow, Key.Enter);
                Check(root.Q("previsualizacion-movimiento") != null && capsule.Position == Vector2Int.zero && !capsule.Rotated,
                    "La colocación inválida no altera el objeto");
                Press(Key.Escape);
                Check(root.Q("previsualizacion-movimiento") == null && capsule.Position == Vector2Int.zero && !capsule.Rotated,
                    "Escape cancela movimiento y rotación");
                Press(Key.Space, Key.E, Key.Enter, Key.R, Key.DownArrow, Key.Enter);
                Check(capsule.Position == Vector2Int.up && capsule.Rotated &&
                    Vector3.ProjectOnPlane(crew.transform.position - start, Vector3.up).sqrMagnitude < .001f &&
                    crew.Actor.Velocity.y <= 0, "La navegación y la rotación no mueven ni hacen saltar a la piloto");

                Press(Key.Tab);
                Press(Key.H);
                Check(crew.Actor.Health == crew.Actor.MaxHealth && bag.Count(medkit) == 2 && !crew.Actor.Healing,
                    "A vida completa H no consume botiquines");
                crew.Actor.TakeDamage(75);
                Press(Key.H, Key.H);
                Check(crew.Actor.Health == 60 && bag.Count(medkit) == 1 && crew.Actor.Healing &&
                    !crew.Weapon.FirePistol(Vector3.forward), "H cura una sola vez y bloquea disparos durante la animación");
                crew.Actor.Heal();
                bag.AddUpTo(medkit, 1);
                Press(Key.E);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Cargo && root.Q("menu-contextual") == null,
                    "E de la compuerta abre el baúl sin confirmar también un objeto");
                Press(Key.D, Key.RightArrow, Key.D, Key.W, Key.Enter);
                Check(root.Q("menu-contextual")?.Query<Label>().ToList().Any(label => label.text == "Depositar recursos") == true,
                    "El encabezado del baúl abre el menú de gestión por teclado");
                Press(Key.Escape, Key.S, Key.E, Key.Enter, Key.S, Key.Enter);
                Check(cargo.Count(ore) == 2 && bag.Count(ore) == 10, "Recuperar una pila con flechas, E y Enter");
                Press(Key.LeftArrow, Key.A, Key.LeftArrow, Key.E, Key.S, Key.Enter, Key.Enter);
                Check(cargo.Count(medkit) == 1 && bag.Count(medkit) == 1, "Volver a la cuadrícula y almacenar una unidad por teclado");
            });
        }
        finally
        {
            if (healBinding == null) heal.RemoveBindingOverride(0);
            else heal.ApplyBindingOverride(0, healBinding);
            bag.Clear();
            cargo.Clear();
        }
    }

    delegate void PressKeys(params Key[] keys);

    static void WithKeyboard(CrewSession crew, Action<PressKeys> test)
    {
        var input = InputSystem.settings;
        var previousFocus = input.editorInputBehaviorInPlayMode;
        var previousBackground = input.backgroundBehavior;
        bool previousRunInBackground = Application.runInBackground;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Application.runInBackground = true;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var update = typeof(CrewSession).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        try { test(Press); }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode = previousFocus;
            input.backgroundBehavior = previousBackground;
            Application.runInBackground = previousRunInBackground;
        }

        void Press(params Key[] keys)
        {
            foreach (var key in keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                update.Invoke(crew, null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
            }
        }
    }

    static void BeginFlight()
    {
        ship.DebugRestore();
        // Feed the same normalized request as the action map without requiring a focused Game view in batch.
        ship.Flight.HabilitarEntradaPiloto(false);
        ship.Flight.SendMessage("OnApplicationFocus", true);
        started = Time.time;
        SetDirection(Vector2.up);
    }

    static void SetDirection(Vector2 direction) => FlightDirection.Invoke(ship.Flight, new object[] { direction });

    static void Transactions()
    {
        var crew = Object.FindAnyObjectByType<CrewSession>();
        var catalog = ship.Catalog;
        var cargo = ship.Cargo;
        var propulsion = ShipUpgradeCategory.Propulsion;
        var reactor = ShipUpgradeCategory.Reactor;
        var hull = ShipUpgradeCategory.Hull;
        var cargoCategory = ShipUpgradeCategory.Cargo;
        var weapons = ShipUpgradeCategory.Weaponry;
        var baseline = ship.Levels;
        Check(catalog.Definitions.Length == 25 && catalog.Definitions.Select(d => d.Id).Distinct().Count() == 25, "25 definiciones únicas");
        foreach (var definition in catalog.Definitions)
            Check(definition.Exterior != null && definition.Stats.Readout(definition.Category).Any() &&
                definition.Costs.All(cost => !string.IsNullOrEmpty(cost.Resource.id) && cost.Amount > 0), definition.Id);
        var mixed = baseline.With(propulsion, 4).With(reactor, 2).With(hull, 3).With(cargoCategory, 5);
        var stats = catalog.Calculate(mixed);
        Check(mixed.GeneralTier == 3 && stats.MaxSpeed == 30 && stats.MaxFuel == 130 &&
            stats.MaxIntegrity == 190 && stats.CargoCapacity == 160 && stats.BaseDamage == 10, "Cálculo independiente; no acumula niveles");
        Check(Mathf.Abs(stats.FuelConsumption(11, .8f, 1) - 17.6f) < .001f, "Eficiencia base y ahorro de boost se aplican una vez");
        Check(!baseline.With(propulsion, 6).Valid, "Límite T5");
        Check(cargo.Capacity == 40, "Bodega T1");
        var ore = catalog.Resources.Single(r => r.id == "ore");
        Check(cargo.Add(ore, 400) && !cargo.Add(ore, 1) && cargo.UsedSlots == 40, "Capacidad en pilas de diez");
        Check(crew.Inventory.AddUpTo(ore, 1) == 1 && crew.Inventory.Store(cargo, crew.Inventory.Stacks[0], 1) == 0 &&
            crew.Inventory.Count(ore) == 1,
            "Transferencia a bodega llena no pierde recursos");
        cargo.Clear();
        var next = catalog.Find(propulsion, 2);
        Check(!ship.TryUpgrade(next, crew, null, out _), "Confirmación sin mercader rechazada");
        var merchant = VisitMerchant(crew);
        typeof(CrewSession).GetMethod("OpenUpgrades", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(crew, new object[] { false });
        var terminal = crew.Panels.GetComponent<UIDocument>().rootVisualElement.Q("Comercio");
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Trade &&
            terminal.Q("ingenieria")?.Q<Image>("vista-3d")?.image is RenderTexture &&
            ship.Levels == baseline && cargo.Items.Count == 0, "La vista previa aísla el modelo y no cambia la nave");
        Check(!ship.TryUpgrade(next, crew, merchant, out _), "Material insuficiente");
        Check(!ship.TryUpgrade(catalog.Find(propulsion, 3), crew, merchant, out _), "No se saltan niveles");

        var storeField = PrivateField("store", typeof(ShipSystems));
        var saveDirectory = Path.Combine(Path.GetTempPath(), "overborne-ship-check-" + Guid.NewGuid());
        Directory.CreateDirectory(saveDirectory);
        var path = Path.Combine(saveDirectory, "ship.json");
        try
        {
            foreach (var cost in next.Costs)
                Check(crew.Inventory.AddUpTo(cost.Resource, cost.Amount) == cost.Amount, "Material de nave en la mochila");
            storeField.SetValue(ship, new ShipSaveStore(saveDirectory));
            Check(!ship.TryUpgrade(next, crew, merchant, out _), "Fallo de guardado durante la instalación");
            Check(ship.Levels[propulsion] == 1 && ship.Visuals.ActiveName(propulsion) == "Propulsion_T1" &&
                next.Costs.All(cost => crew.Inventory.Count(cost.Resource) == cost.Amount + (cost.Resource == ore ? 1 : 0)),
                "Fallo sin consumo ni montaje parcial");
            storeField.SetValue(ship, new ShipSaveStore(path));

            var otherModule = ship.Visuals.GetComponentsInChildren<ShipModuleVisual>().Single(m => m.name == "Reactor_T1");
            ship.Flight.ApplyShipStats(ship.Stats, 53, false);
            Check(ship.Damage(20, ship.transform.position, Vector3.back) == 0 && ship.Shield == 5, "El escudo protege el casco");
            ship.Damage(25, ship.transform.position, Vector3.back);
            Check(ship.TryUpgrade(next, crew, merchant, out string message), message);
            Check(cargo.Items.Count == 0 && ship.Visuals.ActiveName(propulsion) == "Propulsion_T2" &&
                otherModule.gameObject.activeInHierarchy && ship.Stats.MaxSpeed == 22 &&
                next.Costs.All(cost => crew.Inventory.Count(cost.Resource) == (cost.Resource == ore ? 1 : 0)),
                "Compra desde la mochila, recálculo y reemplazo localizado");
            Check(new ShipSaveStore(path).Read().Backpack.Stacks.Single().Amount == 1,
                "El guardado de la mejora incluye el coste descontado de la mochila");
            Check(!ship.TryUpgrade(next, crew, merchant, out _), "Rechaza confirmación repetida");
            Upgrade(reactor);
            Upgrade(hull);
            Check(Mathf.Approximately(ship.Flight.CombustibleActual, 53) && Mathf.Approximately(ship.Integrity, 80) &&
                ship.Stats.MaxFuel == 130 && ship.Stats.MaxIntegrity == 140, "Conserva valores actuales al ampliar máximos");
            Check(Mathf.Abs(ship.Damage(10, ship.transform.position, Vector3.back) - 9.5f) < .001f, "Mitigación efectiva");
            Upgrade(cargoCategory);
            Check(cargo.Add(ore, 430) && cargo.Capacity == 60 && cargo.UsedSlots == 43, "Bodega ampliada sin recrear inventario");
            Check(ship.Save(out message), message);
            Check(ship.DebugConfigure(baseline, out message), message);
            Check(cargo.Count(ore) == 430 && !cargo.Add(ore, 1), "Downgrade de desarrollo conserva exceso");
            Check(ship.Load(out message), message);
            Check(ship.Levels.GeneralTier == 1 && ship.Levels[cargoCategory] == 2 && ship.Stats.CargoCapacity == 60 &&
                ship.Visuals.ActiveName(hull) == "Hull_T2" && cargo.Count(ore) == 430 &&
                Mathf.Approximately(ship.Integrity, 70.5f) && Mathf.Approximately(ship.Flight.CombustibleActual, 53),
                "Reconstrucción de componentes, contenidos e integridad");
            File.WriteAllText(path, "{bad JSON");
            Check(!ship.Load(out _) && ship.Levels[cargoCategory] == 2 && cargo.Count(ore) == 430, "Guardado roto deja el estado intacto");

            Check(ship.DebugConfigure(mixed.With(weapons, 5), out message), message);
            var mount = ship.GetComponent<ShipWeaponMount>();
            Check(Mathf.Approximately(mount.Range, 25.6f) && ship.Stats.FireRate == 2 && ship.Stats.BaseDamage == 45, "Armamento reconfigurado");
            CheckShipAim(mount);
            Check(ship.DebugConfigure(baseline, out message), message);
            crew.Board(ship.Boarding);
            Check(crew.Disembark() && crew.Mode == CrewSession.TravelMode.Foot, "Salida segura al exterior");
        }
        finally { Directory.Delete(saveDirectory, true); }

        void Upgrade(ShipUpgradeCategory category)
        {
            var definition = catalog.Find(category, 2);
            foreach (var cost in definition.Costs)
                Check(crew.Inventory.AddUpTo(cost.Resource, cost.Amount) == cost.Amount, "Material de nave en la mochila");
            Check(ship.TryUpgrade(definition, crew, merchant, out string result), result);
        }
    }

    static void CheckShipAim(ShipWeaponMount mount)
    {
        var cannon = ship.Visuals.GetComponentsInChildren<ShipModuleVisual>().Single(module => module.name == "Weaponry_T5");
        var drone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var target = drone.AddComponent<PlaygroundShipTarget>();
        var body = ship.Flight.Body;
        Vector3 originalPosition = ship.transform.position;
        try
        {
            ship.transform.position += Vector3.up * 12;
            Physics.SyncTransforms();
            Quaternion originalRotation = body.rotation;
            Vector3 originalVelocity = body.linearVelocity;
            Vector3 center = body.position;
            Vector3 pointer = center - Vector3.right * 6 + Vector3.up * 2;
            Check(!mount.TryFire(out _), "Sin apuntado no se dispara");
            Aim(pointer, 0);
            Hit(pointer, cannon.Muzzles[0], 1);
            Check(!mount.TryFire(out _), "Cadencia respetada");
            PrivateField("nextPulse", typeof(ShipWeaponMount)).SetValue(mount, 0f);

            pointer = center + Vector3.down * 5;
            Aim(pointer, .1f);
            Check(!mount.TryFire(out _), "No dispara mientras se abre la compuerta inferior");
            Aim(pointer, .15f);
            Hit(pointer, cannon.Muzzles[1], 2);
            Check(cannon.Muzzles[1].position.y < center.y, "El cañón se despliega bajo el casco");

            for (int angle = 0; angle < 360; angle += 45)
            {
                pointer = center + Quaternion.AngleAxis(angle, Vector3.forward) * Vector3.right * 5;
                Aim(pointer, .25f);
                foreach (var muzzle in cannon.Muzzles)
                    Check(Alignment(pointer, muzzle) > .999f, $"Apuntado a {angle}°");
            }
            Check(body.rotation == originalRotation && body.linearVelocity == originalVelocity,
                "El apuntado no cambia rumbo ni velocidad de la nave");
        }
        finally
        {
            mount.Aim(null, 0);
            ship.transform.position = originalPosition;
            Physics.SyncTransforms();
            Object.Destroy(drone);
        }

        void Aim(Vector3 point, float dt) => mount.Aim(new Ray(point + Vector3.back * 20, Vector3.forward), dt);

        float Alignment(Vector3 point, Transform muzzle)
        {
            Vector2 direction = point - muzzle.position;
            return Vector2.Dot(direction.normalized, muzzle.parent.right);
        }

        void Hit(Vector3 point, Transform muzzle, int expectedHits)
        {
            Check(Alignment(point, muzzle) > .999f, "El emisor apunta al blanco");
            drone.transform.position = point;
            Physics.SyncTransforms();
            Check(mount.TryFire(out float damage) && damage == 45 && target.Hits == expectedHits, "Daño real contra blanco");
        }
    }

    static Merchant VisitMerchant(CrewSession crew)
    {
        var merchant = Object.FindAnyObjectByType<Merchant>();
        crew.ReturnToFoot(merchant.transform.position + new Vector3(0, -.78f, -1.35f), merchant.transform.rotation);
        Physics.SyncTransforms();
        merchant.Use(crew);
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Trade, "Comercio abierto en el mercader");
        return merchant;
    }

    static FieldInfo PrivateField(string name, Type type) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void End(Exception error)
    {
        EditorApplication.update -= Step;
        SessionState.SetBool(Pending, false);
        if (error == null) Debug.Log($"ShipValidation: OK · T1 {speedT1:F1} m/s · T5 {speedT5:F1} m/s");
        else Debug.LogException(error);
        if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
