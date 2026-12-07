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
            var panel = new Rect(12f, PanelsTop, Mathf.Max(1f, Screen.width - 24f), Mathf.Max(1f, Screen.height - PanelsTop - 50f));
            VillageUITheme.DrawPanel(panel);
            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 12f, panel.width - 28f, panel.height - 24f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Le conoscenze del villaggio", VillageUITheme.Title);
            GUILayout.FlexibleSpace();
            var closeResearch = GUILayout.Button("Chiudi", VillageUITheme.QuietButton, GUILayout.Width(70f));
            GUILayout.EndHorizontal();
            researchScroll = GUILayout.BeginScrollView(researchScroll, false, true);
            GUILayout.Label("Il villaggio impara facendo. Le scoperte sono automatiche e non consumano scorte.", VillageUITheme.Body);
            GUILayout.Space(10f);
            var research = village == null ? null : village.Research;
            if (research != null)
            {
                BeginResearchCard("Utensili primitivi", research.PrimitiveToolsUnlocked ? "COMPLETATA" : "IN CORSO",
                    "Permette agli abitanti di estrarre pietra dalle rocce.", "Raccolta automatica");
                VillageUITheme.ProgressBar("Legno consegnato", ledger.TotalDeposited, research.RequiredWood);
                VillageUITheme.ProgressBar("Ciottoli consegnati", ledger.TotalPebblesDeposited, research.RequiredPebbles);
                GUILayout.Label(research.PrimitiveToolsUnlocked ? "Scoperta acquisita: le rocce sono lavorabili." :
                    "Assegna boscaioli e raccoglitori di ciottoli per soddisfare entrambi i requisiti.", VillageUITheme.Muted);
                GUILayout.EndVertical();
                GUILayout.Space(10f);
                BeginResearchCard("Lavorazione della pietra", research.StoneHousesUnlocked ? "COMPLETATA" :
                    research.PrimitiveToolsUnlocked ? "IN CORSO" : "BLOCCATA",
                    "Sblocca la conoscenza delle case di pietra, con spazio per due abitanti.",
                    "Prerequisito: Utensili primitivi");
                VillageUITheme.ProgressBar("Pietra estratta e consegnata", research.MasonryStoneProgress, research.RequiredExtractedStone);
                GUILayout.Label(research.StoneHousesUnlocked ? "Conoscenza acquisita: case di pietra sbloccate." :
                    research.PrimitiveToolsUnlocked ? (ledger.FreeStoneSpace == 0 ?
                    "Deposito pieno: libera spazio dal pannello lavori per ricevere pietra estratta." :
                    "Estrai dalle rocce e porta la pietra al deposito. I ciottoli non contano.") :
                    "Completa Utensili primitivi per iniziare a estrarre pietra dalle rocce.", VillageUITheme.Muted);
                GUILayout.EndVertical();
                GUILayout.Space(10f);
                GUILayout.BeginVertical(VillageUITheme.Card);
                VillageUITheme.Badge("CONOSCENZE ANCORA NASCOSTE", VillageUITheme.MutedText);
                GUILayout.Label("Le scoperte pi\u00f9 lontane si riveleranno con il progresso del villaggio.", VillageUITheme.Muted);
                GUILayout.EndVertical();
            }
            else GUILayout.Label("Fonda il villaggio per iniziare le prime scoperte.", VillageUITheme.Body);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (closeResearch)
            {
                researchOpen = false;
                GUIUtility.ExitGUI();
            }
        }

        private void BeginResearchCard(string title, string status, string benefit, string requirement)
        {
            GUILayout.BeginVertical(VillageUITheme.Card);
            VillageUITheme.Badge(status, status == "COMPLETATA" ? VillageUITheme.Success :
                status == "BLOCCATA" ? VillageUITheme.MutedText : VillageUITheme.Gold);
            GUILayout.Label(title, VillageUITheme.Title);
            GUILayout.Label(benefit, VillageUITheme.Body);
            GUILayout.Label(requirement, VillageUITheme.Muted);
            GUILayout.Space(8f);
            GUILayout.Label("CONSEGNE CUMULATIVE", VillageUITheme.Eyebrow);
        }

        private void DrawIntroduction()
        {
            if (introductionDismissed || (village != null && village.CompletedHouseCount > 0)) return;
            var width = Mathf.Min(430f, Screen.width - 24f);
            VillageUITheme.Ensure();
            GUILayout.BeginArea(new Rect(12f, PanelsTop, width, 145f), VillageUITheme.Panel);
            GUILayout.BeginHorizontal();
            GUILayout.Label("IL PRIMO VILLAGGIO", VillageUITheme.Eyebrow);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", VillageUITheme.QuietButton, GUILayout.Width(30f))) introductionDismissed = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Assegna raccoglitori per funghi e bacche, boscaioli per il legno.", VillageUITheme.Body);
            GUILayout.Label("Assegna un costruttore: le case nascono quando mancano posti.", VillageUITheme.Body);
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
            DrawHudStat(new Rect(left, bar.y + 7, cell, 43), "ABITANTI / POSTI", residents + " / " + beds, false);
            DrawHudStat(new Rect(left + cell, bar.y + 7, cell, 43), "LEGNO", ledger.StoredWood + " / " + ledger.WoodCapacity, false);
            DrawHudStat(new Rect(left + cell * 2, bar.y + 7, cell, 43), "PIETRA", ledger.StoredStone + " / " + ResourceLedger.StoneCapacity, false);
            DrawHudStat(new Rect(left + cell * 3, bar.y + 7, cell, 43), "CIBO", ledger.StoredFood + " / " + ResourceLedger.FoodCapacity, population != null && population.Hungry);
            VillageUITheme.Fill(new Rect(left, bar.y + 51, width, 1), new Color(.3f, .36f, .27f));
            var status = "Liberi " + (coordinator == null ? 0 : coordinator.Unassigned) + "   \u00b7   Case " + GetHudConstructionStatus();
            if (!compact) status += "   \u00b7   " + (village == null ? "" : village.HousingStatus);
            GUI.Label(new Rect(left, bar.y + 56, width, 21), status, VillageUITheme.Muted);
            if (compact) GUI.Label(new Rect(left, bar.y + 77, width, 21), village == null ? "" : village.HousingStatus, VillageUITheme.Muted);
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
            GUILayout.Space(6f);
            GUILayout.Label(coordinator.Unassigned == 0 ? "Tutti al lavoro. Usa - per ridistribuire gli abitanti." :
                "Usa + per assegnare un abitante.", VillageUITheme.Muted);
            if (population != null && population.Hungry)
                GUILayout.Label("Cibo insufficiente: crescita sospesa.", VillageUITheme.Body);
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
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (layoutChanged) GUIUtility.ExitGUI();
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
                coordinator.StoneGatherers + (job == 3 ? delta : 0));
        }

        private string GetHudConstructionStatus()
        {
            if (village == null || village.HouseCount == 0) return "0";
            return village.CompletedHouseCount + "/" + village.HouseCount +
                (village.ActiveHouseCount > 0 ? " (" + village.ActiveHouseCount + " in corso)" : "");
        }

    }
}
