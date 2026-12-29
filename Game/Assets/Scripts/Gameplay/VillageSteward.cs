using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // Zero is reserved for saves made before administrators had identities.
    public enum StewardProfile { Legacy, Clea, Doro, Mirto }

    /// <summary>A revocable mandate over selected village jobs and existing fields.</summary>
    public sealed class VillageSteward : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private VillageJobCoordinator jobs;
        private readonly List<string> decisions = new List<string>();
        private bool applying, nominated, paused;
        private StewardProfile profile = StewardProfile.Clea;
        public StewardProfile Profile => profile;
        internal const float DecisionInterval = 10f;
        internal bool PreparesHarvest => profile == StewardProfile.Mirto && ManagesFields && !village.Population.Hungry;
        private bool food = true, wood = true, building = true, stone = true;
        private bool farming;
        public bool ManagesFields => nominated && !paused && farming && village.Development.AgricultureUnlocked;
        private int limit = 4, foodTarget = 20;
        private float nextDecision;
        private int[] previous = new int[5];
        private const int Farm = 4;

        public bool IsNominated => nominated;
        public bool IsPaused => paused;
        public int WorkerLimit => limit;
        public IReadOnlyList<string> Decisions => decisions;
        public void Initialize(PrototypeBootstrap owner, VillageJobCoordinator coordinator)
        {
            village = owner; jobs = coordinator;
            RememberAssignments();
            jobs.AssignmentsChanged += AssignmentsChanged;
        }

        internal void Capture(VillageSnapshot.Steward data)
        {
            data.nominated = nominated;
            data.paused = paused;
            data.profile = profile;
            data.decisionDelay = Mathf.Clamp(nextDecision - Time.time, 0f, DecisionInterval);
            data.food = food;
            data.wood = wood;
            data.building = building;
            data.stone = stone;
            data.farming = farming;
            data.limit = limit;
            data.target = foodTarget;
        }

        internal void Restore(VillageSnapshot.Steward data)
        {
            nominated = data.nominated;
            paused = data.paused;
            profile = data.profile == StewardProfile.Legacy
                ? (data.prudent ? StewardProfile.Clea : StewardProfile.Doro) : data.profile;
            food = data.food;
            wood = data.wood;
            building = data.building;
            stone = data.stone;
            farming = data.farming;
            limit = data.limit;
            foodTarget = data.target;
            nextDecision = Time.time + (data.profile == StewardProfile.Legacy ? DecisionInterval :
                Mathf.Clamp(data.decisionDelay, 0f, DecisionInterval));
            RememberAssignments();
        }

        private void OnDestroy()
        {
            if (jobs != null) jobs.AssignmentsChanged -= AssignmentsChanged;
        }

        private int[] Counts() => new[] { jobs.Gatherers, jobs.Lumberjacks, jobs.Builders, jobs.StoneGatherers, jobs.Farmers };
        private void RememberAssignments() { if (jobs != null) previous = Counts(); }
        private void AssignmentsChanged()
        {
            var now = Counts();
            if (nominated && !paused && !applying && !jobs.ChangingWorkforce &&
                (now[0] != previous[0] || now[1] != previous[1] || now[2] != previous[2] || now[3] != previous[3] ||
                 (ManagesFields && now[Farm] != previous[Farm])))
            {
                paused = true;
                Log("Gestione sospesa: il sovrano ha cambiato le assegnazioni.");
            }
            previous = now;
        }
        private void Log(string message)
        {
            decisions.Insert(0, profile + " · " + message);
            if (decisions.Count > 8) decisions.RemoveAt(decisions.Count - 1);
        }

        private void Update()
        {
            if (Time.timeScale == 0f || !nominated || paused || village == null || village.Development == null ||
                village.Development.Era < 2 || Time.time < nextDecision) return;
            nextDecision = Time.time + DecisionInterval;
            ManageOnce();
        }

        // Fill one place per active plot before adding helpers. Prefer moving an
        // idle worker over interrupting work, and keep equal-priority ties stable.
        private int FieldPriority(FieldPlot field, bool hasSpace)
        {
            switch (field.Stage)
            {
                case CropStage.Ready: return hasSpace ? 5 : 0;
                case CropStage.Harvesting: return 4;
                case CropStage.Growing:
                    return PreparesHarvest && field.RemainingGrowth <= DecisionInterval ? 3 : 0;
                case CropStage.Sowing: return 2;
                case CropStage.Preparation: return 1;
                default: return 0;
            }
        }

        private bool TryRedistribute(bool allowTransfer, out FieldPlot destination, out FieldPlot source, out int places)
        {
            destination = source = null;
            var best = 0;
            var worst = int.MaxValue;
            places = 0;
            foreach (var field in village.Development.Fields)
            {
                if (field == null || field.Removed) continue;
                var priority = FieldPriority(field, village.Resources.FoodSpaceFor("agriculture") > 0);
                var needed = priority == 0 ? 0 : field.Stage == CropStage.Ready
                    ? Mathf.Min(field.WorkerLimit, Mathf.CeilToInt((float)field.Stock / VillageSpecialWork.GrainCapacity)) : field.WorkerLimit;
                if (field.Stage == CropStage.Growing) needed = Mathf.Min(needed, 1);
                places += needed;
                var count = field.WorkersAssigned;
                // Every first place outranks any helper, including a second carrier.
                var next = priority + (3 - count) * 5;
                if (count < needed && next > best) { destination = field; best = next; }
                var last = count > needed ? 0 : next + 5;
                if (count > 0 && last < worst) { source = field; worst = last; }
            }
            if (allowTransfer && source != null && worst < best)
            {
                source.WorkersAssigned--;
                destination.WorkersAssigned++;
                Log(source.name + " → " + destination.name + " · " + destination.Status);
                return true;
            }
            return false;
        }

        private int FoodBuffer => Mathf.Min(village.Resources.CurrentFoodCapacity,
            foodTarget + Mathf.CeilToInt(village.Population.RequiredFoodPerMinute * .5f));

        private void MaterialNeeds(out int missingWood, out int missingStone)
        {
            missingWood = missingStone = 0;
            foreach (var site in jobs.Constructions)
            {
                if (site == null || site.IsComplete) continue;
                missingWood = site.MissingWood;
                missingStone = site.MissingStone;
                return;
            }
            var dev = village.Development;
            if (dev.CampaignActive && !dev.CampaignPaused)
                missingStone = Mathf.Max(0, dev.UpgradeCost + dev.StoneReserve - village.Resources.StoredStone);
        }

        private void ManageOnce()
        {
            var ledger = village.Resources;
            var current = Counts();
            var enabled = new[] { food, wood, building, stone, ManagesFields };
            var managed = 0;
            for (var i = 0; i < current.Length; i++) if (enabled[i]) managed += current[i];
            // Existing orders are never reduced to force the total under a new limit.
            if (managed > limit) return;

            var population = village.Population.Current;
            var shortage = village.Population.FoodState == FoodSupplyState.Shortage;
            var reserve = profile == StewardProfile.Clea ? FoodBuffer : foodTarget;
            var gatherers = shortage || ledger.StoredFood < reserve ? Mathf.Max(1, Mathf.CeilToInt(population / 4f)) : 1;
            var practical = profile == StewardProfile.Doro && !shortage;
            MaterialNeeds(out var missingWood, out var missingStone);
            var supplyWood = practical && wood && missingWood > 0;
            var supplyStone = practical && stone && missingStone > 0;
            // A transfer between plots also uses the single decision for this turn.
            var urgentFood = shortage && food && jobs.Gatherers < gatherers;
            FieldPlot destination = null, origin = null;
            var places = 0;
            if (enabled[Farm] && TryRedistribute(!urgentFood, out destination, out origin, out places)) return;
            // Reserve room for field work and, if authorised, the last builder.
            if (places > 0 && !shortage) gatherers = Mathf.Clamp(gatherers, 1, Mathf.Max(1, limit - (building ? 2 : 1)));
            var desired = new[] {
                food ? gatherers : 0,
                wood ? (ledger.FreeWoodSpace > 0 ? 2 : 1) : 0,
                building ? 1 : 0,
                stone && (ledger.StoredStone < 10 || supplyStone) ? 1 : 0,
                places
            };
            var order = new[] { 0, 2, Farm, 1, 3 };
            if (supplyStone) order = new[] { 3, 2, 0, Farm, 1 };
            else if (supplyWood) order = new[] { 1, 2, 0, Farm, 3 };
            else if (practical) order = new[] { 2, 0, Farm, 1, 3 };
            else if (PreparesHarvest && HasUrgentField())
                order = new[] { Farm, 0, 2, 1, 3 };
            foreach (var target in order)
            {
                if (!enabled[target] || current[target] >= desired[target]) continue;
                var source = -1;
                if (jobs.Unassigned == 0 || managed >= limit)
                {
                    // First move people out of a delegated job that exceeds its need.
                    for (var i = order.Length - 1; i >= 0; i--)
                    {
                        var candidate = order[i];
                        if (candidate == target || !enabled[candidate] || current[candidate] <= desired[candidate]) continue;
                        source = candidate;
                        break;
                    }
                    // When a higher-priority need remains unmet at the mandate limit,
                    // it can take a worker from a lower-priority delegated activity.
                    // Never take from a protected role or from an equal/higher priority.
                    if (source < 0)
                    {
                        var targetRank = System.Array.IndexOf(order, target);
                        for (var i = order.Length - 1; i > targetRank; i--)
                        {
                            var candidate = order[i];
                            var urgentTarget = (target == 0 && shortage) || (target == 1 && supplyWood) || (target == 3 && supplyStone);
                            if (!enabled[candidate] || current[candidate] == 0 ||
                                (candidate == 2 && current[candidate] <= 1 && !urgentTarget) ||
                                (candidate == 0 && current[candidate] <= 1)) continue;
                            source = candidate;
                            break;
                        }
                    }
                    if (source < 0) continue;
                    current[source]--;
                }
                current[target]++;
                if (Apply(current, source == Farm ? origin : null, target == Farm ? destination : null))
                {
                    if (target == Farm)
                    {
                        if (destination.Stage == CropStage.Growing)
                        {
                            Log("Un contadino in cammino verso " + destination.name + ". Il grano maturerà entro 10 secondi.");
                            return;
                        }
                        Log(destination.name + " · un contadino in più per " +
                            (destination.Stage == CropStage.Ready ? "il trasporto" : "la " + destination.Status.ToLowerInvariant()) + ".");
                        return;
                    }
                    var reasons = new[] { "rafforzare le scorte di cibo", "rifornire il deposito di legno",
                        "garantire un costruttore disponibile", "mantenere una scorta di pietra" };
                    if (shortage) reasons[0] = "coprire le razioni mancanti";
                    else if (profile == StewardProfile.Clea && ledger.StoredFood < reserve)
                        reasons[0] = "portare le scorte a " + reserve + " razioni, compreso il margine di sicurezza";
                    if (supplyWood) reasons[1] = "procurare il legno mancante al cantiere (" + missingWood + ")";
                    if (supplyStone) reasons[3] = "procurare la pietra mancante ai lavori (" + missingStone + ")";
                    var names = new[] { "raccoglitore", "boscaiolo", "costruttore", "addetto alla pietra" };
                    Log("Assegnato un " + names[target] + " per " + reasons[target] +
                        (source == Farm ? " (da " + origin.name + ")" : "") + ".");
                }
                return;
            }
            if (enabled[Farm] && current[Farm] > places && origin != null)
            {
                current[Farm]--;
                if (Apply(current, origin, null))
                    Log("Un contadino torna disponibile da " + origin.name + " (" + origin.Status.ToLowerInvariant() + ").");
            }
        }

        private bool Apply(int[] counts, FieldPlot origin, FieldPlot destination)
        {
            applying = true;
            try
            {
                if (!jobs.TrySetAssignments(counts[1], counts[2], counts[0], counts[3], counts[Farm], jobs.Researchers))
                    return false;
                if (origin != null) origin.WorkersAssigned--;
                if (destination != null) destination.WorkersAssigned++;
                return true;
            }
            finally { applying = false; }
        }

        private bool HasUrgentField()
        {
            foreach (var field in village.Development.Fields)
                if (field != null && !field.Removed && FieldPriority(field, village.Resources.FoodSpaceFor("agriculture") > 0) >= 3)
                    return true;
            return false;
        }

        private string Assessment()
        {
            if (village.Population.Hungry)
                return food ? "Mancano razioni. La raccolta di cibo ha la precedenza." : "Mancano razioni, ma la raccolta è esclusa dal mandato.";
            switch (profile)
            {
                case StewardProfile.Clea:
                    if (!food) return "Per applicare il margine, autorizza la raccolta di cibo.";
                    return "Scorte " + village.Resources.StoredFood + " · obiettivo " + foodTarget + " · con margine " + FoodBuffer + ".";
                case StewardProfile.Doro:
                    MaterialNeeds(out var logs, out var rocks);
                    if (logs + rocks == 0) return "Nessun materiale mancante per i lavori autorizzati.";
                    return "Mancano " + logs + " legni e " + rocks + " pietre." +
                        ((logs > 0 && !wood) || (rocks > 0 && !stone) ? " Verifica i lavori autorizzati." : "");
                default:
                    if (!village.Development.AgricultureUnlocked) return "La sua specialità sarà disponibile dopo la scoperta dell’agricoltura.";
                    if (!farming) return "Per anticipare i raccolti, autorizza i contadini.";
                    var count = 0;
                    foreach (var field in village.Development.Fields)
                        if (field.Stage == CropStage.Growing && field.RemainingGrowth <= DecisionInterval) count++;
                    return "Campi che matureranno entro 10 secondi: " + count + ".";
            }
        }

        private void DrawCandidate()
        {
            if (!nominated)
            {
                GUILayout.BeginHorizontal();
                for (var candidate = StewardProfile.Clea; candidate <= StewardProfile.Mirto; candidate++)
                {
                    if (!GUILayout.Button(candidate.ToString(), profile == candidate ? VillageUITheme.Button : VillageUITheme.QuietButton)) continue;
                    profile = candidate;
                    GUIUtility.ExitGUI();
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginVertical(VillageUITheme.Card);
            switch (profile)
            {
                case StewardProfile.Clea:
                    GUILayout.Label("Clea · prudente", VillageUITheme.Title);
                    GUILayout.Label("Dispensa", VillageUITheme.Eyebrow);
                    GUILayout.Label("Tiene da parte fino a 30 secondi di razioni oltre l’obiettivo. Può lasciare meno mani ai cantieri.", VillageUITheme.Body);
                    break;
                case StewardProfile.Doro:
                    GUILayout.Label("Doro · pratico", VillageUITheme.Title);
                    GUILayout.Label("Cantieri", VillageUITheme.Eyebrow);
                    GUILayout.Label("Cerca prima la pietra e il legno mancanti, poi assegna un costruttore. I campi possono attendere.", VillageUITheme.Body);
                    break;
                case StewardProfile.Mirto:
                    GUILayout.Label("Mirto · previdente", VillageUITheme.Title);
                    GUILayout.Label("Coltivazione", VillageUITheme.Eyebrow);
                    GUILayout.Label("Può inviare un contadino fino a 10 secondi prima che il grano maturi, sottraendolo ad altri lavori.", VillageUITheme.Body);
                    break;
            }
            GUILayout.Label(Assessment(), VillageUITheme.Muted);
            GUILayout.EndVertical();
        }

        public void Nominate()
        {
            if (nominated || village?.Development == null || village.Development.Era < 2) return;
            nominated = true;
            paused = false;
            nextDecision = Time.time + DecisionInterval;
            Log("Mandato conferito dal sovrano.");
        }

        /// <summary>Draw inside the village government panel's scroll view.</summary>
        public void DrawPanel()
        {
            VillageUITheme.Ensure();
            GUILayout.Space(8);
            GUILayout.Label("AMMINISTRATORE DEL VILLAGGIO", VillageUITheme.Title);
            if (village == null || village.Development == null || village.Development.Era < 2)
            {
                GUILayout.Label("La delega dei lavori si rende disponibile nella seconda era.", VillageUITheme.Muted);
                return;
            }
            GUILayout.Label("L’amministratore assegna solo i lavori autorizzati. Ricerca, spese e nuovi cantieri restano a te.", VillageUITheme.Body);
            DrawCandidate();
            if (!nominated)
            {
                if (GUILayout.Button("Nomina " + profile, VillageUITheme.Button))
                { Nominate(); GUIUtility.ExitGUI(); }
            }
            else
            {
                GUILayout.Label(paused ? "Mandato sospeso: le assegnazioni sono sotto il tuo controllo." : "Mandato attivo: una decisione al massimo ogni 10 secondi di gioco.", VillageUITheme.Body);
                if (GUILayout.Button(paused ? "Riprendi la delega" : "Sospendi la delega", VillageUITheme.QuietButton))
                { paused = !paused; nextDecision = Time.time + DecisionInterval; Log(paused ? "Mandato sospeso dal sovrano." : "Mandato ripreso dal sovrano."); }
                if (GUILayout.Button("Revoca il mandato", VillageUITheme.QuietButton))
                { nominated = false; paused = false; Log("Mandato revocato: le assegnazioni restano al loro posto."); GUIUtility.ExitGUI(); }
            }
            GUILayout.Label("Lavori autorizzati nel mandato", VillageUITheme.Body);
            food = GUILayout.Toggle(food, "Raccolta di cibo", VillageUITheme.Toggle);
            wood = GUILayout.Toggle(wood, "Legno", VillageUITheme.Toggle);
            building = GUILayout.Toggle(building, "Costruzione dei cantieri già autorizzati", VillageUITheme.Toggle);
            stone = GUILayout.Toggle(stone, "Ciottoli / pietra", VillageUITheme.Toggle);
            if (village.Development.AgricultureUnlocked)
            {
                farming = GUILayout.Toggle(farming, "Contadini nei campi esistenti", VillageUITheme.Toggle);
                if (farming)
                {
                    GUILayout.Label("Dà precedenza al raccolto e libera i contadini durante la crescita. Se cambi gli incarichi nei campi, il mandato si sospende.", VillageUITheme.Muted);
                    GUILayout.Label("Contadini assegnati: " + jobs.Farmers + " · Campi: " + village.Development.Fields.Count, VillageUITheme.Body);
                }
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", VillageUITheme.QuietButton, GUILayout.Width(35))) limit = Mathf.Max(0, limit - 1);
            GUILayout.Label("Limite lavoratori nei lavori autorizzati: " + limit, VillageUITheme.Body);
            if (GUILayout.Button("+", VillageUITheme.QuietButton, GUILayout.Width(35))) limit = Mathf.Min(jobs.Workers.Count, limit + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", VillageUITheme.QuietButton, GUILayout.Width(35))) foodTarget = Mathf.Max(0, foodTarget - 5);
            GUILayout.Label("Obiettivo scorte di cibo: " + foodTarget, VillageUITheme.Body);
            if (GUILayout.Button("+", VillageUITheme.QuietButton, GUILayout.Width(35))) foodTarget = Mathf.Min(village.Resources.CurrentFoodCapacity, foodTarget + 5);
            GUILayout.EndHorizontal();
            var managed = (food ? jobs.Gatherers : 0) + (wood ? jobs.Lumberjacks : 0) +
                (stone ? jobs.StoneGatherers : 0) + (building ? jobs.Builders : 0) + (farming ? jobs.Farmers : 0);
            GUILayout.Label("Lavoratori negli incarichi autorizzati: " + managed + "/" + limit +
                (managed > limit ? ". Limite superato. Aumentalo o riduci gli incarichi per consentire nuove decisioni." : ""), VillageUITheme.Muted);
            if (decisions.Count > 0) GUILayout.Label("Ultime decisioni", VillageUITheme.Title);
            foreach (var entry in decisions) GUILayout.Label("• " + entry, VillageUITheme.Muted);
        }
    }
}
