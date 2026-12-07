using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-5)]
public sealed class ChapterSession : MonoBehaviour
{
    internal enum Screen { Game, Title, Intro, Pause, Chart, Travel, Settings, Credits, Replace, Quit, Leave, Outro, End }

    [SerializeField] CrewSession crew;
    [SerializeField] ShipSystems ship;
    [SerializeField] ChapterLocation[] locations;
    [SerializeField] ChapterRoute[] routes;
    [SerializeField] ChapterBackdrop backdrop;
    [SerializeField, Min(1)] float startFuel = 56, reserveFuel = 38, reserveHull = 35;
    [SerializeField, Min(1)] float emergencyThreshold = 9, flightRange = 105;
    [SerializeField, Min(1)] float startHull = 74;
    [SerializeField, Min(0)] float landingApproach = 5;
    [SerializeField, Min(1)] int signalsRequired = 2;
    ChapterView view;
    InventoryInput menuInput;
    ChapterLocation current, selected;
    Screen screen, parent;
    float enteredAt, arrivalAt, messageUntil;
    string message;
    int unlockFrame, choice;
    bool quietMotion, introducedInventory;
    float inventoryHintUntil;
    ChapterProgress Progress => ship.Chapter;
    internal IReadOnlyList<ChapterLocation> Locations => locations;
    internal IReadOnlyList<ChapterRoute> Routes => routes;
    internal ChapterLocation Current => current;

#if UNITY_EDITOR
    public void ConfigureGraph(ChapterLocation[] nodes, ChapterRoute[] connections)
    {
        locations = nodes;
        routes = connections;
    }
#endif

    void Awake() => ship.BindChapter(ValidProgress);

    void Start()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("overborne.volume", .8f);
        quietMotion = PlayerPrefs.GetInt("overborne.quietMotion", 0) != 0;
        backdrop.SetReducedMotion(quietMotion);
        ship.Flight.HabilitarAtraqueAsistido(landingApproach);
        crew.ChapterHud = true;
        view = new ChapterView(crew.Panels);
        menuInput = new InventoryInput(Navigate, Confirm, Back);
        Show(Screen.Title);
    }

    bool ValidProgress(ChapterProgress saved)
    {
        return saved != null && saved.Visited != null && saved.Signals != null && saved.Cleared != null &&
            saved.Visited.Contains(saved.Location) && locations.Any(location => location.id == saved.Location) &&
            (!saved.Finished || locations.Any(location => location.final && location.id == saved.Location));
    }

    void Update()
    {
        if (screen == Screen.Game)
        {
            UpdateGame();
            return;
        }

        float elapsed = Time.unscaledTime - enteredAt;
        if (screen is Screen.Title or Screen.Intro or Screen.Outro or Screen.End ||
            parent == Screen.Title && screen is not (Screen.Chart or Screen.Travel or Screen.Pause))
            backdrop.Tick(screen, elapsed, quietMotion);
        if (screen is Screen.Intro or Screen.Outro)
        {
            view.Cinematic(screen, elapsed);
            if (elapsed >= (screen == Screen.Intro ? 17 : 10))
            {
                if (screen == Screen.Intro) Begin();
                else Show(Screen.End);
                return;
            }
        }

        menuInput.Read();
    }

    void UpdateGame()
    {
        if (crew.ChapterInputBlocked && Time.frameCount >= unlockFrame) crew.BlockChapterInput(false);
        var keys = Keyboard.current;
        bool exploreInput = crew.ScreenMode == CrewSession.InventoryScreen.Closed;
        if (exploreInput && keys?.escapeKey.wasPressedThisFrame == true) { Show(Screen.Pause); return; }
        if (exploreInput && keys?.mKey.wasPressedThisFrame == true) { OpenChart(Screen.Game); return; }

        if (crew.Mode == CrewSession.TravelMode.Pilot)
        {
            if (Mathf.Abs(ship.transform.position.x - current.entry.position.x) > flightRange ||
                ship.transform.position.y < -14 || ship.transform.position.y > 58)
            {
                ship.Flight.Reiniciar();
                Report("La baliza de retorno te ha recuperado.");
            }
            if (NeedsRecovery && keys?.hKey.wasPressedThisFrame == true)
            {
                ship.RecoverForChapter(reserveFuel, reserveHull);
                ship.Flight.Reiniciar();
                Checkpoint();
                Report("Remolque de emergencia · reserva de maniobra y parche de casco.");
            }
        }

        foreach (var entry in current.encounters)
            if (entry.Enemy.isActiveAndEnabled && entry.Enemy.Actor.Alive && entry.Enemy.transform.position.y < -7)
                entry.Enemy.ResetEnemy();

        if (!introducedInventory && crew.CanExplore)
        {
            introducedInventory = true;
            inventoryHintUntil = Time.unscaledTime + 13;
        }
        view.Hud(crew, ship, exploreInput, current.title, HudText(), Time.unscaledTime < messageUntil ? message : null,
            crew.Mode == CrewSession.TravelMode.Pilot && NeedsRecovery);
    }

    bool NeedsRecovery => ship.Flight.CombustibleActual < emergencyThreshold ||
        ship.Integrity <= 0 || !routes.Any(route => (route.From == current || route.To == current) &&
            CanPlot(route.From == current ? route.To : route.From) && ship.Flight.CombustibleActual >= route.Fuel);

    string HudText()
    {
        float elapsed = Time.unscaledTime - arrivalAt;
        if (elapsed < 5) return current.arrival;
        if (crew.Mode == CrewSession.TravelMode.Cabin) return "E · Usa los terminales. Ingeniería trabaja con materiales del baúl.";
        if (crew.Mode == CrewSession.TravelMode.Pilot)
        {
            if (current == locations[0] && elapsed < 23)
                return elapsed < 11 ? "WASD / ↑↓←→ · Maniobra en XY. Suelta para estabilizarte."
                    : "Shift · Impulso   /   Espacio · Freno   /   M · Carta estelar";
            if (current.id == "kael" && !Cleared("kael-veta"))
                return "G · Abre la veta brillante con pulsos de proa. Aterriza para recoger el mineral.";
            if (!ship.Boarding.Parked && current != locations[0])
                return "Busca las luces de atraque. Mantén S hasta posar la nave y deja que se nivele.  /  M · Carta";
            return ship.Boarding.Parked
                ? "E · Salir   /   F · Camarote   /   W · Despegar   /   M · Carta"
                : "M · Carta estelar   /   Esc · Pausa";
        }
        if (Time.unscaledTime < inventoryHintUntil || current.id == "vesper" && !HasSignal(current) &&
            crew.Actor.transform.position.x < current.safeFoot.position.x + 12)
            return "Tab · Mochila   /   1–4 · Accesos rápidos   /   E · Baúl, junto a la compuerta exterior";
        if (current.id == "vesper" && crew.Actor.transform.position.x > current.safeFoot.position.x + 49 && !HasSignal(current))
            return "Envía materiales al baúl para mejorar en Ingeniería. El transmisor queda al este.";
        if (current.encounters.Length > 0 && !EncounterComplete(current))
            return $"{current.objective}\nRatón · Apunta y dispara   /   R · Recarga   /   Shift + Espacio · Salto largo";
        return HasSignal(current) ? "Transmisión registrada · vuelve a los mandos para continuar." : current.objective;
    }

    void Begin()
    {
        var previous = Progress;
        var first = locations[0];
        ship.SetChapter(new ChapterProgress { Location = first.id, Visited = new List<string> { first.id } });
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
        Enter(Array.Find(locations, location => location.id == Progress.Location));
    }

    void Enter(ChapterLocation location)
    {
        foreach (var bolt in FindObjectsByType<GroundProjectile>(FindObjectsSortMode.None)) bolt.Expire();
        if (current != null) current.gameObject.SetActive(false);
        current = location;
        foreach (var entry in current.encounters)
            entry.Enemy.gameObject.SetActive(!Cleared(entry.Id));
        current.gameObject.SetActive(true);
        foreach (var deposit in current.GetComponentsInChildren<ChapterDeposit>(true)) deposit.Restore();
        foreach (var entry in current.encounters)
        {
            if (!entry.Enemy.gameObject.activeInHierarchy) continue;
            entry.Enemy.SetTarget(crew);
            entry.Enemy.Actor.Died -= EncounterChanged;
            entry.Enemy.Actor.Died += EncounterChanged;
        }
        Physics.SyncTransforms();
        ship.Flight.ArriveAt(location.entry.position, location.entry.rotation);
        crew.ArriveAt(location.safeFoot, ship.Boarding);
        ship.SetChapterAutosave(true);
        arrivalAt = Time.unscaledTime;
        messageUntil = 0;
        backdrop.Follow(current);
        Show(Screen.Game);
    }

    void EncounterChanged()
    {
        foreach (var entry in current.encounters)
            if (entry.Enemy.isActiveAndEnabled && !entry.Enemy.Actor.Alive && !Cleared(entry.Id))
                Progress.Cleared.Add(entry.Id);
        Checkpoint();
    }

    internal bool EncounterComplete(ChapterLocation location) => location.encounters.All(entry => Cleared(entry.Id));
    internal bool Cleared(string id) => Progress?.Cleared.Contains(id) == true;
    internal bool HasSignal(ChapterLocation location) => Progress?.Signals.Contains(location.id) == true;
    internal bool Visited(ChapterLocation location) => Progress?.Visited.Contains(location.id) == true;
    int SignalsFound => locations.Count(candidate => candidate.signal && HasSignal(candidate));
    internal bool CanPlot(ChapterLocation location) => location != current && (!location.final || SignalsFound >= signalsRequired);
    internal bool HasRoute(ChapterLocation location) => CanPlot(location) && routes.Any(route => route.Connects(current, location));

    internal void Extract(string id)
    {
        Progress.Cleared.Add(id);
        Checkpoint();
        Report("Veta fracturada · recoge el mineral en la plataforma inferior.");
    }

    internal void ReadRelay(ChapterLocation location, string transmission)
    {
        if (location != current || !EncounterComplete(location)) return;
        if (location.final)
        {
            Progress.Finished = true;
            if (!ship.Save(out string error))
            {
                Progress.Finished = false;
                Report(error);
                return;
            }
            ship.SetChapterAutosave(false);
            Show(Screen.Outro);
            return;
        }
        string reward = "";
        if (!HasSignal(location))
        {
            Progress.Signals.Add(location.id);
            if (location.signal)
            {
                const int echoCredits = 35;
                if (!ship.TryAwardCredits($"echo:{location.id}", echoCredits, out string result))
                {
                    Progress.Signals.Remove(location.id);
                    Report(result);
                    return;
                }
                reward = $"\nRegistro de eco · +{echoCredits} CR";
            }
            else Checkpoint();
        }
        Report(location.signal ? $"{transmission}\nTriangulación del Umbral · {SignalsFound}/{signalsRequired}{reward}" : transmission, 16);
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
        selected = current;
        Show(Screen.Chart);
    }

    void Travel()
    {
        var route = Array.Find(routes, link => link.Connects(current, selected));
        if (route.From == null || !CanPlot(selected) || crew.Mode != CrewSession.TravelMode.Pilot || !crew.Actor.Alive) return;
        float fuel = ship.Flight.CombustibleActual - route.Fuel;
        if (fuel < 0) return;
        string origin = Progress.Location;
        Progress.Location = selected.id;
        bool firstVisit = !Visited(selected);
        if (firstVisit) Progress.Visited.Add(selected.id);
        if (!ship.SaveAtFuel(fuel, out string error))
        {
            Progress.Location = origin;
            if (firstVisit) Progress.Visited.Remove(selected.id);
            Show(Screen.Travel, error);
            return;
        }
        Enter(selected);
    }

    void Show(Screen next, string error = null)
    {
        if (next is Screen.Intro or Screen.Outro or Screen.End or Screen.Title) backdrop.Stage(next, ship.Levels);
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
            case Screen.Title:
                view.Menu("OVERBORNE", "01   /   MÁS ALLÁ DEL HORIZONTE", choice, error, !ship.HasSave,
                    "Continuar", "Nueva partida", "Configuración", "Créditos", "Salir");
                break;
            case Screen.Pause:
                view.Menu("PAUSA", current.title, choice, error, false, "Reanudar", "Mapa", "Configuración", "Volver al menú principal");
                break;
            case Screen.Settings:
                view.Menu("CONFIGURACIÓN", "A / D   AJUSTAR VOLUMEN", choice, error, false,
                    $"Volumen general   {AudioListener.volume:P0}", $"Movimiento ambiental   {(quietMotion ? "Reducido" : "Completo")}", "Volver");
                break;
            case Screen.Credits:
                view.Menu("CRÉDITOS", "OVERBORNE · Proyecto TIF IDSE / UNSA\nArte voxel, diseño y programación · Equipo Overborne\nAudio de motor · freesound_community", choice, error, false, "Volver");
                break;
            case Screen.Replace: view.Popup("¿Reemplazar la partida?", "El progreso anterior se reemplazará al llegar a órbita.", choice, error, false); break;
            case Screen.Quit: view.Popup("¿Salir de Overborne?", "", choice, error, false); break;
            case Screen.Leave: view.Popup("¿Volver al menú?", "Se guardará el estado actual.", choice, error, false); break;
            case Screen.Travel:
                var route = Array.Find(routes, link => link.Connects(current, selected));
                bool aboard = crew.Mode == CrewSession.TravelMode.Pilot && crew.Actor.Alive;
                bool enough = ship.Flight.CombustibleActual >= route.Fuel;
                view.Popup(selected.title, $"Consumo: {route.Fuel:0.#}   /   Tanque: {ship.Flight.CombustibleActual:0.#}" +
                    (!aboard ? "\nVuelve a los mandos para trazar el salto." : !enough ? "\nCombustible insuficiente." : ""),
                    choice, error, !aboard || !enough);
                break;
            case Screen.End: view.Menu("CONTINUARÁ", "OVERBORNE — CHAPTER I", choice, error, false, "Volver al menú principal"); break;
            default: view.Cinematic(screen, 0); break;
        }
    }

    void Navigate(Vector2Int direction)
    {
        if (screen == Screen.Chart)
        {
            var axis = ((Vector2)direction).normalized;
            var best = selected;
            float score = float.PositiveInfinity;
            foreach (var location in locations)
            {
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
        else if (screen == Screen.Settings && choice == 0 && direction.x != 0)
            SetVolume(AudioListener.volume + .1f * direction.x);
        else
        {
            int count = screen switch
            {
                Screen.Title => 5, Screen.Pause => 4, Screen.Settings => 3,
                Screen.Replace or Screen.Quit or Screen.Leave or Screen.Travel => 2, _ => 1
            };
            int first = screen == Screen.Title && !ship.HasSave ? 1 : 0;
            int step = direction.y != 0 ? direction.y : direction.x;
            choice = first + (choice - first + step + count - first) % (count - first);
        }
        if (screen is not (Screen.Intro or Screen.Outro)) Render();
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
                    case 1: Show(ship.HasSave ? Screen.Replace : Screen.Intro); break;
                    case 2: Show(Screen.Settings); break;
                    case 3: Show(Screen.Credits); break;
                    case 4: Show(Screen.Quit); break;
                }
                break;
            case Screen.Intro: Begin(); break;
            case Screen.Outro: Show(Screen.End); break;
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
                if (choice == 2) Back();
                else if (choice == 0) { SetVolume(AudioListener.volume >= .99f ? 0 : AudioListener.volume + .1f); Render(); }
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
            case Screen.Replace: if (choice == 1) Show(Screen.Intro); else Back(); break;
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
            case Screen.Intro: Begin(); break;
            case Screen.Outro: Show(Screen.End); break;
            case Screen.End: ReturnToTitle(); break;
            case Screen.Pause: Show(Screen.Game); break;
            case Screen.Chart or Screen.Settings or Screen.Credits or Screen.Leave or Screen.Replace or Screen.Quit:
                Show(parent);
                break;
            case Screen.Travel: Show(Screen.Chart); break;
        }
    }

    static void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("overborne.volume", AudioListener.volume);
        PlayerPrefs.Save();
    }

    void ReturnToTitle()
    {
        ship.SetChapterAutosave(false);
        SceneManager.LoadScene(gameObject.scene.name);
    }

    void OnDestroy()
    {
        Time.timeScale = 1;
        menuInput?.Dispose();
        view?.Dispose();
    }
}
