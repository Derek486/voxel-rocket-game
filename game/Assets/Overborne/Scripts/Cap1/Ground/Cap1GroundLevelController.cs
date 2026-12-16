using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Controla cámara, HUD minimalista y modales de extracción / Game Over en niveles a pie del Capítulo I.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class Cap1GroundLevelController : MonoBehaviour
{
    static readonly Color Cyan = new(0.24f, 0.82f, 0.96f, 1f);
    static readonly Color Amber = new(0.98f, 0.72f, 0.25f, 1f);
    static readonly Color Green = new(0.28f, 0.85f, 0.55f, 1f);
    static readonly Color Red = new(0.95f, 0.32f, 0.32f, 1f);
    static readonly Color Ink = new(0.92f, 0.96f, 1f, 1f);
    static readonly Color Muted = new(0.58f, 0.68f, 0.78f, 1f);

    [SerializeField] Cap1MapGraph fallbackMapGraph;
    [SerializeField] Cap1GroundPlayerController player;
    [SerializeField] Cap1GroundExtractionPoint extractionPoint;
    [SerializeField] Cap1WaveSpawner waveSpawner;
    [SerializeField] Cap1BossController bossController;
    [SerializeField] Cap1UpgradedEnginePickup enginePickup;
    [SerializeField] Transform cameraTransform;
    [SerializeField] Vector3 cameraOffset = new(0f, 15.5f, -11.5f);

    UIDocument uiDocument;
    VisualElement root;
    Label objectiveLabel;
    Label belHpLabel;
    Label fuelLabel;
    Label creditsLabel;
    Label medkitLabel;
    Label resourcesLabel;
    Label toastLabel;
    Label interactPrompt;
    VisualElement overlayHost;

    float toastTimer;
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

        if (player == null) player = FindAnyObjectByType<Cap1GroundPlayerController>();
        if (extractionPoint == null) extractionPoint = FindAnyObjectByType<Cap1GroundExtractionPoint>();
        if (waveSpawner == null) waveSpawner = FindAnyObjectByType<Cap1WaveSpawner>();
        if (bossController == null) bossController = FindAnyObjectByType<Cap1BossController>();
        if (enginePickup == null) enginePickup = FindAnyObjectByType<Cap1UpgradedEnginePickup>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        if (player != null)
            player.OnToastMessage += ShowToast;
        if (extractionPoint != null)
        {
            extractionPoint.OnExtracted += HandleExtracted;
            extractionPoint.OnPlayerProximityChanged += HandleExtractionProximity;
        }
        if (waveSpawner != null)
        {
            waveSpawner.OnWaveStateChanged += RefreshHud;
            waveSpawner.OnWaveBanner += ShowToast;
        }
        if (bossController != null)
        {
            bossController.OnBossHealthChanged += RefreshHud;
            bossController.OnBossDefeated += RefreshHud;
            bossController.OnBossBanner += ShowToast;
        }
        if (enginePickup != null)
            enginePickup.OnEngineCollected += RefreshHud;

        Cap1GroundPickup.OnAnyPickupCollected += ShowToast;
        Cap1UpgradedEnginePickup.OnAnyEngineToast += ShowToast;
        Session.OnStateChanged += RefreshHud;
        Session.OnGameOver += HandleGameOver;
        Session.OnChapterCompleted += HandleChapterCompleted;

        BuildHud();
        RefreshHud();
    }

    void OnDisable()
    {
        if (player != null)
            player.OnToastMessage -= ShowToast;
        if (extractionPoint != null)
        {
            extractionPoint.OnExtracted -= HandleExtracted;
            extractionPoint.OnPlayerProximityChanged -= HandleExtractionProximity;
        }
        if (waveSpawner != null)
        {
            waveSpawner.OnWaveStateChanged -= RefreshHud;
            waveSpawner.OnWaveBanner -= ShowToast;
        }
        if (bossController != null)
        {
            bossController.OnBossHealthChanged -= RefreshHud;
            bossController.OnBossDefeated -= RefreshHud;
            bossController.OnBossBanner -= ShowToast;
        }
        if (enginePickup != null)
            enginePickup.OnEngineCollected -= RefreshHud;

        Cap1GroundPickup.OnAnyPickupCollected -= ShowToast;
        Cap1UpgradedEnginePickup.OnAnyEngineToast -= ShowToast;

        if (Cap1RunManager.Instance != null)
        {
            var s = Cap1RunManager.Instance.Session;
            s.OnStateChanged -= RefreshHud;
            s.OnGameOver -= HandleGameOver;
            s.OnChapterCompleted -= HandleChapterCompleted;
        }
    }

    void LateUpdate()
    {
        if (player != null && cameraTransform != null)
        {
            Vector3 target = player.transform.position + cameraOffset;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, target, Time.deltaTime * 8f);
            cameraTransform.LookAt(player.transform.position + Vector3.up * 0.8f);
        }

        if (toastTimer > 0f && toastLabel != null)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f)
                toastLabel.style.display = DisplayStyle.None;
        }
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

        // Top corners
        var topBar = new VisualElement();
        topBar.style.flexDirection = FlexDirection.Row;
        topBar.style.justifyContent = Justify.SpaceBetween;
        topBar.style.alignItems = Align.FlexStart;
        topBar.pickingMode = PickingMode.Ignore;
        root.Add(topBar);

        // Top-left: Node + Objective
        var leftCard = new VisualElement();
        leftCard.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.76f);
        leftCard.style.borderLeftWidth = 2;
        leftCard.style.borderLeftColor = Cyan;
        leftCard.style.paddingLeft = 12;
        leftCard.style.paddingRight = 16;
        leftCard.style.paddingTop = 8;
        leftCard.style.paddingBottom = 8;
        leftCard.style.borderTopRightRadius = 4;
        leftCard.style.borderBottomRightRadius = 4;
        topBar.Add(leftCard);

        string nodeTitle = Session.CurrentNode != null ? Session.CurrentNode.DisplayName : "Sector a Pie";
        leftCard.Add(MakeLabel(nodeTitle.ToUpperInvariant(), 13, Ink, true));
        objectiveLabel = MakeLabel("-", 11, Cyan, true);
        objectiveLabel.style.marginTop = 2;
        leftCard.Add(objectiveLabel);

        // Top-right: Bel & Ship stats
        var stats = new VisualElement();
        stats.style.flexDirection = FlexDirection.Row;
        stats.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.76f);
        stats.style.borderRightWidth = 2;
        stats.style.borderRightColor = Cyan;
        stats.style.paddingLeft = 10;
        stats.style.paddingRight = 14;
        stats.style.paddingTop = 7;
        stats.style.paddingBottom = 7;
        stats.style.borderTopLeftRadius = 4;
        stats.style.borderBottomLeftRadius = 4;
        topBar.Add(stats);

        belHpLabel = AddStat(stats, "BEL");
        fuelLabel = AddStat(stats, "COMB NAVE");
        creditsLabel = AddStat(stats, "CR");
        medkitLabel = AddStat(stats, "BOTIQUÍN [H]");
        resourcesLabel = AddStat(stats, "BOTÍN");

        // Toast + Prompt + Modal host
        var centerStack = new VisualElement();
        centerStack.style.flexGrow = 1;
        centerStack.style.alignItems = Align.Center;
        centerStack.style.justifyContent = Justify.SpaceBetween;
        centerStack.pickingMode = PickingMode.Ignore;
        root.Add(centerStack);

        toastLabel = MakeLabel("", 13, Green, true);
        toastLabel.style.backgroundColor = new Color(0.04f, 0.09f, 0.14f, 0.88f);
        toastLabel.style.paddingLeft = 14;
        toastLabel.style.paddingRight = 14;
        toastLabel.style.paddingTop = 6;
        toastLabel.style.paddingBottom = 6;
        toastLabel.style.borderTopLeftRadius = 4;
        toastLabel.style.borderTopRightRadius = 4;
        toastLabel.style.borderBottomLeftRadius = 4;
        toastLabel.style.borderBottomRightRadius = 4;
        toastLabel.style.marginTop = 10;
        toastLabel.style.display = DisplayStyle.None;
        centerStack.Add(toastLabel);

        overlayHost = new VisualElement();
        overlayHost.style.flexGrow = 1;
        overlayHost.style.justifyContent = Justify.Center;
        overlayHost.style.alignItems = Align.Center;
        overlayHost.pickingMode = PickingMode.Ignore;
        centerStack.Add(overlayHost);

        interactPrompt = MakeLabel("", 13, Amber, true);
        interactPrompt.style.backgroundColor = new Color(0.04f, 0.08f, 0.13f, 0.86f);
        interactPrompt.style.paddingLeft = 14;
        interactPrompt.style.paddingRight = 14;
        interactPrompt.style.paddingTop = 6;
        interactPrompt.style.paddingBottom = 6;
        interactPrompt.style.borderTopLeftRadius = 4;
        interactPrompt.style.borderTopRightRadius = 4;
        interactPrompt.style.borderBottomLeftRadius = 4;
        interactPrompt.style.borderBottomRightRadius = 4;
        interactPrompt.style.marginBottom = 8;
        interactPrompt.style.display = DisplayStyle.None;
        centerStack.Add(interactPrompt);

        // Bottom controls hint
        var footer = new VisualElement();
        footer.style.alignSelf = Align.Center;
        footer.style.opacity = 0.65f;
        footer.Add(MakeLabel("WASD   MOVER     SHIFT   CORRER     RATÓN + CLIC IZQ   DISPARAR     CLIC DER / F   MELEE     H   BOTIQUÍN     E   EXTRAER", 11, Muted, false));
        root.Add(footer);
    }

    void RefreshHud()
    {
        if (belHpLabel == null) return;

        belHpLabel.text = $"{Session.BelHealth:0}/{Session.MaxBelHealth:0}";
        belHpLabel.style.color = Session.BelHealth <= 30f ? Red : Green;

        fuelLabel.text = $"{Session.Fuel:0}/{Session.MaxFuel:0}";
        fuelLabel.style.color = Session.Fuel <= 25f ? Red : Amber;

        creditsLabel.text = $"{Session.Credits} CR";
        creditsLabel.style.color = Amber;

        int medkits = Session.GetResourceCount("medkit") + Session.GetResourceCount("Botiquín de campo");
        medkitLabel.text = medkits.ToString();
        medkitLabel.style.color = medkits > 0 ? Green : Muted;

        int scrap = Session.GetResourceCount("scrap") + Session.GetResourceCount("Chatarra");
        int tech = Session.GetResourceCount("electronics") + Session.GetResourceCount("Componente tecnológico");
        int crystal = Session.GetResourceCount("crystal") + Session.GetResourceCount("Cristal alienígena");
        resourcesLabel.text = $"C:{scrap} T:{tech} X:{crystal}";
        resourcesLabel.style.color = Ink;

        if (bossController != null)
        {
            if (bossController.CurrentHp <= 0f)
            {
                bool gotEngine = enginePickup == null || enginePickup.IsCollected;
                objectiveLabel.text = gotEngine
                    ? "Motor Mejorado equipado · Vuelve a tu nave [E]"
                    : "Jefe derrotado · Recoge el Motor Mejorado en la cámara norte";
                objectiveLabel.style.color = gotEngine ? Green : Amber;
            }
            else
            {
                objectiveLabel.text = $"JEFE: MÁRTIR DE ÓRBITA · {bossController.CurrentHp:0}/{bossController.MaxHp:0} HP";
                objectiveLabel.style.color = Red;
            }
        }
        else if (waveSpawner != null)
        {
            objectiveLabel.text = waveSpawner.AllWavesCleared
                ? "Sala de Tesoros abierta · Recoge tu botín y extrae [E]"
                : $"OLEADA {waveSpawner.CurrentWaveNumber}/{waveSpawner.TotalWaves} · Enemigos: {waveSpawner.AliveCount}";
            objectiveLabel.style.color = waveSpawner.AllWavesCleared ? Green : Amber;
        }
        else
        {
            objectiveLabel.text = "RECOLECCIÓN · Recoge suministros y vuelve a la nave [E]";
            objectiveLabel.style.color = Cyan;
        }
    }

    void ShowToast(string msg)
    {
        if (toastLabel == null || string.IsNullOrWhiteSpace(msg)) return;
        toastLabel.text = msg;
        toastLabel.style.display = DisplayStyle.Flex;
        toastTimer = 2.8f;
        RefreshHud();
    }

    void HandleExtractionProximity(bool inside)
    {
        if (interactPrompt == null || showingModal) return;
        if (!inside)
        {
            interactPrompt.style.display = DisplayStyle.None;
            return;
        }

        bool unlocked = extractionPoint == null || extractionPoint.IsUnlocked;
        interactPrompt.text = unlocked
            ? "Pulsa [E] para volver a la nave y extraer"
            : (bossController != null
                ? "Derrota al Jefe y recoge el Motor Mejorado para despegar"
                : "Derrota todas las oleadas para desbloquear la extracción");
        interactPrompt.style.color = unlocked ? Green : Red;
        interactPrompt.style.display = DisplayStyle.Flex;
    }

    void HandleExtracted()
    {
        if (Session.IsChapterCompleted)
        {
            HandleChapterCompleted();
            return;
        }

        if (showingModal) return;
        showingModal = true;
        if (player != null) player.SetControlsEnabled(false);
        if (interactPrompt != null) interactPrompt.style.display = DisplayStyle.None;

        overlayHost.Clear();
        overlayHost.pickingMode = PickingMode.Position;

        var card = MakeModalCard(Green);
        card.Add(MakeLabel("SECTOR COMPLETADO", 13, Green, true));
        var title = MakeLabel("EXTRACCIÓN EXITOSA", 30, Ink, true);
        title.style.marginTop = 4;
        title.style.marginBottom = 10;
        card.Add(title);

        var summary = MakeLabel(
            $"Salud de Bel: {Session.BelHealth:0}/{Session.MaxBelHealth:0}\n" +
            $"Combustible en nave: {Session.Fuel:0}/{Session.MaxFuel:0}\n" +
            $"Créditos: {Session.Credits} CR",
            15, Muted, false);
        summary.style.unityTextAlign = TextAnchor.MiddleCenter;
        summary.style.marginBottom = 22;
        card.Add(summary);

        card.Add(MakeButton("Volver al Mapa de Órbitas", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.ReturnToHubScene();
        }));

        overlayHost.Add(card);
    }

    void HandleChapterCompleted()
    {
        if (showingModal) return;
        showingModal = true;
        if (player != null) player.SetControlsEnabled(false);
        if (interactPrompt != null) interactPrompt.style.display = DisplayStyle.None;

        overlayHost.Clear();
        overlayHost.pickingMode = PickingMode.Position;

        var card = MakeModalCard(Green);
        card.Add(MakeLabel("MOTOR MEJORADO EQUIPADO · CAPÍTULO I", 12, Green, true));
        var title = MakeLabel("¡ÓRBITA SUPERADA!", 32, Ink, true);
        title.style.marginTop = 4;
        title.style.marginBottom = 10;
        card.Add(title);

        var desc = MakeLabel(
            "Bel derrotó al Mártir de Órbita e instaló el Motor Mejorado en el Carguero Modular.\n" +
            "La nave está lista para saltar hacia órbitas más lejanas (Capítulo II).",
            15, Muted, false);
        desc.style.whiteSpace = WhiteSpace.Normal;
        desc.style.unityTextAlign = TextAnchor.MiddleCenter;
        desc.style.marginBottom = 18;
        card.Add(desc);

        var summary = MakeLabel(
            $"Nodos completados: {Session.CompletedNodesCount}  ·  Créditos finales: {Session.Credits} CR",
            13, Amber, true);
        summary.style.marginBottom = 22;
        card.Add(summary);

        card.Add(MakeButton("Iniciar Nueva Run (Taller de Bel)", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.StartNewRun(fallbackMapGraph);
            RunManager.ReturnToHubScene();
        }));

        overlayHost.Add(card);
    }

    void HandleGameOver(string reason)
    {
        if (showingModal) return;
        showingModal = true;
        if (player != null) player.SetControlsEnabled(false);
        if (interactPrompt != null) interactPrompt.style.display = DisplayStyle.None;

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

        card.Add(MakeButton("Iniciar Nueva Run (Taller de Bel)", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.StartNewRun(fallbackMapGraph);
            RunManager.ReturnToHubScene();
        }));

        overlayHost.Add(card);
    }

    static Label AddStat(VisualElement parent, string title)
    {
        var box = new VisualElement();
        box.style.marginLeft = 16;
        box.Add(MakeLabel(title, 9, Muted, true));
        var val = MakeLabel("-", 14, Ink, true);
        box.Add(val);
        parent.Add(box);
        return val;
    }

    static VisualElement MakeModalCard(Color topBorder)
    {
        var card = new VisualElement();
        card.style.width = 520;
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
