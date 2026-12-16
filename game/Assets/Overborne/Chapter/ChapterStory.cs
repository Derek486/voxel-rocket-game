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
    float defended, retryAt, nextLine;
    float capsuleLaunchedAt = -1;
    Vector3 capsuleVelocity;
    ChapterWalker companion;
    readonly Queue<ChapterBeat> radio = new();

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
                i > 0 && !routes.Any(route => route.Connects(locations[i - 1], zone)) ||
                i < locations.Length - 1 && zone.beats[^1].action != ChapterAction.Fly)
                throw new InvalidOperationException($"Campaña: revisa el escenario {i + 1}, sus puntos de llegada, objetivos y ruta.");
            Register(zone.id);
            if (zone.id == "kael" && (!zone.distress || !zone.distress.transform.IsChildOf(zone.transform) ||
                !zone.distress.GetComponentsInChildren<ChapterRelay>(true).Any(relay => relay.Id == Aid)))
                throw new InvalidOperationException("Kael: falta el transporte o su enlace de auxilio.");
            if (zone.id == "huida" && !zone.capsule || zone.id == "regreso" && (!zone.passenger || !zone.capsule))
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
                if (string.IsNullOrWhiteSpace(beat.objective) ||
                     beat.action == ChapterAction.Interact && (!beat.target || !beat.target.TryGetComponent<ChapterRelay>(out var relay) || relay.Id != beat.id) ||
                     beat.action is ChapterAction.Fly or ChapterAction.Eject && (!beat.target || !beat.target.IsChildOf(zone.transform)) ||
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
            if (a < 0 || b != a + 1 || !connections.Add((a, b)))
                throw new InvalidOperationException("Conexión inválida: la ruta debe unir dos etapas consecutivas.");
        }
    }

    bool ValidProgress(ChapterProgress saved)
    {
        if (saved?.Story == null || saved.Visited == null || saved.Cleared == null ||
            !saved.Visited.Contains(saved.Location) || !saved.Visited.Contains(locations[0].id) ||
            saved.Visited.Distinct().Count() != saved.Visited.Count ||
            saved.Cleared.Distinct().Count() != saved.Cleared.Count) return false;
        // El guion es un prefijo ordenado; la expedición nunca cambia de rumbo desde el mapa.
        if (saved.Visited.Count > locations.Length || saved.Location != saved.Visited[^1] ||
            !saved.Visited.SequenceEqual(locations.Take(saved.Visited.Count).Select(z => z.id))) return false;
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
            (here.Pending(saved)?.action != ChapterAction.Eject || !saved.OnFoot) &&
            (here.Pending(saved)?.action != ChapterAction.Defend || saved.OnFoot) &&
            (saved.OnFoot || string.IsNullOrEmpty(saved.Beacon)) &&
            (string.IsNullOrEmpty(saved.Beacon) || here.beacons.Any(b => b.name == saved.Beacon)) &&
            (here.id != "regreso" || saved.Has("huida.separacion")) &&
            saved.Finished == saved.Has("regreso.foto");
    }

    ChapterProgress MigrateProgress(ChapterProgress previous)
    {
        if (previous?.Story == null || previous.Visited == null || previous.Cleared == null ||
            !previous.Visited.Contains(previous.Location)) return null;
        var frontier = Array.FindLastIndex(locations, zone => previous.Visited.Contains(zone.id));
        if (frontier < 0) return null;
        var next = previous.Copy();
        var destination = locations[frontier];
        bool atFrontier = previous.Location == destination.id;
        MoveTo(next, destination);
        if (atFrontier)
        {
            next.OnFoot = previous.OnFoot;
            next.Beacon = previous.Beacon;
        }
        next.Visited = locations.Take(frontier + 1).Select(zone => zone.id).ToList();
        if (!previous.Visited.All(next.Visited.Contains) || next.Visited.Any(id => !previous.Visited.Contains(id))) return null;
        next.Story.Clear();
        int legacy = 0;
        for (int i = 0; i <= frontier; i++)
        {
            var zone = locations[i];
            foreach (var beat in zone.beats)
            {
                if (legacy < previous.Story.Count && previous.Story[legacy] == beat.id)
                {
                    next.Story.Add(beat.id);
                    legacy++;
                    continue;
                }
                bool alreadyPassed = beat.id switch
                {
                    "eryon.espacio" => i < frontier,
                    "ciudadela.aproximacion" => i < frontier || atFrontier && previous.OnFoot || previous.Has("ciudadela.acceso") ||
                        zone.encounters.Any(e => e.Beat == "ciudadela.acceso" && previous.Cleared.Contains(e.Id)),
                    "huida.expulsion" => previous.Has("huida.separacion"),
                    "regreso.descenso" or "regreso.aterrizaje" => next.OnFoot || previous.Has("regreso.despertar"),
                    _ => i < frontier && beat.id.EndsWith(".travesia", StringComparison.Ordinal)
                };
                if (!alreadyPassed)
                    return legacy == previous.Story.Count && ValidProgress(next) ? next : null;
                next.Story.Add(beat.id);
                foreach (var patrol in zone.interceptors)
                    if (patrol.beatId == beat.id && !next.Cleared.Contains(patrol.id)) next.Cleared.Add(patrol.id);
            }
        }
        return legacy == previous.Story.Count && ValidProgress(next) ? next : null;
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
        if (current.id == "regreso")
        {
            ApplyExpeditionState(current, Progress.OnFoot);
            if (Progress.OnFoot) PresentRen();
        }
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
        crew.FlightOnly = current.flightOnly ||
            pending?.id is "kael.dique" or "ciudadela.aproximacion" or "regreso.descenso";
        crew.BoardingLocked = pending != null && (current.startOnFoot && !Progress.Has("tierra.salida") ||
            pending.action == ChapterAction.Defend || current.id == "ciudadela" && !Progress.Has("ciudadela.celdas")) &&
            pending.action != ChapterAction.Board;
        crew.CapsuleReleaseReady = false;
        ship.Flight.AllowBoost = !crew.EscapePod && (current.id != "huida" || !Progress.Has("huida.trayectoria"));
        if (current.transports)
        {
            current.transports.gameObject.SetActive(Progress.Has("eryon.combate"));
            if (!Progress.Has("eryon.espacio")) current.transports.localPosition = new Vector3(26, 9, 3);
        }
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
            if (beat.action is ChapterAction.Fly or ChapterAction.Interact or ChapterAction.Eject)
                beat.target.gameObject.SetActive(beat.target == pending?.target);
        if (current.id == "huida" && completed == "huida.trayectoria")
        {
            radio.Clear();
            speaking = null;
            sound.Line(null, 0);
        }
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
        Checkpoint();
    }

    internal string Objective()
    {
        if (pending?.action == ChapterAction.Defend && crew.CanExplore &&
            Vector3.Distance(crew.transform.position, pending.target.position) <= 16)
            return pending.objective;
        if (pending?.action == ChapterAction.Eject && crew.CapsuleReleaseReady)
            return "Estabilizador averiado. Ren está listo.";
        return null;
    }

    void TickObjective(bool pilot)
    {
        if (pending == null || Time.unscaledTime < retryAt) return;
        switch (pending.action)
        {
            case ChapterAction.Radio: break;
            case ChapterAction.Interact: return;
            case ChapterAction.Board:
                if (!pilot) return;
                break;
            case ChapterAction.Land:
                if (pilot) return;
                break;
            case ChapterAction.Eject:
                crew.CapsuleReleaseReady = pilot && ship.Integrity > 0 &&
                    (pending.target.position - ship.Flight.Body.position).sqrMagnitude <= 36f;
                return;
            case ChapterAction.Defend:
                if (pilot) return;
                bool inRange = Vector3.Distance(crew.transform.position, pending.target.position) <= 12;
                if (inRange) defended = Mathf.Min(pending.seconds, defended + Time.deltaTime);
                foreach (var entry in current.encounters)
                    if (entry.Beat == pending.id && !Cleared(entry.Id) && !entry.Enemy.gameObject.activeSelf && defended >= entry.Delay)
                        Activate(entry.Enemy);
                if (defended < pending.seconds) return;
                goto case ChapterAction.Clear;
            case ChapterAction.Clear:
                if (pilot) return;
                foreach (var entry in current.encounters)
                    if (entry.Beat == pending.id && !Cleared(entry.Id)) return;
                break;
            case ChapterAction.Fly:
                if (!pilot) return;
                foreach (var enemy in current.interceptors)
                    if (enemy.beatId == pending.id && !Cleared(enemy.id)) return;
                var delta = pending.target.position - ship.Flight.Body.position;
                if (pending.id == "eryon.espacio" && current.transports.localPosition.x < 73) return;
                if (delta.sqrMagnitude > 16) return;
                break;
        }
        CompleteBeat();
    }

    internal bool CanUse(ChapterLocation zone, string id) => current == zone && screen == Screen.Game &&
        (id == Aid ? !Progress.HelpedTransport : pending?.id == id && pending.action == ChapterAction.Interact);

    internal void ReadRelay(ChapterLocation zone, string id)
    {
        if (!CanUse(zone, id)) return;
        if (id == Aid) Show(Screen.Donate, CanDonate ? null : "Se requieren 8 unidades además de la reserva de vuelo.");
        else CompleteBeat();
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

    void CompleteBeat()
    {
        if (pending == null || Progress.Has(pending.id) || Time.unscaledTime < retryAt) return;
        var beat = pending;
        var next = Progress.Copy();
        next.Story.Add(beat.id);
        next.Finished = beat.id == "regreso.foto";
        if (!Commit(next, ship.Flight.CombustibleActual, out string error))
        {
            Report(error);
            retryAt = Time.unscaledTime + 2;
            return;
        }
        if (beat.id == "huida.trayectoria")
        {
            ship.Visuals.Impact(ship.Flight.Body.position + Vector3.back, Vector3.left, alarm);
        }
        if (beat.id == "huida.expulsion") LaunchCapsule();
        if (beat.id == "huida.separacion")
        {
            ship.Flight.DetenerVuelo();
            ship.Visuals.gameObject.SetActive(false);
            var sparks = current.interceptors[0].sparks;
            for (int i = 0; i < 4; i++)
                Instantiate(sparks, ship.transform.position + new Vector3(i - 1.5f, i % 2 * .7f, -1.4f),
                    Quaternion.Euler(25 * i, 55 * i, 0), current.transform);
            connectionRetryAt = Time.unscaledTime + .55f;
            PlayEffect(alarm);
        }
        if (beat.action == ChapterAction.Board && companion) companion.gameObject.SetActive(false);
        RefreshStage(beat.id);
        if (beat.lines.Length > 0) radio.Enqueue(beat);
        if (next.Finished) ship.SetChapterAutosave(false);
    }

    void ReleaseCapsule()
    {
        if (pending?.action == ChapterAction.Eject && crew.CapsuleReleaseReady && !crew.InputBlocked)
            CompleteBeat();
    }

    void LaunchCapsule()
    {
        capsuleLaunchedAt = Time.time;
        capsuleVelocity = ship.Flight.Body.linearVelocity + new Vector3(4, -4, 0);
        current.capsule.SetPositionAndRotation(ship.Flight.Body.position + new Vector3(.8f, -.85f, -1),
            Quaternion.Euler(0, 0, -35));
        current.capsule.gameObject.SetActive(true);
        sound.Depressurize();
    }

    void ApplyExpeditionState(ChapterLocation location, bool foot)
    {
        crew.Passenger = location.id == "regreso" && foot;
        crew.EscapePod = location.id == "regreso" && !foot;
        crew.CapsuleReleaseReady = false;
        ship.Visuals.gameObject.SetActive(location.id != "regreso");
        if (location.id == "regreso") location.capsule.gameObject.SetActive(true);
    }

    void TickRadio()
    {
        if (current.abduction && current.abduction.gameObject.activeSelf)
            current.abduction.localPosition += new Vector3(5, 3, 0) * Time.deltaTime;
        if (current.transports && current.transports.gameObject.activeSelf && pending?.action == ChapterAction.Fly &&
            !Array.Exists(current.interceptors, enemy => enemy.isActiveAndEnabled))
        {
            var fleet = current.transports;
            fleet.localPosition = Vector3.MoveTowards(fleet.localPosition, new Vector3(97, 22, 3), 12 * Time.deltaTime);
        }
        if (current.id == "huida" && capsuleLaunchedAt >= 0 && current.capsule.gameObject.activeSelf)
        {
            current.capsule.position += capsuleVelocity * Time.deltaTime;
            if (Time.time - capsuleLaunchedAt > 4) current.capsule.gameObject.SetActive(false);
        }
        if (crew.EscapePod)
            current.capsule.SetPositionAndRotation(ship.transform.position, ship.transform.rotation);

        if (crew.ScreenMode != CrewSession.InventoryScreen.Closed)
        {
            nextLine += Time.deltaTime;
            view.ClearRadio();
            return;
        }
        bool advance = UnityEngine.InputSystem.Keyboard.current?.enterKey.wasPressedThisFrame == true;
        if (speaking == null || Time.time >= nextLine || advance)
        {
            bool hadLine = speaking != null;
            if (speaking == null || ++lineIndex >= speaking.lines.Length)
            {
                speaking = radio.Count > 0 ? radio.Dequeue() : null;
                lineIndex = 0;
            }
            if (speaking != null)
            {
                sound.Line(speaking, lineIndex);
                nextLine = Time.time + Mathf.Clamp(1.5f + speaking.lines[lineIndex].Length * .041f, 2.2f, 6.4f);
            }
            else
            {
                if (hadLine) sound.Line(null, 0);
                view.ClearRadio();
                if (Progress.Finished) Show(Screen.End);
                return;
            }
        }
        view.Radio(speaking, lineIndex);
    }

    void ResumeClimax()
    {
        if (Progress.Has("huida.separacion") && !Progress.Has("regreso.aterrizaje"))
            radio.Enqueue(new ChapterBeat { lines = new[]
            {
                "REGISTRO DE LA CÁPSULA|El Outcast se desintegró durante la reentrada. Bel murió a los mandos.",
                "SERA · RADIO|Ren, te veo. Busca la explanada junto a la antena."
            } });
        else if (Progress.Has("huida.expulsion") && !Progress.Has("huida.separacion"))
            radio.Enqueue(new ChapterBeat { lines = new[]
            {
                "REN · RADIO|La cápsula está fuera. Bel, sigue hablándome.",
                "BEL|Mantendré el rumbo. Ya puedes volver a casa."
            } });
    }

    void PresentRen()
    {
        crew.Actor.VisualRig.gameObject.SetActive(false);
        current.passenger.SetParent(crew.transform, false);
        current.passenger.localPosition = Vector3.zero;
        current.passenger.localRotation = Quaternion.identity;
        ship.Visuals.gameObject.SetActive(false);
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
