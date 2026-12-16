using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-5)]
public sealed partial class ChapterSession : MonoBehaviour
{
    internal enum Screen { Game, Title, Intro, Pause, Chart, Travel, Settings, Credits, Replace, Quit, Leave, Dialogue, Donate, End }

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
    ChapterLocation current, selected;
    Screen screen, parent;
    float enteredAt, messageUntil;
    string message;
    int unlockFrame, choice, bindFrame;
    bool quietMotion, bindingHeal;
    bool returningToTitle, docking;
    ChapterProgress Progress => ship.Chapter;
    internal IReadOnlyList<ChapterLocation> Locations => locations;
    internal IReadOnlyList<ChapterRoute> Routes => routes;
    internal ChapterLocation Current => current;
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
        ship.BindChapter(ValidProgress, TestSavePath);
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
        sound.Tick(current?.id, speaking?.id == "huida.separacion" && lineIndex >= 7,
            screen is Screen.Pause or Screen.Dialogue or Screen.Settings);
        if (screen == Screen.Game)
        {
            UpdateGame();
            return;
        }

        float elapsed = Time.unscaledTime - enteredAt;
        if (screen is Screen.Title or Screen.Intro or Screen.End || current == null)
            backdrop.Tick(screen, elapsed, quietMotion);
        if (screen == Screen.Intro)
        {
            view.Cinematic(screen, elapsed);
            if (elapsed >= 17)
            {
                Enter(current);
                return;
            }
        }
        if (screen == Screen.Dialogue) FrameDialogue(elapsed);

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
        if (exploreInput && !crew.Passenger && keys?.mKey.wasPressedThisFrame == true) { OpenChart(Screen.Game); return; }
        if (!exploreInput) return;

        bool pilot = crew.Mode == CrewSession.TravelMode.Pilot;
        if (pilot)
        {
            if (docking && ship.Boarding.Parked) PlayEffect(interfaceSound);
            docking = ship.Flight.Docking;
            var position = ship.Flight.Body.position;
            if (Mathf.Abs(position.x - current.entry.position.x) > flightRange || position.y < -14 || position.y > 58)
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

    bool NeedsRecovery
    {
        get
        {
            if (ship.Flight.CombustibleActual < emergencyThreshold || ship.Integrity <= 0) return true;
            foreach (var route in routes)
                if ((route.From == current || route.To == current) && CanPlot(route.From == current ? route.To : route.From)
                    && ship.Flight.CombustibleActual < route.Fuel) return true;
            return false;
        }
    }

    void Begin()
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
            Show(Screen.Title, error);
            return;
        }
        Enter(first);
    }

    void Continue()
    {
        if (!ship.Load(out string error)) { Show(Screen.Title, error); return; }
        if (Progress.Finished) { Show(Screen.End); return; }
        Enter(Array.Find(locations, location => location.id == Progress.Location), firstVisit: false);
    }

    void Enter(ChapterLocation location, bool firstVisit = true)
    {
        foreach (var bolt in FindObjectsByType<GroundProjectile>()) bolt.Expire();
        if (current != null) LeaveLocation();
        current = location;
        docking = false;
        foreach (var entry in current.encounters) entry.Enemy.gameObject.SetActive(false);
        current.gameObject.SetActive(true);
        foreach (var deposit in current.GetComponentsInChildren<ChapterDeposit>(true)) deposit.Restore();
        entering = true;
        Physics.SyncTransforms();
        bool foot = Progress.OnFoot;
        crew.Passenger = location.id == "regreso";
        crew.FlightOnly = location.flightOnly;
        ship.Flight.SetDockingDeck(location.landingDeck, landingApproach);
        var start = foot && !crew.Passenger ? location.landingDeck.bounds.center + new Vector3(-.25f,
            location.landingDeck.bounds.extents.y + .88f, 2.35f) : location.entry.position;
        ship.Flight.ArriveAt(start, location.entry.rotation);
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
        ship.SetChapterAutosave(true);
        backdrop.Follow(current);
        Show(Screen.Game);
        RefreshStage();
        if (firstVisit && pending?.action != ChapterAction.Radio) Report(current.arrival, 4);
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
    internal bool Visible(ChapterLocation location)
    {
        int i = Array.IndexOf(locations, location);
        return i == 0 || i > 0 && HasSignal(locations[i - 1]);
    }
    internal bool CanPlot(ChapterLocation location) => !current.irreversible && location != current && Visible(location)
        && location.id != "regreso" && (!location.irreversible || HasSignal(current));
    internal bool HasRoute(ChapterLocation location) => CanPlot(location) && routes.Any(route => route.Connects(current, location));

    internal string ChartBriefing(ChapterLocation destination)
    {
        if (destination == current)
        {
            if (pending != null) return Objective().Replace('\n', ' ');
            return crew.CanExplore ? "Registro completo · embarca para viajar." : "Registro completo · selecciona otra ubicación.";
        }
        if (current.irreversible) return "La retirada ya no es posible.";
        if (!HasRoute(destination)) return "Sin enlace directo · sigue las rutas cian desde tu posición.";
        var link = Array.Find(routes, route => route.Connects(current, destination));
        float fuel = ship.Flight.CombustibleActual;
        string hint = crew.CanExplore ? "Embarca para viajar." :
            ship.Integrity <= 0 || fuel < link.Fuel ? "Cierra la carta y solicita remolque con J." :
            ship.Flight.Docking ? "Espera a que termine el atraque." :
            destination.irreversible ? "Salida sin retorno." : "Enter para revisar el salto.";
        return $"Salto: {link.Fuel:0.#}   /   Tanque: {fuel:0.#}     ·     {hint}";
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
        if (crew.Passenger) return;
        parent = source;
        selected = current;
        Show(Screen.Chart);
    }

    void Travel()
    {
        var route = Array.Find(routes, link => link.Connects(current, selected));
        if (route.From == null || !CanPlot(selected) || crew.Mode != CrewSession.TravelMode.Pilot ||
            !crew.Actor.Alive || ship.Integrity <= 0 || ship.Flight.Docking) return;
        float fuel = ship.Flight.CombustibleActual - route.Fuel;
        if (fuel < 0) return;
        var next = Progress.Copy();
        bool firstVisit = !Visited(selected);
        MoveTo(next, selected);
        if (!Commit(next, fuel, out string error))
        {
            Show(Screen.Travel, error);
            return;
        }
        if (firstVisit && selected.id == "orbita")
        {
            LeaveLocation();
            current = selected;
            Show(Screen.Intro);
        }
        else Enter(selected, firstVisit);
    }

    void Show(Screen next, string error = null)
    {
        if (screen == Screen.Dialogue) sound.Line(null, 0);
        if (screen == Screen.Intro) sound.StopLaunch();
        if (next == Screen.Intro) sound.Launch(ship.GetComponent<AudioSource>().clip);
        if (next == Screen.Dialogue)
        {
            sound.Line(speaking, 0);
            if (speaking.id is "huida.separacion" or "nox.permiso" or "tierra.captura") PlayEffect(alarm);
            FrameDialogue(0);
        }
        if (next is Screen.Travel or Screen.Chart or Screen.Pause or Screen.Settings) PlayEffect(interfaceSound);
        if (next is Screen.Intro or Screen.End or Screen.Title) backdrop.Stage(next, ship.Levels);
        if (next != Screen.Game) crew.BlockChapterInput(true);
        else unlockFrame = Time.frameCount + 1;
        menuInput.SetActive(next != Screen.Game);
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
            case Screen.Chart: view.Chart(this, selected); break;
            case Screen.Dialogue: view.Dialogue(current.title, speaking, lineIndex); break;
            case Screen.Donate: view.Popup("Transporte sin combustible", "Ceder 8 de combustible. Tu reserva de vuelo queda protegida.", choice, error, !CanDonate); break;
            case Screen.Title:
                view.Menu("OVERBORNE", "REGISTRO DE BEL   /   TIERRA OCUPADA", choice, error, !ship.HasSave,
                    "Continuar", "Nueva partida", "Configuración", "Créditos", "Salir");
                break;
            case Screen.Pause:
                view.Menu("PAUSA", current.title, choice, error, false, "Reanudar", crew.Passenger ? "Objetivo" : "Mapa", "Configuración", "Volver al menú principal");
                break;
            case Screen.Settings:
                view.Menu("CONFIGURACIÓN", bindingHeal ? "PULSA UNA TECLA PARA CURAR · ESC CANCELA" : "A / D   AJUSTAR VOLUMEN",
                    choice, error, false, $"Volumen general   {AudioListener.volume:P0}",
                    $"Música   {sound.Music:P0}", $"Efectos   {ChapterSound.EffectGain:P0}", $"Voces   {sound.Voice:P0}",
                    $"Movimiento ambiental   {(quietMotion ? "Reducido" : "Completo")}",
                    $"Controles · Curar   [{crew.HealKey}]", DisplayLabel, "Volver");
                break;
            case Screen.Credits:
                view.Menu("CRÉDITOS", "OVERBORNE · Proyecto TIF IDSE / UNSA\nArte voxel, diseño y programación · Equipo Overborne\nAudio de motor · freesound_community", choice, error, false, "Volver");
                break;
            case Screen.Replace: view.Popup("¿Reemplazar la partida?", "El nuevo registro comenzará en el taller.", choice, error, false); break;
            case Screen.Quit: view.Popup("¿Salir de Overborne?", "", choice, error, false); break;
            case Screen.Leave: view.Popup("¿Volver al menú?", "Se guardará el estado actual.", choice, error, false); break;
            case Screen.Travel:
                var route = Array.Find(routes, link => link.Connects(current, selected));
                bool aboard = crew.Mode == CrewSession.TravelMode.Pilot && crew.Actor.Alive && ship.Integrity > 0;
                bool docking = ship.Flight.Docking;
                bool enough = ship.Flight.CombustibleActual >= route.Fuel;
                view.Popup(selected.title, $"Consumo: {route.Fuel:0.#}   /   Tanque: {ship.Flight.CombustibleActual:0.#}" +
                    (selected.irreversible ? "\nHuida sin retorno. ¿Listos para partir?" : selected.id == "ciudadela" ?
                        "\nAder es el último taller. Tras la Ciudadela, confirmar la huida cerrará las rutas de regreso." : "") +
                    (!aboard ? "\nNecesitas estar a los mandos de una nave operativa." : docking ? "\nEspera a que termine el atraque." :
                    !enough ? "\nCombustible insuficiente." : ""), choice, error, !aboard || docking || !enough);
                break;
            case Screen.End: view.Menu("CRÉDITOS", "OVERBORNE · FIN\nProyecto TIF IDSE / UNSA\nArte, diseño y programación · Equipo Overborne\nMotor · freesound_community\n\nGracias por jugar.", choice, error, false, "Volver al menú principal"); break;
            default: view.Cinematic(screen, 0); break;
        }
    }

    void Navigate(Vector2Int direction)
    {
        if (screen == Screen.Chart)
        {
            if (direction.x != 0)
            {
                int i = Mathf.Clamp(Array.IndexOf(locations, selected) + direction.x, 0, locations.Length - 1);
                if (Visible(locations[i])) selected = locations[i];
                Render();
                return;
            }
            var axis = ((Vector2)direction).normalized;
            var best = selected;
            float score = float.PositiveInfinity;
            foreach (var location in locations)
            {
                if (!Visible(location)) continue;
                var delta = location.chartPosition - selected.chartPosition;
                float alignment = Vector2.Dot(delta.normalized, axis);
                if (alignment < .3f) continue;
                float distance = delta.magnitude / (alignment * alignment);
                if (!routes.Any(route => route.Connects(selected, location))) distance += 2;
                if (distance >= score) continue;
                best = location;
                score = distance;
            }
            selected = best;
        }
        else if (screen == Screen.Settings && choice <= 3 && direction.x != 0)
            AdjustVolume(direction.x);
        else
        {
            int count = screen switch
            {
                Screen.Title => 5, Screen.Settings => 8, Screen.Pause => 4,
                Screen.Replace or Screen.Quit or Screen.Leave or Screen.Travel or Screen.Donate => 2, _ => 1
            };
            int first = screen == Screen.Title && !ship.HasSave ? 1 : 0;
            int step = direction.y != 0 ? direction.y : direction.x;
            choice = first + (choice - first + step + count - first) % (count - first);
        }
        if (screen is not (Screen.Intro or Screen.Dialogue)) Render();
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
            case Screen.Intro: Enter(current); break;
            case Screen.Dialogue: AdvanceLine(false); break;
            case Screen.Donate: if (choice == 1) Donate(); else Back(); break;
            case Screen.Pause:
                parent = Screen.Pause;
                switch (choice)
                {
                    case 0: Show(Screen.Game); break;
                    case 1: if (crew.Passenger) Render(Objective()); else OpenChart(Screen.Pause); break;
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
            case Screen.Chart: if (HasRoute(selected)) Show(Screen.Travel); break;
            case Screen.Travel: if (choice == 1) Travel(); else Back(); break;
            case Screen.End: ReturnToTitle(); break;
        }
    }

    void Back()
    {
        switch (screen)
        {
            case Screen.Intro: Enter(current); break;
            case Screen.Dialogue: AdvanceLine(true); break;
            case Screen.Donate: Show(Screen.Game); break;
            case Screen.End: ReturnToTitle(); break;
            case Screen.Pause: Show(Screen.Game); break;
            case Screen.Chart or Screen.Settings or Screen.Credits or Screen.Leave or Screen.Replace or Screen.Quit:
                Show(parent);
                break;
            case Screen.Travel: Show(Screen.Chart); break;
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
        }
        menuInput?.Dispose();
        sound?.Dispose();
        view?.Dispose();
    }
}
