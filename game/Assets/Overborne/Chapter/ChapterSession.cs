using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-5)]
public sealed partial class ChapterSession : MonoBehaviour
{
    internal enum Screen { Game, Title, Pause, Chart, Connection, Settings, Credits, Replace, Quit, Leave, Donate, End }

    [SerializeField] CrewSession crew;
    [SerializeField] ShipSystems ship;
    [SerializeField] ChapterLocation[] locations;
    [SerializeField] ChapterRoute[] routes;
    [SerializeField] ChapterBackdrop backdrop;
    [SerializeField, Min(1)] float startFuel = 90, reserveFuel = 38, reserveHull = 35;
    [SerializeField, Min(1)] float emergencyThreshold = 9, flightRange = 105;
    [SerializeField, Min(1)] float startHull = 74;
    [SerializeField, Min(0)] float landingApproach = 5;
    ChapterView view;
    InventoryInput menuInput;
    ChapterLocation current, destination;
    Screen screen, parent;
    float enteredAt, messageUntil, connectionRetryAt;
    string message;
    int unlockFrame, choice, bindFrame;
    bool quietMotion, bindingHeal;
    bool returningToTitle, docking;
    Bounds flightArea;
    Scene scenery;
    ChapterProgress Progress => ship.Chapter;
    public IReadOnlyList<ChapterLocation> Locations => locations;
    internal ChapterLocation Current => current;
    internal ChapterLocation NextLocation => NextOf(current);
    AudioSource effects;
    ChapterSound sound;
    [SerializeField] AudioClip interfaceSound, alarm;
    internal void PlayEffect(AudioClip clip)
    {
        if (clip == null) return;
        if (effects == null) effects = gameObject.AddComponent<AudioSource>();
        effects.PlayOneShot(clip, .35f * ChapterSound.EffectGain);
    }

#if UNITY_EDITOR
    public void ConfigureGraph(ChapterLocation[] nodes, ChapterRoute[] connections)
    {
        locations = nodes;
        routes = connections;
    }
#endif

    void Awake()
    {
        ValidateGraph();
        ship.BindChapter(ValidProgress, TestSavePath, MigrateProgress);
    }

    void Start()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("overborne.volume", .8f);
        sound = new ChapterSound(gameObject);
        quietMotion = PlayerPrefs.GetInt("overborne.quietMotion", 0) != 0;
        backdrop.SetReducedMotion(quietMotion);
        view = new ChapterView(crew.Panels);
        menuInput = new InventoryInput(Navigate, Confirm, Back);
        crew.BeaconReached += OnBeacon;
        crew.ModeChanged += OnMode;
        crew.Retried += Retry;
        crew.CapsuleReleased += ReleaseCapsule;
        RestoreDisplay();
        Show(Screen.Title, ship.InspectCampaignSave());
#if UNITY_EDITOR
        int scenario = UnityEditor.SessionState.GetInt(PlaygroundKey, 0);
        if (scenario > 0 && scenario <= locations.Length) StartCoroutine(StartScenario(scenario));
#endif
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (TestSavePath != null)
        {
            Application.runInBackground = true;
            ChapterChecks.Run(Application.Quit);
        }
#endif
    }

    void Update()
    {
        if (returningToTitle) return;
        sound.Tick(current?.id, current?.id == "huida" && Progress?.Has("huida.expulsion") == true,
            screen is Screen.Pause or Screen.Chart or Screen.Settings);
        if (screen == Screen.Game)
        {
            UpdateGame();
            return;
        }

        if (screen is Screen.Title or Screen.End || current == null)
            backdrop.Tick(screen, Time.unscaledTime - enteredAt, quietMotion);
        if (screen == Screen.Connection) return;
        if (screen == Screen.Chart && Keyboard.current?.mKey.wasPressedThisFrame == true)
        {
            Back();
            return;
        }

        if (bindingHeal)
        {
            if (Time.frameCount == bindFrame || Keyboard.current == null) return;
            foreach (var key in Keyboard.current.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                if (key.keyCode != Key.Escape && !crew.TryBindHeal(key))
                {
                    Render("Esa tecla ya tiene otra función. Elige otra.");
                    return;
                }
                bindingHeal = false;
                Render();
                return;
            }
        }
        else menuInput.Read();
    }

    void UpdateGame()
    {
        if (Time.frameCount < unlockFrame) return;
        if (crew.ChapterInputBlocked) crew.BlockChapterInput(false);
        var keys = Keyboard.current;
        bool exploreInput = crew.ScreenMode == CrewSession.InventoryScreen.Closed;
        if (exploreInput && keys?.escapeKey.wasPressedThisFrame == true) { Show(Screen.Pause); return; }
        if (exploreInput && keys?.mKey.wasPressedThisFrame == true) { OpenChart(Screen.Game); return; }
        TickRadio();
        if (screen != Screen.Game) return;
        if (!exploreInput) return;

        bool pilot = crew.Mode == CrewSession.TravelMode.Pilot;
        if (pilot)
        {
            if (docking && ship.Boarding.Parked) PlayEffect(interfaceSound);
            docking = ship.Flight.Docking;
            var position = ship.Flight.Body.position;
            position.z = flightArea.center.z;
            if (!flightArea.Contains(position))
            {
                ship.Flight.Reiniciar();
                Report("La baliza de retorno te ha recuperado.");
            }
            if (!ship.Flight.Docking && NeedsRecovery && keys?.jKey.wasPressedThisFrame == true)
                Recover();
        }

        foreach (var entry in current.encounters)
            if (entry.Enemy.isActiveAndEnabled && entry.Enemy.Actor.Alive && entry.Enemy.transform.position.y < -7)
                entry.Enemy.ResetEnemy();

        if (!crew.Actor.Alive) return;
        if (pilot && ship.Integrity <= 0)
        {
            crew.SetChapterNotice("Casco inutilizado · [J] Volver a la baliza de entrada");
            return;
        }
        TickObjective(pilot);
        if (screen != Screen.Game) return;
        if (TryAdvance(pilot)) return;
        crew.SetChapterNotice(Time.unscaledTime < messageUntil ? message : Objective(),
            pilot && !ship.Flight.Docking && NeedsRecovery);
    }

    void Recover()
    {
        ship.RecoverForChapter(reserveFuel, reserveHull);
        ship.Flight.Reiniciar();
        Checkpoint();
        Report("Remolque de emergencia · reserva de maniobra y parche de casco.");
    }

    bool NeedsRecovery => ship.Flight.CombustibleActual < emergencyThreshold || ship.Integrity <= 0;

    void Begin() => StartCoroutine(EnterLoaded(locations[0], BeginCheckpoint));

    string BeginCheckpoint()
    {
        var previous = Progress;
        var first = locations[0];
        ship.SetChapter(new ChapterProgress { Location = first.id, Visited = new List<string> { first.id }, OnFoot = first.startOnFoot });
        float integrity = ship.Integrity;
        ship.SetChapterStartingHull(startHull);
        if (!ship.SaveAtFuel(Mathf.Min(startFuel, ship.Flight.CombustibleMaximo), out string error))
        {
            ship.SetChapter(previous);
            ship.SetChapterStartingHull(integrity);
            return error;
        }
        return null;
    }

    void Continue()
    {
        if (!ship.Load(out string error)) { Show(Screen.Title, error); return; }
        if (Progress.Finished) { Show(Screen.End); return; }
        ResumeClimax();
        var savedLocation = Array.Find(locations, location => location.id == Progress.Location);
        var next = NextOf(savedLocation);
        // El hito de salida puede haberse guardado justo antes de cerrar el juego.
        if (next != null && ReadyToLeave(savedLocation) && ship.Integrity > 0)
            StartConnection(savedLocation, next, resume: true);
        else StartCoroutine(EnterLoaded(savedLocation));
    }

    internal IEnumerator EnterLoaded(ChapterLocation location) =>
        EnterLoaded(location, null);

    IEnumerator EnterLoaded(ChapterLocation location, Func<string> checkpoint, FlightArrival? motion = null)
    {
        destination = location;
        Show(Screen.Connection);

        Scene loaded = default;
        string error = null;
        yield return LoadScenery(location, (scene, failure) => { loaded = scene; error = failure; });
        if (error == null && checkpoint != null) error = checkpoint();
        if (error != null)
        {
            if (loaded != scenery) yield return UnloadScenery(loaded, location);
            if (current == null) Show(Screen.Title, error);
            else
            {
                Show(Screen.Game);
                connectionRetryAt = Time.unscaledTime + 5;
                Report(error);
            }
            yield break;
        }

        var previousScenery = scenery;
        var previousLocation = current;
        scenery = loaded;
        Enter(location, motion);
        // Follow restaura las posiciones originales del paralaje anterior; sus objetos
        // deben seguir vivos hasta después del cambio de cámara.
        if (previousScenery != scenery) yield return UnloadScenery(previousScenery, previousLocation);
    }

    IEnumerator LoadScenery(ChapterLocation location, Action<Scene, string> complete)
    {
        string path = location.sceneryScene;
        if (string.IsNullOrEmpty(path))
        {
            complete(default, null); // VesperSlice: conserva las capas en la raíz local.
            yield break;
        }

        var loaded = SceneManager.GetSceneByPath(path);
        if (loaded == gameObject.scene)
        {
            complete(default, $"La escena principal no puede ser el entorno de {location.title}.");
            yield break;
        }
        if (!loaded.IsValid() || !loaded.isLoaded)
        {
            AsyncOperation operation = null;
            string failure = null;
            try { operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive); }
            catch (Exception error) { failure = error.Message; }
            if (operation == null)
            {
                complete(default, $"No se pudo cargar el entorno de {location.title}. {failure}".TrimEnd());
                yield break;
            }
            yield return operation;
            loaded = SceneManager.GetSceneByPath(path);
        }

        if (!loaded.IsValid() || !loaded.isLoaded)
        {
            complete(default, $"No se pudo cargar el entorno de {location.title}.");
            yield break;
        }
        var sky = Array.Find(loaded.GetRootGameObjects(), root => root.name == "Capas de paralaje");
        if (!sky || sky.transform.childCount == 0)
        {
            complete(loaded, $"El entorno de {location.title} no contiene capas de paralaje.");
            yield break;
        }
        var layers = new Transform[sky.transform.childCount];
        for (int i = 0; i < layers.Length; i++) layers[i] = sky.transform.GetChild(i);
        location.parallaxLayers = layers;
        complete(loaded, null);
    }

    static IEnumerator UnloadScenery(Scene scene, ChapterLocation location)
    {
        if (!scene.IsValid() || !scene.isLoaded) yield break;
        var operation = SceneManager.UnloadSceneAsync(scene);
        if (operation == null) yield break;
        yield return operation;
        if (location) location.parallaxLayers = Array.Empty<Transform>();
    }

    void Enter(ChapterLocation location, FlightArrival? motion = null)
    {
        foreach (var bolt in FindObjectsByType<GroundProjectile>()) bolt.Expire();
        if (current != null) LeaveLocation();
        current = location;
        docking = false;
        foreach (var entry in current.encounters) entry.Enemy.gameObject.SetActive(false);
        current.gameObject.SetActive(true);
        foreach (var deposit in current.GetComponentsInChildren<ChapterDeposit>(true)) deposit.Restore();
        entering = true;
        bool foot = Progress.OnFoot;
        ApplyExpeditionState(location, foot);
        crew.FlightOnly = location.flightOnly;
        Physics.SyncTransforms();
        ship.Flight.SetDockingDeck(location.landingDeck, landingApproach);
        var start = foot && !crew.Passenger ? location.landingDeck.bounds.center + new Vector3(-.25f,
            location.landingDeck.bounds.extents.y + .88f, 2.35f) : location.entry.position;
        SetFlightArea(location);
        ship.Flight.ArriveAt(start, location.entry.rotation);
        if (!foot && motion is FlightArrival arrival) arrival.Apply(ship.Flight.Body, start);
        crew.ArriveAt(location.safeFoot, ship.Boarding);
        if (foot)
        {
            var beacon = Array.Find(location.beacons, point => point.name == Progress.Beacon);
            var point = beacon != null ? beacon : location.safeFoot;
            crew.ReturnToFoot(point.position, point.rotation);
            if (beacon != null) crew.SetCheckpoint(beacon);
            if (crew.Passenger) PresentRen();
        }
        entering = false;
        connectionRetryAt = 0;
        ship.SetChapterAutosave(true);
        backdrop.Follow(current);
        Show(Screen.Game);
        RefreshStage();
    }

    void SetFlightArea(ChapterLocation location)
    {
        var entry = location.entry.position;
        flightArea = new Bounds(new Vector3(entry.x, 22, entry.z), new Vector3(2 * flightRange, 72, 2));
        var margin = new Vector3(12, 8, 0);
        foreach (var beat in location.beats)
            if (beat.action == ChapterAction.Fly && beat.target)
            {
                flightArea.Encapsulate(beat.target.position - margin);
                flightArea.Encapsulate(beat.target.position + margin);
            }
    }

    void EncounterChanged()
    {
        foreach (var entry in current.encounters)
            if (entry.Enemy.isActiveAndEnabled && !entry.Enemy.Actor.Alive && !Cleared(entry.Id))
            {
                Progress.Cleared.Add(entry.Id);
                if (entry.Salvage != null) entry.Salvage.SetActive(true);
            }
        Checkpoint();
    }

    internal bool Cleared(string id) => Progress?.Cleared.Contains(id) == true;
    internal bool HasSignal(ChapterLocation location) => Progress?.Has(location.LastBeat) == true;
    internal bool Visited(ChapterLocation location) => Progress?.Visited.Contains(location.id) == true;
    ChapterLocation NextOf(ChapterLocation location)
    {
        int index = Array.IndexOf(locations, location);
        if (index < 0 || index + 1 >= locations.Length) return null;
        var next = locations[index + 1];
        return Array.Exists(routes, route => route.Connects(location, next)) ? next : null;
    }

    internal void Extract(string id)
    {
        Progress.Cleared.Add(id);
        Checkpoint();
        Report("Veta fracturada · recoge el mineral en la plataforma inferior.");
    }

    void Report(string text, float duration = 6)
    {
        message = text;
        messageUntil = Time.unscaledTime + duration;
    }

    void Checkpoint()
    {
        ship.SetChapter(Progress);
        if (!ship.Save(out string error)) Report(error);
    }

    void OpenChart(Screen source)
    {
        parent = source;
        Show(Screen.Chart);
    }

    bool ReadyToLeave(ChapterLocation from) => !Progress.OnFoot
        && (from.beats[^1].action == ChapterAction.Fly || locations.Length == 2)
        && HasSignal(from) && from.Pending(Progress) == null;

    bool TryAdvance(bool pilot)
    {
        if (!pilot || pending != null || ship.Flight.Docking || Time.unscaledTime < connectionRetryAt) return false;
        var next = NextLocation;
        if (next == null || !ReadyToLeave(current)) return false;
        StartConnection(current, next);
        return true;
    }

    void StartConnection(ChapterLocation from, ChapterLocation to, bool resume = false)
    {
        var exit = from.beats[^1];
        FlightArrival? motion = !resume && to.id != "regreso" && exit.action == ChapterAction.Fly
            ? new FlightArrival(ship.Flight.Body, exit.target.position)
            : null;
        StartCoroutine(EnterLoaded(to, () => ConnectionCheckpoint(to), motion));
    }

    string ConnectionCheckpoint(ChapterLocation to)
    {
        var next = Progress.Copy();
        MoveTo(next, to);
        return Commit(next, ship.Flight.CombustibleActual, out string error) ? null : error;
    }

    readonly struct FlightArrival
    {
        readonly Vector2 offset, speed;
        readonly float angularSpeed;
        readonly Quaternion rotation;

        internal FlightArrival(Rigidbody body, Vector3 exit)
        {
            offset = Vector2.ClampMagnitude(body.position - exit, 2);
            speed = body.linearVelocity;
            angularSpeed = body.angularVelocity.z;
            rotation = body.rotation;
        }

        internal void Apply(Rigidbody body, Vector3 entry)
        {
            // Conservar el plano y no trasladar la nave por debajo de la cubierta de llegada.
            entry += new Vector3(offset.x, Mathf.Max(-.75f, offset.y), 0);
            body.transform.SetPositionAndRotation(entry, rotation);
            body.position = entry;
            body.rotation = rotation;
            body.linearVelocity = speed;
            body.angularVelocity = Vector3.forward * angularSpeed;
        }
    }

    void Show(Screen next, string error = null)
    {
        if (next is Screen.Chart or Screen.Pause or Screen.Settings) PlayEffect(interfaceSound);
        if (next is Screen.End or Screen.Title) backdrop.Stage(next, ship.Levels);
        if (next != Screen.Game) crew.BlockChapterInput(true);
        else unlockFrame = Time.frameCount + 1;
        menuInput.SetActive(next is not (Screen.Game or Screen.Connection));
        view.SetRadioVisible(next == Screen.Game);
        Time.timeScale = next == Screen.Game ? 1 : 0;
        if (next != screen) enteredAt = Time.unscaledTime;
        screen = next;
        choice = next == Screen.Title && !ship.HasSave ? 1 : 0;
        Render(error);
    }

    void Render(string error = null)
    {
        switch (screen)
        {
            case Screen.Game: view.Clear(); break;
            case Screen.Chart: view.Chart(this); break;
            case Screen.Connection: view.Connection(destination.title); break;
            case Screen.Donate: view.Popup("Transporte sin combustible", "Ceder 8 de combustible. Tu reserva de vuelo queda protegida.", choice, error, !CanDonate); break;
            case Screen.Title:
                view.Menu("OVERBORNE", "REGISTRO DE BEL   /   TIERRA OCUPADA", choice, error, !ship.HasSave,
                    "Continuar", "Nueva partida", "Configuración", "Créditos", "Salir");
                break;
            case Screen.Pause:
                view.Menu("PAUSA", current.title, choice, error, false, "Reanudar", "Mapa", "Configuración", "Volver al menú principal");
                break;
            case Screen.Settings:
                view.Menu("CONFIGURACIÓN", bindingHeal ? "PULSA UNA TECLA PARA CURAR · ESC CANCELA" : "A / D   AJUSTAR VOLUMEN",
                    choice, error, false, $"Volumen general   {AudioListener.volume:P0}",
                    $"Música   {sound.Music:P0}", $"Efectos   {ChapterSound.EffectGain:P0}", $"Voces   {sound.Voice:P0}",
                    $"Movimiento ambiental   {(quietMotion ? "Reducido" : "Completo")}",
                    $"Controles · Curar   [{crew.HealKey}]", DisplayLabel, "Volver");
                break;
            case Screen.Credits:
                view.Menu("CRÉDITOS", "OVERBORNE · Proyecto TIF IDSE / UNSA\nIntroducción al software del entretenimiento · Equipo \n-Juan Sergio Zeballos Perez\n- Max Edu Ramirez Ccahuana\n- Juan José Condori Pinto\n- Alvaro Gustavo Suasaca Pacompia", choice, error, false, "Volver");
                break;
            case Screen.Replace: view.Popup("¿Reemplazar la partida?", "El nuevo registro comenzará en el taller.", choice, error, false); break;
            case Screen.Quit: view.Popup("¿Salir de Overborne?", "", choice, error, false); break;
            case Screen.Leave: view.Popup("¿Volver al menú?", "Se guardará el estado actual.", choice, error, false); break;
            case Screen.End: view.Menu("CRÉDITOS",
                "No siempre podremos cambiar el mundo. Pero siempre podemos hacer algo para mejorar la vida de alguien más.\n\n" +
                "OVERBORNE · Proyecto TIF IDSE / UNSA\nIntroducción al software del entretenimiento · Equipo:\n\n"  +
                "- Juan Sergio Zeballos Perez\n\n" +
                "- Max Edu Ramirez Ccahuana\n\n" +
                "- Juan José Condori Pinto\n\n" +
                "- Alvaro Gustavo Suasaca Pacompia\n\n" +
                "Motor · freesound_community",
                choice, error, false, "Volver al menú principal"); break;
        }
    }

    void Navigate(Vector2Int direction)
    {
        if (screen is Screen.Chart or Screen.Connection) return;
        if (screen == Screen.Settings && choice <= 3 && direction.x != 0)
            AdjustVolume(direction.x);
        else
        {
            int count = screen switch
            {
                Screen.Title => 5, Screen.Settings => 8, Screen.Pause => 4,
                Screen.Replace or Screen.Quit or Screen.Leave or Screen.Donate => 2, _ => 1
            };
            int first = screen == Screen.Title && !ship.HasSave ? 1 : 0;
            int step = direction.y != 0 ? direction.y : direction.x;
            choice = first + (choice - first + step + count - first) % (count - first);
        }
        Render();
    }

    void Confirm()
    {
        switch (screen)
        {
            case Screen.Title:
                parent = Screen.Title;
                switch (choice)
                {
                    case 0: if (ship.HasSave) Continue(); break;
                    case 1: if (ship.HasFile) Show(Screen.Replace); else Begin(); break;
                    case 2: Show(Screen.Settings); break;
                    case 3: Show(Screen.Credits); break;
                    case 4: Show(Screen.Quit); break;
                }
                break;
            case Screen.Donate: if (choice == 1) Donate(); else Back(); break;
            case Screen.Pause:
                parent = Screen.Pause;
                switch (choice)
                {
                    case 0: Show(Screen.Game); break;
                    case 1: OpenChart(Screen.Pause); break;
                    case 2: Show(Screen.Settings); break;
                    case 3: Show(Screen.Leave); break;
                }
                break;
            case Screen.Settings:
                if (choice == 7) Back();
                else if (choice == 6) { ChangeDisplay(); Render(); }
                else if (choice == 5) { bindingHeal = true; bindFrame = Time.frameCount; Render(); }
                else if (choice <= 3) { AdjustVolume(1, true); Render(); }
                else
                {
                    quietMotion = !quietMotion;
                    backdrop.SetReducedMotion(quietMotion);
                    PlayerPrefs.SetInt("overborne.quietMotion", quietMotion ? 1 : 0);
                    PlayerPrefs.Save();
                    Render();
                }
                break;
            case Screen.Credits: Back(); break;
            case Screen.Replace: if (choice == 1) Begin(); else Back(); break;
            case Screen.Quit: if (choice == 1) Application.Quit(); else Back(); break;
            case Screen.Leave:
                if (choice == 0) Back();
                else if (ship.Save(out string error)) ReturnToTitle();
                else Show(Screen.Leave, error);
                break;
            case Screen.End: ReturnToTitle(); break;
        }
    }

    void Back()
    {
        switch (screen)
        {
            case Screen.Donate: Show(Screen.Game); break;
            case Screen.End: ReturnToTitle(); break;
            case Screen.Pause: Show(Screen.Game); break;
            case Screen.Chart or Screen.Settings or Screen.Credits or Screen.Leave or Screen.Replace or Screen.Quit:
                Show(parent);
                break;
        }
    }

    void AdjustVolume(int direction, bool cycle = false)
    {
        float now = choice switch { 1 => sound.Music, 2 => ChapterSound.EffectGain, 3 => sound.Voice, _ => AudioListener.volume };
        float value = cycle && now >= .99f ? 0 : now + .1f * direction;
        if (choice > 0) { sound.Set(choice, value); return; }
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("overborne.volume", AudioListener.volume);
        PlayerPrefs.Save();
    }

    void ReturnToTitle()
    {
        if (returningToTitle) return;
        returningToTitle = true;
        ship.SetChapterAutosave(false);
        menuInput.SetActive(false);
        SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
    }

    void OnDestroy()
    {
        Time.timeScale = 1;
        if (crew != null)
        {
            crew.BeaconReached -= OnBeacon;
            crew.ModeChanged -= OnMode;
            crew.Retried -= Retry;
            crew.CapsuleReleased -= ReleaseCapsule;
        }
        menuInput?.Dispose();
        sound?.Dispose();
        view?.Dispose();
    }
}
