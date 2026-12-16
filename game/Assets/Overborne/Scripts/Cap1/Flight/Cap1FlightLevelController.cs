using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Controla el flujo, cámara y HUD UI Toolkit de los niveles de vuelo A -> B en el Capítulo I.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class Cap1FlightLevelController : MonoBehaviour
{
    static readonly Color PanelBg = new(0.05f, 0.09f, 0.14f, 0.90f);
    static readonly Color Cyan = new(0.24f, 0.82f, 0.96f, 1f);
    static readonly Color Amber = new(0.98f, 0.72f, 0.25f, 1f);
    static readonly Color Green = new(0.28f, 0.85f, 0.55f, 1f);
    static readonly Color Red = new(0.95f, 0.32f, 0.32f, 1f);
    static readonly Color Ink = new(0.92f, 0.96f, 1f, 1f);
    static readonly Color Muted = new(0.55f, 0.65f, 0.75f, 1f);

    [SerializeField] Cap1MapGraph fallbackMapGraph;
    [SerializeField] Cap1ShipFlightController ship;
    [SerializeField] Cap1FlightGoalBeacon goalBeacon;
    [SerializeField] Transform cameraTransform;
    [SerializeField] float startX;
    [SerializeField] float goalX = 240f;

    UIDocument uiDocument;
    VisualElement root;
    Label fuelLabel;
    Label hullLabel;
    Label creditsLabel;
    Label progressLabel;
    VisualElement progressFill;
    VisualElement overlayHost;

    bool showingModal;

    Cap1RunManager RunManager
    {
        get
        {
            if (Cap1RunManager.Instance != null)
                return Cap1RunManager.Instance;

            var existing = FindAnyObjectByType<Cap1RunManager>();
            if (existing != null)
                return existing;

            var go = new GameObject("Cap1RunManager");
            var mgr = go.AddComponent<Cap1RunManager>();
            if (fallbackMapGraph != null)
                mgr.SetDefaultMapIfUnset(fallbackMapGraph);
            return mgr;
        }
    }

    Cap1SessionState Session => RunManager.Session;

    void Awake()
    {
        uiDocument = GetComponent<UIDocument>();
        if (uiDocument.panelSettings == null)
        {
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            uiDocument.panelSettings = ps;
        }
    }

    void OnEnable()
    {
        var mgr = RunManager;
        if (fallbackMapGraph != null)
            mgr.SetDefaultMapIfUnset(fallbackMapGraph);

        if (ship == null)
            ship = FindAnyObjectByType<Cap1ShipFlightController>();
        if (goalBeacon == null)
            goalBeacon = FindAnyObjectByType<Cap1FlightGoalBeacon>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (ship != null)
            startX = ship.transform.position.x;
        if (goalBeacon != null)
        {
            goalX = goalBeacon.transform.position.x;
            goalBeacon.OnGoalReached += HandleGoalReached;
        }

        Session.OnStateChanged += RefreshHud;
        Session.OnGameOver += HandleGameOver;

        BuildHud();
        RefreshHud();
    }

    void OnDisable()
    {
        if (goalBeacon != null)
            goalBeacon.OnGoalReached -= HandleGoalReached;

        if (Cap1RunManager.Instance != null)
        {
            var s = Cap1RunManager.Instance.Session;
            s.OnStateChanged -= RefreshHud;
            s.OnGameOver -= HandleGameOver;
        }
    }

    void LateUpdate()
    {
        if (ship != null && cameraTransform != null)
        {
            float targetX = Mathf.Clamp(ship.transform.position.x + 6f, 6f, Mathf.Max(6f, goalX - 6f));
            Vector3 target = new(targetX, 0f, -28f);
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, target, Time.deltaTime * 5f);
        }

        UpdateProgressBar();
    }

    void BuildHud()
    {
        root = uiDocument.rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1;
        root.style.justifyContent = Justify.SpaceBetween;
        root.style.paddingLeft = 24;
        root.style.paddingRight = 24;
        root.style.paddingTop = 16;
        root.style.paddingBottom = 16;

        // Top HUD minimalista en las esquinas (estilo Overborne)
        var topBar = new VisualElement();
        topBar.style.flexDirection = FlexDirection.Row;
        topBar.style.justifyContent = Justify.SpaceBetween;
        topBar.style.alignItems = Align.FlexStart;
        topBar.pickingMode = PickingMode.Ignore;
        root.Add(topBar);

        // Esquina superior izquierda: Nodo + progreso compacto
        var leftCard = new VisualElement();
        leftCard.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.72f);
        leftCard.style.borderLeftWidth = 2;
        leftCard.style.borderLeftColor = Cyan;
        leftCard.style.paddingLeft = 12;
        leftCard.style.paddingRight = 14;
        leftCard.style.paddingTop = 7;
        leftCard.style.paddingBottom = 8;
        leftCard.style.borderTopRightRadius = 4;
        leftCard.style.borderBottomRightRadius = 4;
        leftCard.style.width = 230;
        topBar.Add(leftCard);

        string nodeTitle = Session.CurrentNode != null ? Session.CurrentNode.DisplayName : "Tramo Orbital";
        var nodeLbl = MakeLabel(nodeTitle.ToUpperInvariant(), 12, Ink, true);
        nodeLbl.style.marginBottom = 3;
        leftCard.Add(nodeLbl);

        progressLabel = MakeLabel("RUTA A → B · 0%", 10, Muted, true);
        progressLabel.style.marginBottom = 4;
        leftCard.Add(progressLabel);

        var progTrack = new VisualElement();
        progTrack.style.height = 4;
        progTrack.style.backgroundColor = new Color(0.14f, 0.20f, 0.28f, 0.85f);
        progTrack.style.borderTopLeftRadius = 2;
        progTrack.style.borderTopRightRadius = 2;
        progTrack.style.borderBottomLeftRadius = 2;
        progTrack.style.borderBottomRightRadius = 2;
        progTrack.style.overflow = Overflow.Hidden;
        leftCard.Add(progTrack);

        progressFill = new VisualElement();
        progressFill.style.height = Length.Percent(100);
        progressFill.style.width = Length.Percent(0);
        progressFill.style.backgroundColor = Cyan;
        progTrack.Add(progressFill);

        // Esquina superior derecha: Stats compactos
        var stats = new VisualElement();
        stats.style.flexDirection = FlexDirection.Row;
        stats.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.72f);
        stats.style.borderRightWidth = 2;
        stats.style.borderRightColor = Cyan;
        stats.style.paddingLeft = 10;
        stats.style.paddingRight = 14;
        stats.style.paddingTop = 7;
        stats.style.paddingBottom = 7;
        stats.style.borderTopLeftRadius = 4;
        stats.style.borderBottomLeftRadius = 4;
        topBar.Add(stats);

        fuelLabel = AddStat(stats, "COMB");
        hullLabel = AddStat(stats, "NAVE");
        creditsLabel = AddStat(stats, "CR");

        // Host modal centrado
        overlayHost = new VisualElement();
        overlayHost.style.flexGrow = 1;
        overlayHost.style.justifyContent = Justify.Center;
        overlayHost.style.alignItems = Align.Center;
        overlayHost.pickingMode = PickingMode.Ignore;
        root.Add(overlayHost);

        // Controles sutiles abajo
        var footer = new VisualElement();
        footer.style.alignSelf = Align.Center;
        footer.style.opacity = 0.65f;
        footer.Add(MakeLabel("WASD / FLECHAS   MOVER 360°     RATÓN   APUNTAR     CLIC / ESPACIO   DISPARAR     SHIFT   TURBO", 11, Muted, false));
        root.Add(footer);
    }

    void RefreshHud()
    {
        if (fuelLabel == null) return;
        fuelLabel.text = $"{Session.Fuel:0.0}/{Session.MaxFuel:0}";
        fuelLabel.style.color = Session.Fuel <= 25f ? Red : Amber;

        hullLabel.text = $"{Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0} (+{Session.ShipShield:0})";
        hullLabel.style.color = Session.ShipIntegrity <= 30f ? Red : Cyan;

        creditsLabel.text = $"{Session.Credits} CR";
        creditsLabel.style.color = Amber;
    }

    void UpdateProgressBar()
    {
        if (ship == null || progressFill == null) return;
        float span = Mathf.Max(1f, goalX - startX);
        float pct = Mathf.Clamp01((ship.transform.position.x - startX) / span);
        progressFill.style.width = Length.Percent(pct * 100f);
        progressLabel.text = $"RUTA A → B: {Mathf.RoundToInt(pct * 100f)}%";
    }

    void HandleGoalReached()
    {
        if (showingModal) return;
        showingModal = true;

        overlayHost.Clear();
        overlayHost.pickingMode = PickingMode.Position;

        var card = MakeModalCard(Green);
        card.Add(MakeLabel("TRAMO COMPLETADO", 13, Green, true));
        var title = MakeLabel("¡PUNTO B ALCANZADO!", 32, Ink, true);
        title.style.marginTop = 4;
        title.style.marginBottom = 10;
        card.Add(title);

        var summary = MakeLabel(
            $"Combustible restante: {Session.Fuel:0.0}/{Session.MaxFuel:0}\n" +
            $"Integridad de nave: {Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0}  (Escudo: {Session.ShipShield:0})\n" +
            $"Créditos: {Session.Credits} CR",
            15, Muted, false);
        summary.style.unityTextAlign = TextAnchor.MiddleCenter;
        summary.style.marginBottom = 22;
        card.Add(summary);

        var backBtn = MakeButton("Volver al Mapa de Órbitas", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.ReturnToHubScene();
        });
        card.Add(backBtn);

        overlayHost.Add(card);
    }

    void HandleGameOver(string reason)
    {
        if (showingModal) return;
        showingModal = true;

        if (ship != null)
            ship.SetFlightActive(false);

        overlayHost.Clear();
        overlayHost.pickingMode = PickingMode.Position;

        var card = MakeModalCard(Red);
        card.Add(MakeLabel("EXPEDICIÓN FALLIDA", 13, Red, true));
        var title = MakeLabel("GAME OVER", 38, Red, true);
        title.style.marginTop = 4;
        title.style.marginBottom = 10;
        card.Add(title);

        var desc = MakeLabel(reason, 16, Ink, false);
        desc.style.marginBottom = 22;
        card.Add(desc);

        var retryBtn = MakeButton("Iniciar Nueva Run (Taller de Bel)", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.StartNewRun(fallbackMapGraph);
            RunManager.ReturnToHubScene();
        });
        card.Add(retryBtn);

        overlayHost.Add(card);
    }

    static Label AddStat(VisualElement parent, string title)
    {
        var box = new VisualElement();
        box.style.marginLeft = 18;
        box.Add(MakeLabel(title, 10, Muted, true));
        var val = MakeLabel("-", 15, Ink, true);
        box.Add(val);
        parent.Add(box);
        return val;
    }

    static VisualElement MakeModalCard(Color topBorder)
    {
        var card = new VisualElement();
        card.style.width = 540;
        card.style.backgroundColor = new Color(0.06f, 0.10f, 0.16f, 0.97f);
        card.style.borderTopWidth = 3;
        card.style.borderTopColor = topBorder;
        card.style.paddingLeft = 28;
        card.style.paddingRight = 28;
        card.style.paddingTop = 24;
        card.style.paddingBottom = 24;
        card.style.borderTopLeftRadius = 8;
        card.style.borderTopRightRadius = 8;
        card.style.borderBottomLeftRadius = 8;
        card.style.borderBottomRightRadius = 8;
        card.style.alignItems = Align.Center;
        return card;
    }

    static Label MakeLabel(string text, int size, Color color, bool bold)
    {
        var lbl = new Label(text);
        lbl.style.fontSize = size;
        lbl.style.color = color;
        lbl.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        return lbl;
    }

    static Button MakeButton(string text, Color bg, Color fg, System.Action onClick)
    {
        var btn = new Button(onClick) { text = text };
        btn.style.backgroundColor = bg;
        btn.style.color = fg;
        btn.style.fontSize = 15;
        btn.style.unityFontStyleAndWeight = FontStyle.Bold;
        btn.style.paddingLeft = 22;
        btn.style.paddingRight = 22;
        btn.style.paddingTop = 12;
        btn.style.paddingBottom = 12;
        btn.style.borderTopWidth = 0;
        btn.style.borderRightWidth = 0;
        btn.style.borderBottomWidth = 0;
        btn.style.borderLeftWidth = 0;
        btn.style.borderTopLeftRadius = 5;
        btn.style.borderTopRightRadius = 5;
        btn.style.borderBottomLeftRadius = 5;
        btn.style.borderBottomRightRadius = 5;
        return btn;
    }
}
