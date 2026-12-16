using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Controla las zonas seguras a pie del Capítulo I (Mercader y Taller):
/// cámara, HUD minimalista, interfaz de comercio (compra/venta) e interfaz de taller (reparación y mejoras).
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class Cap1SafeZoneController : MonoBehaviour
{
    readonly struct TradeItemSpec
    {
        public readonly string Id;
        public readonly string Label;
        public readonly int BuyPrice;
        public readonly int SellPrice;

        public TradeItemSpec(string id, string label, int buyPrice, int sellPrice)
        {
            Id = id;
            Label = label;
            BuyPrice = buyPrice;
            SellPrice = sellPrice;
        }
    }

    static readonly TradeItemSpec[] TradeItems =
    {
        new("scrap", "Chatarra", 15, 8),
        new("electronics", "Componente tecnológico", 38, 22),
        new("crystal", "Cristal alienígena", 0, 45),
        new("medkit", "Botiquín de campo", 22, 12),
        new("repair", "Kit de reparación", 26, 16)
    };

    static readonly Color BgPanel = new(0.045f, 0.08f, 0.13f, 0.96f);
    static readonly Color RowBg = new(0.075f, 0.12f, 0.19f, 0.95f);
    static readonly Color Cyan = new(0.24f, 0.82f, 0.96f, 1f);
    static readonly Color Amber = new(0.98f, 0.72f, 0.25f, 1f);
    static readonly Color Green = new(0.28f, 0.85f, 0.55f, 1f);
    static readonly Color Red = new(0.95f, 0.32f, 0.32f, 1f);
    static readonly Color Ink = new(0.92f, 0.96f, 1f, 1f);
    static readonly Color Muted = new(0.58f, 0.68f, 0.78f, 1f);
    static readonly Color DisabledBtn = new(0.18f, 0.23f, 0.30f, 1f);

    [SerializeField] Cap1MapGraph fallbackMapGraph;
    [SerializeField] Cap1GroundPlayerController player;
    [SerializeField] Cap1GroundExtractionPoint extractionPoint;
    [SerializeField] Cap1SafeStationInteractable station;
    [SerializeField] Transform cameraTransform;
    [SerializeField] Vector3 cameraOffset = new(0f, 13.5f, -10.5f);

    UIDocument uiDocument;
    VisualElement root;
    Label belHpLabel;
    Label hullLabel;
    Label fuelLabel;
    Label creditsLabel;
    Label feedbackLabel;
    Label promptLabel;
    VisualElement modalHost;

    Cap1SafeStationInteractable activeStation;
    bool nearExtraction;
    bool modalOpen;
    bool extracted;
    string lastFeedback = string.Empty;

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
        if (station == null) station = FindAnyObjectByType<Cap1SafeStationInteractable>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        if (station != null)
        {
            station.OnInteractRequested += OpenStationModal;
            station.OnProximityChanged += HandleStationProximity;
        }
        if (extractionPoint != null)
        {
            extractionPoint.OnExtracted += HandleExtracted;
            extractionPoint.OnPlayerProximityChanged += HandleExtractionProximity;
        }

        Session.OnStateChanged += RefreshAll;
        BuildHud();
        RefreshAll();
    }

    void OnDisable()
    {
        if (station != null)
        {
            station.OnInteractRequested -= OpenStationModal;
            station.OnProximityChanged -= HandleStationProximity;
        }
        if (extractionPoint != null)
        {
            extractionPoint.OnExtracted -= HandleExtracted;
            extractionPoint.OnPlayerProximityChanged -= HandleExtractionProximity;
        }
        if (Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.OnStateChanged -= RefreshAll;
    }

    void Update()
    {
        if (!modalOpen || extracted) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            CloseModal();
    }

    void LateUpdate()
    {
        if (player != null && cameraTransform != null)
        {
            Vector3 target = player.transform.position + cameraOffset;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, target, Time.deltaTime * 8f);
            cameraTransform.LookAt(player.transform.position + Vector3.up * 0.9f);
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

        // Esquinas superiores
        var topBar = new VisualElement();
        topBar.style.flexDirection = FlexDirection.Row;
        topBar.style.justifyContent = Justify.SpaceBetween;
        topBar.style.alignItems = Align.FlexStart;
        topBar.pickingMode = PickingMode.Ignore;
        root.Add(topBar);

        var leftCard = new VisualElement();
        leftCard.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.78f);
        leftCard.style.borderLeftWidth = 2;
        leftCard.style.borderLeftColor = Green;
        leftCard.style.paddingLeft = 12;
        leftCard.style.paddingRight = 16;
        leftCard.style.paddingTop = 8;
        leftCard.style.paddingBottom = 8;
        leftCard.style.borderTopRightRadius = 4;
        leftCard.style.borderBottomRightRadius = 4;
        topBar.Add(leftCard);

        string title = Session.CurrentNode != null ? Session.CurrentNode.DisplayName : "Zona Segura";
        leftCard.Add(MakeLabel(title.ToUpperInvariant(), 13, Ink, true));
        string sub = station != null && station.StationKind == Cap1StationKind.MerchantNpc
            ? "ZONA SEGURA · Habla con el comerciante [E] o regresa a la nave [E]"
            : "ZONA SEGURA · Usa la estación del taller [E] o regresa a la nave [E]";
        leftCard.Add(MakeLabel(sub, 11, Green, true));

        var stats = new VisualElement();
        stats.style.flexDirection = FlexDirection.Row;
        stats.style.backgroundColor = new Color(0.035f, 0.07f, 0.12f, 0.78f);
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
        hullLabel = AddStat(stats, "NAVE");
        fuelLabel = AddStat(stats, "COMB");
        creditsLabel = AddStat(stats, "CR");

        // Centro: modal + prompt
        var center = new VisualElement();
        center.style.flexGrow = 1;
        center.style.alignItems = Align.Center;
        center.style.justifyContent = Justify.Center;
        center.pickingMode = PickingMode.Ignore;
        root.Add(center);

        modalHost = new VisualElement();
        modalHost.style.alignItems = Align.Center;
        modalHost.style.justifyContent = Justify.Center;
        modalHost.pickingMode = PickingMode.Ignore;
        center.Add(modalHost);

        promptLabel = MakeLabel("", 13, Amber, true);
        promptLabel.style.backgroundColor = new Color(0.04f, 0.08f, 0.13f, 0.88f);
        promptLabel.style.paddingLeft = 14;
        promptLabel.style.paddingRight = 14;
        promptLabel.style.paddingTop = 6;
        promptLabel.style.paddingBottom = 6;
        promptLabel.style.borderTopLeftRadius = 4;
        promptLabel.style.borderTopRightRadius = 4;
        promptLabel.style.borderBottomLeftRadius = 4;
        promptLabel.style.borderBottomRightRadius = 4;
        promptLabel.style.marginBottom = 8;
        promptLabel.style.alignSelf = Align.Center;
        promptLabel.style.display = DisplayStyle.None;
        root.Add(promptLabel);

        var footer = new VisualElement();
        footer.style.alignSelf = Align.Center;
        footer.style.opacity = 0.65f;
        footer.Add(MakeLabel("WASD   MOVER     E   INTERACTUAR / EXTRAER     ESC   CERRAR MENÚ", 11, Muted, false));
        root.Add(footer);
    }

    void RefreshAll()
    {
        if (belHpLabel == null) return;
        belHpLabel.text = $"{Session.BelHealth:0}/{Session.MaxBelHealth:0}";
        belHpLabel.style.color = Session.BelHealth <= 30f ? Red : Green;

        hullLabel.text = $"{Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0} (+{Session.ShipShield:0})";
        hullLabel.style.color = Session.ShipIntegrity <= 30f ? Red : Cyan;

        fuelLabel.text = $"{Session.Fuel:0}/{Session.MaxFuel:0}";
        fuelLabel.style.color = Session.Fuel <= 25f ? Red : Amber;

        creditsLabel.text = $"{Session.Credits} CR";
        creditsLabel.style.color = Amber;

        if (modalOpen && !extracted)
            RenderStationModal();
    }

    void HandleStationProximity(bool inside, Cap1SafeStationInteractable target)
    {
        activeStation = inside ? target : null;
        UpdatePrompt();
    }

    void HandleExtractionProximity(bool inside)
    {
        nearExtraction = inside;
        UpdatePrompt();
    }

    void UpdatePrompt()
    {
        if (promptLabel == null) return;
        if (modalOpen || extracted)
        {
            promptLabel.style.display = DisplayStyle.None;
            return;
        }

        if (activeStation != null)
        {
            string label = activeStation.StationKind == Cap1StationKind.MerchantNpc
                ? $"Pulsa [E] para comerciar con {activeStation.OverheadTag}"
                : $"Pulsa [E] para abrir {activeStation.OverheadTag}";
            promptLabel.text = label;
            promptLabel.style.color = Amber;
            promptLabel.style.display = DisplayStyle.Flex;
        }
        else if (nearExtraction)
        {
            promptLabel.text = "Pulsa [E] para abordar la nave y volver al mapa";
            promptLabel.style.color = Green;
            promptLabel.style.display = DisplayStyle.Flex;
        }
        else
        {
            promptLabel.style.display = DisplayStyle.None;
        }
    }

    void OpenStationModal(Cap1SafeStationInteractable target)
    {
        if (extracted) return;
        activeStation = target;
        modalOpen = true;
        lastFeedback = string.Empty;
        target.SetModalOpen(true);
        if (player != null) player.SetControlsEnabled(false);
        UpdatePrompt();
        RenderStationModal();
    }

    void CloseModal()
    {
        modalOpen = false;
        if (station != null) station.SetModalOpen(false);
        if (player != null) player.SetControlsEnabled(true);
        modalHost.Clear();
        modalHost.pickingMode = PickingMode.Ignore;
        UpdatePrompt();
    }

    void RenderStationModal()
    {
        modalHost.Clear();
        modalHost.pickingMode = PickingMode.Position;

        bool isMerchant = (activeStation != null ? activeStation.StationKind : Cap1StationKind.MerchantNpc) == Cap1StationKind.MerchantNpc;
        var card = new VisualElement();
        card.style.width = 760;
        card.style.backgroundColor = BgPanel;
        card.style.borderTopWidth = 3;
        card.style.borderTopColor = isMerchant ? Amber : Cyan;
        card.style.paddingLeft = 24;
        card.style.paddingRight = 24;
        card.style.paddingTop = 20;
        card.style.paddingBottom = 20;
        card.style.borderTopLeftRadius = 8;
        card.style.borderTopRightRadius = 8;
        card.style.borderBottomLeftRadius = 8;
        card.style.borderBottomRightRadius = 8;
        modalHost.Add(card);

        // Header
        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 12;
        card.Add(header);

        var titleCol = new VisualElement();
        titleCol.Add(MakeLabel(isMerchant ? "PUESTO COMERCIAL" : "ESTACIÓN DE TALLER", 11, isMerchant ? Amber : Cyan, true));
        titleCol.Add(MakeLabel(activeStation != null ? activeStation.OverheadTag : "Terminal", 24, Ink, true));
        header.Add(titleCol);

        var closeBtn = MakeButton("Cerrar [ESC]", DisabledBtn, Ink, CloseModal);
        header.Add(closeBtn);

        if (isMerchant)
            BuildMerchantContent(card);
        else
            BuildWorkshopContent(card);

        // Feedback bar
        feedbackLabel = MakeLabel(string.IsNullOrEmpty(lastFeedback) ? "Selecciona una operación." : lastFeedback, 13,
            string.IsNullOrEmpty(lastFeedback) ? Muted : Green, false);
        feedbackLabel.style.marginTop = 10;
        card.Add(feedbackLabel);
    }

    void BuildMerchantContent(VisualElement card)
    {
        var cols = new VisualElement();
        cols.style.flexDirection = FlexDirection.Row;
        cols.style.justifyContent = Justify.SpaceBetween;
        card.Add(cols);

        // Columna izquierda: VENDER
        var sellCol = new VisualElement();
        sellCol.style.width = Length.Percent(48.5f);
        cols.Add(sellCol);

        var sellHeader = MakeLabel("VENDER BOTÍN RECOLECTADO", 12, Amber, true);
        sellHeader.style.marginBottom = 8;
        sellCol.Add(sellHeader);

        for (int i = 0; i < TradeItems.Length; i++)
        {
            var item = TradeItems[i];
            if (item.SellPrice <= 0) continue;

            int owned = GetInventoryCount(item);
            var row = MakeRow();
            sellCol.Add(row);

            var info = new VisualElement();
            info.Add(MakeLabel($"{item.Label} (x{owned})", 13, Ink, true));
            info.Add(MakeLabel($"Venta: +{item.SellPrice} CR c/u", 11, Muted, false));
            row.Add(info);

            var btns = new VisualElement();
            btns.style.flexDirection = FlexDirection.Row;
            row.Add(btns);

            var sellOne = MakeSmallButton("+1", owned > 0, Amber, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
            {
                if (ConsumeInventoryItem(item, 1))
                {
                    Session.AddCredits(item.SellPrice);
                    lastFeedback = $"Vendido 1x {item.Label} (+{item.SellPrice} CR)";
                    RefreshAll();
                }
            });
            btns.Add(sellOne);

            var sellAll = MakeSmallButton("Todo", owned > 0, DisabledBtn, Ink, () =>
            {
                int count = GetInventoryCount(item);
                if (count > 0 && ConsumeInventoryItem(item, count))
                {
                    int total = count * item.SellPrice;
                    Session.AddCredits(total);
                    lastFeedback = $"Vendido {count}x {item.Label} (+{total} CR)";
                    RefreshAll();
                }
            });
            sellAll.style.marginLeft = 6;
            btns.Add(sellAll);
        }

        // Columna derecha: COMPRAR
        var buyCol = new VisualElement();
        buyCol.style.width = Length.Percent(48.5f);
        cols.Add(buyCol);

        var buyHeader = MakeLabel("COMPRAR SUMINISTROS", 12, Cyan, true);
        buyHeader.style.marginBottom = 8;
        buyCol.Add(buyHeader);

        // Combustible directo al tanque
        {
            float missingFuel = Mathf.Max(0f, Session.MaxFuel - Session.Fuel);
            bool canBuyFuel = Session.Credits >= 25 && missingFuel > 0.5f;
            var row = MakeRow();
            buyCol.Add(row);

            var info = new VisualElement();
            info.Add(MakeLabel("Combustible refinado (+25)", 13, Ink, true));
            info.Add(MakeLabel($"Tanque: {Session.Fuel:0}/{Session.MaxFuel:0} · 25 CR", 11, Muted, false));
            row.Add(info);

            row.Add(MakeSmallButton("25 CR", canBuyFuel, Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
            {
                if (Session.TrySpendCredits(25))
                {
                    Session.AddFuel(25f);
                    lastFeedback = "Combustible recargado (+25) · -25 CR";
                    RefreshAll();
                }
            }));
        }

        for (int i = 0; i < TradeItems.Length; i++)
        {
            var item = TradeItems[i];
            if (item.BuyPrice <= 0) continue;

            bool canBuy = Session.Credits >= item.BuyPrice;
            var row = MakeRow();
            buyCol.Add(row);

            var info = new VisualElement();
            info.Add(MakeLabel($"{item.Label} (+1)", 13, Ink, true));
            info.Add(MakeLabel($"En mochila: {GetInventoryCount(item)} · {item.BuyPrice} CR", 11, Muted, false));
            row.Add(info);

            row.Add(MakeSmallButton($"{item.BuyPrice} CR", canBuy, Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
            {
                if (Session.TrySpendCredits(item.BuyPrice))
                {
                    Session.AddResource(item.Id, 1);
                    lastFeedback = $"Comprado 1x {item.Label} · -{item.BuyPrice} CR";
                    RefreshAll();
                }
            }));
        }
    }

    void BuildWorkshopContent(VisualElement card)
    {
        var cols = new VisualElement();
        cols.style.flexDirection = FlexDirection.Row;
        cols.style.justifyContent = Justify.SpaceBetween;
        card.Add(cols);

        // Columna izquierda: REPARACIÓN Y REPOSTAJE
        var serviceCol = new VisualElement();
        serviceCol.style.width = Length.Percent(48.5f);
        cols.Add(serviceCol);

        var servHeader = MakeLabel("SERVICIOS DE NAVE Y BEL", 12, Green, true);
        servHeader.style.marginBottom = 8;
        serviceCol.Add(servHeader);

        AddServiceRow(serviceCol, "Reparar Casco (+30 Nave)", $"Actual: {Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0}",
            25, Session.ShipIntegrity < Session.MaxShipIntegrity - 0.5f, () =>
            {
                if (Session.TrySpendCredits(25))
                {
                    Session.RepairShip(30f);
                    lastFeedback = "Casco reparado (+30 Integridad) · -25 CR";
                    RefreshAll();
                }
            });

        int repairKits = Session.GetResourceCount("repair") + Session.GetResourceCount("Kit de reparación");
        AddCustomRow(serviceCol, "Usar Kit de reparación (+35)", $"Disponibles: {repairKits}", "Usar Kit",
            repairKits > 0 && Session.ShipIntegrity < Session.MaxShipIntegrity - 0.5f, Green, () =>
            {
                if (Session.TryConsumeResource("repair", 1) || Session.TryConsumeResource("Kit de reparación", 1))
                {
                    Session.RepairShip(35f);
                    lastFeedback = "Kit de reparación aplicado (+35 Integridad)";
                    RefreshAll();
                }
            });

        AddServiceRow(serviceCol, "Recargar Escudo (+40)", $"Actual: {Session.ShipShield:0}/{Session.MaxShipShield:0}",
            20, Session.ShipShield < Session.MaxShipShield - 0.5f, () =>
            {
                if (Session.TrySpendCredits(20))
                {
                    Session.RechargeShield(40f);
                    lastFeedback = "Escudos recargados (+40) · -20 CR";
                    RefreshAll();
                }
            });

        AddServiceRow(serviceCol, "Repostar Combustible (+30)", $"Actual: {Session.Fuel:0}/{Session.MaxFuel:0}",
            25, Session.Fuel < Session.MaxFuel - 0.5f, () =>
            {
                if (Session.TrySpendCredits(25))
                {
                    Session.AddFuel(30f);
                    lastFeedback = "Tanque repostado (+30 Combustible) · -25 CR";
                    RefreshAll();
                }
            });

        AddServiceRow(serviceCol, "Curación Médica Bel (+40)", $"Actual: {Session.BelHealth:0}/{Session.MaxBelHealth:0}",
            20, Session.BelHealth < Session.MaxBelHealth - 0.5f, () =>
            {
                if (Session.TrySpendCredits(20))
                {
                    Session.HealBel(40f);
                    lastFeedback = "Bel curada (+40 Salud) · -20 CR";
                    RefreshAll();
                }
            });

        // Columna derecha: MEJORAS DE ESTADÍSTICAS
        var upgCol = new VisualElement();
        upgCol.style.width = Length.Percent(48.5f);
        cols.Add(upgCol);

        var upgHeader = MakeLabel("MEJORAS DE ESTADÍSTICAS (NV MÁX 4)", 12, Cyan, true);
        upgHeader.style.marginBottom = 8;
        upgCol.Add(upgHeader);

        var u = Session.Upgrades;
        AddUpgradeRow(upgCol, "Tanque de Combustible", $"+25 Máx. ({u.FuelTankLevel}/4)", u.FuelTankLevel, 45 + u.FuelTankLevel * 20, () =>
        {
            int cost = 45 + u.FuelTankLevel * 20;
            if (u.FuelTankLevel < 4 && Session.TrySpendCredits(cost))
            {
                u.FuelTankLevel++;
                Session.AddFuel(25f);
                lastFeedback = $"Tanque mejorado a Nv {u.FuelTankLevel} (+25 Máx. Combustible)";
                RefreshAll();
            }
        });

        AddUpgradeRow(upgCol, "Blindaje de Casco", $"+25 Integridad Máx. ({u.HullArmorLevel}/4)", u.HullArmorLevel, 50 + u.HullArmorLevel * 25, () =>
        {
            int cost = 50 + u.HullArmorLevel * 25;
            if (u.HullArmorLevel < 4 && Session.TrySpendCredits(cost))
            {
                u.HullArmorLevel++;
                Session.RepairShip(25f);
                lastFeedback = $"Blindaje mejorado a Nv {u.HullArmorLevel} (+25 Integridad Máx.)";
                RefreshAll();
            }
        });

        AddUpgradeRow(upgCol, "Eficiencia Propulsores", $"-10% Consumo ({u.ThrusterEfficiencyLevel}/4)", u.ThrusterEfficiencyLevel, 55 + u.ThrusterEfficiencyLevel * 25, () =>
        {
            int cost = 55 + u.ThrusterEfficiencyLevel * 25;
            if (u.ThrusterEfficiencyLevel < 4 && Session.TrySpendCredits(cost))
            {
                u.ThrusterEfficiencyLevel++;
                lastFeedback = $"Propulsores mejorados a Nv {u.ThrusterEfficiencyLevel}";
                RefreshAll();
            }
        });

        AddUpgradeRow(upgCol, "Vitalidad de Bel", $"+20 Salud Máx. ({u.BelVitalityLevel}/4)", u.BelVitalityLevel, 45 + u.BelVitalityLevel * 20, () =>
        {
            int cost = 45 + u.BelVitalityLevel * 20;
            if (u.BelVitalityLevel < 4 && Session.TrySpendCredits(cost))
            {
                u.BelVitalityLevel++;
                Session.HealBel(20f);
                lastFeedback = $"Vitalidad de Bel mejorada a Nv {u.BelVitalityLevel}";
                RefreshAll();
            }
        });

        AddUpgradeRow(upgCol, "Potencia de Armamento", $"+15% Daño ({u.WeaponDamageLevel}/4)", u.WeaponDamageLevel, 60 + u.WeaponDamageLevel * 30, () =>
        {
            int cost = 60 + u.WeaponDamageLevel * 30;
            if (u.WeaponDamageLevel < 4 && Session.TrySpendCredits(cost))
            {
                u.WeaponDamageLevel++;
                lastFeedback = $"Armamento mejorado a Nv {u.WeaponDamageLevel} (+15% Daño)";
                RefreshAll();
            }
        });
    }

    void AddServiceRow(VisualElement parent, string title, string sub, int cost, bool needed, Action onClick)
    {
        AddCustomRow(parent, title, sub, $"{cost} CR", needed && Session.Credits >= cost, Cyan, onClick);
    }

    void AddUpgradeRow(VisualElement parent, string title, string sub, int level, int cost, Action onClick)
    {
        bool maxed = level >= 4;
        string btnLabel = maxed ? "MÁX" : $"{cost} CR";
        AddCustomRow(parent, title, sub, btnLabel, !maxed && Session.Credits >= cost, Amber, onClick);
    }

    void AddCustomRow(VisualElement parent, string title, string sub, string btnText, bool enabled, Color btnColor, Action onClick)
    {
        var row = MakeRow();
        parent.Add(row);

        var info = new VisualElement();
        info.Add(MakeLabel(title, 13, Ink, true));
        info.Add(MakeLabel(sub, 11, Muted, false));
        row.Add(info);

        row.Add(MakeSmallButton(btnText, enabled, btnColor, new Color(0.03f, 0.05f, 0.09f, 1f), onClick));
    }

    void HandleExtracted()
    {
        if (extracted) return;
        extracted = true;
        CloseModal();
        if (player != null) player.SetControlsEnabled(false);

        modalHost.Clear();
        modalHost.pickingMode = PickingMode.Position;

        var card = new VisualElement();
        card.style.width = 480;
        card.style.backgroundColor = BgPanel;
        card.style.borderTopWidth = 3;
        card.style.borderTopColor = Green;
        card.style.paddingLeft = 28;
        card.style.paddingRight = 28;
        card.style.paddingTop = 24;
        card.style.paddingBottom = 24;
        card.style.borderTopLeftRadius = 8;
        card.style.borderTopRightRadius = 8;
        card.style.borderBottomLeftRadius = 8;
        card.style.borderBottomRightRadius = 8;
        card.style.alignItems = Align.Center;

        card.Add(MakeLabel("ZONA SEGURA COMPLETADA", 12, Green, true));
        var heading = MakeLabel("LISTO PARA DESPEGAR", 28, Ink, true);
        heading.style.marginTop = 4;
        heading.style.marginBottom = 12;
        card.Add(heading);

        var summary = MakeLabel(
            $"Combustible: {Session.Fuel:0}/{Session.MaxFuel:0}\n" +
            $"Nave: {Session.ShipIntegrity:0}/{Session.MaxShipIntegrity:0} · Bel: {Session.BelHealth:0}/{Session.MaxBelHealth:0}\n" +
            $"Créditos: {Session.Credits} CR",
            14, Muted, false);
        summary.style.unityTextAlign = TextAnchor.MiddleCenter;
        summary.style.marginBottom = 20;
        card.Add(summary);

        card.Add(MakeButton("Volver al Mapa de Órbitas", Cyan, new Color(0.03f, 0.05f, 0.09f, 1f), () =>
        {
            RunManager.ReturnToHubScene();
        }));

        modalHost.Add(card);
    }

    int GetInventoryCount(TradeItemSpec spec) =>
        Session.GetResourceCount(spec.Id) + Session.GetResourceCount(spec.Label);

    bool ConsumeInventoryItem(TradeItemSpec spec, int amount) =>
        Session.TryConsumeResource(spec.Id, amount) || Session.TryConsumeResource(spec.Label, amount);

    static VisualElement MakeRow()
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.alignItems = Align.Center;
        row.style.backgroundColor = RowBg;
        row.style.paddingLeft = 10;
        row.style.paddingRight = 10;
        row.style.paddingTop = 7;
        row.style.paddingBottom = 7;
        row.style.marginBottom = 6;
        row.style.borderTopLeftRadius = 4;
        row.style.borderTopRightRadius = 4;
        row.style.borderBottomLeftRadius = 4;
        row.style.borderBottomRightRadius = 4;
        return row;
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

    static Label MakeLabel(string text, int size, Color color, bool bold)
    {
        var lbl = new Label(text);
        lbl.style.fontSize = size;
        lbl.style.color = color;
        lbl.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        return lbl;
    }

    static Button MakeButton(string text, Color bg, Color fg, Action onClick)
    {
        var btn = new Button(onClick) { text = text };
        btn.style.backgroundColor = bg;
        btn.style.color = fg;
        btn.style.fontSize = 14;
        btn.style.unityFontStyleAndWeight = FontStyle.Bold;
        btn.style.paddingLeft = 16;
        btn.style.paddingRight = 16;
        btn.style.paddingTop = 9;
        btn.style.paddingBottom = 9;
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

    static Button MakeSmallButton(string text, bool enabled, Color bg, Color fg, Action onClick)
    {
        var btn = new Button(onClick) { text = text };
        btn.SetEnabled(enabled);
        btn.style.backgroundColor = enabled ? bg : DisabledBtn;
        btn.style.color = enabled ? fg : Muted;
        btn.style.fontSize = 12;
        btn.style.unityFontStyleAndWeight = FontStyle.Bold;
        btn.style.paddingLeft = 10;
        btn.style.paddingRight = 10;
        btn.style.paddingTop = 5;
        btn.style.paddingBottom = 5;
        btn.style.borderTopWidth = 0;
        btn.style.borderRightWidth = 0;
        btn.style.borderBottomWidth = 0;
        btn.style.borderLeftWidth = 0;
        btn.style.borderTopLeftRadius = 4;
        btn.style.borderTopRightRadius = 4;
        btn.style.borderBottomLeftRadius = 4;
        btn.style.borderBottomRightRadius = 4;
        return btn;
    }
}
