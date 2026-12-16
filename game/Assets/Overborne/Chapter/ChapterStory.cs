using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class ChapterSession
{
    const string Aid = "kael.auxilio";
    ChapterBeat pending, speaking;
    bool entering;
    int lineIndex;
    float defended, retryAt;
    string guidance;
    int secondsShown = -1;
    int threatCount;
    string groundGoal;
    ChapterWalker companion;
    readonly List<ResourcePickup> dialoguePickups = new();

    static string TestSavePath
    {
        get
        {
#if UNITY_EDITOR
            if (playgroundSession || UnityEditor.SessionState.GetInt(PlaygroundKey, 0) > 0)
                return System.IO.Path.Combine(Application.temporaryCachePath, "overborne-playground.json");
            if (Application.isBatchMode) return System.IO.Path.Combine(Application.temporaryCachePath, "overborne-test.json");
#elif DEVELOPMENT_BUILD
            if (Environment.GetCommandLineArgs().Contains("-overborne-smoke"))
                return System.IO.Path.Combine(Application.temporaryCachePath, "overborne-player-test.json");
#endif
            return null;
        }
    }

    public void ValidateGraph()
    {
        if (!ship || !crew || !backdrop || locations == null || locations.Length < 2 || routes == null)
            throw new InvalidOperationException("Campaña: faltan nave, piloto, cámara, rutas o escenarios.");
        var ids = new HashSet<string>();
        void Register(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new InvalidOperationException($"Campaña: ID vacío o repetido «{id}».");
        }
        for (int i = 0; i < locations.Length; i++)
        {
            var zone = locations[i];
            if (!zone || !zone.entry || !zone.safeFoot || !zone.landingDeck || zone.beats == null || zone.beats.Length == 0 ||
                i > 0 && !routes.Any(route => route.Connects(locations[i - 1], zone)))
                throw new InvalidOperationException($"Campaña: revisa el escenario {i + 1}, sus puntos de llegada, objetivos y ruta.");
            Register(zone.id);
            if (zone.id == "kael" && (!zone.distress || !zone.distress.transform.IsChildOf(zone.transform) ||
                !zone.distress.GetComponentsInChildren<ChapterRelay>(true).Any(relay => relay.Id == Aid)))
                throw new InvalidOperationException("Kael: falta el transporte o su enlace de auxilio.");
            if (zone.id == "huida" && (!zone.capsule || !zone.wreckage) || zone.id == "regreso" && !zone.passenger)
                throw new InvalidOperationException($"Falta la presentación del desenlace en {zone.id}.");
            foreach (var beacon in zone.beacons)
            {
                if (!beacon || !beacon.IsChildOf(zone.transform))
                    throw new InvalidOperationException($"Baliza ajena a {zone.id}.");
                Register(beacon.name);
            }
            foreach (var pickup in zone.GetComponentsInChildren<ResourcePickup>(true))
            {
                if (!pickup.Item) throw new InvalidOperationException($"Recurso sin definir en {zone.id}: {pickup.name}.");
                Register(pickup.SaveId);
            }
            foreach (var beat in zone.beats)
            {
                if (beat == null || beat.lines == null || beat.lines.Any(string.IsNullOrWhiteSpace))
                    throw new InvalidOperationException($"Secuencia inválida en {zone.id}.");
                Register(beat.id);
                if (beat.shot && (!beat.shot.bel || !beat.shot.ren ||
                    beat.shot.scene != ChapterTableau.Scene.Cabin && !beat.shot.prop || beat.shot.shoulders == null ||
                    Array.Exists(beat.shot.shoulders, arm => !arm)))
                    throw new InvalidOperationException($"Plano cinematográfico incompleto: {beat.id}.");
                if (string.IsNullOrWhiteSpace(beat.objective) ||
                    beat.action == ChapterAction.Interact && (!beat.target || !beat.target.TryGetComponent<ChapterRelay>(out var relay) || relay.Id != beat.id) ||
                    beat.action == ChapterAction.Fly && !beat.target ||
                    beat.action == ChapterAction.Defend && (!beat.target || beat.seconds <= 0) ||
                    beat.action is ChapterAction.Clear or ChapterAction.Defend && !zone.encounters.Any(e => e.Beat == beat.id) ||
                    beat.action == ChapterAction.Radio && beat.lines.Length == 0)
                    throw new InvalidOperationException($"Objetivo incompleto: {beat.id}.");
            }
            foreach (var entry in zone.encounters)
            {
                Register(entry.Id);
                if (!entry.Enemy || !zone.beats.Any(b => b.id == entry.Beat &&
                    (b.action == ChapterAction.Clear && entry.Delay == 0 ||
                     b.action == ChapterAction.Defend && entry.Delay >= 0 && entry.Delay <= b.seconds)))
                    throw new InvalidOperationException($"Encuentro sin objetivo: {entry.Id}.");
            }
            foreach (var enemy in zone.interceptors)
            {
                if (!enemy || !enemy.bolt || !enemy.warning || !enemy.sparks)
                    throw new InvalidOperationException($"Patrulla incompleta en {zone.id}.");
                Register(enemy.id);
                if (!zone.beats.Any(b => b.id == enemy.beatId && b.action == ChapterAction.Fly))
                    throw new InvalidOperationException($"Patrulla fuera de ruta: {enemy.id}.");
            }
            foreach (var change in zone.changes)
                if (!change.Object || !zone.beats.Any(b => b.id == change.Beat) ||
                    !string.IsNullOrEmpty(change.Until) && !zone.beats.Any(b => b.id == change.Until) ||
                    change.Object.TryGetComponent<ChapterWalker>(out var walker) && walker.path.Length < 2)
                    throw new InvalidOperationException($"Cambio de escenario inválido: {change.Beat}.");
        }
        var connections = new HashSet<(int, int)>();
        foreach (var route in routes)
        {
            int a = Array.IndexOf(locations, route.From), b = Array.IndexOf(locations, route.To);
            if (a < 0 || b < 0 || a == b ||
                !connections.Add((Math.Min(a,b), Math.Max(a,b))) ||
                !float.IsFinite(route.Fuel) || route.Fuel < 0 || route.Fuel > reserveFuel)
                throw new InvalidOperationException("Ruta inválida o superior a la reserva de remolque.");
        }
    }

    bool ValidProgress(ChapterProgress saved)
    {
        if (saved?.Story == null || saved.Visited == null || saved.Cleared == null ||
            !saved.Visited.Contains(saved.Location) || !saved.Visited.Contains(locations[0].id) ||
            saved.Visited.Distinct().Count() != saved.Visited.Count ||
            saved.Cleared.Distinct().Count() != saved.Cleared.Count) return false;
        // El guion es un prefijo ordenado. Las visitas son independientes y pueden retroceder.
        int cursor = 0;
        var validKills = new HashSet<string>();
        var allowed = new HashSet<string>();
        foreach (var zone in locations)
        {
            allowed.Add(zone.id);
            foreach (var beat in zone.beats)
            {
                bool complete = cursor < saved.Story.Count;
                if (complete && (beat.id != saved.Story[cursor++] || !saved.Visited.Contains(zone.id))) return false;
                foreach (var e in zone.encounters.Where(e => e.Beat == beat.id))
                {
                    if (complete && !saved.Cleared.Contains(e.Id)) return false;
                    validKills.Add(e.Id);
                }
                foreach (var e in zone.interceptors.Where(e => e.beatId == beat.id))
                {
                    if (complete && !saved.Cleared.Contains(e.id)) return false;
                    validKills.Add(e.id);
                }
                if (!complete) break;
            }
            if (!saved.Has(zone.LastBeat)) break;
        }
        if (saved.Visited.Contains("kael")) validKills.Add("kael-veta");
        else if (saved.HelpedTransport) return false;
        if (cursor != saved.Story.Count || !saved.Visited.All(allowed.Contains) || !saved.Cleared.All(validKills.Contains)) return false;
        var here = Array.Find(locations, z => z.id == saved.Location);
        return (!here.flightOnly || !saved.OnFoot) &&
            (here.Pending(saved)?.action != ChapterAction.Fly || !saved.OnFoot) &&
            (here.Pending(saved)?.action != ChapterAction.Defend || saved.OnFoot) &&
            (saved.OnFoot || string.IsNullOrEmpty(saved.Beacon)) &&
            (!here.startOnFoot || saved.OnFoot || saved.Has(here.LastBeat) || here.Pending(saved)?.action == ChapterAction.Board) &&
            (string.IsNullOrEmpty(saved.Beacon) || here.beacons.Any(b => b.name == saved.Beacon)) &&
            (!saved.Visited.Contains("huida") || here.irreversible) &&
            (saved.Has("huida.separacion") == (here.id == "regreso")) &&
            saved.Finished == saved.Has("regreso.foto");
    }

    void LeaveLocation()
    {
        foreach (var entry in current.encounters)
            if (entry.Enemy.Actor != null) entry.Enemy.Actor.Died -= EncounterChanged;
        current.gameObject.SetActive(false);
    }

    void OnMode(CrewSession.TravelMode mode)
    {
        if (entering || current == null || Progress == null) return;
        Progress.OnFoot = mode == CrewSession.TravelMode.Foot;
        if (!Progress.OnFoot)
        {
            crew.ClearCheckpoint();
            Progress.Beacon = null;
        }
        ship.SetChapter(Progress);
        messageUntil = 0;
    }

    void OnBeacon(Transform point)
    {
        if (entering || !current || !current.beacons.Contains(point) || Progress.Beacon == point.name) return;
        Progress.Beacon = point.name;
        Checkpoint();
    }

    void Retry()
    {
        if (entering || current == null) return;
        if (crew.Passenger) PresentRen();
        foreach (var projectile in FindObjectsByType<GroundProjectile>()) projectile.Expire();
        foreach (var e in current.encounters)
            if (e.Enemy.isActiveAndEnabled && !Cleared(e.Id)) e.Enemy.ResetEnemy();
        RefreshStage();
        Checkpoint();
    }

    static void MoveTo(ChapterProgress progress, ChapterLocation next)
    {
        progress.Location = next.id;
        progress.OnFoot = next.startOnFoot;
        progress.Beacon = null;
        if (!progress.Visited.Contains(next.id)) progress.Visited.Add(next.id);
    }

    bool Commit(ChapterProgress next, float fuel, out string error)
    {
        var original = Progress;
        ship.SetChapter(next);
        if (ship.SaveAtFuel(fuel, out error)) return true;
        ship.SetChapter(original);
        return false;
    }

    void RefreshStage(string completed = null)
    {
        pending = current.Pending(Progress);
        defended = 0;
        secondsShown = -1;
        threatCount = 0;
        groundGoal = pending?.action == ChapterAction.Interact ? pending.objective.TrimEnd(' ', '→', '←') : null;
        crew.FlightOnly = current.flightOnly || pending?.action == ChapterAction.Fly;
        crew.BoardingLocked = pending != null && (current.startOnFoot || pending.action == ChapterAction.Defend ||
            current.id == "ciudadela" && Progress.Has("ciudadela.ren"))
            && pending.action != ChapterAction.Board;
        companion = null;
        foreach (var change in current.changes)
        {
            bool visible = Progress.Has(change.Beat) == change.VisibleAfter && !Progress.Has(change.Until);
            change.Object.SetActive(visible);
            if (!visible || !change.Object.TryGetComponent<ChapterWalker>(out var walker)) continue;
            companion = walker;
            if (change.Beat == completed) walker.Travel();
            else walker.Arrive();
        }
        foreach (var entry in current.encounters)
        {
            bool defeated = Cleared(entry.Id);
            if (entry.Salvage) entry.Salvage.SetActive(defeated);
            if (defeated || entry.Beat != pending?.id || entry.Delay > 0) entry.Enemy.gameObject.SetActive(false);
            else Activate(entry.Enemy);
        }
        foreach (var enemy in current.interceptors)
            enemy.Deploy(this, ship, enemy.beatId == pending?.id && !Cleared(enemy.id));
        if (current.distress) current.distress.SetActive(!Progress.HelpedTransport);
        foreach (var beat in current.beats)
            if (beat.action is ChapterAction.Fly or ChapterAction.Interact)
                beat.target.gameObject.SetActive(beat.target == pending?.target);
        guidance = pending?.objective ?? (current.shipment ?
            "← Pasarelas abiertas. Salvamento opcional en el muelle · regresa a la nave." :
            "Registro completo · vuelve a los mandos y abre la carta [M].");
        messageUntil = 0;
    }

    void Activate(GroundEnemy enemy)
    {
        enemy.gameObject.SetActive(true);
        enemy.SetTarget(crew);
        enemy.Actor.Died -= EncounterChanged;
        enemy.Actor.Died += EncounterChanged;
    }

    internal void Down(ChapterInterceptor target)
    {
        if (pending?.id != target.beatId || Cleared(target.id)) return;
        Progress.Cleared.Add(target.id);
        secondsShown = -1;
        Checkpoint();
        Report("Interceptor neutralizado.", 1.4f);
    }

    internal string Objective()
    {
        if (pending == null)
            return crew.Mode == CrewSession.TravelMode.Foot ? guidance : "[M] Carta estelar · elige el siguiente destino.";
        if (crew.Mode == CrewSession.TravelMode.Pilot && pending.action is ChapterAction.Interact or ChapterAction.Clear)
            return ship.Boarding.Parked ? "Pulsa E para salir de la nave." :
                "Desciende sobre las luces cian · Espacio frena · [E] estacionar y desembarcar.";
        return guidance;
    }

    void TickObjective(bool pilot)
    {
        if (pending == null || Time.unscaledTime < retryAt) return;
        switch (pending.action)
        {
            case ChapterAction.Radio: break;
            case ChapterAction.Interact:
                if (!pilot)
                {
                    var offset = pending.target.position - crew.Actor.CombatCenter;
                    int metres = Mathf.RoundToInt(offset.magnitude);
                    int way = Mathf.Abs(offset.x) >= Mathf.Abs(offset.z) ? offset.x > 0 ? 0 : 1 : offset.z > 0 ? 2 : 3;
                    int marker = metres * 4 + way;
                    if (secondsShown != marker)
                    {
                        secondsShown = marker;
                        string arrow = way switch { 0 => "→", 1 => "←", 2 => "↑", _ => "↓" };
                        guidance = metres <= 2 ? pending.objective : $"{groundGoal}   {arrow} {metres} m";
                    }
                }
                return;
            case ChapterAction.Board:
                if (!pilot) return;
                break;
            case ChapterAction.Defend:
                if (pilot) return;
                bool inRange = Vector3.Distance(crew.transform.position, pending.target.position) <= 12;
                if (inRange)
                    defended = Mathf.Min(pending.seconds, defended + Time.deltaTime);
                int left = Mathf.CeilToInt(pending.seconds - defended);
                if (left > 0 && !inRange)
                {
                    if (secondsShown != -2)
                    {
                        guidance = $"Defensa en pausa · vuelve a menos de 12 m del enlace. Quedan {left} s.";
                        secondsShown = -2;
                    }
                }
                else if (left > 0 && secondsShown != left)
                {
                    secondsShown = left;
                    guidance = $"{pending.objective} · {left} s (radio 12 m)";
                }
                foreach (var entry in current.encounters)
                    if (entry.Beat == pending.id && !Cleared(entry.Id) && !entry.Enemy.gameObject.activeSelf && defended >= entry.Delay)
                        Activate(entry.Enemy);
                if (left > 0) return;
                goto case ChapterAction.Clear;
            case ChapterAction.Clear:
                if (pilot) return;
                Vector3 closest = default;
                float distance = float.PositiveInfinity;
                int count = 0;
                foreach (var entry in current.encounters)
                {
                    if (entry.Beat != pending.id || Cleared(entry.Id)) continue;
                    count++;
                    var offset = entry.Enemy.transform.position - crew.transform.position;
                    if (offset.sqrMagnitude >= distance) continue;
                    distance = offset.sqrMagnitude;
                    closest = offset;
                }
                if (count > 0)
                {
                    int range = Mathf.RoundToInt(Mathf.Sqrt(distance));
                    int code = range * 2 + (closest.x < 0 ? 1 : 0);
                    if (code != secondsShown || count != threatCount)
                    {
                        threatCount = count;
                        secondsShown = code;
                        string goal = pending.action == ChapterAction.Clear ? pending.objective : "Despeja la zona.";
                        guidance = $"{goal}\nPenitentes: {count}  ·  Más cercano {(closest.x < 0 ? "←" : "→")} {range} m";
                    }
                    return;
                }
                break;
            case ChapterAction.Fly:
                if (!pilot) return;
                foreach (var enemy in current.interceptors)
                    if (enemy.beatId == pending.id && !Cleared(enemy.id))
                    {
                        Track(enemy.transform.position, "Interceptor · ratón + clic o G");
                        return;
                    }
                var delta = pending.target.position - ship.Flight.Body.position;
                Track(pending.target.position, pending.objective);
                if (delta.sqrMagnitude > 16) return;
                break;
        }
        PlayBeat();
    }

    void Track(Vector3 position, string label)
    {
        Vector3 delta = position - ship.Flight.Body.position;
        int distance = Mathf.RoundToInt(delta.magnitude);
        int quadrant = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x > 0 ? 0 : 1 : delta.y > 0 ? 2 : 3;
        int code = distance * 4 + quadrant;
        if (code == secondsShown) return;
        secondsShown = code;
        string arrow = quadrant switch { 0 => "→", 1 => "←", 2 => "↑", _ => "↓" };
        guidance = $"{label}   {arrow} {distance} m";
    }

    internal bool CanUse(ChapterLocation zone, string id) => current == zone && screen == Screen.Game &&
        (id == Aid ? !Progress.HelpedTransport : pending?.id == id && pending.action == ChapterAction.Interact);

    internal void ReadRelay(ChapterLocation zone, string id)
    {
        if (!CanUse(zone, id)) return;
        if (id == Aid) Show(Screen.Donate, CanDonate ? null : "Se requieren 8 unidades además de la reserva de vuelo.");
        else PlayBeat();
    }

    bool CanDonate => !Progress.HelpedTransport && ship.Flight.CombustibleActual >= reserveFuel + 8;
    void Donate()
    {
        if (!CanDonate) return;
        var next = Progress.Copy();
        next.HelpedTransport = true;
        if (!Commit(next, ship.Flight.CombustibleActual - 8, out string error)) { Render(error); return; }
        current.distress.SetActive(false);
        Show(Screen.Game);
        Report("TRANSPORTE · Ya tenemos impulso. Gracias, Bel. Nos vemos en Vesper.");
    }

    void PlayBeat()
    {
        // Bel puede llegar antes que Ren. El siguiente plano siempre los reúne.
        if (companion) companion.Arrive();
        speaking = pending;
        lineIndex = 0;
        if (speaking.lines.Length == 0) FinishBeat();
        else
        {
            // No tapar a los personajes con los marcadores flotantes de los objetos.
            current.GetComponentsInChildren(false, dialoguePickups);
            foreach (var pickup in dialoguePickups) pickup.gameObject.SetActive(false);
            if (speaking.action == ChapterAction.Interact) speaking.target.gameObject.SetActive(false);
            Show(Screen.Dialogue);
        }
    }

    void AdvanceLine(bool skip)
    {
        if (!skip && lineIndex + 1 < speaking.lines.Length)
        {
            lineIndex++;
            sound.Line(speaking, lineIndex);
            enteredAt = Time.unscaledTime;
            Render();
        }
        else FinishBeat();
    }

    void FinishBeat()
    {
        if (speaking == null || speaking != pending || Progress.Has(speaking.id)) return;
        foreach (var pickup in dialoguePickups) pickup.gameObject.SetActive(true);
        dialoguePickups.Clear();
        if (speaking.action == ChapterAction.Interact) speaking.target.gameObject.SetActive(true);
        if (speaking.shot) speaking.shot.gameObject.SetActive(false);
        var next = Progress.Copy();
        next.Story.Add(speaking.id);
        bool returnHome = speaking.id == "huida.separacion";
        if (returnHome) MoveTo(next, locations[^1]);
        next.Finished = speaking.id == "regreso.foto";
        if (!Commit(next, ship.Flight.CombustibleActual, out string error))
        {
            if (companion)
            {
                companion.gameObject.SetActive(true);
                companion.Arrive();
            }
            if (returnHome)
            {
                ship.Visuals.gameObject.SetActive(true);
                current.capsule.gameObject.SetActive(false);
                current.wreckage.gameObject.SetActive(false);
            }
            speaking = null;
            Show(Screen.Game);
            Report(error);
            retryAt = Time.unscaledTime + 5;
            return;
        }
        var completed = speaking.id;
        speaking = null;
        if (next.Finished)
        {
            ship.SetChapterAutosave(false);
            Show(Screen.End);
            return;
        }
        if (returnHome) { Enter(locations[^1]); return; }
        Show(Screen.Game);
        RefreshStage(completed);
    }

    void PresentRen()
    {
        crew.Actor.VisualRig.gameObject.SetActive(false);
        current.passenger.SetParent(crew.transform, false);
        current.passenger.localPosition = Vector3.zero;
        current.passenger.localRotation = Quaternion.identity;
        ship.Visuals.gameObject.SetActive(false);
    }

    void FrameDialogue(float elapsed)
    {
        if (speaking.shot && speaking.shot.Frame(backdrop, lineIndex, elapsed)) return;
        bool pilot = crew.Mode == CrewSession.TravelMode.Pilot;
        // Con la física detenida, encuadrar la pose visible y no el siguiente paso interpolado.
        Vector3 focus = pilot ? ship.transform.position : crew.transform.position + Vector3.up;
        float size = pilot ? 5.1f : 2.9f;
        if (speaking.action == ChapterAction.Board && companion && companion.isActiveAndEnabled)
            companion.Embark(ship.Boarding.transform.position, lineIndex == 0 ? elapsed : 10);
        if (!pilot && speaking.target) focus = Vector3.Lerp(focus, speaking.target.position, .5f);
        if (speaking.id == "huida.separacion")
        {
            float separation = Mathf.Clamp01((lineIndex - 10 + Mathf.Min(1, elapsed * .5f)) / 3);
            current.capsule.gameObject.SetActive(true);
            current.capsule.position = focus + new Vector3(2 + separation * 4, -separation * 1.45f, -1);
            bool last = lineIndex == speaking.lines.Length - 1;
            ship.Visuals.gameObject.SetActive(!last);
            if (last)
            {
                var debris = current.wreckage;
                debris.gameObject.SetActive(true);
                float t = Mathf.Min(elapsed, 6);
                debris.position = focus + new Vector3(-2.1f * t, -1.1f * t, 0);
                debris.localScale = new(1 + t * .45f, 1 + t * .75f, 1);
                debris.localRotation = Quaternion.Euler(0, 0, t * 11);
            }
            focus += new Vector3(1.65f, -.85f, 0);
        }
        if (speaking.id == "regreso.foto")
        {
            focus = speaking.target.position + new Vector3(0,.43f,2.8f);
            size = 1.88f;
        }
        backdrop.Frame(focus, size, elapsed);
    }

    static readonly string[] Modes = { "Ventana 1280×720", "Ventana 1600×900", "Pantalla completa" };
    int display;
    string DisplayLabel => $"Pantalla · {Modes[display]}";
    void RestoreDisplay()
    {
        display = Mathf.Clamp(PlayerPrefs.GetInt("overborne.display", 2), 0, Modes.Length - 1);
        if (PlayerPrefs.HasKey("overborne.display")) ApplyDisplay();
    }
    void ChangeDisplay()
    {
        display = (display + 1) % Modes.Length;
        PlayerPrefs.SetInt("overborne.display", display);
        PlayerPrefs.Save();
        ApplyDisplay();
    }
    void ApplyDisplay()
    {
        if (Application.isEditor || Application.isBatchMode) return;
        var resolution = UnityEngine.Screen.currentResolution;
        UnityEngine.Screen.SetResolution(display == 2 ? resolution.width : display == 0 ? 1280 : 1600,
            display == 2 ? resolution.height : display == 0 ? 720 : 900, display == 2);
    }
}
