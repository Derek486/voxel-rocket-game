#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
#if !UNITY_EDITOR
using Unity.Profiling;
#endif

// Debe sobrevivir al menú para comprobar la carga de una escena nueva desde cero.
public sealed class ChapterChecks : MonoBehaviour
{
    public static void Run(Action<int> exit, bool entries = false)
    {
        if (FindAnyObjectByType<ChapterChecks>()) return;
        var host = new GameObject("Prueba de campaña").AddComponent<ChapterChecks>();
        DontDestroyOnLoad(host);
        host.StartCoroutine(Guard());

        IEnumerator Guard()
        {
            IEnumerator test;
#if UNITY_EDITOR
            if (entries) test = ChapterSession.CheckEntries();
            else
#endif
                test = FindAnyObjectByType<ChapterSession>().CheckCampaign();
            while (true)
            {
                bool more;
                try { more = test.MoveNext(); }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    exit(1);
                    yield break;
                }
                if (!more) break;
                yield return test.Current;
            }
            exit(0);
        }
    }
}

public sealed partial class ChapterSession
{
#if UNITY_EDITOR
    public const string PlaygroundKey = "Overborne.Playground.Scenario";
    static bool playgroundSession;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPlaygroundSession() => playgroundSession = false;

    IEnumerator StartScenario(int number)
    {
        playgroundSession = true;
        UnityEditor.SessionState.EraseInt(PlaygroundKey);
        yield return null;
        var destination = locations[number - 1];
        var progress = ScenarioProgress(number);
        Check(ValidProgress(progress), "entrada de desarrollo inválida");
        ship.SetChapter(progress);
        ship.SetChapterStartingHull(startHull);
        Check(ship.SaveAtFuel(startFuel, out var message), message);
        Enter(destination);
    }

    internal static IEnumerator CheckEntries()
    {
        yield return null;
        if (!FindAnyObjectByType<PlaygroundDebug>()) throw new InvalidOperationException("Falta el Playground.");
        for (int i = 1; i <= 12; i++)
        {
            yield return PlaygroundDebug.LaunchScenario(i);
            for (int j = 0; j < 5; j++) yield return null;
            var session = FindAnyObjectByType<ChapterSession>();
            var node = session.locations[i - 1];
            session.Check(session.current == node && session.pending == node.beats[0] && session.ValidProgress(session.Progress) &&
                session.crew.Passenger == (i == 12) && session.crew.CanExplore == node.startOnFoot &&
                session.ship.HasSave && File.Exists(TestSavePath), "entrada directa " + node.id);
            session.Check(FindObjectsByType<ChapterLocation>().Length == 1 && FindObjectsByType<AudioListener>().Length == 1,
                "escenarios o listeners duplicados");
            Debug.Log($"ChapterEntries: {i:00} {node.id} · {session.pending.id}");
            if (node.id == "orbita")
            {
                var rates = session.CheckFlightRates();
                while (rates.MoveNext()) yield return rates.Current;
            }
            if (node.id == "nox")
            {
                var variants = session.CheckBlockade(node);
                while (variants.MoveNext()) yield return variants.Current;
            }
            if (i != 3) continue;
            var landing = session.Land();
            while (landing.MoveNext()) yield return landing.Current;
            session.crew.SetCheckpoint(node.beacons[0]);
            session.crew.Actor.TakeDamage(5000);
            session.Check(!session.crew.Actor.Alive, "muerte antes de guardar");
            session.Show(Screen.Pause);
            session.choice = 3;
            session.Confirm();
            session.choice = 1;
            session.Confirm();
            var menu = WaitForMenu();
            while (menu.MoveNext()) yield return menu.Current;
            session = FindAnyObjectByType<ChapterSession>();
            session.Check(session.screen == Screen.Title && session.ship.HasSave && playgroundSession, "menú tras pausa");
            session.Confirm();
            yield return null;
            session.Check(session.current.id == "vesper" && session.crew.CanExplore &&
                Vector3.Distance(session.crew.transform.position, session.current.beacons[0].position) < .2f &&
                session.messageUntil <= Time.unscaledTime,
                "Continuar desde baliza de Vesper");
        }
        Debug.Log("ChapterEntries: OK · 12 entradas · muerte, pausa, menú y Continuar con baliza.");
    }

    // Comparar la misma maniobra con distintas proporciones de Update/FixedUpdate.
    // captureDeltaTime controla el paso del reloj de prueba, no los FPS del equipo.
    IEnumerator CheckFlightRates()
    {
        var flight = ship.Flight;
        float initialFuel = flight.CombustibleActual;
        float fixedStep = Time.fixedDeltaTime, frameStep = Time.captureDeltaTime;
        Vector3 baseline = default;
        flight.HabilitarEntradaPiloto(false);
        flight.SendMessage("OnApplicationFocus", true);
        try
        {
            foreach (var (frames, ticks) in new[] { (30, 50), (60, 60), (120, 100) })
            {
                Time.captureDeltaTime = 1f / frames;
                Time.fixedDeltaTime = 1f / ticks;
                flight.Reiniciar();
                flight.SetFuel(initialFuel);
                yield return new WaitForFixedUpdate();
                var origin = flight.Body.position;
                flight.SendMessage("LeerDireccion", Vector2.right);
                for (int i = 0; i < ticks; i++) yield return new WaitForFixedUpdate();
                flight.SendMessage("LeerDireccion", Vector2.zero);
                var sample = new Vector3(flight.Body.position.x - origin.x, flight.Body.linearVelocity.x,
                    initialFuel - flight.CombustibleActual);
                if (frames == 30) baseline = sample;
                Check(sample.x > 3 && sample.y > 7 && sample.z > 0 && (baseline - sample).magnitude < .25f,
                    $"maniobra de un segundo a {frames}/{ticks} Hz: {sample:F3} frente a {baseline:F3}");
                Debug.Log($"ChapterEntries: reloj {frames}/{ticks} Hz · {sample.x:F2} m · {sample.y:F2} m/s · {sample.z:F2} combustible.");
            }
        }
        finally
        {
            Time.fixedDeltaTime = fixedStep;
            Time.captureDeltaTime = frameStep;
            flight.Reiniciar();
            flight.SetFuel(initialFuel);
            flight.HabilitarEntradaPiloto(true);
        }
    }

    IEnumerator CheckBlockade(ChapterLocation node)
    {
        // La campaña directa llega en T1 y la de mejoras en T4. Probar los otros
        // tres niveles desde el mismo guardado aislado de la entrada del Playground.
        var store = new ShipSaveStore(TestSavePath);
        var start = store.Read();
        foreach (int tier in new[] { 2, 3, 5 })
        {
            foreach (var category in ShipUpgradeCatalog.Categories)
                start.Levels = start.Levels.With(category, tier);
            store.Write(start);
            Check(ship.Load(out var error) && ship.Levels.GeneralTier == tier, error);
            Enter(node);
            yield return null;
            yield return null;
            foreach (var leg in node.beats)
            {
                Check(pending == leg, "orden de balizas en Nox");
                var route = FlyRoute(leg);
                while (route.MoveNext()) yield return route.Current;
                Check(screen == Screen.Dialogue, "transmisión del bloqueo");
                Back();
                yield return null;
                yield return null;
            }
            TestTravel(locations[8]);
            Check(current.id == "ader" && ship.Integrity > 0 && ship.Levels.GeneralTier == tier &&
                ValidProgress(Progress), "llegada a Ader");
            Debug.Log($"ChapterEntries: Nox → Ader T{tier} · casco {ship.Integrity:F1}.");
        }
    }

    ChapterProgress ScenarioProgress(int number)
    {
        var progress = new ChapterProgress();
        foreach (var zone in locations.Take(number - 1))
        {
            progress.Visited.Add(zone.id);
            progress.Story.AddRange(zone.beats.Select(b => b.id));
            progress.Cleared.AddRange(zone.encounters.Select(e => e.Id));
            progress.Cleared.AddRange(zone.interceptors.Select(e => e.id));
        }
        MoveTo(progress, locations[number - 1]);
        return progress;
    }
#endif
    static IEnumerator WaitForMenu()
    {
        float until = Time.realtimeSinceStartup + 15;
        do
        {
            yield return null;
            if (Time.realtimeSinceStartup >= until) throw new TimeoutException("No se pudo volver al menú inicial.");
        } while (FindAnyObjectByType<ChapterSession>()?.screen != Screen.Title);
    }

    internal IEnumerator CheckCampaign()
    {
        if (TestSavePath == null) throw new InvalidOperationException("Falta el guardado aislado.");
        yield return null;
        yield return null;
        yield return Capture("menu");
        var routine = CheckRoute();
        while (routine.MoveNext()) yield return routine.Current;
        Debug.Log($"ChapterValidation: {locations.Length} nodos · {Progress.Story.Count} hitos.");
        if (locations.Length > 2)
        {
            Confirm();
            var menu = WaitForMenu();
            while (menu.MoveNext()) yield return menu.Current;
            var next = FindAnyObjectByType<ChapterSession>();
            next.Check(next.ship.HasSave && next.choice == 0, "campaña completa no disponible");
            next.choice = 1;
            next.Confirm();
            next.Check(next.screen == Screen.Replace, "reemplazo sin confirmación");
            next.Back();
            next.Confirm();
            next.Check(next.screen == Screen.End && next.Progress.Finished, "Continuar tras los créditos");
            Debug.Log("ChapterValidation: menú, cancelar reemplazo y Continuar → créditos.");
        }
        Debug.Log("ChapterValidation: OK");
    }

    IEnumerator Capture(string name)
    {
#if !UNITY_EDITOR
        var path = Environment.GetEnvironmentVariable("OVERBORNE_QA_DIR");
        if (Application.isBatchMode || string.IsNullOrEmpty(path)) yield break;
        Directory.CreateDirectory(path);
        yield return new WaitForEndOfFrame();
        int w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
        var image = new Texture2D(w, h, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        File.WriteAllBytes(Path.Combine(path, $"{name}-{w}x{h}.rgb"), image.GetRawTextureData());
        Destroy(image);
#else
        yield break;
#endif
    }

    IEnumerator Measure(string stage)
    {
#if !UNITY_EDITOR
        if (Application.isBatchMode) yield break;
        using var thread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
        using var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread");
        using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate");
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        var studio = FindObjectsByType<Camera>().SingleOrDefault(c => c.targetTexture && c.targetTexture.name == "Estudio de ingeniería");
        int previewFrames = 0;
        for (int i = 0; i < 20; i++) yield return null;
        const int frames = 90;
        var samples = new float[frames];
        long mainNs = 0, renderNs = 0, physicsNs = 0, allocations = 0, batchesDrawn = 0;
        for (int i = 0; i < frames; i++)
        {
            yield return null;
            samples[i] = Time.unscaledDeltaTime * 1000;
            if (thread.Valid) mainNs += thread.LastValue;
            if (render.Valid) renderNs += render.LastValue;
            if (physics.Valid) physicsNs += physics.LastValue;
            if (gc.Valid) allocations += gc.LastValue;
            if (batches.Valid) batchesDrawn += batches.LastValue;
            if (studio && studio.enabled) previewFrames++;
        }
        Array.Sort(samples);
        string Mean(long total, double divisor = 1) => total > 0 ? (total / divisor / frames).ToString("F2") : "n/d";
        Debug.Log($"ChapterBench: {stage}, {UnityEngine.Screen.width}x{UnityEngine.Screen.height}, " +
            $"{SystemInfo.graphicsDeviceName}, {frames} frames, median {samples[frames / 2]:F2} ms, p95 {samples[85]:F2} ms, " +
            $"main {Mean(mainNs, 1e6)} ms, render {Mean(renderNs, 1e6)} ms, physics {Mean(physicsNs, 1e6)} ms, " +
            $"GC {Mean(allocations)} B/frame, batches {Mean(batchesDrawn)}, " +
            $"allocated {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MiB.");
        if (studio) Debug.Log($"ChapterBench: cámara de Ingeniería activa {previewFrames}/{frames} cuadros.");
#else
        yield break;
#endif
    }

    void Check(bool result, string reason)
    {
        if (!result) throw new InvalidOperationException($"{current?.id}/{pending?.id}/{screen}: {reason}");
    }

    void Approach(Transform target)
    {
        crew.Actor.Place(target.position + new Vector3(0, -.8f, -.98f), Quaternion.identity);
        Physics.SyncTransforms();
    }

    int crossings;
    int walks;
    int medkitsUsed;

    IEnumerator CheckShield()
    {
        float fuel = ship.Flight.CombustibleActual, hull = ship.Integrity, original = ship.Shield;
        Check(original >= 10, "escudo inicial");
        Time.timeScale = 4;
        for (int hit = 1; hit <= 2; hit++)
        {
            ship.Damage(5, ship.transform.position, Vector3.up);
            float value = original - hit * 5;
            yield return new WaitForSeconds(ship.Stats.ShieldDelay * .62f);
            Check(ship.Shield == value && ship.Integrity == hull, "regeneración prematura o daño a través del escudo");
            Check(ship.Save(out var error) && ship.Load(out error) && ship.Shield == value, "recarga del escudo: " + error);
        }
        yield return new WaitForSeconds(ship.Stats.ShieldDelay * .55f);
        Check(ship.Shield > original - 10 && ship.Integrity == hull && ship.Flight.CombustibleActual == fuel,
            "reanudación del escudo o consumo en reposo");
        Time.timeScale = 1;
        Debug.Log("ChapterValidation: escudo, demora tras segundo impacto, recarga y consumo en reposo OK.");
    }

    // Acceso a pie con el controlador de la partida. Simular pasos cortos también
    // detecta obstáculos entre objetivos que no se ven al probar los saltos aislados.
    void WalkTo(Transform target) => WalkTo(target.position, target.name);

    void WalkTo(Vector3 goal, string label)
    {
        const float dt = 1f / 60;
        var actor = crew.Actor;
        var decks = current.GetComponentsInChildren<BoxCollider>()
            .Where(c => c.name is "Terraza de roca" or "Chapa de cubierta")
            .Select(c => c.bounds).OrderBy(b => b.min.x).ToArray();
        int sign = goal.x > actor.transform.position.x ? 1 : -1;
        Step(false, -6.95f);
        Step(true, goal.x);
        Step(false, goal.z - .72f);
        for (int i = 0; i < 30 && !actor.Grounded; i++)
            actor.Move(Vector3.zero, false, false, Vector3.zero, dt);
        Check(actor.Grounded && Vector3.Distance(actor.CombatCenter, goal) < 1.6f,
            $"acceso a {label}: {actor.transform.position-current.Origin} → {goal-current.Origin}");
        Physics.SyncTransforms();
        walks++;

        void Step(bool horizontal, float destination)
        {
            for (int n = 0; n < 1500; n++)
            {
                var p = actor.transform.position;
                float delta = destination - (horizontal ? p.x : p.z);
                if (Mathf.Abs(delta) < .06f) return;
                bool jump = false;
                if (horizontal && actor.Grounded)
                    for (int i = 1; i < decks.Length; i++)
                    {
                        var a = decks[i-1];
                        var b = decks[i];
                        if (b.min.x - a.max.x < .5f) continue;
                        float left = sign > 0 ? a.max.x - p.x : p.x - b.min.x;
                        if (left is >= 0 and < .48f) jump = true;
                    }
                var direction = (horizontal ? Vector3.right : Vector3.forward) * Mathf.Sign(delta);
                actor.Move(direction, true, jump, direction, dt);
                if (actor.transform.position.y < -1 || n > 10 && (actor.transform.position - p).sqrMagnitude < .00001f) break;
            }
            throw new InvalidOperationException($"Paso bloqueado en {current.id}: {actor.transform.position-current.Origin} → {goal-current.Origin}.");
        }
    }

    void CheckPrediction()
    {
        var actor = crew.Actor;
        var start = actor.transform.position;
        var rotation = actor.transform.rotation;
        var gun = crew.Weapon;
        float dt = Mathf.Clamp(Time.deltaTime, .002f, .04f);
        for (int i = 0; i < 15; i++) actor.Move(Vector3.zero, false, false, Vector3.zero, .02f);
        var muzzle = actor.CombatCenter - Vector3.forward * 6;
        Check(EnemyAim.Intercept(actor, gun, muzzle, 20, 2, .7f) == actor.CombatCenter, "objetivo quieto");
        for (int i = 0; i < 8; i++)
        {
            var direction = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
            var before = actor.transform.position;
            actor.Move(direction, false, false, Vector3.forward, dt);
            var actual = Vector3.ProjectOnPlane(actor.transform.position - before, Vector3.up);
            Check(Vector3.Dot(direction, actual.normalized) > .99f && actor.transform.forward.z > .99f, "strafe " + i);
        }
        actor.Move(Vector3.right, true, false, Vector3.forward, dt);
        Check(EnemyAim.Intercept(actor, gun, muzzle, 20, 2, .7f).x > actor.CombatCenter.x, "anticipación lateral");
        Check(EnemyAim.Intercept(actor, gun, muzzle, .5f, 2, .7f) == actor.CombatCenter, "objetivo inalcanzable");
        actor.Move(Vector3.zero, false, true, Vector3.forward, dt);
        Check(EnemyAim.Intercept(actor, gun, muzzle, 20, 2, .7f).y > actor.CombatCenter.y, "anticipación vertical");
        actor.Place(start, rotation);
        Debug.Log("ChapterValidation: ocho direcciones, objetivo quieto, lateral, en salto e inalcanzable OK.");
    }

    void CheckWalkways(ChapterLocation zone)
    {
        var actor = crew.Actor;
        var original = actor.transform.position;
        var rotation = actor.transform.rotation;
        var floors = zone.GetComponentsInChildren<BoxCollider>()
            .Where(c => c.name is "Terraza de roca" or "Chapa de cubierta")
            .Select(c => c.bounds).OrderBy(b => b.min.x).ToArray();
        for (int i = 1; i < floors.Length; i++)
        {
            var left = floors[i - 1];
            var right = floors[i];
            if (left.max.x >= right.min.x && Mathf.Abs(left.max.y - right.max.y) < .32f) continue;
            Jump(left.max.x, left.max.y, right.min.x, right.max.y, 1);
            Jump(right.min.x, right.max.y, left.max.x, left.max.y, -1);
        }
        actor.Place(original, rotation);
        Physics.SyncTransforms();

        void Jump(float x, float y, float end, float top, int direction)
        {
            const float dt = 1f / 60;
            actor.Place(new Vector3(x - direction * .45f, y + .08f, -5.3f), Quaternion.identity);
            for (int n = 0; n < 18 && !actor.Grounded; n++)
                actor.Move(Vector3.zero, false, false, Vector3.zero, dt);
            Check(actor.Grounded, $"salida de salto sin suelo: {x-zone.Origin.x}");
            for (int n = 0; n < 54; n++)
            {
                actor.Move(Vector3.right * direction, true, n == 0, Vector3.zero, dt);
                if (n > 3 && actor.Grounded) break;
            }
            var p = actor.transform.position;
            Check(actor.Grounded && (p.x - end) * direction > 0 && Mathf.Abs(p.y - top) < .16f,
                $"salto {x-zone.Origin.x:F1} → {end-zone.Origin.x:F1}: {p-zone.Origin}");
            crossings++;
        }
    }

    void VesperTransactions()
    {
        var supplies = current.GetComponentsInChildren<ResourcePickup>();
        foreach (var pickup in supplies.Where(p => p.Item.id is "scrap" or "electronics" or "ore"))
        {
            Approach(pickup.transform);
            pickup.Use(crew);
        }
        var inventory = crew.Inventory;
        var merchant = current.GetComponentInChildren<Merchant>();
        Approach(merchant.transform);
        merchant.Use(crew);
        Check(crew.IsTradingWith(merchant), "terminal");
        Check(!ship.TryUpgradeWeapon(crew, merchant, out _), "cobro incorrecto de la mochila");
        crew.CloseInventory();
        Approach(ship.Hatch.transform);
        crew.OpenCargo(ship.Hatch);
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Cargo, "baúl exterior");
        Check(inventory.DepositResources(ship.Cargo) >= 39, "depósito incompleto");
        crew.CloseInventory();
        Approach(merchant.transform);
        merchant.Use(crew);
        crew.OpenUpgrades(true);
        Check(crew.Weapon.Tier == 1, "preview cambió el tier");
        Check(ship.TryUpgradeWeapon(crew, merchant, out var result), result);
        var ore = ship.Catalog.Resources.Single(r => r.id == "ore");
        var scrap = ship.Catalog.Resources.Single(r => r.id == "scrap");
        int stock = ship.Cargo.Count(ore);
        Check(ship.TryTrade(crew, merchant, TradeKind.Fuel, ore, 1, out result), result);
        Check(ship.TryTrade(crew, merchant, TradeKind.Repair, scrap, 1, out result), result);
        Check(!ship.TryTrade(crew, merchant, TradeKind.Fuel, ore, 300, out _), "sobrecobro");
        crew.CloseInventory();
        Check(ship.Load(out result), result);
        Check(crew.Weapon.Tier == 2 && ship.Cargo.Count(ore) == stock - 1 && ship.Cargo.Count(scrap) == 13, "recarga de materiales");
        Check(!supplies.Any(p => p.Item.id == "ore" && p.gameObject.activeSelf), "reaparición de suministro");
        if (locations.Length == 2)
        {
            merchant.Use(crew);
            var product = merchant.Catalog.Products.First(p => p.Offered && p.InitialStock > 0);
            int price = product.InitialStock * product.BuyPrice;
            Check(!ship.TryTrade(crew, merchant, TradeKind.Buy, product.Item, 1, out _) &&
                ship.TradeAvailability(merchant, TradeKind.Buy, product.Item) == product.InitialStock, "compra sin saldo");
            Check(ship.TryAwardCredits("slice:comercio", price, out result), result);
            Check(ship.TryTrade(crew, merchant, TradeKind.Buy, product.Item, product.InitialStock, out result), result);
            Check(ship.Load(out result) && ship.Credits == 0 && ship.TradeAvailability(merchant, TradeKind.Buy, product.Item) == 0,
                "stock agotado o saldo no persiste");
            Check(!ship.TryAwardCredits("slice:comercio", price, out _), "créditos duplicados");
            merchant.Use(crew);
            Check(!ship.TryTrade(crew, merchant, TradeKind.Buy, product.Item, 1, out _), "venta sin stock");
            ship.Flight.SetFuel(ship.Stats.MaxFuel - .5f);
            Check(ship.TryTrade(crew, merchant, TradeKind.Fuel, ore, 1, out result) &&
                ship.Flight.CombustibleActual == ship.Stats.MaxFuel && !ship.TryTrade(crew, merchant, TradeKind.Fuel, ore, 1, out _) &&
                ship.Cargo.Count(ore) == stock - 2, "servicio con déficit fraccional");
            Check(ship.TryTrade(crew, merchant, TradeKind.Sell, product.Item, product.InitialStock, out result), result);
            int credits = product.InitialStock * product.SellPrice;
            Check(ship.Credits == credits && inventory.Count(product.Item) == 0, "venta a precio fijo");
            inventory.AddUpTo(scrap, 1000);
            Check(inventory.UsedCells == inventory.Layout.Rows * inventory.Layout.Columns, "mochila llena antes de misión");
            var other = merchant.Catalog.Products.First(p => p != product && p.Offered && p.BuyPrice <= credits);
            Check(!ship.TryTrade(crew, merchant, TradeKind.Buy, other.Item, 1, out _) && ship.Credits == credits &&
                ship.TradeAvailability(merchant, TradeKind.Buy, other.Item) == other.InitialStock, "compra sin espacio");
            crew.CloseInventory();
        }
        Debug.Log("ChapterValidation: Vesper · aterrizaje, baúl, terminal, ingeniería, servicios y recarga OK");
    }

    IEnumerator CheckRoute()
    {
        Check(screen == Screen.Title, "menú inicial");
        choice = 2;
        Confirm();
        Check(screen == Screen.Settings && crew.ChapterInputBlocked, "configuración");
        yield return Capture("ajustes");
        Back();
        choice = 1;
        Confirm();
        if (screen == Screen.Replace) { choice = 1; Confirm(); }
        yield return null;
        yield return null;
        if (locations.Length > 2)
        {
            var campaign = FullRoute();
            while (campaign.MoveNext()) yield return campaign.Current;
            yield break;
        }
        Check(current.id == "vesper", "inicio del slice");
        Check(ship.Flight.TryDock(), "entrada fuera de alcance de atraque");
        for (int i = 0; i < 200 && !ship.Boarding.Parked; i++) yield return new WaitForFixedUpdate();
        yield return null;
        Check(crew.Disembark(), "desembarque");
        VesperTransactions();
        foreach (var beat in current.beats)
        {
            Approach(beat.target);
            beat.target.GetComponent<ChapterRelay>().Use(crew);
            Check(screen == Screen.Dialogue, "secuencia ausente");
            Back();
            yield return null;
            yield return null;
        }
        crew.Board(ship.Boarding);
        OpenChart(Screen.Game);
        selected = locations[1];
        Confirm();
        float fuel = ship.Flight.CombustibleActual;
        choice = 1;
        Confirm();
        Check(current.id == "kael" && Mathf.Approximately(ship.Flight.CombustibleActual, fuel - 9), "viaje a Kael");
        Check(ship.Load(out var result) && Progress.Location == "kael" && HasSignal(locations[0]), result);
        File.WriteAllText(TestSavePath, "{");
        Check(ship.InspectCampaignSave() != null && ship.HasSave && ship.Load(out result) && Progress.Location == "vesper",
            "rescate desde copia: " + result);
        Check(ship.Save(out result), result);
        File.WriteAllText(TestSavePath, "{");
        Check(ship.Load(out result), "la recuperación destruyó la copia buena");
        File.WriteAllText(TestSavePath + ".bak", "{");
        Check(ship.InspectCampaignSave() != null && !ship.HasSave && !ship.Load(out _), "Continuar activo sin archivo válido");
        Check(ship.Save(out result), result);
        Debug.Log("ChapterValidation: saldo, stock, venta, mochila llena, corrupción y recuperación OK.");
    }

    void TestTravel(ChapterLocation destination)
    {
        float fuel = ship.Flight.CombustibleActual;
        var route = routes.Single(r => r.Connects(current, destination));
        OpenChart(Screen.Game);
        selected = destination;
        Confirm();
        Check(screen == Screen.Travel, "ruta inaccesible a " + destination.id);
        Back();
        Check(screen == Screen.Chart && ship.Flight.CombustibleActual == fuel, "cancelación de viaje");
        Confirm();
        choice = 1;
        Confirm();
        Check(current == destination && Mathf.Approximately(ship.Flight.CombustibleActual, fuel - route.Fuel), "coste de viaje");
    }

    IEnumerator Land()
    {
        var flight = ship.Flight;
        if (!flight.CanDock && !ship.Boarding.Parked)
        {
            // Kael comienza sobre el cinturón, fuera del alcance del atraque asistido.
            flight.HabilitarEntradaPiloto(false);
            flight.SendMessage("OnApplicationFocus", true);
            for (int i = 0; i < 300 && !flight.CanDock && !ship.Boarding.Parked; i++)
            {
                float height = flight.Body.position.y - current.landingDeck.bounds.max.y;
                flight.SendMessage("LeerDireccion", height > landingApproach && flight.Body.linearVelocity.y > -3
                    ? Vector2.down : Vector2.zero);
                yield return new WaitForFixedUpdate();
            }
            flight.SendMessage("LeerDireccion", Vector2.zero);
            flight.HabilitarEntradaPiloto(true);
        }
        Check(ship.Boarding.Parked || flight.TryDock(), $"atraque desde {flight.Body.position-current.Origin}");
        for (int i = 0; i < 200 && !ship.Boarding.Parked; i++) yield return new WaitForFixedUpdate();
        yield return null;
        Check(crew.Disembark(), $"salida bloqueada: {ship.Flight.Estado} {ship.Flight.Body.position}, " +
            $"suelo={ship.Flight.EnSuelo}, estacionada={ship.Boarding.Parked}, puerta={ship.Boarding.transform.position}, vuelo={crew.FlightOnly}");
    }

    // El piloto de prueba suelta la dirección a distancia de frenado y apunta al
    // centro de cada patrulla. Navegación, cadencia, alcance y daños son los del juego.
    IEnumerator FlyRoute(ChapterBeat leg)
    {
        var flight = ship.Flight;
        var mount = ship.GetComponent<ShipWeaponMount>();
        flight.HabilitarEntradaPiloto(false);
        flight.SendMessage("OnApplicationFocus", true);
        float deadline = Time.time + 55;
        int hits = 0;
        float fuel = flight.CombustibleActual;
        Time.timeScale = 3;
        while (pending == leg && screen == Screen.Game)
        {
            if (Time.time > deadline || ship.Integrity <= 0)
                throw new InvalidOperationException($"{leg.id}: vuelo en {flight.Body.position-current.Origin}, " +
                    $"velocidad {flight.Body.linearVelocity}, impactos {hits}, casco {ship.Integrity}");
            var enemy = Array.Find(current.interceptors, candidate => candidate.isActiveAndEnabled);
            var target = enemy ? enemy.transform : leg.target;
            Vector2 delta = target.position - flight.Body.position;
            float speed = flight.Body.linearVelocity.magnitude;
            float stop = speed * speed / (2 * ship.Stats.AutoDeceleration);
            float radius = enemy ? mount.Range * .58f : 1;
            bool thrust = delta.magnitude > radius + stop && speed < 9;
            flight.SendMessage("LeerDireccion", thrust ? delta.normalized : Vector2.zero);
            if (enemy && delta.magnitude <= mount.Range * .85f)
            {
                Physics.SyncTransforms();
                var ray = new Ray(target.position + Vector3.back * 10, Vector3.forward);
                mount.Aim(ray, .5f);
                if (mount.TryFire(out float damage) && damage > 0) hits++;
            }
            yield return null;
        }
        flight.SendMessage("LeerDireccion", Vector2.zero);
        flight.HabilitarEntradaPiloto(!crew.ChapterInputBlocked);
        if (screen == Screen.Game) Time.timeScale = 1;
        Debug.Log($"ChapterFlight: {leg.id} · {hits} impactos · consumo {fuel-flight.CombustibleActual:F2}.");
    }

    IEnumerator CheckPreviews()
    {
        var terminal = current.GetComponentInChildren<Merchant>();
        Approach(terminal.transform);
        int tier = crew.Weapon.Tier;
        long slots = ship.Cargo.UsedSlots;
        const int cycles = 24;
        for (int i = 0; i < cycles; i++)
        {
            bool bel = (i & 1) != 0;
            terminal.Use(crew);
            if (i == 0) yield return Capture("comercio");
            crew.OpenUpgrades(bel);
            yield return null;
            var preview = FindObjectsByType<Camera>().Single(c => c.targetTexture && c.targetTexture.name == "Estudio de ingeniería");
            var image = preview.targetTexture;
            if (i < 2) yield return Capture(bel ? "ingenieria-bel" : "ingenieria-nave");
            if (i == 2) yield return Measure("ingeniería");
            crew.CloseInventory();
            yield return null;
            Check(!preview && !image && FindObjectsByType<Camera>().Length == 1 &&
                crew.Weapon.Tier == tier && ship.Cargo.UsedSlots == slots, "fuga o compra al cerrar Ingeniería");
            if (i is 1 or 7 || i == cycles - 1) LogMemory($"preview {i + 1}");
            if (i == 7 || i == cycles - 1)
            {
                GC.Collect();
                LogMemory($"preview {i + 1} tras GC de prueba");
            }
        }
        Approach(ship.Hatch.transform);
        crew.OpenCargo(ship.Hatch);
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Cargo, "abrir baúl tras Ingeniería");
        yield return Capture("baul");
        crew.CloseInventory();
        Debug.Log($"ChapterValidation: {cycles} previews · cámaras y texturas liberadas.");
    }

    static void LogMemory(string step)
    {
        long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576;
        Debug.Log($"ChapterMemory: {step} · {memory} MiB · {FindObjectsByType<Camera>().Length} cámara(s).");
    }

    IEnumerator Revisit()
    {
        var record = Progress.Copy();
        int credits = ship.Credits;
        LogMemory("antes de revisitas");
        for (int n = 1; n <= 18; n++)
        {
            var destination = locations[Math.Abs(9 - n)];
            if (NeedsRecovery) Recover();
            TestTravel(destination);
            yield return null;
            yield return null;
            Check(pending == null && screen == Screen.Game && !crew.InputBlocked && ValidProgress(Progress) &&
                Progress.Story.SequenceEqual(record.Story) && Progress.Cleared.SequenceEqual(record.Cleared) &&
                ship.Credits == credits && !FindAnyObjectByType<GroundEnemy>() && !FindAnyObjectByType<ChapterInterceptor>() &&
                FindObjectsByType<ChapterLocation>().Length == 1 && FindObjectsByType<AudioListener>().Length == 1,
                "revisita con eventos, enemigos o sistemas duplicados");
            foreach (var change in current.changes)
                Check(change.Object.activeSelf == (change.VisibleAfter && string.IsNullOrEmpty(change.Until)), "escenario sin actualizar");
            if (current.distress) Check(!current.distress.activeSelf && Progress.HelpedTransport, "retorno del transporte auxiliado");
            if (current.shipment) Check(!current.shipment.GetComponentInChildren<ResourcePickup>(), "salvamento duplicado");
            if (crew.CanExplore)
            {
                // La primera consulta de proximidad requiere que PhysX haya procesado el traslado.
                yield return new WaitForFixedUpdate();
                for (int i = 0; i < 160 && !ship.Boarding.Parked; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Check(ship.Boarding.Parked, $"nave sin apoyo al volver a Tierra: {ship.Flight.Estado} " +
                    $"{ship.Flight.Body.position-current.Origin} · velocidad {ship.Flight.Body.linearVelocity}");
                WalkTo(ship.Boarding.transform);
                yield return null;
                if (crew.InteractionPrompt != "Embarcar · tomar mandos")
                {
                    var hits = Physics.OverlapSphere(crew.Actor.CombatCenter, 1.7f, ~0, QueryTriggerInteraction.Collide);
                    var eye = crew.transform.position + Vector3.up * .85f;
                    var toward = ship.Boarding.transform.position - eye;
                    Physics.Raycast(eye, toward.normalized, out var block, toward.magnitude, ~0, QueryTriggerInteraction.Ignore);
                    throw new InvalidOperationException($"Salida de Tierra: {crew.InteractionPrompt ?? "sin interacción"} · " +
                        $"piloto {crew.transform.position-current.Origin} · puerta {ship.Boarding.transform.position-current.Origin} · " +
                        $"nave {ship.Flight.Body.position-current.Origin} · {ship.Flight.Estado} · {ship.Boarding.Prompt(crew)} · " +
                        $"UI {crew.ScreenMode} · curando {crew.Actor.Healing} · obstáculo {block.collider?.name} · " +
                        $"{string.Join(", ", hits.Select(h => h.name))}");
                }
                ship.Boarding.Use(crew);
                Check(crew.CurrentShip == ship.Boarding, "embarque en Tierra al revisitar");
            }
            if (n is 9 or 18) LogMemory($"revisita {n}");
        }
        Debug.Log("ChapterValidation: 18 revisitas · 10 destinos · sin reactivar hitos, encuentros ni salvamento.");
    }

    void CollectShipment()
    {
        var supplies = current.shipment.GetComponentsInChildren<ResourcePickup>();
        Check(supplies.Length >= 4, "salvamento inaccesible");
        foreach (var pickup in supplies)
        {
            int trips = 0;
            while (pickup.isActiveAndEnabled)
            {
                Check(++trips <= 4, "salvamento bloqueado: " + pickup.name);
                Approach(pickup.transform);
                pickup.Use(crew);
                Approach(ship.Hatch.transform);
                crew.OpenCargo(ship.Hatch);
                Check(crew.ScreenMode == CrewSession.InventoryScreen.Cargo && crew.Inventory.DepositResources(ship.Cargo) > 0,
                    "sin espacio en el baúl");
                crew.CloseInventory();
            }
        }
        Check(ship.Save(out var error) && ship.Load(out error), error);
        Check(!supplies.Any(p => p.gameObject.activeSelf), "salvamento duplicado");
    }

    void UpgradeAtPort(int tier)
    {
        var port = current.GetComponentInChildren<Merchant>();
        Approach(port.transform);
        port.Use(crew);
        crew.OpenUpgrades();
        float fuel = ship.Flight.CombustibleActual, hull = ship.Integrity;
        int health = crew.Actor.Health;
        string result;
        foreach (var category in ShipUpgradeCatalog.Categories)
            Check(ship.TryUpgrade(ship.Catalog.Find(category, tier), crew, port, out result), $"{category} T{tier}: {result}");
        if (crew.Weapon.Tier < tier) Check(ship.TryUpgradeWeapon(crew, port, out result), result);
        if (tier <= 3) Check(ship.TryUpgradeBackpack(crew, port, out result), result);
        Check(ship.TryUpgradeSurvival(crew, port, out result), result);
        Check(ship.Integrity == hull && crew.Actor.Health == health && ship.Flight.CombustibleActual == fuel,
            "la instalación regaló reservas");
        if (tier == 5)
            Check(!ship.TryUpgradeWeapon(crew, port, out _) && !ship.TryUpgradeSurvival(crew, port, out _) &&
                !ship.TryUpgradeBackpack(crew, port, out _) && !ship.TryUpgrade(null, crew, port, out _), "límite de mejoras");
        if (tier == 4)
        {
            var ore = ship.Catalog.Resources.Single(r => r.id == "ore");
            Check(ship.TryTrade(crew, port, TradeKind.Fuel, ore, 5, out result), result);
        }
        crew.CloseInventory();
        Check(ship.Load(out result), result);
        Check(ship.Levels.GeneralTier == tier && crew.Weapon.Tier == tier && crew.Actor.SurvivalTier == tier &&
            crew.Inventory.Tier == Mathf.Min(3,tier), "niveles tras la recarga de ingeniería");
        Debug.Log($"ChapterValidation: {current.id} · T{tier} instalado con salvamento real, baúl {ship.Cargo.UsedSlots}/{ship.Cargo.Capacity}.");
    }

    IEnumerator FullRoute()
    {
        bool high = Environment.GetCommandLineArgs().Contains("-overborne-high");
        var started = Time.realtimeSinceStartup;
        var bad = Progress.Copy();
        bad.Story.Add("huida.separacion");
        Check(!ValidProgress(bad), "progreso imposible aceptado");
        int steps = 0;
        for (int level = 0; level < locations.Length; level++)
        {
            var zone = locations[level];
#if UNITY_EDITOR
            var seeded = ScenarioProgress(level + 1);
            Check(ValidProgress(seeded) && zone.Pending(seeded) == zone.beats[0], "entrada de Playground " + zone.id);
#endif
            if (current != zone) TestTravel(zone);
            if (zone.id == "orbita")
            {
                Check(screen == Screen.Intro && crew.ChapterInputBlocked, "prólogo de vuelo omitido");
                if (high)
                {
                    foreach (int elapsed in new[] { 2, 7, 13 })
                    {
                        enteredAt = Time.unscaledTime - elapsed;
                        yield return null;
                        yield return Capture($"despegue-{elapsed:00}");
                    }
                }
                Back();
            }
            yield return null;
            yield return null;
            Check(current == zone && ValidProgress(Progress), "entrada y serialización");
            if (crew.Mode == CrewSession.TravelMode.Pilot)
            {
                yield return new WaitForFixedUpdate();
                yield return null;
                Check(Mathf.Abs(Camera.main.transform.position.x - zone.entry.position.x) < 10, "cámara fuera de la llegada");
            }
            if (zone.id is "tierra" or "vesper" or "ciudadela" or "regreso") yield return Capture(zone.id);
            if (zone.id is "vesper" or "ciudadela") yield return Measure(zone.id);
            if (high && zone.id == "orbita")
            {
                var shield = CheckShield();
                while (shield.MoveNext()) yield return shield.Current;
                var firstLeg = pending;
                ship.Damage(10000, ship.transform.position, Vector3.up);
                Recover();
                Check(pending == firstLeg && screen == Screen.Game && ship.Integrity == reserveHull,
                    "reintento de ascenso sin repetir el despegue");
            }
            if (zone.irreversible) Check(!locations.Any(HasRoute), "regreso tras punto sin retorno");
            Check(GameObject.FindObjectsByType<ChapterLocation>().Length == 1, "dos escenarios activos");
            if (level + 1 < locations.Length) Check(!HasRoute(locations[level + 1]), "salto de objetivo");
            bool visitedPort = false, checkedEntry = false;
            while (current == zone && !HasSignal(zone))
            {
                Check(++steps < 250 && pending != null, "progresión bloqueada");
                if (screen == Screen.Dialogue)
                {
                    string id = speaking.id;
                    if (id is "ciudadela.ren" or "regreso.foto" or "vesper.comedor") yield return Capture(id);
                    if (high)
                    {
                        if (id == "ciudadela.salida")
                        {
                            enteredAt = Time.unscaledTime - .65f;
                            yield return null;
                            yield return Capture("embarque-ren");
                        }
                        int last = speaking.lines.Length - 1;
                        while (true)
                        {
                            if (id is "tierra.captura" or "neral.recuerdo" or "ciudadela.ren" or "huida.separacion" && lineIndex == 4 ||
                                id == "huida.separacion" && lineIndex is 6 or 12 or 13)
                            {
                                enteredAt = Time.unscaledTime - 1.8f;
                                yield return null;
                                yield return Capture($"{id}.{lineIndex}");
                            }
                            if (lineIndex == last) break;
                            Confirm();
                            yield return null;
                        }
                        Confirm();
                    }
                    else Back();
                    Check(Progress.Has(id) && ValidProgress(Progress), "cierre de " + id);
                    yield return null;
                    yield return null;
                    if (!high && id == "tierra.combate") CheckDrop();
                    continue;
                }
                Check(screen == Screen.Game, "entrada bloqueada");
                if (pending.action is ChapterAction.Clear or ChapterAction.Interact && crew.Mode == CrewSession.TravelMode.Pilot)
                {
                    var landing = Land();
                    while (landing.MoveNext()) yield return landing.Current;
                }
                if (!checkedEntry && crew.CanExplore && !crew.Passenger)
                {
                    checkedEntry = true;
                    if (zone.id == "vesper") CheckPrediction();
                    CheckWalkways(zone);
                    // Sólo la variante de estrés fuerza muertes. T1 conserva la vida
                    // de toda la travesía y depende de botiquines recogidos en el mundo.
                    if (high)
                    {
                        foreach (var point in zone.beacons.Prepend(zone.safeFoot))
                        {
                            if (point != zone.safeFoot) crew.SetCheckpoint(point);
                            int story = Progress.Story.Count;
                            crew.Actor.TakeDamage(5000);
                            Check(!crew.Actor.Alive, "muerte de Bel");
                            crew.Respawn();
                            Check(crew.Actor.Alive && Progress.Story.Count == story && Vector3.Distance(crew.transform.position, point.position) < .1f,
                                "retorno a " + point.name);
                        }
                        crew.ClearCheckpoint();
                        crew.Respawn();
                    }
                    if (zone.id == "vesper")
                    {
                        yield return Measure("vesper-pie");
                        if (high)
                        {
                            VesperTransactions();
                            var previews = CheckPreviews();
                            while (previews.MoveNext()) yield return previews.Current;
                        }
                        else
                        {
                            var kits = zone.GetComponentsInChildren<ResourcePickup>().Single(p => p.Item == crew.Medkit);
                            WalkTo(kits.transform);
                            yield return null;
                            Check(crew.InteractionPrompt == kits.Prompt(crew), "botiquines de Vesper inaccesibles");
                            kits.Use(crew);
                            Check(crew.Weapon.Tier == 1 && crew.MedkitCount == 2, "suministros T1");
                        }
                    }
                    if (zone.id == "kael" && high)
                    {
                        var relay = current.GetComponentsInChildren<ChapterRelay>().Single(x => x.Id == Aid);
                        Approach(relay.transform);
                        float fuel = ship.Flight.CombustibleActual;
                        relay.Use(crew);
                        choice = 1;
                        Confirm();
                        Check(Progress.HelpedTransport && fuel - ship.Flight.CombustibleActual == 8 &&
                            !CanUse(zone, Aid) && !relay.isActiveAndEnabled, "ayuda opcional");
                        yield return null;
                        yield return null;
                    }
                }
                switch (pending.action)
                {
                    case ChapterAction.Interact:
                        if (high) Approach(pending.target);
                        else WalkTo(pending.target);
                        var action = pending.target.GetComponent<ChapterRelay>();
                        yield return null;
                        Check(crew.InteractionPrompt != null && crew.InteractionPrompt == action.Prompt(crew), "interacción fuera de alcance");
                        action.Use(crew);
                        break;
                    case ChapterAction.Clear:
                    case ChapterAction.Defend:
                        var encounter = GroundFight(pending);
                        while (encounter.MoveNext()) yield return encounter.Current;
                        break;
                    case ChapterAction.Fly:
                        if (pending.id == "huida.corredor")
                        {
                            yield return Capture("huida");
                            yield return Measure("huida");
                        }
                        if (high && !visitedPort && zone.id is "nox" or "huida")
                        {
                            visitedPort = true;
                            float before = ship.Flight.CombustibleActual;
                            int story = Progress.Story.Count;
                            var fight = pending;
                            ship.Flight.SetFuel(0);
                            ship.Flight.HabilitarEntradaPiloto(false);
                            ship.Flight.SendMessage("OnApplicationFocus", true);
                            // Medir antes de alcanzar la primera patrulla, no después de la colisión.
                            ship.Flight.SendMessage("LeerDireccion", Vector2.right);
                            for (int i = 0; i < 35; i++) yield return new WaitForFixedUpdate();
                            var speed = ship.Flight.Body.linearVelocity.magnitude;
                            Check(Mathf.Abs(speed - ship.Stats.MaxSpeed * .3f) < .15f && ship.Flight.Boost01 == 0 &&
                                ship.Flight.CombustibleActual == 0, $"emergencia a {speed} m/s");
                            ship.Flight.HabilitarEntradaPiloto(true);
                            ship.Damage(10000, ship.transform.position, Vector3.up);
                            Check(NeedsRecovery && ship.Integrity == 0 && ship.Shield == 0, "reserva de emergencia");
                            Recover();
                            Check(ship.Integrity == reserveHull && ship.Flight.CombustibleActual == reserveFuel &&
                                pending == fight && story == Progress.Story.Count, "remolque");
                            Debug.Log($"ChapterValidation: {zone.id} · simulación de avería con {before:F1} de tanque, " +
                                $"emergencia {speed:F1} m/s sin impulso, remolque OK.");
                        }
                        var sortie = FlyRoute(pending);
                        while (sortie.MoveNext()) yield return sortie.Current;
                        break;
                    case ChapterAction.Board:
                        if (!high) WalkTo(ship.Boarding.transform);
                        else Approach(ship.Boarding.transform);
                        yield return null;
                        Check(crew.InteractionPrompt == "Embarcar · tomar mandos", "compuerta inaccesible");
                        ship.Boarding.Use(crew);
                        Check(crew.CurrentShip != null, "embarque");
                        break;
                }
                yield return null;
                yield return null;
            }
            Check(HasSignal(zone) && ValidProgress(Progress), "progreso inválido");
            if (!high) Check(crew.Actor.Alive && crew.Weapon.Tier == 1 && ship.Levels.GeneralTier == 1, "ruta básica T1");
            Debug.Log($"ChapterValidation: {level + 1:00} {zone.id} · hitos {Progress.Story.Count} · {ship.Flight.CombustibleActual:F1} combustible");
            if (level == 11) break;
            if (current != zone) continue;
            if (high && zone.shipment)
            {
                CollectShipment();
                if (zone.id == "kael") UpgradeAtPort(2);
                if (zone.id == "ader") UpgradeAtPort(5);
            }
            if (crew.CanExplore)
            {
                if (!high) WalkTo(ship.Boarding.transform);
                else Approach(ship.Boarding.transform);
                yield return null;
                Check(crew.InteractionPrompt == "Embarcar · tomar mandos", "retorno al muelle");
                ship.Boarding.Use(crew);
            }
            Check(crew.Mode == CrewSession.TravelMode.Pilot, "regreso a la nave");
            if (NeedsRecovery && high) Recover();
            Check(ship.Save(out var msg) && ship.Load(out msg), msg);
            Check(HasSignal(zone), "recarga tras hito");
            if (zone.id == "ciudadela")
            {
                OpenChart(Screen.Game);
                Navigate(Vector2Int.right);
                Check(selected == locations[10] && crew.ChapterInputBlocked, "selección de Huida");
                yield return Capture("mapa");
                Back();
                yield return null;
                if (high)
                {
                    var visits = Revisit();
                    while (visits.MoveNext()) yield return visits.Current;
                    if (NeedsRecovery) Recover();
                }
            }
            if (high && zone.id is "neral" or "k17")
            {
                TestTravel(locations[2]);
                yield return null;
                yield return null;
                Check(current.Pending(Progress) == null, "revisita de Vesper");
                var landing = Land();
                while (landing.MoveNext()) yield return landing.Current;
                UpgradeAtPort(zone.id == "neral" ? 3 : 4);
                crew.Board(ship.Boarding);
                TestTravel(zone);
                if (NeedsRecovery) Recover();
            }
        }
        Check(screen == Screen.End && Progress.Finished && crew.Passenger && Progress.HelpedTransport == high,
            "desenlace incorrecto");
        Check(ship.Load(out string loaded) && Progress.Finished, loaded);
        yield return Capture("creditos");
        Debug.Log($"ChapterValidation: {crossings} saltos de ida/vuelta, {walks} tramos a pie, {medkitsUsed} botiquines, créditos en {Time.realtimeSinceStartup-started:F2} s de simulación, T{ship.Levels.GeneralTier}");
    }

    // Posiciones de tiro en las plataformas, por orden de aparición. Las defensas
    // comparten una posición dentro del radio del enlace durante las tres oleadas.
    IEnumerator GroundFight(ChapterBeat objective)
    {
        (float x, float floor, float z)[] positions = objective.id switch
        {
            "tierra.combate" => Array.Empty<(float, float, float)>(),
            "kael.combate" => new[] { (10f,0f,-6.9f), (26f,.65f,-6.9f), (39f,1.4f,-6.9f) },
            "neral.combate" => new[] { (1f,0f,-6.9f), (13f,0f,-6.9f), (30f,.65f,-6.9f), (51f,2f,-1f), (65.5f,2f,-6.9f) },
            "eryon.combate" => new[] { (74f,2.5f,-6.9f) },
            "k17.combate" => new[] { (2f,0f,-6.9f), (16f,0f,-6.9f), (17f,0f,-6.9f), (59f,1.2f,.2f), (67f,1.2f,-6.9f) },
            // Quedarse antes de la fundición y la prensa en vez de pisar sus franjas durante el combate.
            "ader.combate" => new[] { (5f,0f,-6.9f), (28f,.65f,-6.9f), (49f,.65f,-6.9f) },
            "ciudadela.acceso" => new[] { (1f,0f,-6.9f), (23f,.6f,-6.9f) },
            "ciudadela.combate" => new[] { (78f,2.6f,-7.25f) },
            _ => throw new InvalidOperationException("Falta recorrido de combate para " + objective.id)
        };
        // En defensa, responder al refuerzo cercano antes de seguir con el objetivo lejano.
        var enemies = current.encounters.Where(e => e.Beat == objective.id).OrderByDescending(e => e.Delay).ToArray();
        int last = -1;
        int shots = 0;
        if (current.id == "tierra") yield return Measure("tierra-combate");
        float start = Time.time;
        Time.timeScale = current.id == "tierra" ? 3 : 5;
        while (pending == objective && screen == Screen.Game)
        {
            if (!crew.Actor.Alive || Time.time - start > 90)
                throw new InvalidOperationException($"{objective.id}: {shots} disparos · vida {crew.Actor.Health} · " +
                    $"{crew.transform.position-current.Origin} · {defended:F1} s · " +
                    string.Join(", ", enemies.Select(e => $"{e.Id}: {e.Enemy.Actor?.Health}")));
            if (crew.Actor.Health <= 65 && crew.MedkitCount > 0 && crew.QuickHeal()) medkitsUsed++;
            if (crew.Actor.Healing) { yield return null; continue; }
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (!e.Enemy.isActiveAndEnabled || !e.Enemy.Actor.Alive) continue;
                int next = objective.action == ChapterAction.Defend ? 0 : i;
                if (positions.Length > 0 && next != last)
                {
                    var p = positions[next];
                    WalkTo(current.Origin + new Vector3(p.x, p.floor + .85f, p.z + .72f), e.Id);
                    last = next;
                }
                var center = e.Enemy.Actor.CombatCenter;
                crew.Actor.Face(center - crew.transform.position, 900 * Time.deltaTime);
                crew.Weapon.AimPistol(center, Time.deltaTime);
                if (crew.Weapon.FirePistol(center) && ++shots == 1) yield return Capture(objective.id);
                break;
            }
            yield return null;
        }
        Check(shots > 0 && enemies.All(e => Cleared(e.Id)), "bajas pendientes en " + objective.id);
        Debug.Log($"ChapterFight: {objective.id} · T{crew.Weapon.Tier} · {shots} disparos · {Time.time-start:F2} s de juego · vida {crew.Actor.Health}.");
    }

    void CheckDrop()
    {
        var drop = current.encounters[0].Salvage.GetComponentInChildren<ResourcePickup>();
        Check(drop && crew.CanExplore, "salvamento de la primera patrulla");
        WalkTo(drop.transform);
        var item = drop.Item;
        int expected = crew.Inventory.Count(item) + drop.Available;
        Check(drop.Available == 2, "cantidad de chatarra del primer Vigía");
        drop.Use(crew);
        Check(!drop.gameObject.activeSelf && crew.Inventory.Count(item) == expected, "recogida de baja");
        Check(ship.Save(out var error) && ship.Load(out error), error);
        drop.Use(crew);
        Check(!drop.gameObject.activeSelf && crew.Inventory.Count(item) == expected, "salvamento duplicado tras recarga");
        Debug.Log("ChapterValidation: Tierra · dos piezas de salvamento sin duplicación tras recarga.");
    }
}
#endif
