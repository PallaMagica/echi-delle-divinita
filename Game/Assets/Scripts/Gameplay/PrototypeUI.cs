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
        private Vector2 workScroll;
        private Vector2 researchScroll;
        public bool IsResearchOpen => researchOpen;
        private bool compactWorkSelected;
        public bool ShowTutorialPanel => Screen.width >= 760 || !compactWorkSelected;
        private bool DebugOpen => village != null && village.GetComponent<DebugToolsUI>() is DebugToolsUI debug && debug.IsOpen;
        private bool HasGuide => tutorial != null && tutorial.CanShowGuide;
        private bool ShowWorkPanel => coordinator != null && !DebugOpen &&
            (Screen.width >= 760 || !HasGuide || compactWorkSelected);
        private float PanelsTop => Screen.width < 760 ? 126f : 106f;
        private Rect ResearchToggleRect => new Rect(Mathf.Max(12f, Screen.width - 142f), Screen.height - 42f, 130f, 30f);
        private Rect CompactToggleRect => new Rect((Screen.width - 110f) * .5f, Screen.height - 42f, 110f, 30f);
        private Rect WorkPanelRect => new Rect(Mathf.Max(12f, Screen.width - 292f), PanelsTop,
            Mathf.Min(280f, Screen.width - 24f), Mathf.Max(1f, Mathf.Min(350f, Screen.height - PanelsTop - 60f)));

        public bool BlocksWorldInput(Vector2 guiPoint) => researchOpen ||
            (village != null && village.Development != null && village.Development.BlocksWorldInput(guiPoint)) ||
            new Rect(12f, 12f, Screen.width - 24f, PanelsTop - 24f).Contains(guiPoint) ||
            ResearchToggleRect.Contains(guiPoint) ||
            (Screen.width < 760 && HasGuide && CompactToggleRect.Contains(guiPoint)) ||
            (ShowWorkPanel && WorkPanelRect.Contains(guiPoint)) ||
            (tutorial != null && tutorial.BlocksWorldInput(guiPoint));

        private void Update()
        {
            if (researchOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                researchOpen = false;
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
        }

        public void SetWorkers(WorkerController[] villagers)
        {
            workers = villagers;
        }

        private void OnGUI()
        {
            if (workers == null || ledger == null) return;
            DrawHud();
            if (GUI.Button(ResearchToggleRect, researchOpen ? "Chiudi ricerche" : "Ricerche", VillageUITheme.Button))
            {
                researchOpen = !researchOpen;
                GUIUtility.ExitGUI();
            }
            if (researchOpen)
            {
                DrawResearch();
                return;
            }
            if (Screen.width < 760 && HasGuide && !DebugOpen &&
                GUI.Button(CompactToggleRect, compactWorkSelected ? "Obiettivo" : "Lavori", VillageUITheme.Button))
            {
                compactWorkSelected = !compactWorkSelected;
                GUIUtility.ExitGUI();
            }
            if (ShowWorkPanel) DrawWorkAssignments();
            var debug = village == null ? null : village.GetComponent<DebugToolsUI>();
            if (tutorial == null && (debug == null || !debug.IsOpen)) DrawIntroduction();
        }

        private void DrawResearch()
        {
            VillageUITheme.Ensure();
            var panel = new Rect(12f, PanelsTop, Mathf.Max(1f, Screen.width - 24f),
                Mathf.Max(1f, Screen.height - PanelsTop - 50f));
            VillageUITheme.DrawPanel(panel);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 10f, panel.width - 110f, 28f),
                "Albero delle ricerche", VillageUITheme.Title);
            if (GUI.Button(new Rect(panel.xMax - 84f, panel.y + 10f, 70f, 30f),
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
            var canvas = new Rect(0f, 0f, Mathf.Max(1000f, viewport.width - 18f), 660f);
            researchScroll = GUI.BeginScrollView(viewport, researchScroll, canvas);
            var tools = new Rect(24f, 24f, 270f, 250f);
            var masonry = new Rect(366f, 24f, 270f, 250f);
            var hidden = new Rect(708f, 67f, 250f, 164f);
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
                ledger.FreeStoneSpace == 0 ? "Deposito pieno: libera spazio dal pannello lavori." :
                "Estrai dalle rocce. I ciottoli non contano.", VillageUITheme.Muted);
            GUILayout.EndArea();

            VillageUITheme.DrawPanel(hidden);
            GUILayout.BeginArea(new Rect(hidden.x + 14f, hidden.y + 14f, hidden.width - 28f, hidden.height - 28f));
            VillageUITheme.Badge("DA RIVELARE", VillageUITheme.MutedText);
            GUILayout.Label("Conoscenze nascoste", VillageUITheme.Title);
            GUILayout.Space(8f);
            GUILayout.Label("Nuove scoperte si riveleranno con il progresso del villaggio.", VillageUITheme.Muted);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(24, 315, 900, 325));
            if (village.Development != null)
            {
                var dev = village.Development;
                GUILayout.Label("Passaggio d'era", VillageUITheme.Title);
                GUILayout.Label(dev.EraRequirements, VillageUITheme.Body);
                GUILayout.Label(dev.Era == 1 ? "La seconda era abilita sapere, agricoltura, granaio e accoglienza" : "Era del villaggio raggiunta", VillageUITheme.Body);
                if (dev.Era >= 2)
                {
                    GUILayout.Label("Agricoltura - campi e contadini", VillageUITheme.Title);
                    GUILayout.Label("Casa del sapere completata; avvio 4 legni e 2 pietre; " + dev.ResearchWorkRequired + " secondi di lavoro", VillageUITheme.Body);
                    GUILayout.Label("Avanzamento " + (dev.ResearchProgress * 100).ToString("0") + "%", VillageUITheme.Body);
                    if (!dev.AgricultureUnlocked && GUILayout.Button(dev.ResearchPaid ? "Riprendi agricoltura" : "Avvia agricoltura")) { dev.StartAgriculture(); GUIUtility.ExitGUI(); }
                    if (dev.ResearchPaid && !dev.AgricultureUnlocked && GUILayout.Button("Sospendi agricoltura")) { dev.PauseResearch(); GUIUtility.ExitGUI(); }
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
            VillageUITheme.Fill(new Rect(inner.x, inner.y, inner.width, 4f), accent);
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

        private void DrawHud()
        {
            VillageUITheme.Ensure();
            var compact = Screen.width < 760;
            var bar = new Rect(12f, 12f, Screen.width - 24f, compact ? 102f : 82f);
            VillageUITheme.DrawPanel(bar);
            var left = bar.x + 12f;
            var width = bar.width - 24f;
            var cell = width / 4f;
            var residents = population == null ? "?" : population.Current.ToString();
            var beds = population == null ? "?" : population.Capacity.ToString();
            DrawHudStat(new Rect(left, bar.y + 7, cell, 43), "ABITANTI / RIPARI", residents + " / " + beds, false);
            DrawHudStat(new Rect(left + cell, bar.y + 7, cell, 43), "LEGNO", ledger.StoredWood + " / " + ledger.WoodCapacity, false);
            DrawHudStat(new Rect(left + cell * 2, bar.y + 7, cell, 43), "PIETRA", ledger.StoredStone + " / " + ResourceLedger.StoneCapacity, false);
            DrawHudStat(new Rect(left + cell * 3, bar.y + 7, cell, 43), "CIBO", ledger.StoredFood + " / " + ledger.CurrentFoodCapacity,
                population != null && population.FoodState != FoodSupplyState.Regular);
            VillageUITheme.Fill(new Rect(left, bar.y + 51, width, 1), new Color(.3f, .36f, .27f));
            var status = "Liberi " + (coordinator == null ? 0 : coordinator.Unassigned) + "   \u00b7   Case " + GetHudConstructionStatus();
            if (!compact) status += "   \u00b7   " + (village == null ? "" : village.HousingStatus);
            GUI.Label(new Rect(left, bar.y + 56, Mathf.Max(1f, width - 196f), 21), status, VillageUITheme.Muted);
            DrawSimulationSpeed(new Rect(left + width - 190f, bar.y + 54f, 190f, 25f));
            if (compact) GUI.Label(new Rect(left, bar.y + 77, width, 21), village == null ? "" : village.HousingStatus, VillageUITheme.Muted);
        }

        private void DrawSimulationSpeed(Rect rect)
        {
            var speed = Time.timeScale;
            var label = Mathf.Approximately(speed, 0f) ? "Pausa" : "Tempo \u00d7" + speed.ToString("0.##");
            GUI.Label(new Rect(rect.x, rect.y + 2f, 70f, 21f), label, VillageUITheme.Muted);
            for (var multiplier = 1; multiplier <= 3; multiplier++)
            {
                var button = new Rect(rect.x + 70f + (multiplier - 1) * 41f, rect.y, 38f, rect.height);
                var active = Mathf.Approximately(speed, multiplier);
                var previous = GUI.contentColor;
                if (active) GUI.contentColor = VillageUITheme.Gold;
                if (GUI.Button(button, "\u00d7" + multiplier, active ? VillageUITheme.Button : VillageUITheme.QuietButton))
                    Time.timeScale = multiplier;
                GUI.contentColor = previous;
                if (active)
                    VillageUITheme.Fill(new Rect(button.x + 7f, button.yMax - 3f, button.width - 14f, 2f), VillageUITheme.Gold);
            }
        }

        private void DrawHudStat(Rect rect, string label, string value, bool warning)
        {
            GUI.Label(new Rect(rect.x, rect.y, rect.width, 16), label, VillageUITheme.Eyebrow);
            var previous = GUI.contentColor;
            if (warning) GUI.contentColor = VillageUITheme.Warning;
            GUI.Label(new Rect(rect.x, rect.y + 16, rect.width, 25), value, VillageUITheme.Number);
            GUI.contentColor = previous;
        }

        private void DrawWorkAssignments()
        {
            if (coordinator == null) return;
            var layoutChanged = false;
            VillageUITheme.Ensure();
            VillageUITheme.DrawPanel(WorkPanelRect);
            GUILayout.BeginArea(new Rect(WorkPanelRect.x + 1, WorkPanelRect.y + 1, WorkPanelRect.width - 2, WorkPanelRect.height - 2), VillageUITheme.Panel);
            workScroll = GUILayout.BeginScrollView(workScroll);
            GUILayout.Label("I lavori del villaggio", VillageUITheme.Title);
            GUILayout.Label(coordinator.Unassigned + " abitanti disponibili", VillageUITheme.Body);
            GUILayout.Space(6f);
            DrawAssignmentRow("Boscaioli", coordinator.Lumberjacks, true);
            DrawAssignmentRow("Costruttori", coordinator.Builders, false);
            DrawJobRow("Raccoglitori", coordinator.Gatherers, 2);
            var stoneJob = village != null && village.Research != null && village.Research.PrimitiveToolsUnlocked
                ? "Pietra" : "Ciottoli";
            DrawJobRow(stoneJob, coordinator.StoneGatherers, 3);
            if (village.Development != null && village.Development.Era >= 2)
            {
                GUILayout.Label("Ricercatori " + coordinator.Researchers + " | Contadini " + coordinator.Farmers, VillageUITheme.Body);
                GUILayout.Label("Clicca gli edifici per assegnare i lavoratori", VillageUITheme.Muted);
            }
            GUILayout.Space(6f);
            GUILayout.Label(coordinator.Unassigned == 0 ? "Tutti al lavoro. Usa - per ridistribuire gli abitanti." :
                "Usa + per assegnare un abitante.", VillageUITheme.Muted);
            if (population != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Alimentazione: " + population.FoodStatus, VillageUITheme.Body);
                GUILayout.Label("Fabbisogno " + population.RequiredFoodPerMinute.ToString("0.#") +
                    " /min di gioco", VillageUITheme.Muted);
                GUILayout.Label("Consegne " + population.DeliveredFoodPerMinute.ToString("0.#") +
                    " /min  ·  Consumo " + population.ConsumedFoodPerMinute.ToString("0.#") + " /min", VillageUITheme.Muted);
                GUILayout.Label("Media su " + population.StatisticsDurationSeconds.ToString("0") + " s di gioco (max 120)",
                    VillageUITheme.Muted);
                GUILayout.Label("Autonomia: " + population.FoodAutonomySeconds.ToString("0") +
                    " s senza rifornimenti", VillageUITheme.Muted);
                if (population.PendingRations > 0 || population.MissedRationsRecently > 0)
                    GUILayout.Label("Razioni in attesa: " + population.PendingRations + "  ·  Mancate: " +
                        population.MissedRationsRecently, VillageUITheme.Muted);
                if (ledger.FreeFoodSpace == 0)
                    GUILayout.Label("Deposito pieno: le consegne non indicano la capacità massima di raccolta.", VillageUITheme.Muted);
                GUILayout.Label(population.ArrivalStatus, VillageUITheme.Muted);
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
                        layoutChanged = true;
                    }
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Conferma scarto", VillageUITheme.Button))
                    {
                        ledger.TryConsumeStone(5);
                        confirmStoneDiscard = false;
                        layoutChanged = true;
                    }
                    if (GUILayout.Button("Annulla", VillageUITheme.QuietButton))
                    {
                        confirmStoneDiscard = false;
                        layoutChanged = true;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else confirmStoneDiscard = false;
            DrawDevelopment();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (layoutChanged) GUIUtility.ExitGUI();
        }

        private void DrawDevelopment()
        {
            var dev = village.Development;
            if (dev == null) return;
            GUILayout.Space(10);
            GUILayout.Label(dev.Era == 1 ? "Prima era" : "Era del villaggio", VillageUITheme.Title);
            GUILayout.Label(dev.EraRequirements, VillageUITheme.Muted);
            if (village.Research.StoneHousesUnlocked)
            {
                GUILayout.Label("Case di pietra: +1 posto, costo " + dev.UpgradeCost + " pietre per casa", VillageUITheme.Body);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Riserva -")) { dev.StoneReserve = Mathf.Max(0, dev.StoneReserve - 1); GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.StoneReserve.ToString(), VillageUITheme.Body);
                if (GUILayout.Button("Riserva +")) { dev.StoneReserve = Mathf.Min(ResourceLedger.StoneCapacity - dev.UpgradeCost, dev.StoneReserve + 1); GUIUtility.ExitGUI(); }
                GUILayout.EndHorizontal();
                if (!dev.CampaignActive && GUILayout.Button("Avvia miglioramenti")) { dev.StartCampaign(); GUIUtility.ExitGUI(); }
                if (dev.CampaignActive && GUILayout.Button(dev.CampaignPaused ? "Riprendi campagna" : "Sospendi campagna")) { dev.ToggleCampaign(); GUIUtility.ExitGUI(); }
                if (GUILayout.Button(dev.WantsUpgradeFirst ? "Priorita: miglioramenti" : "Priorita: nuove case")) { dev.WantsUpgradeFirst = !dev.WantsUpgradeFirst; GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.CampaignStatus + " | Restano " + dev.CampaignRemaining, VillageUITheme.Muted);
            }
            if (dev.Era < 2) return;
            if (GUILayout.Button(population.ArrivalsAllowed ? "Sospendi arrivi" : "Consenti arrivi")) { dev.ToggleArrivals(); GUIUtility.ExitGUI(); }
            GUILayout.Label("Edifici: 6 legni e 4 pietre ciascuno", VillageUITheme.Muted);
            if (dev.ResearchHall == null && GUILayout.Button("Costruisci casa del sapere")) { dev.Build(VillageBuilding.ResearchHall); GUIUtility.ExitGUI(); }
            if (dev.Granary == null && GUILayout.Button("Costruisci granaio (+" + dev.GranaryBonus + " cibo)")) { dev.Build(VillageBuilding.Granary); GUIUtility.ExitGUI(); }
            GUILayout.Label("Capienza cibo " + ledger.CurrentFoodCapacity, VillageUITheme.Muted);
            if (dev.ResearchHall != null && !dev.ResearchHall.IsComplete) GUILayout.Label("Casa del sapere in costruzione", VillageUITheme.Muted);
            if (dev.Granary != null && !dev.Granary.IsComplete) GUILayout.Label("Granaio in costruzione", VillageUITheme.Muted);
            if (dev.ResearchHall != null && dev.ResearchHall.IsComplete)
            {
                GUILayout.Label("Agricoltura: " + Mathf.Min(100, dev.ResearchProgress * 100).ToString("0") + "%", VillageUITheme.Body);
                GUILayout.Label("4 legni, 2 pietre; " + dev.ResearchWorkRequired + " secondi di ricerca", VillageUITheme.Muted);
                if (!dev.AgricultureUnlocked && GUILayout.Button(dev.ResearchPaid ? "Riprendi ricerca" : "Avvia agricoltura")) { dev.StartAgriculture(); GUIUtility.ExitGUI(); }
                if (dev.ResearchPaid && !dev.ResearchPaused && !dev.AgricultureUnlocked && GUILayout.Button("Sospendi ricerca")) { dev.PauseResearch(); GUIUtility.ExitGUI(); }
            }
            if (dev.AgricultureUnlocked)
            {
                if (GUILayout.Button("Traccia campo (max 15 tile)")) { dev.BeginFieldPlacement(); GUIUtility.ExitGUI(); }
                GUILayout.Label(dev.FieldDescription, VillageUITheme.Muted);
                foreach (var field in dev.Fields)
                    GUILayout.Label(field.name + " - " + field.Status + (field.Stage == CropStage.Growing ? " " + field.RemainingGrowth.ToString("0") + " s" : "") + " | raccolto " + field.Stock, VillageUITheme.Muted);
            }
            GUILayout.Label(dev.Message, VillageUITheme.Muted);
        }

        private void DrawAssignmentRow(string title, int count, bool lumberjacks)
        {
            DrawJobRow(title, count, lumberjacks ? 0 : 1);
        }

        private void DrawJobRow(string title, int count, int job)
        {
            GUILayout.BeginHorizontal();
            var relevant = tutorial != null && tutorial.CanShowGuide && tutorial.RelevantJob == title;
            var previous = GUI.contentColor;
            if (relevant) GUI.contentColor = VillageUITheme.Gold;
            GUILayout.Label(title, VillageUITheme.Body, GUILayout.MinWidth(72f), GUILayout.ExpandWidth(true), GUILayout.Height(30f));
            GUI.contentColor = previous;
            var enabled = GUI.enabled;
            GUI.enabled = enabled && count > 0;
            if (GUILayout.Button("-", VillageUITheme.Button, GUILayout.Width(30f))) ChangeJob(job, -1);
            GUI.enabled = enabled;
            GUILayout.Label(count.ToString(), VillageUITheme.Number, GUILayout.Width(25f), GUILayout.Height(30f));
            GUI.enabled = enabled && coordinator.Unassigned > 0;
            previous = GUI.contentColor;
            if (relevant && GUI.enabled) GUI.contentColor = VillageUITheme.Gold;
            if (GUILayout.Button("+", VillageUITheme.Button, GUILayout.Width(30f))) ChangeJob(job, 1);
            GUI.contentColor = previous;
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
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
