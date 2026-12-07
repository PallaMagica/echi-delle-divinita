using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    public sealed class PrototypeUI : MonoBehaviour
    {
        private static readonly Color OverlayTint = new Color(.08f, .11f, .13f, .92f);
        private static readonly Color PanelTint = new Color(.16f, .22f, .19f, .98f);
        private static readonly Color AccentTint = new Color(.78f, .61f, .33f, 1f);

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
        private GUIStyle researchText;
        private GUIStyle researchTitle;
        private GUIStyle researchStatus;
        private Texture2D cloudDisc;
        public bool IsResearchOpen => researchOpen;
        private float PanelsTop => Screen.width < 600 ? 104f : 80f;
        private Rect ResearchToggleRect => new Rect(Mathf.Max(12f, Screen.width - 142f), Screen.height - 38f, 130f, 28f);
        private Rect WorkPanelRect => new Rect(Mathf.Max(12f, Screen.width - 292f), PanelsTop, 280f,
            Mathf.Max(80f, Mathf.Min(310f, tutorial != null && tutorial.IsGuidanceVisible && Screen.width < 760
                ? VillageTutorial.GuideRect.y - PanelsTop - 12f : Screen.height - PanelsTop - 60f)));

        public bool BlocksWorldInput(Vector2 guiPoint) => researchOpen || ResearchToggleRect.Contains(guiPoint) ||
            (coordinator != null && WorkPanelRect.Contains(guiPoint)) ||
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
            if (GUI.Button(ResearchToggleRect, researchOpen ? "Chiudi ricerche" : "Ricerche"))
            {
                researchOpen = !researchOpen;
                GUIUtility.ExitGUI();
            }
            if (researchOpen)
            {
                DrawResearch();
                return;
            }
            DrawWorkAssignments();
            var debug = village == null ? null : village.GetComponent<DebugToolsUI>();
            if (tutorial == null && (debug == null || !debug.IsOpen)) DrawIntroduction();
        }

        private void DrawResearch()
        {
            EnsureResearchStyles();
            var panel = new Rect(12f, PanelsTop, Mathf.Max(1f, Screen.width - 24f), Mathf.Max(1f, Screen.height - PanelsTop - 50f));
            var previousColor = GUI.color;
            GUI.color = OverlayTint;
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 12f, panel.width - 28f, panel.height - 24f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("RICERCHE", researchTitle);
            GUILayout.FlexibleSpace();
            var closeResearch = GUILayout.Button("Chiudi", GUILayout.Width(70f), GUILayout.Height(26f));
            GUILayout.EndHorizontal();
            researchScroll = GUILayout.BeginScrollView(researchScroll, false, true);
            GUILayout.Label("Il villaggio impara facendo. Le scoperte di raccolta si completano automaticamente e non consumano materiali.", researchText);
            GUILayout.Space(10f);
            var research = village == null ? null : village.Research;
            if (research != null)
            {
                DrawResearchCard("Utensili primitivi", research.PrimitiveToolsUnlocked ? "COMPLETATA" : "IN CORSO",
                    "Raccolta automatica", "Permette agli abitanti di estrarre pietra dalle rocce.",
                    "Legno consegnato: " + Mathf.Min(ledger.TotalDeposited, research.RequiredWood) + " / " + research.RequiredWood +
                    "\nCiottoli consegnati: " + Mathf.Min(ledger.TotalPebblesDeposited, research.RequiredPebbles) + " / " + research.RequiredPebbles,
                    research.PrimitiveToolsUnlocked ? "Scoperta acquisita: le rocce sono lavorabili." :
                    "Assegna boscaioli e raccoglitori di ciottoli per soddisfare entrambi i requisiti.");
                GUILayout.Space(10f);
                DrawResearchCard("Lavorazione della pietra", research.StoneHousesUnlocked ? "COMPLETATA" :
                    research.PrimitiveToolsUnlocked ? "IN CORSO" : "BLOCCATA",
                    "Raccolta automatica · Prerequisito: Utensili primitivi",
                    "Sblocca la conoscenza delle case di pietra, con spazio per due abitanti.",
                    "Pietra estratta e consegnata: " + Mathf.Min(research.MasonryStoneProgress, research.RequiredExtractedStone) +
                    " / " + research.RequiredExtractedStone,
                    research.StoneHousesUnlocked ? "Conoscenza acquisita: case di pietra sbloccate." :
                    research.PrimitiveToolsUnlocked ? (ledger.FreeStoneSpace == 0 ?
                    "Deposito pieno: libera spazio dal pannello lavori per ricevere pietra estratta." :
                    "Estrai dalle rocce e porta la pietra al deposito. I ciottoli non contano.") :
                    "Completa Utensili primitivi per iniziare a estrarre pietra dalle rocce.");
                GUILayout.Space(14f);
                DrawHiddenResearch();
            }
            else GUILayout.Label("Fonda il villaggio per iniziare le prime scoperte.", researchText);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (closeResearch)
            {
                researchOpen = false;
                GUIUtility.ExitGUI();
            }
        }

        private void DrawResearchCard(string title, string status, string requirement, string benefit,
            string progress, string guidance)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            var previousColor = GUI.color;
            GUI.color = AccentTint;
            GUILayout.Label(status, researchStatus);
            GUI.color = previousColor;
            GUILayout.Label(title, researchTitle);
            GUILayout.Label(requirement, researchText);
            GUILayout.Space(5f);
            GUILayout.Label(benefit, researchText);
            GUILayout.Space(6f);
            GUILayout.Label(progress, researchText);
            GUILayout.Label(guidance, researchText);
            GUILayout.EndVertical();
        }

        private void DrawHiddenResearch()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            var cloud = GUILayoutUtility.GetRect(1f, 56f, GUILayout.ExpandWidth(true));
            var previousColor = GUI.color;
            GUI.color = new Color(.55f, .62f, .62f, .7f);
            var center = cloud.center;
            GUI.DrawTexture(new Rect(center.x - 73f, center.y - 10f, 65f, 36f), cloudDisc);
            GUI.DrawTexture(new Rect(center.x - 42f, center.y - 25f, 66f, 51f), cloudDisc);
            GUI.DrawTexture(new Rect(center.x - 5f, center.y - 15f, 78f, 41f), cloudDisc);
            GUI.color = previousColor;
            GUILayout.Label("CONOSCENZE ANCORA NASCOSTE", researchStatus);
            GUILayout.Label("Le scoperte piu lontane si riveleranno con il progresso del villaggio.", researchText);
            GUILayout.EndVertical();
        }

        private void EnsureResearchStyles()
        {
            if (researchText != null) return;
            researchText = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 };
            researchTitle = new GUIStyle(researchText) { fontSize = 19, fontStyle = FontStyle.Bold };
            researchStatus = new GUIStyle(researchText) { fontSize = 12, fontStyle = FontStyle.Bold };
            cloudDisc = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[32 * 32];
            for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16f, 16f));
                    pixels[y * 32 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(16f - distance));
                }
            cloudDisc.SetPixels(pixels);
            cloudDisc.Apply();
        }

        private void OnDestroy()
        {
            if (cloudDisc != null) Destroy(cloudDisc);
        }

        private void DrawIntroduction()
        {
            if (introductionDismissed || (village != null && village.CompletedHouseCount > 0)) return;
            var width = Mathf.Min(430f, Screen.width - 24f);
            GUILayout.BeginArea(new Rect(12f, 80f, width, 112f), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("IL PRIMO VILLAGGIO");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", GUILayout.Width(25f))) introductionDismissed = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Assegna raccoglitori per funghi e bacche, boscaioli per il legno.");
            GUILayout.Label("Assegna un costruttore: le case nascono quando mancano posti.");
            GUILayout.Label("Muovi la camera con WASD o le frecce; zoom con la rotella.");
            GUILayout.EndArea();
        }

        private void DrawHud()
        {
            var barHeight = Screen.width < 600 ? 88f : 64f;
            const float sideMargin = 12f;
            var bar = new Rect(sideMargin, sideMargin, Screen.width - sideMargin * 2f, barHeight);
            var previousColor = GUI.color;
            GUI.color = PanelTint;
            GUI.Box(bar, GUIContent.none);
            GUI.color = previousColor;

            GUILayout.BeginArea(new Rect(bar.x + 14f, bar.y + 9f, bar.width - 28f, bar.height - 18f));
            GUILayout.BeginHorizontal();
            var compact = Screen.width < 900;
            GUILayout.Label(compact ? "ECHI" : "ECHI DELLE DIVINITA", GUILayout.Width(compact ? 65 : 165));
            GUILayout.Space(compact ? 4 : 12);

            var residents = population == null ? "?" : population.Current.ToString();
            var beds = population == null ? "?" : population.Capacity.ToString();
            GUILayout.Label("ABITANTI  " + residents + "  POSTI  " + beds, GUILayout.Width(compact ? 145 : 190));
            if (Screen.width < 600)
            {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }
            GUILayout.Label("LEGNO  " + ledger.StoredWood + "/" + ledger.WoodCapacity, GUILayout.Width(compact ? 90 : 115));
            GUILayout.Label("PIETRA  " + ledger.StoredStone + "/" + ResourceLedger.StoneCapacity, GUILayout.Width(compact ? 90 : 115));
            var previousContentColor = GUI.contentColor;
            if (population != null && population.Hungry) GUI.contentColor = new Color(1f, .65f, .4f);
            GUILayout.Label("CIBO  " + ledger.StoredFood + "/" + ResourceLedger.FoodCapacity, GUILayout.Width(compact ? 90 : 115));
            GUI.contentColor = previousContentColor;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("LIBERI  " + (coordinator == null ? 0 : coordinator.Unassigned), GUILayout.Width(compact ? 65 : 100));
            GUILayout.Label("CASE  " + GetHudConstructionStatus(), GUILayout.Width(compact ? 80 : 115));

            GUILayout.Label(village == null ? "" : village.HousingStatus, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawWorkAssignments()
        {
            if (coordinator == null) return;
            var layoutChanged = false;
            GUILayout.BeginArea(WorkPanelRect, GUI.skin.box);
            workScroll = GUILayout.BeginScrollView(workScroll);
            GUILayout.Label("ASSEGNA LAVORI");
            DrawAssignmentRow("Boscaioli", coordinator.Lumberjacks, true);
            DrawAssignmentRow("Costruttori", coordinator.Builders, false);
            GUILayout.BeginHorizontal();
            DrawJobLabel("Raccoglitori");
            if (GUILayout.Button("-", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers - 1);
            GUILayout.Label(coordinator.Gatherers.ToString(), GUILayout.Width(25f));
            if (DrawAddJobButton("Raccoglitori")) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            var stoneJob = village != null && village.Research != null && village.Research.PrimitiveToolsUnlocked
                ? "Pietra" : "Ciottoli";
            DrawJobLabel(stoneJob);
            if (GUILayout.Button("-", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers, coordinator.StoneGatherers - 1);
            GUILayout.Label(coordinator.StoneGatherers.ToString(), GUILayout.Width(25f));
            if (DrawAddJobButton(stoneJob)) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers, coordinator.StoneGatherers + 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Non assegnati: " + coordinator.Unassigned);
            GUILayout.Label("Cibo: " + ledger.StoredFood + "/" + ResourceLedger.FoodCapacity +
                (population != null && population.Hungry ? " - fame: crescita sospesa" : ""));
            if (ledger.FreeStoneSpace == 0 && village != null && village.Research != null &&
                !village.Research.StoneHousesUnlocked)
            {
                GUILayout.Space(5f);
                GUILayout.Label("Deposito di pietra pieno");
                if (!confirmStoneDiscard)
                {
                    if (GUILayout.Button("Scarta 5 pietre"))
                    {
                        confirmStoneDiscard = true;
                        layoutChanged = true;
                    }
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Conferma scarto"))
                    {
                        ledger.TryConsumeStone(5);
                        confirmStoneDiscard = false;
                        layoutChanged = true;
                    }
                    if (GUILayout.Button("Annulla"))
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
            GUILayout.BeginHorizontal();
            DrawJobLabel(title);
            if (GUILayout.Button("-", GUILayout.Width(30f)))
                coordinator.TrySetAssignments(coordinator.Lumberjacks - (lumberjacks ? 1 : 0),
                    coordinator.Builders - (lumberjacks ? 0 : 1));
            GUILayout.Label(count.ToString(), GUILayout.Width(25f));
            if (DrawAddJobButton(title))
                coordinator.TrySetAssignments(coordinator.Lumberjacks + (lumberjacks ? 1 : 0),
                    coordinator.Builders + (lumberjacks ? 0 : 1));
            GUILayout.EndHorizontal();
        }

        private void DrawJobLabel(string title)
        {
            var previousColor = GUI.color;
            if (tutorial != null && tutorial.IsGuidanceVisible && tutorial.RelevantJob == title)
                GUI.color = new Color(1f, .84f, .47f);
            GUILayout.Label(title, GUILayout.Width(125f));
            GUI.color = previousColor;
        }

        private bool DrawAddJobButton(string title)
        {
            var previousColor = GUI.backgroundColor;
            if (tutorial != null && tutorial.IsGuidanceVisible && tutorial.RelevantJob == title)
                GUI.backgroundColor = new Color(1f, .84f, .47f);
            var clicked = GUILayout.Button("+", GUILayout.Width(30f));
            GUI.backgroundColor = previousColor;
            return clicked;
        }

        private string GetHudConstructionStatus()
        {
            if (village == null || village.HouseCount == 0) return "0";
            return village.CompletedHouseCount + "/" + village.HouseCount +
                (village.ActiveHouseCount > 0 ? " (" + village.ActiveHouseCount + " in corso)" : "");
        }

    }
}
