using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Controlador de interfaz UI Toolkit para la Fase 1 del Capítulo I:
/// flujo de entrada en Taller de Bel, Mapa de Nodos (abajo -> arriba),
/// vista/simulador de nodo y pantalla de Game Over / Cierre de Capítulo.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class Cap1MapViewController : MonoBehaviour
{
    enum ScreenMode
    {
        TallerDeBel,
        Map,
        NodeView,
        GameOver,
        ChapterComplete
    }

    static readonly Color BgDark = new(0.03f, 0.05f, 0.09f, 1f);
    static readonly Color PanelBg = new(0.06f, 0.10f, 0.16f, 0.96f);
    static readonly Color CardBg = new(0.09f, 0.14f, 0.22f, 1f);
    static readonly Color Cyan = new(0.24f, 0.82f, 0.96f, 1f);
    static readonly Color Amber = new(0.98f, 0.72f, 0.25f, 1f);
    static readonly Color Green = new(0.28f, 0.85f, 0.55f, 1f);
    static readonly Color Red = new(0.95f, 0.32f, 0.32f, 1f);
    static readonly Color Ink = new(0.92f, 0.96f, 1f, 1f);
    static readonly Color Muted = new(0.52f, 0.62f, 0.72f, 1f);
    static readonly Color LockedBorder = new(0.20f, 0.26f, 0.34f, 1f);

    [SerializeField] Cap1MapGraph mapGraph;

    UIDocument uiDocument;
    VisualElement root;
    VisualElement hudBar;
    VisualElement contentHost;
    VisualElement mapCanvas;
    readonly List<(Cap1NodeDefinition from, Cap1NodeDefinition to)> cachedEdges = new();

    ScreenMode currentScreen = ScreenMode.TallerDeBel;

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
            if (mapGraph != null)
                mgr.SetDefaultMapIfUnset(mapGraph);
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
        if (mapGraph != null)
            mgr.SetDefaultMapIfUnset(mapGraph);

        Session.OnStateChanged += HandleStateChanged;
        Session.OnGameOver += HandleGameOver;
        Session.OnChapterCompleted += HandleChapterCompleted;

        BuildBaseLayout();
        SyncScreenWithSession();
        Render();
    }

    void OnDisable()
    {
        if (Cap1RunManager.Instance != null)
        {
            var s = Cap1RunManager.Instance.Session;
            s.OnStateChanged -= HandleStateChanged;
            s.OnGameOver -= HandleGameOver;
            s.OnChapterCompleted -= HandleChapterCompleted;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (mapGraph == null)
        {
            mapGraph = UnityEditor.AssetDatabase.LoadAssetAtPath<Cap1MapGraph>(
                "Assets/Overborne/Gameplay/Content/Cap1/Cap1_MapGraph.asset");
        }
    }
#endif

    void HandleStateChanged()
    {
        if (Session.IsGameOver)
            currentScreen = ScreenMode.GameOver;
        else if (Session.IsChapterCompleted)
            currentScreen = ScreenMode.ChapterComplete;

        Render();
    }

    void HandleGameOver(string _)
    {
        currentScreen = ScreenMode.GameOver;
        Render();
    }

    void HandleChapterCompleted()
    {
        currentScreen = ScreenMode.ChapterComplete;
        Render();
    }

    void SyncScreenWithSession()
    {
        if (Session.IsGameOver)
            currentScreen = ScreenMode.GameOver;
        else if (Session.IsChapterCompleted)
            currentScreen = ScreenMode.ChapterComplete;
        else if (Session.CurrentNode != null && Session.CurrentNode.NodeType == Cap1NodeType.StoryStart)
            currentScreen = ScreenMode.TallerDeBel;
        else
            currentScreen = ScreenMode.Map;
    }

    void BuildBaseLayout()
    {
        root = uiDocument.rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1;
        root.style.backgroundColor = BgDark;
        root.style.flexDirection = FlexDirection.Column;
        root.style.paddingLeft = 24;
        root.style.paddingRight = 24;
        root.style.paddingTop = 18;
        root.style.paddingBottom = 18;

        hudBar = new VisualElement();
        hudBar.style.flexDirection = FlexDirection.Row;
        hudBar.style.justifyContent = Justify.SpaceBetween;
        hudBar.style.alignItems = Align.Center;
        hudBar.style.backgroundColor = PanelBg;
        hudBar.style.borderBottomWidth = 2;
        hudBar.style.borderBottomColor = Cyan;
        hudBar.style.paddingLeft = 18;
        hudBar.style.paddingRight = 18;
        hudBar.style.paddingTop = 12;
        hudBar.style.paddingBottom = 12;
        hudBar.style.marginBottom = 16;
        hudBar.style.borderTopLeftRadius = 6;
        hudBar.style.borderTopRightRadius = 6;
        hudBar.style.borderBottomLeftRadius = 6;
        hudBar.style.borderBottomRightRadius = 6;
        root.Add(hudBar);

        contentHost = new VisualElement();
        contentHost.style.flexGrow = 1;
        contentHost.style.justifyContent = Justify.Center;
        contentHost.style.alignItems = Align.Center;
        root.Add(contentHost);
    }

    void Render()
    {
        if (root == null) return;
        RenderHud();
        contentHost.Clear();

        switch (currentScreen)
        {
            case ScreenMode.TallerDeBel:
                RenderTallerDeBel();
                break;
            case ScreenMode.Map:
                RenderMap();
                break;
            case ScreenMode.NodeView:
                RenderNodeView();
                break;
            case ScreenMode.GameOver:
                RenderGameOver();
                break;
            case ScreenMode.ChapterComplete:
                RenderChapterComplete();
                break;
        }
    }

    void RenderHud()
    {
        hudBar.Clear();

        var leftGroup = new VisualElement();
        leftGroup.style.flexDirection = FlexDirection.Row;
        leftGroup.style.alignItems = Align.Center;
        hudBar.Add(leftGroup);

        var title = MakeLabel("OVERBORNE · CAPÍTULO I", 18, Cyan, true);
        title.style.marginRight = 24;
        leftGroup.Add(title);

        string nodeName = Session.CurrentNode != null ? Session.CurrentNode.DisplayName : "Sin nodo";
        string statusTag = Session.IsCurrentNodeCompleted ? " (Completado)" : " (En curso)";
        leftGroup.Add(MakeStatPill("NODO ACTUAL", nodeName + statusTag, Ink));

        var statsGroup = new VisualElement();
        statsGroup.style.flexDirection = FlexDirection.Row;
        statsGroup.style.alignItems = Align.Center;
        hudBar.Add(statsGroup);

        statsGroup.Add(MakeStatPill("COMBUSTIBLE", $"{Session.Fuel:0}/{Session.MaxFuel:0}", Session.Fuel <= 25f ? Red : Amber));
        statsGroup.Add(MakeStatPill("NAVE", $"{Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0}  (+{Session.ShipShield:0} ESC)", Cyan));
        statsGroup.Add(MakeStatPill("BEL", $"{Session.BelHealth:0}/{Session.MaxBelHealth:0}", Session.BelHealth <= 30f ? Red : Green));
        statsGroup.Add(MakeStatPill("CRÉDITOS", $"{Session.Credits} CR", Amber));

        int scrap = Session.GetResourceCount("scrap") + Session.GetResourceCount("Chatarra");
        if (scrap > 0)
            statsGroup.Add(MakeStatPill("CHATARRA", scrap.ToString(), Ink));

        if (currentScreen != ScreenMode.GameOver && currentScreen != ScreenMode.ChapterComplete)
        {
            var resetBtn = MakeButton("Reiniciar Run", LockedBorder, Ink, () =>
            {
                RunManager.StartNewRun(mapGraph);
                currentScreen = ScreenMode.TallerDeBel;
                Render();
            });
            resetBtn.style.marginLeft = 12;
            resetBtn.style.paddingTop = 6;
            resetBtn.style.paddingBottom = 6;
            resetBtn.style.paddingLeft = 12;
            resetBtn.style.paddingRight = 12;
            statsGroup.Add(resetBtn);
        }
    }

    void RenderTallerDeBel()
    {
        var panel = MakeCard(680);
        panel.style.borderTopWidth = 3;
        panel.style.borderTopColor = Cyan;

        panel.Add(MakeLabel("INICIO DE RUN · ZONA SEGURA", 12, Cyan, true));
        var heading = MakeLabel("Taller de Bel", 34, Ink, true);
        heading.style.marginTop = 4;
        heading.style.marginBottom = 10;
        panel.Add(heading);

        var desc = MakeLabel(
            "Bel prepara su nave antes de ascender por las órbitas bajas.\n" +
            "Tu progreso vive en memoria durante esta run: si Bel cae o la nave queda destruida o sin combustible, deberás iniciar una nueva run.\n\n" +
            "Viajar entre nodos conectados en el mapa no consume combustible, pero no podrás retroceder a nodos ya visitados.",
            15, Muted, false);
        desc.style.whiteSpace = WhiteSpace.Normal;
        desc.style.marginBottom = 22;
        panel.Add(desc);

        var btnRow = new VisualElement();
        btnRow.style.flexDirection = FlexDirection.Row;
        btnRow.style.justifyContent = Justify.FlexEnd;
        panel.Add(btnRow);

        var visitWorkshopBtn = MakeButton("Entrar al Taller", LockedBorder, Ink, () =>
        {
            RunManager.LoadSceneByName("Overborne_Cap1_Workshop");
        });
        visitWorkshopBtn.style.marginRight = 10;
        visitWorkshopBtn.style.paddingLeft = 16;
        visitWorkshopBtn.style.paddingRight = 16;
        visitWorkshopBtn.style.paddingTop = 12;
        visitWorkshopBtn.style.paddingBottom = 12;
        btnRow.Add(visitWorkshopBtn);

        var openMapBtn = MakeButton("Abrir Mapa de Ruta  ↑", Cyan, BgDark, () =>
        {
            currentScreen = ScreenMode.Map;
            Render();
        });
        openMapBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        openMapBtn.style.paddingLeft = 22;
        openMapBtn.style.paddingRight = 22;
        openMapBtn.style.paddingTop = 12;
        openMapBtn.style.paddingBottom = 12;
        btnRow.Add(openMapBtn);

        contentHost.Add(panel);
    }

    void RenderMap()
    {
        var map = Session.ActiveMap;
        if (map == null || map.Nodes == null || map.Nodes.Count == 0)
        {
            var errPanel = MakeCard(540);
            errPanel.Add(MakeLabel("No hay un Cap1MapGraph asignado.", 18, Red, true));
            errPanel.Add(MakeLabel("Ejecuta en Unity: Overborne > Cap1 > Crear Escena y Grafo Fase 1.", 14, Muted, false));
            contentHost.Add(errPanel);
            return;
        }

        var container = new VisualElement();
        container.style.flexGrow = 1;
        container.style.width = Length.Percent(100);
        container.style.maxWidth = 1180;
        container.style.backgroundColor = PanelBg;
        container.style.borderTopWidth = 2;
        container.style.borderTopColor = Cyan;
        container.style.borderTopLeftRadius = 8;
        container.style.borderTopRightRadius = 8;
        container.style.borderBottomLeftRadius = 8;
        container.style.borderBottomRightRadius = 8;
        container.style.paddingLeft = 20;
        container.style.paddingRight = 20;
        container.style.paddingTop = 16;
        container.style.paddingBottom = 16;
        container.style.flexDirection = FlexDirection.Column;
        contentHost.Add(container);

        // Header del mapa
        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 10;
        container.Add(header);

        var titleCol = new VisualElement();
        titleCol.Add(MakeLabel("MAPA DE ÓRBITAS (ABAJO → ARRIBA)", 20, Ink, true));
        titleCol.Add(MakeLabel("Selecciona un nodo conectado hacia arriba. No es posible retroceder.", 13, Muted, false));
        header.Add(titleCol);

        var actionsCol = new VisualElement();
        actionsCol.style.flexDirection = FlexDirection.Row;
        header.Add(actionsCol);

        if (Session.CurrentNode != null && !Session.IsCurrentNodeCompleted)
        {
            var resumeBtn = MakeButton($"Volver a {Session.CurrentNode.DisplayName}", Amber, BgDark, () =>
            {
                currentScreen = ScreenMode.NodeView;
                Render();
            });
            resumeBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            actionsCol.Add(resumeBtn);
        }
        else if (Session.CurrentNode != null && Session.CurrentNode.NodeType == Cap1NodeType.StoryStart)
        {
            var backTallerBtn = MakeButton("Ver Taller de Bel", LockedBorder, Ink, () =>
            {
                currentScreen = ScreenMode.TallerDeBel;
                Render();
            });
            actionsCol.Add(backTallerBtn);
        }

        // Lienzo del grafo
        mapCanvas = new VisualElement();
        mapCanvas.style.flexGrow = 1;
        mapCanvas.style.position = Position.Relative;
        mapCanvas.style.backgroundColor = new Color(0.025f, 0.045f, 0.08f, 1f);
        mapCanvas.style.borderTopLeftRadius = 6;
        mapCanvas.style.borderTopRightRadius = 6;
        mapCanvas.style.borderBottomLeftRadius = 6;
        mapCanvas.style.borderBottomRightRadius = 6;
        mapCanvas.style.overflow = Overflow.Hidden;
        container.Add(mapCanvas);

        cachedEdges.Clear();
        for (int i = 0; i < map.Nodes.Count; i++)
        {
            var from = map.Nodes[i];
            if (from == null || from.NextNodes == null) continue;
            for (int j = 0; j < from.NextNodes.Count; j++)
            {
                var to = from.NextNodes[j];
                if (to != null)
                    cachedEdges.Add((from, to));
            }
        }

        mapCanvas.generateVisualContent += PaintMapEdges;

        // Colocar nodos (espera a que el canvas tenga tamaño si aún es 0, usando GeometryChangedEvent o porcentajes)
        for (int i = 0; i < map.Nodes.Count; i++)
        {
            var node = map.Nodes[i];
            if (node == null) continue;
            mapCanvas.Add(CreateMapNodeWidget(node));
        }

        // Leyenda inferior
        var legend = new VisualElement();
        legend.style.flexDirection = FlexDirection.Row;
        legend.style.justifyContent = Justify.Center;
        legend.style.marginTop = 10;
        container.Add(legend);

        legend.Add(MakeLegendItem("Disponible (hacia arriba)", Amber));
        legend.Add(MakeLegendItem("Nodo Actual", Cyan));
        legend.Add(MakeLegendItem("Completado (bloqueado)", Green));
        legend.Add(MakeLegendItem("Inaccesible", LockedBorder));
    }

    void PaintMapEdges(MeshGenerationContext mgc)
    {
        if (mapCanvas == null) return;
        float w = mapCanvas.resolvedStyle.width;
        float h = mapCanvas.resolvedStyle.height;
        if (w <= 1f || h <= 1f) return;

        var painter = mgc.painter2D;

        for (int i = 0; i < cachedEdges.Count; i++)
        {
            var (from, to) = cachedEdges[i];
            Vector2 p1 = new(
                Mathf.Lerp(0.10f, 0.90f, Mathf.Clamp01(from.NormalizedPosition.x)) * w,
                Mathf.Lerp(0.90f, 0.10f, Mathf.Clamp01(from.NormalizedPosition.y)) * h);
            Vector2 p2 = new(
                Mathf.Lerp(0.10f, 0.90f, Mathf.Clamp01(to.NormalizedPosition.x)) * w,
                Mathf.Lerp(0.90f, 0.10f, Mathf.Clamp01(to.NormalizedPosition.y)) * h);

            bool isAvailableEdge = Session.CurrentNode == from && Session.CanTravelTo(to.NodeId);
            bool isTraversedEdge = Session.IsNodeVisited(from.NodeId) && Session.IsNodeVisited(to.NodeId);

            painter.lineWidth = isAvailableEdge ? 3.5f : (isTraversedEdge ? 3f : 1.8f);
            painter.strokeColor = isAvailableEdge ? Amber : (isTraversedEdge ? Green : new Color(0.24f, 0.34f, 0.45f, 0.7f));
            painter.BeginPath();
            painter.MoveTo(p1);
            painter.LineTo(p2);
            painter.Stroke();
        }
    }

    VisualElement CreateMapNodeWidget(Cap1NodeDefinition node)
    {
        bool isCurrent = Session.CurrentNodeId == node.NodeId;
        bool isCompleted = Session.IsNodeCompleted(node.NodeId);
        bool isAvailable = Session.CanTravelTo(node.NodeId);

        const float nodeW = 176f;
        const float nodeH = 56f;

        var btn = new Button(() =>
        {
            if (!Session.TravelTo(node.NodeId))
                return;

            if (!RunManager.TryLoadCurrentNodeScene())
            {
                currentScreen = ScreenMode.NodeView;
                Render();
            }
        });

        btn.SetEnabled(isAvailable);
        btn.style.position = Position.Absolute;
        btn.style.width = nodeW;
        btn.style.height = nodeH;
        // Posicionamiento responsivo usando porcentajes + translate de -50%
        float leftPct = Mathf.Lerp(10f, 90f, Mathf.Clamp01(node.NormalizedPosition.x));
        float topPct = Mathf.Lerp(90f, 10f, Mathf.Clamp01(node.NormalizedPosition.y));
        btn.style.left = Length.Percent(leftPct);
        btn.style.top = Length.Percent(topPct);
        btn.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

        btn.style.flexDirection = FlexDirection.Column;
        btn.style.justifyContent = Justify.Center;
        btn.style.alignItems = Align.Center;
        btn.style.paddingLeft = 8;
        btn.style.paddingRight = 8;
        btn.style.paddingTop = 4;
        btn.style.paddingBottom = 4;
        btn.style.borderTopLeftRadius = 6;
        btn.style.borderTopRightRadius = 6;
        btn.style.borderBottomLeftRadius = 6;
        btn.style.borderBottomRightRadius = 6;

        Color border = isAvailable ? Amber : (isCurrent ? Cyan : (isCompleted ? Green : LockedBorder));
        Color bg = isAvailable ? new Color(0.14f, 0.13f, 0.08f, 1f) :
                   isCurrent ? new Color(0.08f, 0.18f, 0.24f, 1f) :
                   isCompleted ? new Color(0.06f, 0.14f, 0.11f, 0.85f) :
                   new Color(0.06f, 0.08f, 0.12f, 0.75f);

        btn.style.backgroundColor = bg;
        btn.style.borderTopWidth = 2;
        btn.style.borderRightWidth = 2;
        btn.style.borderBottomWidth = 2;
        btn.style.borderLeftWidth = 2;
        btn.style.borderTopColor = border;
        btn.style.borderRightColor = border;
        btn.style.borderBottomColor = border;
        btn.style.borderLeftColor = border;
        btn.style.opacity = (isAvailable || isCurrent || isCompleted) ? 1f : 0.52f;

        string prefix = isCompleted ? "✓ " : (isCurrent ? "● " : (isAvailable ? "▶ " : ""));
        var nameLbl = MakeLabel(prefix + node.DisplayName, 14, isAvailable ? Amber : Ink, true);
        nameLbl.style.marginBottom = 2;
        btn.Add(nameLbl);

        var typeLbl = MakeLabel(ShortTypeLabel(node.NodeType), 10, isCurrent ? Cyan : Muted, false);
        btn.Add(typeLbl);

        return btn;
    }

    void RenderNodeView()
    {
        var node = Session.CurrentNode;
        if (node == null)
        {
            currentScreen = ScreenMode.Map;
            Render();
            return;
        }

        var panel = MakeCard(720);
        panel.style.borderTopWidth = 3;
        panel.style.borderTopColor = Amber;

        panel.Add(MakeLabel(node.TypeBadgeText, 12, Amber, true));
        var heading = MakeLabel(node.DisplayName, 30, Ink, true);
        heading.style.marginTop = 4;
        heading.style.marginBottom = 8;
        panel.Add(heading);

        var desc = MakeLabel(
            string.IsNullOrWhiteSpace(node.Description)
                ? "Vista de simulación de Fase 1. En las siguientes fases aquí se cargará el nivel jugable correspondiente."
                : node.Description,
            15, Muted, false);
        desc.style.whiteSpace = WhiteSpace.Normal;
        desc.style.marginBottom = 18;
        panel.Add(desc);

        // Panel de simulación de estado para validar Fase 1
        var simBox = new VisualElement();
        simBox.style.backgroundColor = new Color(0.04f, 0.07f, 0.12f, 1f);
        simBox.style.paddingLeft = 14;
        simBox.style.paddingRight = 14;
        simBox.style.paddingTop = 12;
        simBox.style.paddingBottom = 12;
        simBox.style.borderTopLeftRadius = 6;
        simBox.style.borderTopRightRadius = 6;
        simBox.style.borderBottomLeftRadius = 6;
        simBox.style.borderBottomRightRadius = 6;
        simBox.style.marginBottom = 20;
        panel.Add(simBox);

        var simTitle = MakeLabel("SIMULACIÓN DE ESTADO (VALIDACIÓN FASE 1)", 12, Cyan, true);
        simTitle.style.marginBottom = 8;
        simBox.Add(simTitle);

        var simRow1 = new VisualElement();
        simRow1.style.flexDirection = FlexDirection.Row;
        simRow1.style.flexWrap = Wrap.Wrap;
        simBox.Add(simRow1);

        simRow1.Add(MakeSmallActionBtn("-25 Combustible", () => Session.ConsumeFuel(25f, true)));
        simRow1.Add(MakeSmallActionBtn("+25 Combustible", () => Session.AddFuel(25f)));
        simRow1.Add(MakeSmallActionBtn("-35 Vida Bel", () => Session.DamageBel(35f)));
        simRow1.Add(MakeSmallActionBtn("-40 Daño Nave", () => Session.DamageShip(40f)));
        simRow1.Add(MakeSmallActionBtn("+50 CR", () => Session.AddCredits(50)));
        simRow1.Add(MakeSmallActionBtn("+1 Chatarra", () => Session.AddResource("Chatarra", 1)));

        var simRow2 = new VisualElement();
        simRow2.style.flexDirection = FlexDirection.Row;
        simRow2.style.marginTop = 8;
        simBox.Add(simRow2);

        var killBelBtn = MakeSmallActionBtn("Forzar Game Over (Bel)", () => Session.DamageBel(9999f));
        killBelBtn.style.borderTopColor = Red;
        killBelBtn.style.borderRightColor = Red;
        killBelBtn.style.borderBottomColor = Red;
        killBelBtn.style.borderLeftColor = Red;
        simRow2.Add(killBelBtn);

        var killShipBtn = MakeSmallActionBtn("Forzar Game Over (Nave)", () => Session.DamageShip(9999f));
        killShipBtn.style.borderTopColor = Red;
        killShipBtn.style.borderRightColor = Red;
        killShipBtn.style.borderBottomColor = Red;
        killShipBtn.style.borderLeftColor = Red;
        simRow2.Add(killShipBtn);

        // Botones principales de flujo
        var footer = new VisualElement();
        footer.style.flexDirection = FlexDirection.Row;
        footer.style.justifyContent = Justify.SpaceBetween;
        panel.Add(footer);

        var peekMapBtn = MakeButton("Ver Mapa (sin completar)", LockedBorder, Ink, () =>
        {
            currentScreen = ScreenMode.Map;
            Render();
        });
        footer.Add(peekMapBtn);

        string completeLabel = node.NodeType == Cap1NodeType.FinalBoss
            ? "Derrotar Jefe y Obtener Motor Mejorado"
            : "Completar Nodo y Abrir Mapa  ✓";

        var completeBtn = MakeButton(completeLabel, Green, BgDark, () =>
        {
            Session.CompleteCurrentNode();
            if (!Session.IsChapterCompleted && !Session.IsGameOver)
            {
                currentScreen = ScreenMode.Map;
                Render();
            }
        });
        completeBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        completeBtn.style.paddingLeft = 18;
        completeBtn.style.paddingRight = 18;
        footer.Add(completeBtn);

        contentHost.Add(panel);
    }

    void RenderGameOver()
    {
        var panel = MakeCard(580);
        panel.style.borderTopWidth = 3;
        panel.style.borderTopColor = Red;
        panel.style.alignItems = Align.Center;

        panel.Add(MakeLabel("EXPEDICIÓN FALLIDA", 13, Red, true));
        var heading = MakeLabel("GAME OVER", 42, Red, true);
        heading.style.marginTop = 4;
        heading.style.marginBottom = 10;
        panel.Add(heading);

        var reason = MakeLabel(Session.GameOverReason, 17, Ink, false);
        reason.style.marginBottom = 14;
        panel.Add(reason);

        var summary = MakeLabel(
            $"Nodos completados en esta run: {Session.CompletedNodesCount}  ·  Créditos acumulados: {Session.Credits} CR",
            14, Muted, false);
        summary.style.marginBottom = 24;
        panel.Add(summary);

        var restartBtn = MakeButton("Iniciar Nueva Run (Taller de Bel)", Cyan, BgDark, () =>
        {
            RunManager.StartNewRun(mapGraph);
            currentScreen = ScreenMode.TallerDeBel;
            Render();
        });
        restartBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        restartBtn.style.paddingLeft = 24;
        restartBtn.style.paddingRight = 24;
        restartBtn.style.paddingTop = 12;
        restartBtn.style.paddingBottom = 12;
        panel.Add(restartBtn);

        contentHost.Add(panel);
    }

    void RenderChapterComplete()
    {
        var panel = MakeCard(620);
        panel.style.borderTopWidth = 3;
        panel.style.borderTopColor = Green;
        panel.style.alignItems = Align.Center;

        panel.Add(MakeLabel("MOTOR MEJORADO RECUPERADO", 13, Green, true));
        var heading = MakeLabel("CAPÍTULO I COMPLETADO", 34, Ink, true);
        heading.style.marginTop = 4;
        heading.style.marginBottom = 10;
        panel.Add(heading);

        var desc = MakeLabel(
            "Bel ha superado las órbitas bajas y recuperado el motor mejorado para saltar hacia órbitas más lejanas (Capítulo II).",
            15, Muted, false);
        desc.style.whiteSpace = WhiteSpace.Normal;
        desc.style.unityTextAlign = TextAnchor.MiddleCenter;
        desc.style.marginBottom = 22;
        panel.Add(desc);

        var restartBtn = MakeButton("Iniciar Nueva Run", Cyan, BgDark, () =>
        {
            RunManager.StartNewRun(mapGraph);
            currentScreen = ScreenMode.TallerDeBel;
            Render();
        });
        restartBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        restartBtn.style.paddingLeft = 24;
        restartBtn.style.paddingRight = 24;
        restartBtn.style.paddingTop = 12;
        restartBtn.style.paddingBottom = 12;
        panel.Add(restartBtn);

        contentHost.Add(panel);
    }

    static string ShortTypeLabel(Cap1NodeType type) => type switch
    {
        Cap1NodeType.StoryStart => "INICIO",
        Cap1NodeType.ShipFlight => "VUELO A → B",
        Cap1NodeType.GroundScavenge => "RECOLECCIÓN",
        Cap1NodeType.GroundCombatWaves => "OLEADAS",
        Cap1NodeType.SafeMerchant => "MERCADER",
        Cap1NodeType.SafeWorkshop => "TALLER",
        Cap1NodeType.FinalBoss => "JEFE FINAL",
        _ => "NODO"
    };

    static VisualElement MakeCard(float maxWidth)
    {
        var el = new VisualElement();
        el.style.width = Length.Percent(92);
        el.style.maxWidth = maxWidth;
        el.style.backgroundColor = CardBg;
        el.style.paddingLeft = 28;
        el.style.paddingRight = 28;
        el.style.paddingTop = 24;
        el.style.paddingBottom = 24;
        el.style.borderTopLeftRadius = 8;
        el.style.borderTopRightRadius = 8;
        el.style.borderBottomLeftRadius = 8;
        el.style.borderBottomRightRadius = 8;
        return el;
    }

    static Label MakeLabel(string text, int size, Color color, bool bold)
    {
        var lbl = new Label(text);
        lbl.style.fontSize = size;
        lbl.style.color = color;
        lbl.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        return lbl;
    }

    static VisualElement MakeStatPill(string label, string value, Color valueColor)
    {
        var box = new VisualElement();
        box.style.flexDirection = FlexDirection.Column;
        box.style.marginLeft = 14;
        box.style.paddingLeft = 10;
        box.style.paddingRight = 10;
        box.style.paddingTop = 4;
        box.style.paddingBottom = 4;
        box.style.backgroundColor = new Color(0.03f, 0.06f, 0.10f, 0.9f);
        box.style.borderTopLeftRadius = 4;
        box.style.borderTopRightRadius = 4;
        box.style.borderBottomLeftRadius = 4;
        box.style.borderBottomRightRadius = 4;

        box.Add(MakeLabel(label, 10, Muted, true));
        box.Add(MakeLabel(value, 14, valueColor, true));
        return box;
    }

    static Button MakeButton(string text, Color bg, Color fg, Action onClick)
    {
        var btn = new Button(onClick) { text = text };
        btn.style.backgroundColor = bg;
        btn.style.color = fg;
        btn.style.fontSize = 14;
        btn.style.paddingLeft = 16;
        btn.style.paddingRight = 16;
        btn.style.paddingTop = 10;
        btn.style.paddingBottom = 10;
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

    static Button MakeSmallActionBtn(string text, Action onClick)
    {
        var btn = new Button(onClick) { text = text };
        btn.style.backgroundColor = CardBg;
        btn.style.color = Ink;
        btn.style.fontSize = 12;
        btn.style.marginRight = 8;
        btn.style.marginBottom = 6;
        btn.style.paddingLeft = 10;
        btn.style.paddingRight = 10;
        btn.style.paddingTop = 6;
        btn.style.paddingBottom = 6;
        btn.style.borderTopWidth = 1;
        btn.style.borderRightWidth = 1;
        btn.style.borderBottomWidth = 1;
        btn.style.borderLeftWidth = 1;
        btn.style.borderTopColor = LockedBorder;
        btn.style.borderRightColor = LockedBorder;
        btn.style.borderBottomColor = LockedBorder;
        btn.style.borderLeftColor = LockedBorder;
        btn.style.borderTopLeftRadius = 4;
        btn.style.borderTopRightRadius = 4;
        btn.style.borderBottomLeftRadius = 4;
        btn.style.borderBottomRightRadius = 4;
        return btn;
    }

    static VisualElement MakeLegendItem(string text, Color color)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginLeft = 14;
        row.style.marginRight = 14;

        var dot = new VisualElement();
        dot.style.width = 12;
        dot.style.height = 12;
        dot.style.backgroundColor = color;
        dot.style.borderTopLeftRadius = 3;
        dot.style.borderTopRightRadius = 3;
        dot.style.borderBottomLeftRadius = 3;
        dot.style.borderBottomRightRadius = 3;
        dot.style.marginRight = 6;
        row.Add(dot);

        row.Add(MakeLabel(text, 12, Muted, false));
        return row;
    }
}
