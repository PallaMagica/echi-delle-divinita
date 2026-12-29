using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    public sealed class PrototypeUI : MonoBehaviour
    {

        private WorkerController[] workers;
        private ResourceLedger ledger;
        private ConstructionSite construction;
        private TreeResource[] trees;
        private VillageJobCoordinator coordinator;
        private VillagePopulation population;
        private PrototypeBootstrap village;
        private VillageTutorial tutorial;
        private bool introductionDismissed;
        private bool researchOpen;
        private bool confirmStoneDiscard;
        private bool familiesOnly;
        private enum VillageSection { Work, Supplies, Construction, Government, Audiences, Community, Residents, Chronicle, Menu, Forecast, Treasury, Payroll, Market, Shops, Health, Hygiene, Care }
        private VillagePetitions Petitions => village == null ? null : village.GetComponent<VillagePetitions>();
        private VillageSection section;
        private Vector2 workScroll;
        private Vector2 researchScroll;
        public bool IsResearchOpen => researchOpen;
        private bool operationOpen = true;
        private bool locationsOpen;
        public bool ShowTutorialPanel => !researchOpen;
        public bool IsOperationOpen => operationOpen;
        public void CloseOperation() { operationOpen = false; }
        public bool ShowInspector => !researchOpen && !DebugOpen &&
            (!VillageUILayout.Compact || !operationOpen && (tutorial == null || !tutorial.IsExpanded));
        private bool DebugOpen => village != null && village.GetComponent<DebugToolsUI>() is DebugToolsUI debug && debug.IsOpen;
        private bool HasGuide => tutorial != null && tutorial.CanShowGuide;
        private bool ShowWorkPanel => coordinator != null && !DebugOpen && operationOpen && !researchOpen;
        private float PanelsTop => VillageUILayout.Top + 12 * VillageUILayout.Scale;
        private Rect MessageToggleRect => VillageUILayout.Chronicle;
        private VillageMessenger Messenger => village == null ? null : village.GetComponent<VillageMessenger>();
        private bool ExpiringSoon => ledger != null && ledger.NextExpirySeconds <= 30;
        private bool HasNotice => ExpiringSoon || (population != null && population.Hungry) || (Petitions != null && Petitions.PendingCount > 0) ||
            (Messenger != null && Messenger.UnreadCount > 0);
        private bool ExpandedJobs => locationsOpen || village?.Development?.Era >= 2;
        private Rect WorkPanelRect => VillageUILayout.Operation(section == VillageSection.Work && !ExpandedJobs);
        private bool WorkNeedsScroll => section != VillageSection.Work || ExpandedJobs || HasMandateWarning || WorkPanelRect.height < 330 * VillageUILayout.Scale;
        private bool HasMandateWarning => village != null && village.TryGetComponent<VillageSteward>(out var steward) && steward.IsNominated && !steward.IsPaused;
        private float WorkContentWidth => WorkPanelRect.width - 48 * VillageUILayout.Scale - (WorkNeedsScroll ? GUI.skin.verticalScrollbar.fixedWidth + 4 : 0);

        public bool BlocksWorldInput(Vector2 guiPoint) => researchOpen ||
            (village != null && village.Development != null && village.Development.BlocksWorldInput(guiPoint)) ||
            VillageUILayout.Header.Contains(guiPoint) || VillageUILayout.Navigation.Contains(guiPoint) ||
            MessageToggleRect.Contains(guiPoint) || (HasNotice && VillageUILayout.Notice.Contains(guiPoint)) ||
            (ShowWorkPanel && WorkPanelRect.Contains(guiPoint)) ||
            (tutorial != null && tutorial.BlocksWorldInput(guiPoint));

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            HandleEscape();
        }

        private void HandleEscape()
        {
            if (village?.Development != null && village.Development.PlacingField)
            { village.Development.CancelFieldPlacement(); return; }
            if (researchOpen) researchOpen = false;
            else if (tutorial != null && tutorial.IsExpanded) tutorial.Collapse();
            else if (ShowInspector && village?.Development != null && village.Development.HasSelection) village.Development.ClearSelection();
            else if (operationOpen) operationOpen = false;
            else OpenSection(VillageSection.Menu);
        }

        public void InspectSelection()
        {
            researchOpen = false;
            if (VillageUILayout.Compact) operationOpen = false;
            tutorial?.Collapse();
        }

        private void OpenSection(VillageSection target)
        {
            if (village?.Development != null && village.Development.PlacingField) village.Development.CancelFieldPlacement();
            section = target;
            operationOpen = true;
            researchOpen = false;
            workScroll = Vector2.zero;
            confirmStoneDiscard = false;
            locationsOpen = false;
            tutorial?.Collapse();
        }

        public void Initialize(WorkerController[] villagers, ResourceLedger resources, ConstructionSite site,
            TreeResource[] sources, VillageJobCoordinator jobCoordinator)
        {
            workers = villagers;
            ledger = resources;
            construction = site;
            trees = sources;
            coordinator = jobCoordinator;
        }

        public void SetConstructionSite(ConstructionSite site)
        {
            construction = site;
        }

        public void SetPopulation(VillagePopulation villagePopulation)
        {
            population = villagePopulation;
        }

        public void SetVillage(PrototypeBootstrap owner)
        {
            village = owner;
            tutorial = owner == null ? null : owner.GetComponent<VillageTutorial>();
            if (owner != null) gameObject.AddComponent<VillageSkyOverlay>().Initialize(owner);
        }

        public void SetWorkers(WorkerController[] villagers)
        {
            workers = villagers;
        }

        private void OnGUI()
        {
            if (workers == null || ledger == null) return;
            GUI.depth = 0;
            DrawHud();
            if (DebugOpen) return;
            DrawNavigation();
            if (researchOpen)
            {
                DrawResearch();
                DrawMessageToggle();
                return;
            }
            if (ShowWorkPanel) DrawWorkAssignments();
            var debug = village == null ? null : village.GetComponent<DebugToolsUI>();
            if (tutorial == null && (debug == null || !debug.IsOpen)) DrawIntroduction();
            DrawMessageToggle();
        }

        private void DrawMessageToggle()
        {
            var unread = Messenger == null ? 0 : Messenger.UnreadCount;
            if (GUI.Button(MessageToggleRect, "▤  Cronaca · " + unread, VillageUITheme.ScreenButton))
            {
                OpenSection(VillageSection.Chronicle);
                GUIUtility.ExitGUI();
            }
            if (!HasNotice) return;
            var hungry = population != null && population.Hungry;
            var pending = Petitions == null ? 0 : Petitions.PendingCount;
            var expiryNotice = !hungry && pending == 0 && (Messenger == null || Messenger.UnreadCount == 0);
            var message = expiryNotice ? "Cibo in scadenza fra " + ledger.NextExpirySeconds + " s → Scorte" :
                hungry ? "!  Razioni in attesa: " + population.PendingRations + " → Cibo" :
                pending > 0 ? "!  " + pending + (pending == 1 ? " richiesta attende risposta → Udienze" : " richieste attendono risposta → Udienze") :
                Messenger.Messages[Messenger.Messages.Count - 1].Title + " → Cronaca";
            var noticeStyle = new GUIStyle(VillageUITheme.ScreenQuietButton) { fontSize = VillageUITheme.Px(20) };
            if (GUI.Button(VillageUILayout.Notice, message, noticeStyle))
            {
                OpenSection(hungry || expiryNotice ? VillageSection.Supplies : pending > 0 ? VillageSection.Audiences : VillageSection.Chronicle);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawNavigation()
        {
            var rect = VillageUILayout.Navigation;
            var s = VillageUILayout.Scale;
            VillageUITheme.DrawPanel(rect);
            var labels = new[] { "Lavori", "Costruzioni", "Scorte", "Abitanti", "Governo", "Sapere" };
            var targets = new[] { VillageSection.Work, VillageSection.Construction, VillageSection.Supplies,
                VillageSection.Residents, VillageSection.Government };
            var columns = VillageUILayout.Compact ? 3 : 6;
            var width = (rect.width - 32 * s) / columns;
            var height = VillageUILayout.Compact ? 36 * s : 50 * s;
            for (var i = 0; i < labels.Length; i++)
            {
                var button = new Rect(rect.x + 16 * s + i % columns * width, rect.y + (VillageUILayout.Compact ? 7 : 12) * s + i / columns * (height + 5 * s), width - 5 * s, height);
                var label = labels[i];
                if (i == 4 && Petitions != null && Petitions.PendingCount > 0) label += " · " + Petitions.PendingCount;
                var active = i == 5 ? researchOpen : operationOpen && (section == targets[i] ||
                    i == 3 && (section == VillageSection.Community || section == VillageSection.Health || section == VillageSection.Hygiene) || i == 4 && (section == VillageSection.Audiences || section == VillageSection.Treasury || section == VillageSection.Payroll || section == VillageSection.Market || section == VillageSection.Shops || section == VillageSection.Care));
                var buttonStyle = active ? VillageUITheme.ScreenButton : VillageUITheme.ScreenQuietButton;
                if (!GUI.Button(button, label, buttonStyle)) continue;
                if (i == 5 && village?.Development?.PlacingField == true) village.Development.CancelFieldPlacement();
                if (i == 5) { researchOpen = !researchOpen; operationOpen = false; tutorial?.Collapse(); }
                else if (active) operationOpen = false;
                else OpenSection(targets[i]);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawResearch()
        {
            VillageUITheme.Ensure();
            var panel = new Rect(12f, PanelsTop, Mathf.Max(1f, Screen.width - 24f),
                Mathf.Max(1f, (HasNotice ? VillageUILayout.Notice.y : VillageUILayout.Navigation.y) - PanelsTop - 12f));
            VillageUITheme.DrawPanel(panel);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 10f, panel.width - 110f, 36f),
                "Albero delle ricerche", VillageUITheme.Title);
            if (GUI.Button(new Rect(panel.xMax - 100f, panel.y + 10f, 86f, 38f),
                "Chiudi", VillageUITheme.QuietButton))
            {
                researchOpen = false;
                GUIUtility.ExitGUI();
            }
            GUI.Label(new Rect(panel.x + 14f, panel.y + 44f, panel.width - 28f, 38f),
                "Le scoperte iniziali avanzano con le consegne. La seconda era permette progetti con materiali e ricercatori.",
                VillageUITheme.Muted);
            var viewport = new Rect(panel.x + 12f, panel.y + 86f,
                Mathf.Max(1f, panel.width - 24f), Mathf.Max(1f, panel.height - 98f));
            var research = village == null ? null : village.Research;
            if (research == null)
            {
                GUI.Label(viewport, "Fonda il villaggio per iniziare le prime scoperte.", VillageUITheme.Body);
                return;
            }

            // Fixed node sizes preserve legibility; small windows scroll rather than compress the tree.
            var canvas = new Rect(0f, 0f, Mathf.Max(1120f, viewport.width - 18f), 920f);
            researchScroll = GUI.BeginScrollView(viewport, researchScroll, canvas);
            var tools = new Rect(24f, 24f, 310f, 300f);
            var masonry = new Rect(390f, 24f, 310f, 300f);
            var hidden = new Rect(756f, 67f, 310f, 240f);
            DrawResearchLink(tools, masonry, research.PrimitiveToolsUnlocked);
            DrawResearchLink(masonry, hidden, research.StoneHousesUnlocked);

            BeginResearchNode(tools, "Utensili primitivi", research.PrimitiveToolsUnlocked, true);
            GUILayout.Label("Estrazione della pietra dalle rocce", VillageUITheme.Body);
            GUILayout.Space(8f);
            VillageUITheme.ProgressBar("Legno consegnato", ledger.TotalDeposited, research.RequiredWood);
            VillageUITheme.ProgressBar("Ciottoli consegnati", ledger.TotalPebblesDeposited, research.RequiredPebbles);
            GUILayout.Label(research.PrimitiveToolsUnlocked ? "Le rocce sono lavorabili." :
                "Assegna boscaioli e raccoglitori di ciottoli.", VillageUITheme.Muted);
            GUILayout.EndArea();

            BeginResearchNode(masonry, "Lavorazione della pietra", research.StoneHousesUnlocked,
                research.PrimitiveToolsUnlocked);
            GUILayout.Label("Sblocca la conoscenza delle case di pietra", VillageUITheme.Body);
            GUILayout.Space(8f);
            VillageUITheme.ProgressBar("Pietra estratta consegnata", research.MasonryStoneProgress,
                research.RequiredExtractedStone);
            GUILayout.Label(!research.PrimitiveToolsUnlocked ? "Richiede: Utensili primitivi" :
                research.StoneHousesUnlocked ? "Conoscenza delle case di pietra acquisita." :
                ledger.FreeStoneSpace == 0 ? "Deposito pieno: libera spazio nella sezione Scorte." :
                "Estrai dalle rocce. I ciottoli non contano.", VillageUITheme.Muted);
            GUILayout.EndArea();

            VillageUITheme.DrawPanel(hidden);
            GUILayout.BeginArea(new Rect(hidden.x + 14f, hidden.y + 14f, hidden.width - 28f, hidden.height - 28f));
            VillageUITheme.Badge("DA RIVELARE", VillageUITheme.MutedText);
            GUILayout.Label("Conoscenze nascoste", VillageUITheme.Title);
            GUILayout.Space(8f);
            GUILayout.Label("Nuove scoperte si riveleranno con il progresso del villaggio.", VillageUITheme.Muted);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(24, 350, 1040, 550));
            if (village.Development != null)
            {
                var dev = village.Development;
                if (dev.Era == 1)
                {
                    GUILayout.Label("Passaggio all’Era del villaggio", VillageUITheme.Title);
                    GUILayout.Label(dev.EraRequirements, VillageUITheme.Body);
                    GUILayout.Label("La seconda era abilita sapere, agricoltura, granaio e accoglienza", VillageUITheme.Body);
                }
                else if (dev.Era == 2)
                {
                    GUILayout.Label("Era del villaggio · Verso l’Era della città", VillageUITheme.Title);
                    GUILayout.Label($"Abitanti {village.Population.Current}/{VillageDevelopment.CityPopulation}  |  " +
                        $"Case di pietra {dev.StoneHouseCount}/{VillageDevelopment.CityStoneHouses}", VillageUITheme.Body);
                    GUILayout.Label("Pane prodotto " + (dev.Production.BreadProduced ? "sì" : "no") +
                        "  |  Utensile metallico forgiato " + (dev.Production.Smithy.HasMetalTools ? "sì" : "no") +
                        "  |  Amministratore nominato " + (dev.StewardNominated ? "sì" : "no"), VillageUITheme.Body);
                    GUILayout.Label("Il passaggio è automatico e permanente quando tutti i requisiti sono soddisfatti.", VillageUITheme.Muted);
                }
                else GUILayout.Label("Terza era · Era della città raggiunta", VillageUITheme.Title);
                if (dev.Era >= 2)
                {
                    GUILayout.Label("Agricoltura - campi e contadini", VillageUITheme.Title);
                    GUILayout.Label("Casa del sapere completata; avvio 4 legni e 2 pietre; " + dev.ResearchWorkRequired + " secondi di lavoro", VillageUITheme.Body);
                    GUILayout.Label("Avanzamento " + (dev.ResearchProgress * 100).ToString("0") + "%", VillageUITheme.Body);
                    if (!dev.AgricultureUnlocked && GUILayout.Button(dev.ResearchPaid ? "Riprendi agricoltura" : "Avvia agricoltura", VillageUITheme.Button)) { dev.StartAgriculture(); GUIUtility.ExitGUI(); }
                    if (dev.ResearchPaid && !dev.AgricultureUnlocked && GUILayout.Button("Sospendi agricoltura", VillageUITheme.QuietButton)) { dev.PauseResearch(); GUIUtility.ExitGUI(); }
                }
            }
            GUILayout.EndArea();
            GUI.EndScrollView();
        }

        private void BeginResearchNode(Rect rect, string title, bool completed, bool available,
            bool selected = false)
        {
            var accent = completed ? VillageUITheme.Success : available ? VillageUITheme.Gold : VillageUITheme.MutedText;
            // Selection is presentation-only until the game supports manually choosing research.
            VillageUITheme.Fill(rect, selected ? VillageUITheme.Gold : accent);
            var border = selected ? 3f : 1f;
            var inner = new Rect(rect.x + border, rect.y + border, rect.width - border * 2f, rect.height - border * 2f);
            GUI.Box(inner, GUIContent.none, VillageUITheme.Panel);
            VillageUITheme.Fill(new Rect(inner.x + 7f, inner.y + 2f, Mathf.Max(0f, inner.width - 14f), 2f), accent);
            GUILayout.BeginArea(new Rect(rect.x + 14f, rect.y + 14f, rect.width - 28f, rect.height - 28f));
            VillageUITheme.Badge(completed ? "COMPLETATA" : available ? "IN CORSO" : "BLOCCATA", accent);
            GUILayout.Label(title, VillageUITheme.Title);
            GUILayout.Space(8f);
        }

        private void DrawResearchLink(Rect from, Rect to, bool unlocked)
        {
            var color = unlocked ? VillageUITheme.Gold : new Color(.30f, .37f, .31f);
            var middle = (from.xMax + to.xMin) * .5f;
            VillageUITheme.Fill(new Rect(from.xMax, from.center.y - 1f, middle - from.xMax, 2f), color);
            VillageUITheme.Fill(new Rect(middle - 1f, Mathf.Min(from.center.y, to.center.y),
                2f, Mathf.Max(2f, Mathf.Abs(to.center.y - from.center.y))), color);
            VillageUITheme.Fill(new Rect(middle, to.center.y - 1f, to.xMin - middle, 2f), color);
        }

        private void DrawIntroduction()
        {
            if (introductionDismissed || (village != null && village.CompletedHouseCount > 0)) return;
            var width = Mathf.Min(430f, Screen.width - 24f);
            VillageUITheme.Ensure();
            GUILayout.BeginArea(new Rect(12f, PanelsTop, width, 175f), VillageUITheme.Panel);
            GUILayout.BeginHorizontal();
            GUILayout.Label("IL PRIMO VILLAGGIO", VillageUITheme.Eyebrow);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", VillageUITheme.QuietButton, GUILayout.Width(30f))) introductionDismissed = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Assegna raccoglitori per funghi e bacche, boscaioli per il legno.", VillageUITheme.Body);
            GUILayout.Label("Assegna un costruttore: le prime tre case riparano i fondatori; dalla quarta possono arrivare nuovi abitanti.", VillageUITheme.Body);
            GUILayout.Label("Muovi la camera con WASD o le frecce; zoom con la rotella.", VillageUITheme.Body);
            GUILayout.EndArea();
        }

        private readonly Texture2D[] weatherIcons = new Texture2D[6];

        private Texture2D WeatherIcon(Weather weather)
        {
            int index = (int)weather;
            if (weatherIcons[index] != null) return weatherIcons[index];
            var icon = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            icon.SetPixels(new Color[256]);
            void Bar(int x, int y, int width, Color color)
            {
                for (int i = 0; i < width; i++) icon.SetPixel(x + i, 15 - y, color);
            }
            Color gold = new Color32(255, 203, 92, 255);
            Color ice = new Color32(171, 221, 255, 255);
            if (weather == Weather.Clear || weather == Weather.Heat)
            {
                Color edge = weather == Weather.Heat ? new Color32(247, 110, 48, 255) : gold;
                for (int i = -3; i <= 3; i++)
                {
                    int inset = Mathf.Abs(i) == 3 ? 2 : Mathf.Abs(i) == 2 ? 1 : 0;
                    Bar(4 + inset, 7 + i, 8 - inset * 2, i > 0 ? edge : gold);
                }
                for (int i = 0; i < 2; i++)
                {
                    Bar(7, 1 + i, 2, edge); Bar(7, 12 + i, 2, edge);
                    Bar(0, 7 + i, 2, edge); Bar(14, 7 + i, 2, edge);
                    Bar(2 + i, 2 + i, 1, edge); Bar(13 - i, 2 + i, 1, edge);
                    Bar(2 + i, 12 - i, 1, edge); Bar(13 - i, 12 - i, 1, edge);
                }
            }
            else
            {
                int top = weather == Weather.Cloudy ? 5 : 2;
                Bar(6, top, 5, Color.white);
                Bar(5, top + 1, 7, Color.white);
                Bar(2, top + 2, 11, Color.white);
                Bar(1, top + 3, 14, Color.white);
                Bar(1, top + 4, 14, ice);
                Bar(2, top + 5, 12, ice);
                if (weather == Weather.Storm)
                {
                    Bar(7, 8, 3, gold); Bar(6, 9, 3, gold); Bar(5, 10, 6, gold);
                    Bar(8, 11, 2, gold); Bar(7, 12, 2, gold); Bar(6, 13, 1, gold);
                }
                if (weather == Weather.Snow || weather == Weather.Rain)
                    for (int x = 3; x <= 13; x += 5)
                    {
                        int y = x == 8 ? 12 : 10;
                        if (weather == Weather.Snow) Bar(x - 1, y, 3, Color.white);
                        else Bar(x, y, 1, ice);
                        Bar(x, y - 1, 1, ice);
                        Bar(weather == Weather.Snow ? x : x - 1, y + 1, 1, ice);
                    }
            }
            icon.Apply(false, true);
            return weatherIcons[index] = icon;
        }

        private void OnDestroy()
        {
            foreach (var icon in weatherIcons) if (icon != null) Destroy(icon);
        }

        private void DrawHud()
        {
            VillageUITheme.Ensure();
            var s = VillageUILayout.Scale;
            var bar = VillageUILayout.Header;
            VillageUITheme.Fill(bar, VillageUITheme.Plum);
            VillageUITheme.Rule(new Rect(0, bar.yMax - 3 * s, bar.width, 2 * s));
            if (GUI.Button(VillageUILayout.Menu, "☰", VillageUITheme.ScreenQuietButton))
            {
                if (operationOpen && section == VillageSection.Menu) operationOpen = false;
                else OpenSection(VillageSection.Menu);
                GUIUtility.ExitGUI();
            }
            var starts = new[] { 100f, 361f, 623f, 867f };
            var widths = new[] { 261f, 262f, 244f, 352f };
            var resourceWidth = (Screen.width - 100 * s) / (VillageUILayout.VeryCompact ? 2 : 4);
            var labels = new[] { "Legno " + ledger.StoredWood + "/" + ledger.WoodCapacity,
                "Pietra " + ledger.StoredStone + "/" + ResourceLedger.StoneCapacity,
                "Razioni " + ledger.StoredFood + (ExpiringSoon ? " !" : ""),
                "Abitanti " + (population == null ? 0 : population.Current) + " · Letti " + (population == null ? 0 : population.Capacity) };
            for (var i = 0; i < 4; i++)
            {
                var cell = VillageUILayout.Compact ? new Rect(100 * s + i % (VillageUILayout.VeryCompact ? 2 : 4) * resourceWidth,
                    (4 + (VillageUILayout.VeryCompact ? i / 2 * 50 : 0)) * s, resourceWidth - 8 * s, 49 * s) :
                    new Rect(starts[i] * s, 4 * s, (widths[i] - 8) * s, 49 * s);
                VillageUITheme.Rule(new Rect(cell.x - 10 * s, cell.y, s, 44 * s));
                VillageUITheme.Icon(new Rect(cell.x + 7 * s, cell.y + 11 * s, 30 * s, 30 * s), i);
                var previous = GUI.contentColor;
                if (i == 2 && population != null && population.FoodState != FoodSupplyState.Regular) GUI.contentColor = VillageUITheme.Warning;
                var style = new GUIStyle(VillageUITheme.Inline) { fontSize = VillageUITheme.Px(i == 3 ? 22 : 24) };
                if (GUI.Button(new Rect(cell.x + 43 * s, cell.y, cell.width - 43 * s, cell.height), labels[i], style))
                {
                    OpenSection(i == 3 ? VillageSection.Residents : VillageSection.Supplies);
                    GUIUtility.ExitGUI();
                }
                GUI.contentColor = previous;
            }
            var timeRect = VillageUILayout.Compact ? new Rect(Screen.width - 442 * s, (VillageUILayout.VeryCompact ? 108 : 58) * s, 430 * s, 40 * s) :
                new Rect(Screen.width - 445 * s, 6 * s, 433 * s, 43 * s);
            var clockStyle = new GUIStyle(VillageUITheme.Inline)
            {
                fontSize = VillageUITheme.Px(17), alignment = TextAnchor.MiddleCenter
            };
            if (!VillageUILayout.Compact) VillageUITheme.Rule(new Rect(1209 * s, 5 * s, s, 44 * s));
            if (village?.Life != null)
            {
                var now = village.Life.Forecast;
                var clock = new Rect(timeRect.x, timeRect.y, 236 * s, timeRect.height);
                clockStyle.padding.left = VillageUITheme.Px(28);
                GUI.DrawTexture(new Rect(clock.x + 5 * s, clock.center.y - 14 * s, 28 * s, 28 * s), WeatherIcon(now.Weather));
                var caption = village.Life.Clock + "\n" + now.SeasonName + " · " + now.Conditions;
                if (GUI.Button(clock, new GUIContent(caption, "Previsioni per le prossime 24 ore"), clockStyle))
                {
                    if (operationOpen && section == VillageSection.Forecast) CloseOperation();
                    else OpenSection(VillageSection.Forecast);
                    GUIUtility.ExitGUI();
                }
            }
            DrawSimulationSpeed(new Rect(timeRect.xMax - 191 * s, timeRect.y, 191 * s, timeRect.height));
        }

        private void DrawSimulationSpeed(Rect rect)
        {
            var s = VillageUILayout.Scale;
            var speed = Time.timeScale;
            for (var i = 0; i < 4; i++)
            {
                var active = Mathf.Approximately(speed, i);
                var button = new Rect(rect.x + i * 49 * s, rect.y, 44 * s, rect.height);
                if (GUI.Button(button, i == 0 ? "Ⅱ" : "×" + i, active ? VillageUITheme.ScreenButton : VillageUITheme.ScreenQuietButton))
                    Time.timeScale = i;
            }
        }

        private string SectionTitle => section == VillageSection.Forecast ? "Stagioni e meteo" :
            section == VillageSection.Work ? "Lavori" :
            section == VillageSection.Supplies ? "Scorte" : section == VillageSection.Construction ? "Costruzioni" :
            section == VillageSection.Residents || section == VillageSection.Community || section == VillageSection.Health || section == VillageSection.Hygiene ? "Abitanti" :
            section == VillageSection.Chronicle ? "Cronaca" : section == VillageSection.Menu ? "Partita" : "Governo";

        private void DrawWorkAssignments()
        {
            var rect = WorkPanelRect;
            var s = VillageUILayout.Scale;
            VillageUITheme.DrawPanel(rect);
            GUI.Label(new Rect(rect.x + 24 * s, rect.y + 12 * s, rect.width - 64 * s, 36 * s), SectionTitle, VillageUITheme.Title);
            if (GUI.Button(new Rect(rect.xMax - 38 * s, rect.y + 13 * s, 25 * s, 28 * s), "×", VillageUITheme.Inline))
            { operationOpen = false; GUIUtility.ExitGUI(); }
            VillageUITheme.Rule(new Rect(rect.x + 22 * s, rect.y + 58 * s, rect.width - 44 * s, s));
            GUILayout.BeginArea(new Rect(rect.x + 24 * s, rect.y + 67 * s, rect.width - 48 * s, rect.height - 79 * s));
            var scrollable = WorkNeedsScroll;
            if (scrollable) workScroll = GUILayout.BeginScrollView(workScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            GUILayout.BeginVertical(GUILayout.Width(WorkContentWidth));
            switch (section)
            {
                case VillageSection.Forecast:
                    if (village.Development.Era >= 3) village.Health.DrawForecast();
                    village.Life.Climate.DrawForecast(village.Life.Elapsed, village.Life.SeasonalGrowth);
                    break;
                case VillageSection.Work: DrawJobs(); break;
                case VillageSection.Supplies: DrawSupplies(); break;
                case VillageSection.Construction: DrawConstruction(); break;
                case VillageSection.Government:
                case VillageSection.Payroll:
                case VillageSection.Care:
                case VillageSection.Shops:
                case VillageSection.Market:
                case VillageSection.Treasury:
                case VillageSection.Audiences:
                    GUILayout.BeginHorizontal();
                    DrawSectionButton("Politiche", VillageSection.Government);
                    DrawSectionButton("Udienze" + (Petitions == null ? "" : " · " + Petitions.PendingCount), VillageSection.Audiences);
                    GUILayout.EndHorizontal();
                    if (village.Development.Era >= 3)
                    {
                        GUILayout.BeginHorizontal();
                        DrawSectionButton("Tesoreria", VillageSection.Treasury);
                        DrawSectionButton("Stipendi", VillageSection.Payroll);
                        DrawSectionButton("Mercato", VillageSection.Market);
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        DrawSectionButton("Vestiario e botteghe", VillageSection.Shops);
                        DrawSectionButton("Sanità", VillageSection.Care);
                        GUILayout.EndHorizontal();
                        if (section == VillageSection.Care)
                        {
                            village.Health.DrawPolicy();
                            village.Dispensary.Draw();
                            break;
                        }
                        if (section == VillageSection.Shops) { village.Economy.Shopping.Draw(village.Economy, village.Life.Forecast.Season); break; }
                        if (section == VillageSection.Payroll) { DrawPayroll(); break; }
                        if (section == VillageSection.Market) { DrawMarket(); break; }
                    }
                    if (section == VillageSection.Treasury && village.Development.Era >= 3) DrawTreasury();
                    else if (section == VillageSection.Audiences) Petitions?.DrawPanel();
                    else DrawGovernment();
                    break;
                case VillageSection.Health:
                case VillageSection.Hygiene:
                case VillageSection.Community:
                case VillageSection.Residents:
                    GUILayout.BeginHorizontal();
                    DrawSectionButton("Registro", VillageSection.Residents);
                    DrawSectionButton("Comunità", VillageSection.Community);
                    GUILayout.EndHorizontal();
                    if (village.Development.Era >= 3)
                    {
                        GUILayout.BeginHorizontal();
                        DrawSectionButton("Salute", VillageSection.Health);
                        DrawSectionButton("Igiene", VillageSection.Hygiene);
                        GUILayout.EndHorizontal();
                        if (section == VillageSection.Health)
                        {
                            if (village.Development.Production.Infirmary?.IsComplete == true)
                                village.Development.Production.DrawAssignment(Trade.Doctor);
                            village.Health.DrawHealth();
                            break;
                        }
                        if (section == VillageSection.Hygiene)
                        {
                            village.Development.Production.DrawAssignment(Trade.Caretaker);
                            village.Hygiene.DrawPanel();
                            break;
                        }
                    }
                    if (section == VillageSection.Community) population?.Morale.DrawPanel();
                    else DrawResidents();
                    break;
                case VillageSection.Chronicle: Messenger?.DrawPanel(false); break;
                case VillageSection.Menu:
                    village?.GetComponent<VillageSave>()?.DrawPanel();
                    GUILayout.Space(10 * s);
                    if (Messenger != null) Messenger.AutoPauseUrgent = GUILayout.Toggle(Messenger.AutoPauseUrgent,
                        "Pausa per carenza alimentare", VillageUITheme.Toggle);
                    GUILayout.Label("Esc chiude la vista aperta. H centra il villaggio.", VillageUITheme.Muted);
                    break;
            }
            GUILayout.EndVertical();
            if (scrollable) GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawResidents()
        {
            if (village?.Life == null) return;
            GUILayout.Label($"In età lavorativa {coordinator.Workers.Count} · Minori {village.Life.Children} · In pensione {village.Life.Retirees}", VillageUITheme.Body);
            GUILayout.Label("A 65 anni si lascia il lavoro. Un adulto libero subentra se disponibile.", VillageUITheme.Muted);
            GUILayout.Label(village.Life.FamilyStatus, VillageUITheme.Muted);
            if (GUILayout.Button(familiesOnly ? "Tutti gli abitanti" : "Solo famiglie", VillageUITheme.QuietButton))
            { familiesOnly = !familiesOnly; workScroll = Vector2.zero; GUIUtility.ExitGUI(); }
            var displayed = 0;
            foreach (var worker in workers)
            {
                if (worker == null || familiesOnly && !worker.Routine.HasFamily) continue;
                worker.Routine.Draw();
                displayed++;
            }
            if (displayed == 0) GUILayout.Label("Nessuna famiglia formata finora.", VillageUITheme.Muted);
            if (!familiesOnly && village.Life.Deaths > 0)
            {
                GUILayout.Label("In memoria · " + village.Life.Deaths, VillageUITheme.Title);
                foreach (var entry in village.Life.Memorial) GUILayout.Label(entry, VillageUITheme.Muted);
            }
        }

        private void DrawSectionButton(string label, VillageSection target)
        {
            if (!GUILayout.Button(label, section == target ? VillageUITheme.Button : VillageUITheme.QuietButton)) return;
            section = target;
            workScroll = Vector2.zero;
            confirmStoneDiscard = false;
            GUIUtility.ExitGUI();
        }

        private void DrawWorkshops(bool metal, GUIStyle locationStyle)
        {
            foreach (var site in coordinator.Constructions)
            {
                var role = VillageProduction.Job(site.Kind);
                if (role == Trade.None || role >= Trade.Merchant || VillageProduction.IsMetal(role) != metal) continue;
                if (GUILayout.Button(VillageProduction.Title(site.Kind) + " · " +
                    (site.IsComplete ? VillageProduction.Role(role) + (coordinator.Staffed(role) ? " 1/1" : " 0/1") : "Cantiere"), locationStyle))
                { village.Development.Inspect(site); GUIUtility.ExitGUI(); }
            }
        }

        private void DrawJobs()
        {
            GUILayout.Label("Adulti disponibili: " + coordinator.Unassigned, VillageUITheme.Body);
            GUILayout.Space(6f);
            DrawJobRow("Raccoglitori", coordinator.Gatherers, 2);
            DrawAssignmentRow("Boscaioli", coordinator.Lumberjacks, true);
            DrawAssignmentRow("Costruttori", coordinator.Builders, false);
            var stoneJob = village != null && village.Research != null && village.Research.PrimitiveToolsUnlocked
                ? "Pietra" : "Ciottoli";
            DrawJobRow(stoneJob, coordinator.StoneGatherers, 3);
            if (village != null && village.Development != null && village.Development.Era >= 2)
            {
                var locationStyle = new GUIStyle(VillageUITheme.QuietButton) { fontSize = VillageUITheme.Px(20) };
                village.Exploration?.Expedition.Draw();
                village.Exploration?.Mining.Draw();
                var production = village.Development.Production;
                if (village.Development.Era >= 3)
                {
                    foreach (var site in coordinator.Constructions)
                        if (site.Kind >= VillageBuilding.Sheepfold && GUILayout.Button(CityGoods.Title(site.Kind) + " · " +
                            (!site.IsComplete ? "Cantiere" : site.Kind >= VillageBuilding.Infirmary ?
                                (coordinator.Staffed(VillageProduction.Job(site.Kind)) ? "Presidiato" : "Senza addetto") :
                                village.Economy.Crafts.Status(site.Kind)), locationStyle))
                        { village.Development.Inspect(site); GUIUtility.ExitGUI(); }
                }
                if (production.Market != null && GUILayout.Button("Mercato · " +
                    (production.Market.IsComplete ? "Mercante " + (coordinator.Staffed(Trade.Merchant) ? "1/1" : "0/1") : "Cantiere"), locationStyle))
                { village.Development.Inspect(production.Market); GUIUtility.ExitGUI(); }
                if (production.MetallurgyUnlocked)
                {
                    GUILayout.Label("Metallurgia", VillageUITheme.Title);
                    DrawWorkshops(true, locationStyle);
                    if (production.Smithy.Unlocked && production.Forge == null)
                        GUILayout.Label("Puoi autorizzare la fucina in Costruzioni.", VillageUITheme.Muted);
                    if (production.Kiln == null || production.Foundry == null)
                        GUILayout.Label("Autorizza carbonaia e fonderia in Costruzioni.", VillageUITheme.Muted);
                }
                if (production.Unlocked)
                {
                    GUILayout.Label("Mestieri del grano", VillageUITheme.Title);
                    DrawWorkshops(false, locationStyle);
                    if (production.Mill != null && production.Mill.IsComplete || production.Coop != null && production.Coop.IsComplete)
                        production.DrawAssignment(Trade.Porter);
                    else GUILayout.Label("Costruisci un mulino o un pollaio per iniziare.", VillageUITheme.Muted);
                }
                if (GUILayout.Button("Contadini e ricercatori → edifici", locationStyle, GUILayout.MaxWidth(WorkContentWidth)))
                { locationsOpen = !locationsOpen; GUIUtility.ExitGUI(); }
                if (locationsOpen)
                {
                    var dev = village.Development;
                    if (dev.ResearchHall != null && GUILayout.Button("Casa del sapere · " + coordinator.Researchers, VillageUITheme.QuietButton))
                    { dev.Inspect(dev.ResearchHall); GUIUtility.ExitGUI(); }
                    foreach (var field in dev.Fields)
                        if (GUILayout.Button(field.name + " · " + field.WorkersAssigned, VillageUITheme.QuietButton))
                        { dev.Inspect(field); GUIUtility.ExitGUI(); }
                    if (dev.Fields.Count == 0) GUILayout.Label("Nessun campo. Apri Costruzioni per tracciarlo dopo l'agricoltura.", VillageUITheme.Muted);
                }
            }
            if (HasMandateWarning)
                GUILayout.Label("Modificare gli incarichi sospende il mandato.", VillageUITheme.Muted);
        }

        private void DrawFoodPolicy(FoodPolicy policy, string label)
        {
            var selected = population.Policy == policy;
            if (GUILayout.Button(label, selected ? VillageUITheme.Button : VillageUITheme.QuietButton) && !selected)
            {
                population.SetFoodPolicy(policy);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawFoodLimits()
        {
            GUILayout.Space(8f);
            GUILayout.Label("Limiti del deposito", VillageUITheme.Title);
            GUILayout.Label("Unità presenti / limite. A zero le consegne si fermano. Le scorte già depositate restano disponibili.", VillageUITheme.Muted);
            var button = new GUIStyle(VillageUITheme.QuietButton)
            {
                fontSize = VillageUITheme.Px(18), padding = new RectOffset(2, 2, 0, 0)
            };
            for (int kind = VillagePopulation.FoodKinds - 1; kind >= 0; kind--)
            {
                string source = ResourceLedger.FoodSources[kind];
                int limit = ledger.FoodLimit(source);
                int current = ledger.FoodCount(kind);
                int value = limit < 0 ? ledger.CurrentFoodCapacity : limit;
                float scale = VillageUILayout.Scale;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{FoodPantry.Names[kind]}  {current} / {(limit < 0 ? "libero" : limit.ToString())}", VillageUITheme.Body);
                GUILayout.FlexibleSpace();
                int next = limit;
                if (GUILayout.Button("−5", button, GUILayout.Width(40 * scale))) next = Mathf.Max(0, value - 5);
                if (GUILayout.Button("+5", button, GUILayout.Width(40 * scale)) && limit >= 0)
                    next = Mathf.Min(ledger.CurrentFoodCapacity, value + 5);
                if (GUILayout.Button("Libero", button, GUILayout.Width(64 * scale))) next = -1;
                GUILayout.EndHorizontal();
                if (next == limit) continue;
                ledger.SetFoodLimit(source, next);
                village.Reports.Record("player_decision", source, "food_limit", next, current);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawHarvestReserve()
        {
            float next = float.PositiveInfinity;
            foreach (var field in village.Development.Fields)
            {
                if (field.Stage == CropStage.Ready || field.Stage == CropStage.Harvesting) return;
                if (field.Stage == CropStage.Growing) next = Mathf.Min(next, field.RemainingGrowth);
            }
            if (float.IsInfinity(next) || next <= population.FoodAutonomySeconds) return;
            GUILayout.Label($"Il primo campo matura fra {Mathf.CeilToInt(next)} s, oltre l’autonomia delle scorte. Assegna raccoglitori per integrare le scorte.", VillageUITheme.Body);
        }

        private void DrawSupplies()
        {
            if (village?.Development?.Era >= 3)
            {
                if (GUILayout.Button(showGoods ? "Chiudi scorte delle botteghe" : "Scorte delle botteghe", VillageUITheme.QuietButton))
                { showGoods = !showGoods; GUIUtility.ExitGUI(); }
                if (showGoods) village.Economy.Crafts.DrawStock();
            }
            GUILayout.Label("Economia e provviste", VillageUITheme.Title);
            GUILayout.Label("Legno " + ledger.StoredWood + " / " + ledger.WoodCapacity +
                "   |   Pietra " + ledger.StoredStone + " / " + ResourceLedger.StoneCapacity, VillageUITheme.Body);
            if (village.Development.Era >= 2)
                GUILayout.Label($"Minerale grezzo · Rame {ledger.Copper}   |   Ferro {ledger.Iron}", VillageUITheme.Body);
            if (village.Development.Production.MetallurgyUnlocked)
                GUILayout.Label(village.Development.Production.MetalInventory, VillageUITheme.Muted);
            if (village.Development.Production.Smithy.Unlocked)
                GUILayout.Label(village.Development.Production.Smithy.Inventory, VillageUITheme.Muted);
            GUILayout.Label($"Razioni intere {ledger.StoredFood}   |   Deposito {ledger.FoodUnits} / {ledger.CurrentFoodCapacity}", VillageUITheme.Body);
            GUILayout.Label($"Bacche {ledger.Berries}   ·   Funghi {ledger.Mushrooms}   ·   Provviste {ledger.Supplies}", VillageUITheme.Muted);
            GUILayout.Label(ledger.ExpiryStatus, ExpiringSoon ? VillageUITheme.Body : VillageUITheme.Muted);
            GUILayout.Label((ledger.GranaryActive ? "Granaio · durata doppia" : "Deposito ordinario") +
                $"   |   Unità deteriorate {ledger.Spoiled}", VillageUITheme.Muted);
            if (ledger.GrainStock > 0 || ledger.Bread > 0 || ledger.Eggs > 0 || village?.Development?.Production?.Unlocked == true)
            {
                GUILayout.Label($"Pane {ledger.Bread}   ·   Uova {ledger.Eggs}   ·   Grano {ledger.GrainStock}", VillageUITheme.Body);
                GUILayout.Label("Due grani valgono una razione. Si usano per ultimi.", VillageUITheme.Muted);
            }
            if (village?.Development?.Production != null && village.Development.Production.Unlocked)
            {
                GUILayout.Label(village.Development.Production.Inventory, VillageUITheme.Muted);
                GUILayout.Label("Il trasportatore porta la farina al forno e consegna pane e uova al deposito.", VillageUITheme.Muted);
                DrawFoodLimits();
            }
            if (population != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Alimentazione: " + population.FoodStatus, VillageUITheme.Body);
                GUILayout.Label("Fabbisogno " + population.RequiredFoodPerMinute.ToString("0.#") +
                    " /min di gioco", VillageUITheme.Muted);
                GUILayout.Label("Produzione netta " + population.DeliveredFoodPerMinute.ToString("0.#") +
                    " /min  ·  Consumo " + population.ConsumedFoodPerMinute.ToString("0.#") + " /min", VillageUITheme.Muted);
                if (population.StatisticsDurationSeconds >= 30)
                {
                    GUILayout.Label($"Saldo sul fabbisogno attuale · {population.FoodBalancePerMinute:+0.#;-0.#;0} razioni/min", VillageUITheme.Body);
                    GUILayout.Label($"Perdite per deterioramento · {population.SpoiledFoodPerMinute:0.#} razioni/min", VillageUITheme.Muted);
                }
                GUILayout.Label("Media su " + population.StatisticsDurationSeconds.ToString("0") + " s di gioco (max 120)",
                    VillageUITheme.Muted);
                GUILayout.Label("Autonomia: " + population.FoodAutonomySeconds.ToString("0") +
                    " s senza consegne o perdite", VillageUITheme.Muted);
                if (village.Development.AgricultureUnlocked)
                    DrawHarvestReserve();
                if (population.PendingRations > 0 || population.MissedRationsRecently > 0)
                    GUILayout.Label("Razioni in attesa: " + population.PendingRations + "  ·  Mancate: " +
                        population.MissedRationsRecently, VillageUITheme.Muted);
                if (ledger.FreeFoodSpace == 0)
                    GUILayout.Label("Deposito pieno: le consegne non indicano la capacità massima di raccolta.", VillageUITheme.Muted);
                GUILayout.Label(population.ArrivalStatus, VillageUITheme.Muted);
                if (population.Morale.Active)
                {
                    GUILayout.Space(8f);
                    GUILayout.Label("Politiche alimentari", VillageUITheme.Title);
                    DrawFoodPolicy(FoodPolicy.Rationing, "Razionamento   ·   −25% consumo   ·   −10 fiducia");
                    DrawFoodPolicy(FoodPolicy.Ordinary, "Ordinaria   ·   consumo e fiducia invariati");
                    DrawFoodPolicy(FoodPolicy.Feast, "Abbondanza   ·   +25% consumo   ·   +5 fiducia");
                    GUILayout.Label($"Alimenti consumati in 120 s  {population.Variety}   ·   Fiducia a tavola {population.FoodTrust:+0;-0;0}", VillageUITheme.Body);
                    GUILayout.Label("Ultimi pasti · " + population.RecentMenu, VillageUITheme.Muted);
                    GUILayout.Label(population.Hungry ? "Carenza in corso. La penalità di 20 punti sostituisce gli altri effetti della tavola." :
                        "Dal secondo alimento diverso, ogni tipo aggiunge 5 punti fino a 15. Le provviste generiche sono escluse.", VillageUITheme.Muted);
                }
            }
            if (ledger.FreeStoneSpace == 0 && village != null && village.Research != null &&
                !village.Research.StoneHousesUnlocked)
            {
                GUILayout.Space(5f);
                GUILayout.Label("Deposito di pietra pieno", VillageUITheme.Body);
                if (!confirmStoneDiscard)
                {
                    if (GUILayout.Button("Scarta 5 pietre", VillageUITheme.QuietButton))
                    {
                        confirmStoneDiscard = true;
                        GUIUtility.ExitGUI();
                    }
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Conferma scarto", VillageUITheme.Button))
                    {
                        ledger.TryConsumeStone(5);
                        confirmStoneDiscard = false;
                        GUIUtility.ExitGUI();
                    }
                    if (GUILayout.Button("Annulla", VillageUITheme.QuietButton))
                    {
                        confirmStoneDiscard = false;
                        GUIUtility.ExitGUI();
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else confirmStoneDiscard = false;
        }

        private void DrawConstruction()
        {
            var dev = village == null ? null : village.Development;
            GUILayout.Label("Costruzioni e territorio", VillageUITheme.Title);
            if (dev == null) return;
            GUILayout.Label(village.HousingStatus, VillageUITheme.Body);
            if (village.Research != null && village.Research.StoneHousesUnlocked)
            {
                GUILayout.Label("Case di pietra: +1 posto, costo " + dev.UpgradeCost + " pietre per casa", VillageUITheme.Body);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Riserva −", VillageUITheme.QuietButton)) { dev.StoneReserve = Mathf.Max(0, dev.StoneReserve - 1); GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.StoneReserve.ToString(), VillageUITheme.Body);
                if (GUILayout.Button("Riserva +", VillageUITheme.QuietButton)) { dev.StoneReserve = Mathf.Min(ResourceLedger.StoneCapacity - dev.UpgradeCost, dev.StoneReserve + 1); GUIUtility.ExitGUI(); }
                GUILayout.EndHorizontal();
                if (!dev.CampaignActive && GUILayout.Button("Avvia miglioramenti", VillageUITheme.Button)) { dev.StartCampaign(); GUIUtility.ExitGUI(); }
                if (dev.CampaignActive && GUILayout.Button(dev.CampaignPaused ? "Riprendi campagna" : "Sospendi campagna", VillageUITheme.Button)) { dev.ToggleCampaign(); GUIUtility.ExitGUI(); }
                if (GUILayout.Button(dev.WantsUpgradeFirst ? "Priorità: miglioramenti" : "Priorità: nuove case", VillageUITheme.QuietButton)) { dev.WantsUpgradeFirst = !dev.WantsUpgradeFirst; GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.CampaignStatus + " | Restano " + dev.CampaignRemaining, VillageUITheme.Muted);
            }
            if (dev.Era < 2) return;
            GUILayout.Label("Edifici: 6 legni e 4 pietre ciascuno", VillageUITheme.Muted);
            if (dev.Era >= 3 && dev.Production.Market == null && GUILayout.Button("Costruisci mercato", VillageUITheme.Button))
            { dev.Build(VillageBuilding.Market); GUIUtility.ExitGUI(); }
            if (dev.Era >= 3)
            {
                if (GUILayout.Button(showServices ? "Chiudi servizi" : "Sanità e igiene", VillageUITheme.QuietButton))
                { showServices = !showServices; GUIUtility.ExitGUI(); }
                if (showServices) DrawServices(dev);
                if (GUILayout.Button(showShops ? "Chiudi filiere" : "Filiere e botteghe", VillageUITheme.QuietButton))
                { showShops = !showShops; GUIUtility.ExitGUI(); }
                if (showShops) DrawWorkshopButtons(dev, CityShops);
            }
            if (dev.ResearchHall == null && GUILayout.Button("Costruisci casa del sapere", VillageUITheme.Button)) { dev.Build(VillageBuilding.ResearchHall); GUIUtility.ExitGUI(); }
            if (dev.Granary == null && GUILayout.Button("Costruisci granaio (+" + dev.GranaryBonus + " posti, durata doppia)", VillageUITheme.Button)) { dev.Build(VillageBuilding.Granary); GUIUtility.ExitGUI(); }
            if (dev.ResearchHall != null && !dev.ResearchHall.IsComplete) GUILayout.Label("Casa del sapere in costruzione", VillageUITheme.Muted);
            if (dev.Granary != null && !dev.Granary.IsComplete) GUILayout.Label("Granaio in costruzione", VillageUITheme.Muted);
            if (dev.Production.MetallurgyUnlocked)
            {
                GUILayout.Label("Metallurgia", VillageUITheme.Title);
                GUILayout.Label("La carbonaia produce carbone dal legno. La fonderia lo usa per fondere rame e ferro.", VillageUITheme.Muted);
                DrawWorkshopButtons(dev, MetalWorkshops);
            }
            else GUILayout.Label("La metallurgia si sblocca alla prima consegna di rame o ferro.", VillageUITheme.Muted);
            if (dev.Production.Unlocked)
            {
                GUILayout.Label("Dal grano alla tavola", VillageUITheme.Title);
                GUILayout.Label("Mulino e forno producono pane. Il pollaio produce uova. Riserva per i pasti · 30 s.", VillageUITheme.Muted);
                DrawWorkshopButtons(dev, GrainWorkshops);
            }
            else GUILayout.Label("Mulino, forno e pollaio si sbloccano alla prima consegna di grano.", VillageUITheme.Muted);
            if (dev.AgricultureUnlocked)
            {
                if (GUILayout.Button("Traccia campo (max 15 tile)", VillageUITheme.Button)) { dev.BeginFieldPlacement(); CloseOperation(); GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.FieldDescription, VillageUITheme.Muted);
                foreach (var field in dev.Fields)
                    GUILayout.Label(field.name + " - " + field.Status + (field.Stage == CropStage.Growing ? " " + field.RemainingGrowth.ToString("0") + " s" : "") + " | raccolto " + field.Stock, VillageUITheme.Muted);
            }
            GUILayout.Label(dev.Message, VillageUITheme.Muted);
        }

        private bool showShops, showGoods, showServices;
        private int district;
        private VillageBuilding? proposal;
        private string proposalError;
        private Vector3 proposedCenter, proposedDoor;
        private static readonly VillageBuilding[] Clinics = { VillageBuilding.Infirmary, VillageBuilding.Apothecary };
        private static readonly VillageBuilding[] Works = { VillageBuilding.Well, VillageBuilding.Fountain, VillageBuilding.Latrine };

        private void DrawServices(VillageDevelopment dev)
        {
            DrawWorkshopButtons(dev, Clinics);
            int zones = village.Houses.Count + 1;
            district %= zones;
            int previous = district;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", VillageUITheme.QuietButton)) district = (district + zones - 1) % zones;
            GUILayout.Label(district == 0 ? "Vicino al falò" : $"Zona casa {district}", VillageUITheme.Body);
            if (GUILayout.Button("›", VillageUITheme.QuietButton)) district = (district + 1) % zones;
            GUILayout.EndHorizontal();
            if (previous != district) { proposal = null; proposalError = null; }
            Vector3 center = district == 0 ? (Vector3)village.VillageCenter : village.Houses[district - 1].transform.position;
            foreach (var kind in Works)
                if (GUILayout.Button("Valuta · " + VillageProduction.Title(kind), VillageUITheme.Button))
                {
                    if (village.PlanBuilding(kind, center, out var plan, out proposedCenter))
                    {
                        proposalError = null;
                        proposal = kind;
                        proposedDoor = village.Entrance(plan, proposedCenter);
                    }
                    else { proposal = null; proposalError = "Nessun lotto disponibile"; }
                    GUIUtility.ExitGUI();
                }
            if (proposalError != null) GUILayout.Label(proposalError, VillageUITheme.Muted);
            if (!proposal.HasValue) return;
            GUILayout.Label(VillageProduction.Title(proposal.Value) + " · " + village.Hygiene.Preview(proposal.Value, proposedDoor), VillageUITheme.Body);
            if (GUILayout.Button("Autorizza · 6 legni e 4 pietre", VillageUITheme.Button))
            {
                if (dev.BuildNear(proposal.Value, center, proposedCenter)) proposal = null;
                else proposalError = "Controlla costruttori e materiali. Se il lotto è cambiato, ripeti la valutazione.";
                GUIUtility.ExitGUI();
            }
        }
        private static readonly VillageBuilding[] CityShops = System.Array.FindAll(
            (VillageBuilding[])System.Enum.GetValues(typeof(VillageBuilding)), k => k >= VillageBuilding.Sheepfold && k <= VillageBuilding.Jeweller);
        private static readonly VillageBuilding[] GrainWorkshops = { VillageBuilding.Mill, VillageBuilding.Bakery, VillageBuilding.Coop };
        private static readonly VillageBuilding[] MetalWorkshops = { VillageBuilding.Kiln, VillageBuilding.Foundry, VillageBuilding.Forge };

        private static void DrawWorkshopButtons(VillageDevelopment dev, VillageBuilding[] kinds)
        {
            foreach (var kind in kinds)
            {
                if (kind == VillageBuilding.Forge && !dev.Production.Smithy.Unlocked)
                {
                    GUILayout.Label("La fucina si sblocca al primo lingotto.", VillageUITheme.Muted);
                    continue;
                }
                var site = dev.Production.Site(VillageProduction.Job(kind));
                if (GUILayout.Button((site == null ? "Costruisci · " : "Apri · ") + VillageProduction.Title(kind), VillageUITheme.Button))
                {
                    if (site == null) dev.Build(kind);
                    else dev.Inspect(site);
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawPayroll()
        {
            var economy = village.Economy;
            if (!economy.WagesActive)
            {
                if (village.Development.Production.Market?.IsComplete != true)
                    GUILayout.Label("Completa il mercato per attivare gli stipendi.", VillageUITheme.Muted);
                else
                {
                    GUILayout.Label("Dall’attivazione ogni incarico matura una paga. Alle 06:00 i fondi mancanti diventano arretrati.", VillageUITheme.Body);
                    if (GUILayout.Button("Attiva gli stipendi", VillageUITheme.Button))
                    { economy.Activate(); GUIUtility.ExitGUI(); }
                }
            }
            economy.Payroll.DrawPanel(coordinator.EconomicCounts(), village.TradeOffer.Treasury);
        }

        private void DrawMarket()
        {
            var economy = village.Economy;
            var production = village.Development.Production;
            if (production.Market?.IsComplete != true)
                GUILayout.Label("Completa il mercato in Costruzioni.", VillageUITheme.Muted);
            else
            {
                production.DrawAssignment(Trade.Merchant);
                GUILayout.Label(!economy.Open ? "Banco chiuso · in attesa del mercante" :
                    !economy.WagesActive ? "Per gli acquisti interni attiva gli stipendi." : "Banco aperto", VillageUITheme.Body);
                if (population.Hungry || population.RecoverySecondsRemaining > 0)
                    GUILayout.Label("Vendite sospese durante fame e recupero.", VillageUITheme.Muted);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("−30", VillageUITheme.QuietButton))
                    economy.SetReserveSeconds(economy.ReserveSeconds - 30);
                GUILayout.Label($"Autonomia · {economy.ReserveSeconds} s", VillageUITheme.Body);
                if (GUILayout.Button("+30", VillageUITheme.QuietButton))
                    economy.SetReserveSeconds(economy.ReserveSeconds + 30);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("−1", VillageUITheme.QuietButton))
                    economy.SetBreadReserve(economy.BreadReserve - 1);
                GUILayout.Label($"Riserva · {economy.BreadReserve} pani", VillageUITheme.Body);
                if (GUILayout.Button("+1", VillageUITheme.QuietButton))
                    economy.SetBreadReserve(economy.BreadReserve + 1);
                GUILayout.EndHorizontal();
                GUILayout.Label($"Pane vendibile · {economy.AvailableBread}   Esportato · {economy.ExportedBread}/{VillageEconomy.DailyExportLimit}", VillageUITheme.Muted);
                int lot = Mathf.Min(5, economy.ExportLimit);
                if (lot > 0)
                {
                    GUILayout.Label("Acquirente esterno · 2 dracme per pane", VillageUITheme.Muted);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Esporta 1", VillageUITheme.Button))
                    { economy.Export(1); GUIUtility.ExitGUI(); }
                    if (lot > 1 && GUILayout.Button($"Esporta {lot}", VillageUITheme.Button))
                    { economy.Export(lot); GUIUtility.ExitGUI(); }
                    GUILayout.EndHorizontal();
                }
            }
            economy.Market.DrawPanel();
        }

        private void DrawTreasury()
        {
            var trade = village.TradeOffer;
            var ledger = village.Resources;
            var balance = trade.Treasury.BalanceCents / 100m;
            GUILayout.Label($"Saldo · {balance:0.00} dracme", VillageUITheme.Title);
            GUILayout.Label($"Riserva paghe · {village.Economy.Payroll.ReservedCents / 100m:0.00} dracme", VillageUITheme.Muted);
            GUILayout.Label("Prima offerta commerciale", VillageUITheme.Body);
            GUILayout.Label($"Deposito · {ledger.StoredWood} legni · {ledger.StoredStone}/{ResourceLedger.StoneCapacity} pietre", VillageUITheme.Muted);
            var wood = VillageTrade.WoodLimit - trade.WoodSold;
            var stone = VillageTrade.StoneLimit - trade.StoneBought;
            var enabled = GUI.enabled;
            GUI.enabled = enabled && trade.CanSellWood(ledger);
            if (GUILayout.Button($"Vendi 1 legno · +1 dracma ({wood} rimasti)", VillageUITheme.Button))
            {
                if (trade.SellWood(ledger)) village.Economy.Settle();
                GUIUtility.ExitGUI();
            }
            GUI.enabled = enabled && trade.CanBuyStone(ledger, village.Economy.Payroll.ReservedCents);
            if (GUILayout.Button($"Compra 1 pietra · −3 dracme ({stone} rimaste)", VillageUITheme.Button))
            {
                trade.BuyStone(ledger, village.Economy.Payroll.ReservedCents);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = enabled;
            GUILayout.Label(wood + stone == 0 ? "Offerta conclusa." :
                "Offerta unica. Per comprare servono fondi e spazio nel deposito.", VillageUITheme.Muted);
            GUILayout.Label("Ultimi movimenti", VillageUITheme.Body);
            GUILayout.Label(trade.Treasury.Summary, VillageUITheme.Muted);
        }

        private void DrawGovernment()
        {
            var dev = village == null ? null : village.Development;
            GUILayout.Label("Governo del villaggio", VillageUITheme.Title);
            if (dev == null || dev.Era < 2)
            {
                GUILayout.Label("Udienze, politiche di accoglienza e amministratore saranno disponibili dalla seconda era.", VillageUITheme.Muted);
                return;
            }
            if (dev != null && population != null && dev.Era >= 2)
            {
                GUILayout.Label(population.ArrivalStatus, VillageUITheme.Body);
                if (GUILayout.Button(population.ArrivalsAllowed ? "Sospendi arrivi" : "Consenti arrivi", VillageUITheme.Button)) { dev.ToggleArrivals(); GUIUtility.ExitGUI(); }
                GUILayout.Label("La sospensione ferma solo gli arrivi dall’esterno. Le nascite richiedono un letto libero.", VillageUITheme.Muted);
                if (Petitions != null && Petitions.Outcome(Petition.Families) == PetitionOutcome.Reserve)
                {
                    population.RequireArrivalReserve = GUILayout.Toggle(population.RequireArrivalReserve, "Riserva per gli arrivi", VillageUITheme.Toggle);
                    if (population.RequireArrivalReserve)
                        GUILayout.Label("Scorta minima per accogliere un abitante: " + population.ArrivalReserve + " razioni.", VillageUITheme.Muted);
                }
            }
            if (village != null)
            {
                var steward = village.GetComponent<VillageSteward>();
                if (steward != null) steward.DrawPanel();
            }
        }

        private void DrawAssignmentRow(string title, int count, bool lumberjacks)
        {
            DrawJobRow(title, count, lumberjacks ? 0 : 1);
        }

        private void DrawJobRow(string title, int count, int job)
        {
            var s = VillageUILayout.Scale;
            GUILayout.BeginHorizontal();
            var icon = GUILayoutUtility.GetRect(28 * s, 38 * s, GUILayout.Width(28 * s));
            VillageUITheme.Icon(new Rect(icon.x, icon.y + 7 * s, 25 * s, 25 * s), job == 2 ? 4 : job == 0 ? 5 : job == 1 ? 6 : 1);
            var relevant = tutorial != null && tutorial.CanShowGuide && tutorial.RelevantJob == title;
            var previous = GUI.contentColor;
            if (relevant) GUI.contentColor = VillageUITheme.Gold;
            var jobStyle = new GUIStyle(VillageUITheme.Body) { fontSize = VillageUITheme.Px(22) };
            GUILayout.Label(title, jobStyle, GUILayout.MinWidth(72f * s), GUILayout.ExpandWidth(true), GUILayout.Height(38f * s));
            GUI.contentColor = previous;
            var enabled = GUI.enabled;
            GUI.enabled = enabled && count > 0;
            if (GUILayout.Button("−", VillageUITheme.Button, GUILayout.Width(34f * s))) ChangeJob(job, -1);
            GUI.enabled = enabled;
            GUILayout.Label(count.ToString(), VillageUITheme.Number, GUILayout.Width(25f * s), GUILayout.Height(38f * s));
            GUI.enabled = enabled && coordinator.Unassigned > 0;
            previous = GUI.contentColor;
            if (relevant && GUI.enabled) GUI.contentColor = VillageUITheme.Gold;
            if (GUILayout.Button("+", VillageUITheme.Button, GUILayout.Width(34f * s))) ChangeJob(job, 1);
            GUI.contentColor = previous;
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            VillageUITheme.Rule(GUILayoutUtility.GetRect(1, s, GUILayout.ExpandWidth(true)));
            GUILayout.Space(2f * s);
        }

        private void ChangeJob(int job, int delta)
        {
            coordinator.TrySetAssignments(coordinator.Lumberjacks + (job == 0 ? delta : 0),
                coordinator.Builders + (job == 1 ? delta : 0), coordinator.Gatherers + (job == 2 ? delta : 0),
                coordinator.StoneGatherers + (job == 3 ? delta : 0),
                coordinator.Farmers + (job == 4 ? delta : 0), coordinator.Researchers + (job == 5 ? delta : 0));
        }

        private string GetHudConstructionStatus()
        {
            if (village == null || village.HouseCount == 0) return "0";
            return village.CompletedHouseCount + "/" + village.HouseCount +
                (village.ActiveHouseCount > 0 ? " (" + village.ActiveHouseCount + " in corso)" : "");
        }

        private void OnDisable() { Time.timeScale = 1f; }
    }
}
