using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum TutorialStage
    {
        Campfire, Food, House, NewResident, Tools, Masonry, StoneHouse, SecondEra,
        ResearchHall, Agriculture, Harvest, Completed
    }

    /// <summary>A guide over the live village: progress never resets or grants gameplay resources.</summary>
    public sealed class VillageTutorial : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private bool dismissed;
        private readonly Queue<string> celebrations = new Queue<string>();
        private string celebration;
        private float celebrationUntil;
        private GUIStyle echoStyle;
        private Vector2 scroll;
        private SpriteRenderer blessing;
        private Sprite blessingSprite;
        private Texture2D blessingTexture;
        private float blessingStarted;
        private bool expanded;
        public void Collapse() => expanded = false;
        public bool IsExpanded => expanded && IsGuidanceVisible;

        public TutorialStage Stage { get; private set; }
        private const int StepCount = (int)TutorialStage.Completed;
        public bool IsCompleted => Stage == TutorialStage.Completed;
        public bool WasSkipped { get; private set; }
        public bool IsActive => village != null && !WasSkipped && !IsCompleted;
        public bool CanShowGuide => village != null && !dismissed;
        public bool IsGuidanceVisible
        {
            get
            {
                if (!CanShowGuide) return false;
                if (village.Development != null && village.Development.PlacingField) return false;
                var ui = village.GetComponent<PrototypeUI>();
                var debug = village.GetComponent<DebugToolsUI>();
                return (ui == null || (!ui.IsResearchOpen && ui.ShowTutorialPanel)) &&
                    (debug == null || !debug.IsOpen);
            }
        }

        public static Rect GuideRect => VillageUILayout.Tutorial(false);
        private Rect CurrentGuideRect => VillageUILayout.Tutorial(expanded);

        public bool BlocksWorldInput(Vector2 guiPoint) => IsGuidanceVisible && CurrentGuideRect.Contains(guiPoint);

        public void Initialize(PrototypeBootstrap owner) { village = owner; }

        public event System.Action<TutorialStage, string> StepChanged;

        internal void Capture(VillageSnapshot data)
        {
            data.tutorial = Stage;
            data.skipped = WasSkipped;
            data.dismissed = dismissed;
        }

        internal void Restore(VillageSnapshot data)
        {
            Stage = data.tutorial;
            WasSkipped = data.skipped;
            dismissed = data.dismissed;
        }

        public void Skip()
        {
            if (!IsCompleted && !WasSkipped)
            {
                WasSkipped = true;
                StepChanged?.Invoke(Stage, "skipped");
            }
            dismissed = true;
        }

        private void Update()
        {
            EvaluateProgress();
            UpdateBlessing();
            if (IsGuidanceVisible && Time.unscaledTime >= celebrationUntil && celebrations.Count > 0)
            {
                celebration = celebrations.Dequeue();
                celebrationUntil = Time.unscaledTime + 7f;
            }
        }

        public void EvaluateProgress()
        {
            if (!IsActive) return;
            // Catch up with actions performed early, including discoveries made with the guide hidden.
            while (Stage != TutorialStage.Completed && HasReachedNextMilestone())
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire:
                        celebrations.Enqueue("Tre vite attorno a una scintilla. Il tuo villaggio è nato.");
                        break;
                    case TutorialStage.Food:
                        ShowBlessing();
                        celebrations.Enqueue("Un soffio dorato attraversa il fuoco. La tua presenza li accompagna: il primo cibo è arrivato.");
                        break;
                    case TutorialStage.House:
                        celebrations.Enqueue("I tre fondatori hanno un riparo. Questa radura comincia a sentirsi casa.");
                        break;
                    case TutorialStage.NewResident:
                        celebrations.Enqueue("Qualcuno ha scelto di restare. Una nuova mano può aiutare il villaggio.");
                        break;
                    case TutorialStage.Tools:
                        celebrations.Enqueue("Una prima scoperta! Con gli utensili, anche le rocce diventano una possibilità.");
                        break;
                    case TutorialStage.StoneHouse:
                        celebrations.Enqueue("La prima casa di pietra offre riparo a un abitante in più.");
                        break;
                    case TutorialStage.SecondEra:
                        celebrations.Enqueue("Inizia la seconda era. In Governo puoi affidare parte dei lavori a un amministratore.");
                        break;
                    case TutorialStage.Harvest:
                        celebrations.Clear();
                        celebration = null;
                        celebrationUntil = 0f;
                        break;
                }
                StepChanged?.Invoke(Stage, "completed");
                Stage++;
                if (!IsCompleted) StepChanged?.Invoke(Stage, "started");
                scroll = Vector2.zero;
            }
        }

        private bool HasReachedNextMilestone()
        {
            switch (Stage)
            {
                case TutorialStage.Campfire: return village.VillageStarted;
                case TutorialStage.Food: return village.Resources != null && village.Resources.TotalFoodDeposited > 0;
                case TutorialStage.House: return village.CompletedHouseCount >= 3;
                case TutorialStage.NewResident: return village.Population != null && village.Population.Current > 3;
                case TutorialStage.Tools: return village.Research != null && village.Research.PrimitiveToolsUnlocked;
                case TutorialStage.Masonry: return village.Research.StoneHousesUnlocked;
                case TutorialStage.StoneHouse: return village.Development.StoneHouseCount > 0;
                case TutorialStage.SecondEra: return village.Development.Era >= 2;
                case TutorialStage.ResearchHall:
                    return village.Development.ResearchHall != null && village.Development.ResearchHall.IsComplete;
                case TutorialStage.Agriculture: return village.Development.AgricultureUnlocked;
                case TutorialStage.Harvest: return village.Resources.TotalGrainDeposited > 0;
                default: return false;
            }
        }

        private void ShowBlessing()
        {
            if (!Application.isPlaying) return;
            blessingTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var pixels = new Color[64 * 64];
            for (var y = 0; y < 64; y++)
            for (var x = 0; x < 64; x++)
            {
                var radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                pixels[y * 64 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(radius - 25f) / 3f));
            }
            blessingTexture.SetPixels(pixels);
            blessingTexture.Apply();
            blessingSprite = Sprite.Create(blessingTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 32f);
            var effect = new GameObject("First food blessing");
            effect.transform.SetParent(transform);
            effect.transform.position = village.VillageCenter;
            blessing = effect.AddComponent<SpriteRenderer>();
            blessing.sprite = blessingSprite;
            blessing.sortingOrder = 45;
            blessingStarted = Time.unscaledTime;
            UpdateBlessing();
        }

        private void UpdateBlessing()
        {
            if (blessing == null) return;
            var progress = (Time.unscaledTime - blessingStarted) / 2.5f;
            if (progress >= 1f)
            {
                Destroy(blessing.gameObject);
                Destroy(blessingSprite);
                Destroy(blessingTexture);
                return;
            }
            blessing.transform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.8f, progress);
            blessing.color = new Color(1f, .8f, .35f, Mathf.Sin(progress * Mathf.PI) * .55f);
        }

        private void OnDestroy()
        {
            if (blessing != null) Destroy(blessing.gameObject);
            if (blessingSprite != null) Destroy(blessingSprite);
            if (blessingTexture != null) Destroy(blessingTexture);
        }

        public string RelevantJob
        {
            get
            {
                if (!IsActive || village.Jobs == null) return null;
                if (village.Population != null && village.Population.Hungry) return "Raccoglitori";
                switch (Stage)
                {
                    case TutorialStage.Food: return "Raccoglitori";
                    case TutorialStage.House:
                        return village.Jobs.Lumberjacks == 0 ? "Boscaioli" : "Costruttori";
                    case TutorialStage.NewResident:
                        if (village.CompletedHouseCount < 4)
                            return village.Jobs.Lumberjacks == 0 ? "Boscaioli" : "Costruttori";
                        return "Raccoglitori";
                    case TutorialStage.Tools:
                        return village.Resources.TotalDeposited < village.Research.RequiredWood && village.Jobs.Lumberjacks == 0
                            ? "Boscaioli" : "Ciottoli";
                    case TutorialStage.Masonry: return "Pietra";
                    case TutorialStage.StoneHouse:
                        if (!village.Development.UpgradeInProgress &&
                            village.Resources.StoredStone < village.Development.UpgradeCost + village.Development.StoneReserve)
                            return "Pietra";
                        return "Costruttori";
                    case TutorialStage.SecondEra:
                        if (village.Population.AvailableHousing > 0) return "Raccoglitori";
                        return village.Jobs.Lumberjacks == 0 ? "Boscaioli" : "Costruttori";
                    case TutorialStage.ResearchHall:
                        if (village.Development.ResearchHall == null ||
                            village.Development.ResearchHall.State == ConstructionState.NotStarted)
                        {
                            if (village.Resources.StoredWood < 6) return "Boscaioli";
                            if (village.Resources.StoredStone < 4) return "Pietra";
                        }
                        return "Costruttori";
                    case TutorialStage.Agriculture:
                        if (village.Development.ResearchPaid) return null;
                        if (village.Resources.StoredWood < 4) return "Boscaioli";
                        return village.Resources.StoredStone < 2 ? "Pietra" : null;
                    default: return null;
                }
            }
        }

        private string ObjectiveTitle
        {
            get
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire: return village.Exploration?.Arrived == true ? "Accendi il primo fuoco" : "Scegli il territorio";
                    case TutorialStage.Food: return "Prenditi cura di loro";
                    case TutorialStage.House: return "Dai forma al villaggio";
                    case TutorialStage.NewResident: return "Fai spazio a una nuova vita";
                    case TutorialStage.Tools: return "Il villaggio impara facendo";
                    case TutorialStage.Masonry: return "Impara a lavorare la pietra";
                    case TutorialStage.StoneHouse: return "Migliora la prima casa";
                    case TutorialStage.SecondEra: return "Accogli nuovi abitanti";
                    case TutorialStage.ResearchHall: return "Costruisci la casa del sapere";
                    case TutorialStage.Agriculture: return "Studia l’agricoltura";
                    case TutorialStage.Harvest: return "Porta il primo grano al deposito";
                    default: return "Il primo raccolto è arrivato";
                }
            }
        }

        private string Guidance
        {
            get
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire:
                        return village.Exploration?.Arrived == true
                            ? "I tre coloni sono arrivati. Scegli un punto vicino a loro e clicca quando il falò è verde. Il fuoco rivelerà i dintorni."
                            : "Spostati con WASD o le frecce. Clicca vicino a un bosco e conferma la zona. Vedrai il terreno solo dopo l'arrivo dei coloni.";
                    case TutorialStage.Food:
                        return "Premi + accanto a Raccoglitori: gli abitanti portano funghi e bacche al deposito. Ognuno consuma 1 cibo ogni " +
                            village.Population.FoodConsumptionIntervalSeconds.ToString("0.#") +
                            " secondi di gioco, con consumi distribuiti nel tempo; le bacche ricrescono.\nObiettivo: ricevi la prima consegna di cibo.";
                    case TutorialStage.House:
                        return "Assegna almeno un Boscaiolo e un Costruttore. Con 4 legni, gli abitanti preparano da soli una casa e il sentiero.\nLe prime tre case danno riparo ai tre fondatori, senza nuovi arrivi.\nObiettivo: completa tre case (" + Mathf.Min(village.CompletedHouseCount, 3) + "/3).\n" + village.HousingStatus;
                    case TutorialStage.NewResident:
                        return "Dalla quarta casa ci sono posti per nuovi abitanti. Mantieni un Boscaiolo e un Costruttore finché è pronta; con cibo sufficiente, un nuovo abitante arriverà dopo 60 secondi di simulazione.\nObiettivo: accogli il quarto abitante. Puoi usare ×2 o ×3 per accelerare il tempo.";
                    case TutorialStage.Tools:
                        var research = village.Research;
                        return "Assegna un raccoglitore di Ciottoli e continua a raccogliere legno. Le consegne già fatte contano, anche se hai speso il legno.\nLegno: " + Mathf.Min(village.Resources.TotalDeposited, research.RequiredWood) + "/" + research.RequiredWood +
                            "  ·  Ciottoli: " + Mathf.Min(village.Resources.TotalPebblesDeposited, research.RequiredPebbles) + "/" + research.RequiredPebbles +
                            "\nLa scoperta è automatica. Puoi seguirla in Sapere.";
                    case TutorialStage.Masonry:
                        var stone = village.Research;
                        if (village.Resources.FreeStoneSpace == 0)
                            return "Il deposito è pieno. In Scorte → Materiali → Pietra puoi scegliere Scarta 5 pietre per fare posto alla pietra estratta. " +
                                "Le consegne già registrate restano valide.\nPietra estratta: " + stone.MasonryStoneProgress + "/" + stone.RequiredExtractedStone + ".";
                        return "In Lavori, ora gli Scalpellini estraggono pietra. Lascia un abitante a estrarre dalle rocce. " +
                            "Solo la pietra estratta e consegnata dopo gli utensili conta per la muratura.\n" +
                            "Pietra estratta: " + stone.MasonryStoneProgress + "/" + stone.RequiredExtractedStone +
                            ". Segui la scoperta in Sapere.";
                    case TutorialStage.StoneHouse:
                        var dev = village.Development;
                        if (dev.UpgradeInProgress) return "Il miglioramento è in corso. Mantieni un Costruttore al lavoro fino al termine.";
                        var action = !dev.CampaignActive ? "In Costruzioni → Abitazioni scegli Avvia miglioramenti." :
                            dev.CampaignPaused ? "In Costruzioni → Abitazioni scegli Riprendi campagna." : dev.CampaignStatus + ".";
                        return action + " La campagna riguarda tutte le case già pronte. Puoi sospenderla dopo la prima.\n" +
                            "Servono un Costruttore e " + dev.UpgradeCost + " pietre oltre alla riserva di " + dev.StoneReserve +
                            ". In deposito: " + village.Resources.StoredStone + "/" + (dev.UpgradeCost + dev.StoneReserve) + ".";
                    case TutorialStage.SecondEra:
                        return "Abitanti: " + village.Population.Current + "/" + village.Development.EraPopulation +
                            ". Al raggiungimento della soglia inizierà la seconda era.\n" +
                            (village.Population.AvailableHousing > 0 ? "Mantieni le scorte di cibo. " + village.Population.ArrivalStatus :
                            "Servono posti liberi. Mantieni Boscaioli e Costruttori o migliora altre case di legno.");
                    case TutorialStage.ResearchHall:
                        var hall = village.Development.ResearchHall;
                        if (hall == null) return "In Costruzioni → Sapere seleziona la casa del sapere e scegli Costruisci. Servono un Costruttore, 6 legni e 4 pietre. " +
                            "Se un altro cantiere è aperto, attendi che finisca. Puoi sospendere i miglioramenti.";
                        return "Mantieni un Costruttore. " + (hall.State == ConstructionState.Building ?
                            "Costruzione: " + Mathf.FloorToInt(hall.Progress * 100) + "%." :
                            "Per iniziare dopo lo sgombero servono 6 legni e 4 pietre.");
                    case TutorialStage.Agriculture:
                        var study = village.Development;
                        return "Clicca la casa del sapere. " + (village.Jobs.Researchers == 0 ?
                            "Assegna un ricercatore con +. " : "") + (!study.ResearchPaid ?
                            "Scegli Avvia ricerca. Servono 4 legni e 2 pietre." :
                            (study.ResearchPaused ? "Scegli Riprendi ricerca. " : "") +
                            "Agricoltura: " + Mathf.FloorToInt(study.ResearchProgress * 100) + "%. I ricercatori lavorano dentro la casa.");
                    case TutorialStage.Harvest:
                        if (village.Development.Fields.Count == 0)
                            return "In Costruzioni → Alimentazione passa alla seconda pagina e scegli Traccia campo. Trascina su terreno verde libero vicino al villaggio. " +
                                "Un campo di 3 × 3 costa 2 legni. Poi cliccalo per assegnare i contadini.";
                        if (village.GetComponent<VillageSteward>() is VillageSteward steward && steward.ManagesFields)
                            return "L’amministratore gestisce i contadini. In Governo controlla il limite di lavoratori e le ultime decisioni. " +
                                "Il primo grano deve arrivare al deposito.";
                        if (village.Jobs.Farmers == 0)
                            return "Clicca un campo e assegna un contadino con +. Se necessario, libera un abitante dalla casa del sapere.";
                        if (village.Resources.FreeFoodSpace == 0)
                            return "Il deposito è pieno. Attendi che gli abitanti consumino cibo." +
                                (village.Development.Granary == null ? " Puoi anche costruire un granaio per aumentare la capienza." : "");
                        return "I contadini preparano il terreno, seminano e raccolgono. Durante la crescita puoi dedicarli ad altro. " +
                            "Riassegnali per il raccolto. Segui i campi in Costruzioni fino alla prima consegna.";
                    default:
                        return "Il villaggio produce il proprio grano. In Governo puoi affidare all’amministratore anche i contadini dei campi esistenti. " +
                            "Ricorda di salvare il villaggio prima di uscire.";
                }
            }
        }

        private string RecoveryHint
        {
            get
            {
                if (!IsActive || village.Jobs == null) return null;
                if (village.Population != null && village.Population.Hungry)
                    return "Mancano razioni: mantieni attivi i Raccoglitori. Gli arrivi riprendono dopo " +
                        village.Population.FoodRecoverySeconds.ToString("0.#") + " secondi di approvvigionamento regolare, conservando il progresso.";
                if (village.Jobs.Unassigned == 0)
                    return "Per cambiare i lavori, usa - su un mestiere e + su quello che ti serve.";
                return null;
            }
        }

        private void OnGUI()
        {
            if (!IsGuidanceVisible) return;
            VillageUITheme.Ensure();
            if (echoStyle == null)
                echoStyle = new GUIStyle(VillageUITheme.Body) { normal = { textColor = VillageUITheme.Gold } };
            var oldDepth = GUI.depth;
            GUI.depth = -20;
            var panel = CurrentGuideRect;
            var s = VillageUILayout.Scale;
            VillageUITheme.DrawPanel(panel);
            var heading = new Rect(panel.x + 16 * s, panel.y + 6 * s, panel.width - 32 * s, 38 * s);
            var headingStyle = new GUIStyle(VillageUITheme.Inline) { fontSize = VillageUITheme.Px(20) };
            var caption = Stage == TutorialStage.Harvest || IsCompleted ? "il primo raccolto" :
                Stage == TutorialStage.Food ? "la prima consegna" : Stage == TutorialStage.House ? "le prime tre case" :
                Stage == TutorialStage.NewResident ? "il quarto abitante" : Stage == TutorialStage.Tools ? "utensili primitivi" :
                Stage == TutorialStage.Masonry ? "la muratura" : Stage == TutorialStage.StoneHouse ? "la prima casa di pietra" :
                Stage == TutorialStage.SecondEra ? "la seconda era" : Stage == TutorialStage.ResearchHall ? "la casa del sapere" :
                Stage == TutorialStage.Agriculture ? "l'agricoltura" :
                village.Exploration?.Arrived == true ? "il primo fuoco" : "il territorio";
            if (GUI.Button(heading, "Obiettivo: " + caption, headingStyle))
            {
                expanded = !expanded;
                if (expanded && village.GetComponent<PrototypeUI>() is PrototypeUI ui) ui.CloseOperation();
                GUIUtility.ExitGUI();
            }
            GUI.Label(new Rect(panel.xMax - 35 * s, heading.y, 22 * s, heading.height), expanded ? "▴" : "▾", headingStyle);
            if (!expanded) { GUI.depth = oldDepth; return; }
            GUILayout.BeginArea(new Rect(panel.x + 16 * s, panel.y + 52 * s, panel.width - 32 * s, panel.height - 64 * s));
            GUILayout.Label(IsCompleted ? "Tutti i passi completati" : "Passo " + ((int)Stage + 1) + " di " + StepCount,
                VillageUITheme.Muted);
            DrawSteps();
            GUILayout.Space(6f);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(ObjectiveTitle, VillageUITheme.Title);
            GUILayout.Space(5f);
            GUILayout.Label(Guidance, VillageUITheme.Body);
            if (!string.IsNullOrEmpty(celebration) && Time.unscaledTime < celebrationUntil)
            {
                GUILayout.Space(8f);
                GUILayout.Label(celebration, echoStyle);
            }
            var hint = RecoveryHint;
            if (!string.IsNullOrEmpty(hint))
            {
                GUILayout.Space(8f);
                GUILayout.Label(hint, VillageUITheme.Muted);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(6f);
            if (GUILayout.Button(IsCompleted ? "Continua il tuo villaggio" : "Salta tutorial",
                IsCompleted ? VillageUITheme.Button : VillageUITheme.QuietButton)) Skip();
            GUILayout.EndArea();
            GUI.depth = oldDepth;
        }

        private void DrawSteps()
        {
            var rect = GUILayoutUtility.GetRect(1f, 4f, GUILayout.ExpandWidth(true));
            const float gap = 4f;
            var width = Mathf.Max(0f, (rect.width - gap * (StepCount - 1)) / StepCount);
            for (var step = 0; step < StepCount; step++)
            {
                var color = step < (int)Stage ? VillageUITheme.Success :
                    step == (int)Stage ? VillageUITheme.Gold : new Color(.22f, .29f, .24f);
                VillageUITheme.Fill(new Rect(rect.x + step * (width + gap), rect.y, width, rect.height), color);
            }
        }
    }
}
