using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>A revocable, bounded mandate over the first village's general jobs.</summary>
    public sealed class VillageSteward : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private VillageJobCoordinator jobs;
        private readonly List<string> decisions = new List<string>();
        private bool applying, nominated, paused, prudent = true;
        private bool food = true, wood = true, building = true, stone = true;
        private int limit = 4, foodTarget = 20;
        private float nextDecision;
        private int[] previous = new int[4];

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
            data.prudent = prudent;
            data.food = food;
            data.wood = wood;
            data.building = building;
            data.stone = stone;
            data.limit = limit;
            data.target = foodTarget;
        }

        internal void Restore(VillageSnapshot.Steward data)
        {
            nominated = data.nominated;
            paused = data.paused;
            prudent = data.prudent;
            food = data.food;
            wood = data.wood;
            building = data.building;
            stone = data.stone;
            limit = data.limit;
            foodTarget = data.target;
            nextDecision = Time.time + 10f;
            RememberAssignments();
        }

        private void OnDestroy()
        {
            if (jobs != null) jobs.AssignmentsChanged -= AssignmentsChanged;
        }

        private int[] Counts() => new[] { jobs.Gatherers, jobs.Lumberjacks, jobs.Builders, jobs.StoneGatherers };
        private void RememberAssignments() { if (jobs != null) previous = Counts(); }
        private void AssignmentsChanged()
        {
            var now = Counts();
            if (nominated && !paused && !applying &&
                (now[0] != previous[0] || now[1] != previous[1] || now[2] != previous[2] || now[3] != previous[3]))
            {
                paused = true;
                Log("Gestione sospesa: il sovrano ha cambiato le assegnazioni.");
            }
            previous = now;
        }
        private void Log(string message)
        {
            decisions.Insert(0, message);
            if (decisions.Count > 8) decisions.RemoveAt(decisions.Count - 1);
        }

        private void Update()
        {
            if (!nominated || paused || village == null || village.Development == null ||
                village.Development.Era < 2 || Time.time < nextDecision) return;
            nextDecision = Time.time + 10f;
            ManageOnce();
        }

        private void ManageOnce()
        {
            var ledger = village.Resources;
            var current = Counts();
            var enabled = new[] { food, wood, building, stone };
            var managed = 0;
            for (var i = 0; i < current.Length; i++) if (enabled[i]) managed += current[i];
            // Existing orders are never reduced to force the total under a new limit.
            if (managed > limit) return;

            var population = village.Population.Current;
            var desired = new[] {
                food ? (ledger.StoredFood < foodTarget ? Mathf.Max(1, Mathf.CeilToInt(population / 4f)) : 1) : 0,
                wood ? (ledger.StoredWood < 8 ? 2 : 1) : 0,
                building ? 1 : 0,
                stone && ledger.StoredStone < 10 ? 1 : 0
            };
            // A prudent steward responds to low food first; the practical steward
            // favours an active construction unless food is already in shortage.
            var order = prudent || village.Population.FoodState == FoodSupplyState.Shortage
                ? new[] { 0, 2, 1, 3 } : new[] { 2, 0, 1, 3 };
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
                            if (!enabled[candidate] || current[candidate] == 0 ||
                                (candidate == 2 && current[candidate] <= 1)) continue;
                            source = candidate;
                            break;
                        }
                    }
                    if (source < 0) continue;
                    current[source]--;
                }
                current[target]++;
                applying = true;
                var changed = jobs.TrySetAssignments(current[1], current[2], current[0], current[3]);
                applying = false;
                RememberAssignments();
                if (changed)
                {
                    var reasons = new[] { "rafforzare le scorte di cibo", "rifornire il deposito di legno",
                        "garantire un costruttore disponibile", "mantenere una scorta di pietra" };
                    var names = new[] { "raccoglitore", "boscaiolo", "costruttore", "addetto alla pietra" };
                    Log("Assegnato un " + names[target] + " per " + reasons[target] + ".");
                }
                return;
            }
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
            GUILayout.Label("Il mandato riguarda questo villaggio e i lavori generici. Campi e ricerca restano sotto il tuo controllo; non autorizza spese o costruzioni.", VillageUITheme.Body);
            if (!nominated)
            {
                GUILayout.Label("Scegli un profilo prima della nomina:", VillageUITheme.Body);
                if (GUILayout.Button(prudent ? "Profilo: prudente · priorità al cibo" : "Profilo: pratico · priorità ai cantieri", VillageUITheme.QuietButton)) prudent = !prudent;
                if (GUILayout.Button("Nomina e affida il mandato", VillageUITheme.Button))
                { nominated = true; paused = false; nextDecision = Time.time + 10f; Log("Mandato conferito dal sovrano."); GUIUtility.ExitGUI(); }
            }
            else
            {
                GUILayout.Label(prudent ? "Profilo prudente: affronta prima il fabbisogno alimentare." : "Profilo pratico: favorisce i cantieri, salvo carenze alimentari.", VillageUITheme.Body);
                GUILayout.Label(paused ? "Mandato sospeso: le assegnazioni sono sotto il tuo controllo." : "Mandato attivo: una decisione al massimo ogni 10 secondi di gioco.", VillageUITheme.Body);
                if (GUILayout.Button(paused ? "Riprendi la delega" : "Sospendi la delega", VillageUITheme.QuietButton))
                { paused = !paused; nextDecision = Time.time + 10f; Log(paused ? "Mandato sospeso dal sovrano." : "Mandato ripreso dal sovrano."); }
                if (GUILayout.Button("Revoca il mandato", VillageUITheme.QuietButton))
                { nominated = false; paused = false; Log("Mandato revocato: le assegnazioni restano al loro posto."); GUIUtility.ExitGUI(); }
            }
            GUILayout.Label("Lavori autorizzati nel mandato", VillageUITheme.Body);
            food = GUILayout.Toggle(food, "Raccolta di cibo");
            wood = GUILayout.Toggle(wood, "Legno");
            building = GUILayout.Toggle(building, "Costruzione dei cantieri già autorizzati");
            stone = GUILayout.Toggle(stone, "Ciottoli / pietra");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", VillageUITheme.QuietButton, GUILayout.Width(35))) limit = Mathf.Max(0, limit - 1);
            GUILayout.Label("Limite lavoratori nei lavori autorizzati: " + limit, VillageUITheme.Body);
            if (GUILayout.Button("+", VillageUITheme.QuietButton, GUILayout.Width(35))) limit = Mathf.Min(village.Population.Current, limit + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", VillageUITheme.QuietButton, GUILayout.Width(35))) foodTarget = Mathf.Max(0, foodTarget - 5);
            GUILayout.Label("Obiettivo scorte di cibo: " + foodTarget, VillageUITheme.Body);
            if (GUILayout.Button("+", VillageUITheme.QuietButton, GUILayout.Width(35))) foodTarget = Mathf.Min(village.Resources.CurrentFoodCapacity, foodTarget + 5);
            GUILayout.EndHorizontal();
            GUILayout.Label("Il limite include chi è già assegnato ai lavori autorizzati; se viene superato, l'amministratore attende senza revocare incarichi.", VillageUITheme.Muted);
            if (decisions.Count > 0) GUILayout.Label("Ultime decisioni", VillageUITheme.Title);
            foreach (var entry in decisions) GUILayout.Label("• " + entry, VillageUITheme.Muted);
        }
    }
}
