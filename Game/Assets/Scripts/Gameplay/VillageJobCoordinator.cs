using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Assigns gathering jobs and independent construction sites.</summary>
    public sealed partial class VillageJobCoordinator : MonoBehaviour
    {
        private readonly List<WorkerController> workers = new List<WorkerController>();
        private IList<WorkerController> roster;
        // A retired worker can still be queried while returning home. Only the
        // current occupant of this coordinator's slot has a job.
        internal int SlotOf(WorkerController worker)
        {
            int slot = worker?.WorkforceSlot ?? -1;
            return (uint)slot < workers.Count && ReferenceEquals(workers[slot], worker) ? slot : -1;
        }

        private void Reindex(int first = 0)
        {
            for (int i = first; i < workers.Count; i++) workers[i].WorkforceSlot = i;
        }

        private readonly List<WorkerController> waitingWorkers = new List<WorkerController>();
        private readonly List<TreeResource> trees = new List<TreeResource>();
        private readonly List<ConstructionSite> constructions = new List<ConstructionSite>();
        // Construction lots are stationary. Index each footprint once, but check
        // preparation and activation live, including while a worker is en route.
        private readonly Dictionary<Vector3Int, ConstructionSite> lots = new();
        private int indexedSites;
        internal bool BlocksMovement(Vector3Int cell, UnityEngine.Tilemaps.Tilemap ground)
        {
            while (indexedSites < constructions.Count)
            {
                var site = constructions[indexedSites++];
                if (site != null) lots[ground.WorldToCell(site.transform.position)] = site;
            }
            return lots.TryGetValue(cell, out var building) && building != null &&
                building.IsPrepared && building.gameObject.activeInHierarchy;
        }

        internal Fortifications Forts { get; set; }
        // Spread new routes after a mass deployment. Moving units keep following
        // their paths each frame, and small orders fit in a single batch.
        private int marchFrame = -1, marches;
        internal bool TryPlanMarch()
        {
            if (marchFrame != Time.frameCount)
            {
                marchFrame = Time.frameCount;
                marches = 0;
            }
            if (marches >= 24) return false;
            marches++;
            return true;
        }

        // Each relief validates up to eight outward and return routes. Keep
        // the outgoing company in place while other posts await their turn.
        private int reliefFrame = -1;
        internal bool TryPlanRelief()
        {
            if (reliefFrame == Time.frameCount) return false;
            reliefFrame = Time.frameCount;
            return true;
        }

        internal WorkerMovement.GroupRoute LastRoute { get; } = new();
        internal VillageRoads Roads { get; set; }
        private Storage storage;
        private int nextTreeIndex;
        public int StoneGatherers { get; private set; }
        public bool IsStoneGatherer(WorkerController worker)
        {
            var index = SlotOf(worker);
            return index >= Lumberjacks + Builders + Gatherers &&
                index < Lumberjacks + Builders + Gatherers + StoneGatherers;
        }
        public event System.Action AssignmentsChanged;
        internal bool ChangingWorkforce { get; private set; }
        public int Gatherers { get; private set; }
        public bool IsGatherer(WorkerController worker)
        {
            var index = SlotOf(worker);
            return index >= Lumberjacks + Builders && index < Lumberjacks + Builders + Gatherers;
        }
        public int Lumberjacks { get; private set; }
        public int Builders { get; private set; }
        public int Farmers { get; private set; }
        public int Researchers { get; private set; }
        private bool InRole(WorkerController worker, int first, int count)
        {
            var index = SlotOf(worker);
            return index >= first && index < first + count;
        }
        public bool IsFarmer(WorkerController worker) => InRole(worker, Lumberjacks + Builders + Gatherers + StoneGatherers, Farmers);
        public bool IsResearcher(WorkerController worker) => InRole(worker, Lumberjacks + Builders + Gatherers + StoneGatherers + Farmers, Researchers);
        private int RegularJobs => Lumberjacks + Builders + Gatherers + StoneGatherers + Farmers + Researchers;
        private readonly List<Trade> trades = new List<Trade>();
        internal int WorkforceCount => workers.Count;
        private int EconomicJob(int slot)
        {
            if (slot < Lumberjacks) return 1;
            slot -= Lumberjacks;
            if (slot < Builders) return 2;
            slot -= Builders;
            if (slot < Gatherers) return 3;
            slot -= Gatherers;
            if (slot < StoneGatherers) return 4;
            slot -= StoneGatherers;
            if (slot < Farmers) return 5;
            slot -= Farmers;
            if (slot < Researchers) return 6;
            slot -= Researchers;
            return slot < trades.Count ? 6 + (int)trades[slot] : 0;
        }

        internal void AccrueWages(VillagePayroll payroll, double seconds)
        {
            for (int i = 0; i < workers.Count; i++)
                payroll.Accrue(workers[i].Routine.EconomyId, EconomicJob(i), seconds);
        }

        internal int[] EconomicCounts()
        {
            var counts = new int[7 + (int)Trade.Guard];
            for (int i = 0; i < workers.Count; i++) counts[EconomicJob(i)]++;
            return counts;
        }

        public int Unassigned => Mathf.Max(0, workers.Count - RegularJobs - trades.Count);
        public Trade TradeOf(WorkerController worker)
        {
            if (trades.Count == 0) return Trade.None;
            var slot = SlotOf(worker) - RegularJobs;
            return slot >= 0 && slot < trades.Count ? trades[slot] : Trade.None;
        }
        public int Caretakers
        {
            get
            {
                int count = 0;
                foreach (var job in trades) if (job == Trade.Caretaker) count++;
                return count;
            }
        }

        internal WorkerController SubstituteDoctor()
        {
            for (int i = workers.Count - Unassigned; i < workers.Count; i++)
                if (!workers[i].Routine.Sick) return workers[i];
            return null;
        }

        internal void ReplaceDoctor()
        {
            var doctor = Specialist(Trade.Doctor);
            var substitute = SubstituteDoctor();
            if (doctor == null || !doctor.Routine.Sick || substitute == null) return;
            KeepSpecialist(Trade.Doctor, substitute);
            AssignmentsChanged?.Invoke();
        }
        public bool Staffed(Trade trade) => trades.Contains(trade);
        internal Trade[] CaptureTrades() => trades.ToArray();
        private WorkerController Specialist(Trade trade)
        {
            int index = trades.IndexOf(trade);
            return index < 0 ? null : workers[RegularJobs + index];
        }

        private void KeepSpecialist(Trade trade, WorkerController previous)
        {
            if (previous == null) return;
            int index = trades.IndexOf(trade);
            if (index < 0) return;
            int current = RegularJobs + index;
            int old = SlotOf(previous);
            (workers[old], workers[current]) = (workers[current], workers[old]);
            workers[old].WorkforceSlot = old;
            workers[current].WorkforceSlot = current;
        }

        private readonly List<MilitaryCompany> companies = new();
        public IReadOnlyList<MilitaryCompany> Companies => companies;
        public bool StartWatch(MilitaryCompany post, MilitaryCompany next, MilitaryCompany last) =>
            companies.Contains(post) && companies.Contains(next) && companies.Contains(last) &&
            GuardWatch.Start(post, next, last, GetComponent<PrototypeBootstrap>().Life.Hour) != null;

        private int moraleSecond = -1;
        internal void AdvanceCompanies(PrototypeBootstrap village)
        {
            int now = (int)village.Life.Elapsed;
            bool second = moraleSecond >= 0 && now > moraleSecond;
            foreach (var group in companies)
            {
                if (second) group.AdvanceSupply(village);
                group.AdvanceMorale(village, second);
            }
            if (second) UpdateFieldDemand(village);
            moraleSecond = now;
            foreach (var group in companies)
                if (group.Watch?.Morning == group) group.Watch.Advance(village);
        }

        internal void UpdateFieldDemand(PrototypeBootstrap village)
        {
            int abroad = 0;
            foreach (var group in companies) abroad += group.FieldStrength;
            village.Population.FieldFoodPerMinute = abroad * 60f / MilitaryCompany.SecondsPerRation;
        }

        internal int RosterVersion { get; private set; }

        private void Enlist(WorkerController worker, Trade role, bool conscripted = false)
        {
            RosterVersion++;
            foreach (var group in companies)
            {
                if (group.Conscripted != conscripted || group.Rallying || group.Watch != null || group.Role != role || group.Order != CompanyOrder.Garrison || group.Count == MilitaryCompany.Capacity) continue;
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                    if (group.Member(i) == null) { group.Join(worker, i); return; }
            }
            int number = 1;
            foreach (var existing in companies)
                if (existing.Role == role) number = Mathf.Max(number, existing.Number + 1);
            int slot = 1;
            var occupied = new HashSet<int>();
            foreach (var existing in companies) occupied.Add(existing.ArmySlot);
            while (occupied.Contains(slot)) slot++;
            var company = new MilitaryCompany(new MilitaryCompany.Record { role = role, conscripted = conscripted, number = number, armySlot = slot });
            companies.Add(company);
            company.Join(worker, 0);
        }

        private void DisbandMember(WorkerController person)
        {
            var company = person.Company;
            if (company == null) return;
            RosterVersion++;
            if (company.Watch is { } watch)
            {
                var village = GetComponent<PrototypeBootstrap>();
                GetComponent<VillageMessenger>()?.Report("Turni di guardia interrotti",
                    $"È cambiato l’organico di {company.Name}. Controlla la postazione e riorganizza i turni in Difesa.",
                    village.Terrain.GroundTilemap.GetCellCenterWorld(watch.Duty.First), false);
            }
            person.Routine.LeaveBarracks();
            company.Leave(person);
            if (company.Count == 0) companies.Remove(company);
        }

        internal MilitaryCompany.Record[] CaptureCompanies() =>
            companies.ConvertAll(c => c.Capture(RegularJobs)).ToArray();

        internal void RestoreCompanies(MilitaryCompany.Record[] saved)
        {
            if (saved == null || saved.Length == 0) return;
            companies.Clear();
            foreach (var record in saved)
            {
                // Older villages stored companies in recruitment order without a hierarchy.
                if (record.armySlot == 0) record.armySlot = companies.Count + 1;
                var group = new MilitaryCompany(record);
                companies.Add(group);
                for (int i = 0; i < record.seats.Length; i++)
                {
                    if (record.seats[i] == 0) continue;
                    int slot = record.seats[i] - 1;
                    if (slot >= trades.Count || trades[slot] != record.role) throw new System.IO.InvalidDataException();
                    group.Join(workers[RegularJobs + slot], i);
                }
                group.RestoreBattle(GetComponent<PrototypeBootstrap>().Battle);
            }
            GuardWatch.Restore(saved, companies);
        }

        private void UpdatePosts()
        {
            int militia = 0, guards = 0;
            for (int i = 0; i < trades.Count; i++)
            {
                if (trades[i] == Trade.Militia) workers[RegularJobs + i].PostIndex = militia++;
                if (trades[i] == Trade.Guard) workers[RegularJobs + i].PostIndex = guards++;
            }
        }

        internal bool Recruit(Trade role)
        {
            if (!VillageProduction.Military(role)) return false;
            int first = workers.Count - Unassigned;
            for (int i = first; i < workers.Count; i++)
            {
                if (workers[i].Routine.Sick) continue;
                (workers[i], workers[first]) = (workers[first], workers[i]);
                workers[i].WorkforceSlot = i;
                workers[first].WorkforceSlot = first;
                return SetTrade(role, true);
            }
            return false;
        }

        internal bool SetTrade(Trade trade, bool enable)
        {
            if (trade == Trade.None || (enable ? Unassigned == 0 || trade != Trade.Caretaker && !VillageProduction.Military(trade) && Staffed(trade) : !Staffed(trade)))
                return false;
            if (enable)
            {
                if (VillageProduction.Military(trade)) Enlist(workers[RegularJobs + trades.Count], trade);
                trades.Add(trade);
            }
            else
            {
                // Remove the matching resident and role together, including repeated caretaker slots.
                int index = trades.LastIndexOf(trade);
                // General levies have their own selective discharge command.
                while (index >= 0 && trade == Trade.Militia && workers[RegularJobs + index].Company.Conscripted)
                    index = index == 0 ? -1 : trades.LastIndexOf(trade, index - 1);
                if (index < 0) return false;
                int slot = RegularJobs + index;
                var released = workers[slot];
                if (VillageProduction.Military(trade))
                {
                    DisbandMember(released);
                    released.ReturnEquipment();
                }
                trades.RemoveAt(index);
                workers.RemoveAt(slot);
                workers.Insert(RegularJobs + trades.Count, released);
                Reindex(slot);
            }
            if (VillageProduction.Military(trade)) UpdatePosts();
            AssignmentsChanged?.Invoke();
            return true;
        }

        public bool TrySetAssignments(int lumberjacks, int builders)
        {
            return TrySetAssignments(lumberjacks, builders, Gatherers, StoneGatherers);
        }
        public bool TrySetAssignments(int lumberjacks, int builders, int gatherers)
        {
            return TrySetAssignments(lumberjacks, builders, gatherers, StoneGatherers);
        }
        public bool TrySetAssignments(int lumberjacks, int builders, int gatherers, int stoneGatherers)
        {
            return TrySetAssignments(lumberjacks, builders, gatherers, stoneGatherers, Farmers, Researchers);
        }
        public bool TrySetAssignments(int lumberjacks, int builders, int gatherers, int stoneGatherers, int farmers, int researchers)
        {
            if (farmers < 0 || researchers < 0 || lumberjacks < 0 || builders < 0 || gatherers < 0 || stoneGatherers < 0 ||
                lumberjacks + builders + gatherers + stoneGatherers + farmers + researchers + trades.Count > workers.Count) return false;
            var changed = Lumberjacks != lumberjacks || Builders != builders || Gatherers != gatherers || StoneGatherers != stoneGatherers || Farmers != farmers || Researchers != researchers;
            int previous = RegularJobs;
            Farmers = farmers;
            Researchers = researchers;
            StoneGatherers = stoneGatherers;
            Gatherers = gatherers;
            Lumberjacks = lumberjacks;
            Builders = builders;
            // The workforce is ordered as regular crews, specialists, then unassigned adults.
            // Move the whole specialist block so a change of crew size cannot transfer a job.
            if (previous != RegularJobs && trades.Count > 0)
            {
                var specialists = workers.GetRange(previous, trades.Count);
                workers.RemoveRange(previous, trades.Count);
                workers.InsertRange(RegularJobs, specialists);
                Reindex(Mathf.Min(previous, RegularJobs));
            }
            waitingWorkers.Clear();
            if (changed) AssignmentsChanged?.Invoke();
            return true;
        }

        public bool IsLumberjack(WorkerController worker)
        {
            var index = SlotOf(worker);
            return index >= 0 && index < Lumberjacks;
        }

        public bool IsBuilder(WorkerController worker)
        {
            var index = SlotOf(worker);
            return index >= Lumberjacks && index < Lumberjacks + Builders;
        }

        public IList<WorkerController> Workers => roster ??= workers.AsReadOnly();
        public IReadOnlyList<TreeResource> Trees { get { return trees; } }
        public Storage SharedStorage { get { return storage; } }
        public ConstructionSite Construction { get { return constructions.Count == 0 ? null : constructions[constructions.Count - 1]; } }
        public IReadOnlyList<ConstructionSite> Constructions { get { return constructions; } }
        public bool HasPendingConstruction
        {
            get
            {
                foreach (var site in constructions)
                    if (site != null && !site.IsComplete) return true;
                return false;
            }
        }

        public void Initialize(TreeResource[] resourceTrees, Storage sharedStorage, ConstructionSite site)
        {
            trees.Clear();
            if (resourceTrees != null)
                foreach (var tree in resourceTrees) RegisterTree(tree);
            storage = sharedStorage;
            constructions.Clear();
            lots.Clear();
            indexedSites = 0;
            RegisterConstruction(site);
        }

        public void RegisterTree(TreeResource tree)
        {
            if (tree != null && !trees.Contains(tree)) trees.Add(tree);
        }

        public void UnregisterTree(TreeResource tree)
        {
            trees.Remove(tree);
            if (trees.Count == 0) nextTreeIndex = 0;
        }

        public void SetConstruction(ConstructionSite site)
        {
            RegisterConstruction(site);
        }

        public void RegisterConstruction(ConstructionSite site)
        {
            if (site != null && !constructions.Contains(site)) constructions.Add(site);
        }

        public void RegisterWorker(WorkerController worker)
        {
            if (worker == null || SlotOf(worker) >= 0) return;
            worker.WorkforceSlot = workers.Count;
            workers.Add(worker);
        }

        internal void RestoreWorkforce(IEnumerable<WorkerController> adults)
        {
            workers.Clear();
            workers.AddRange(adults);
            Reindex();
        }

        internal string Retire(WorkerController worker, VillageDevelopment development)
        {
            var slot = SlotOf(worker);
            if (slot < 0) return "";
            ReleaseWorker(worker);
            DisbandMember(worker);
            worker.EndCareer();
            if (slot >= workers.Count - Unassigned)
            {
                workers.RemoveAt(slot);
                Reindex(slot);
                return "";
            }
            // Roles are contiguous ranges. Fill the precise vacancy without moving other crews.
            if (Unassigned > 0 && !VillageProduction.Military(TradeOf(worker)))
            {
                var substitute = workers[workers.Count - 1];
                workers[slot] = substitute;
                substitute.WorkforceSlot = slot;
                workers.RemoveAt(workers.Count - 1);
                return " Subentra " + substitute.Routine.Name + ".";
            }
            string role;
            if (IsLumberjack(worker)) { Lumberjacks--; role = "boschi"; }
            else if (IsBuilder(worker)) { Builders--; role = "costruzioni"; }
            else if (IsGatherer(worker)) { Gatherers--; role = "raccolta"; }
            else if (IsStoneGatherer(worker)) { StoneGatherers--; role = "pietra"; }
            else if (IsFarmer(worker))
            {
                var field = development.AssignedField(worker);
                if (field != null) field.WorkersAssigned--;
                Farmers--;
                role = "campi";
            }
            else if (IsResearcher(worker)) { Researchers--; role = "ricerca"; }
            else
            {
                var trade = TradeOf(worker);
                role = VillageProduction.Role(trade);
                if (trade != Trade.None) trades.RemoveAt(slot - RegularJobs);
            }
            workers.RemoveAt(slot);
            Reindex(slot);
            UpdatePosts();
            ChangingWorkforce = true;
            try { AssignmentsChanged?.Invoke(); }
            finally { ChangingWorkforce = false; }
            return " Manca una persona per il settore " + role + ".";
        }

        public bool TryReserveTree(WorkerController worker, out TreeResource selectedTree, out Vector2 approachPoint)
        {
            selectedTree = null;
            approachPoint = Vector2.zero;
            if (worker == null || !IsLumberjack(worker) || storage == null ||
                storage.FreeWoodSpace <= 0 || trees.Count == 0) return false;
            if (!waitingWorkers.Contains(worker)) waitingWorkers.Add(worker);
            if (waitingWorkers[0] != worker) return false;

            var bestReservationCount = int.MaxValue;
            var bestDistance = float.MaxValue;
            var start = nextTreeIndex % trees.Count;
            for (var offset = 0; offset < trees.Count; offset++)
            {
                var index = (start + offset) % trees.Count;
                var tree = trees[index];
                if (tree == null || tree.AvailableWood <= 0 || !worker.CanReachTree(tree)) continue;

                var reservationCount = tree.ReservedWood;
                var distance = Vector2.Distance(worker.transform.position, tree.transform.position);
                if (reservationCount > bestReservationCount ||
                    (reservationCount == bestReservationCount && distance >= bestDistance)) continue;

                selectedTree = tree;
                bestReservationCount = reservationCount;
                bestDistance = distance;
                nextTreeIndex = (index + 1) % trees.Count;
            }

            if (selectedTree == null || !selectedTree.TryReserveOne(worker.WorkerId))
            {
                selectedTree = null;
                waitingWorkers.Remove(worker);
                return false;
            }

            waitingWorkers.RemoveAt(0);
            approachPoint = GetApproachPoint(selectedTree.transform.position, SlotOf(worker), .9f);
            return true;
        }

        public bool TryClaimBuilder(WorkerController worker, out ConstructionSite site, out Vector2 approachPoint)
        {
            site = null;
            approachPoint = Vector2.zero;
            if (worker == null || !IsBuilder(worker) || worker.Carried > 0) return false;
            foreach (var candidate in constructions)
            {
                if (candidate == null || candidate.IsComplete || !candidate.TryClaimBuilder(worker.WorkerId)) continue;
                var movement = worker.GetComponent<WorkerMovement>();
                if (movement != null && !movement.TryGetConstructionApproach(candidate.transform.position, out approachPoint))
                {
                    candidate.ReleaseBuilder(worker.WorkerId);
                    continue;
                }
                site = candidate;
                CancelWaiting(worker);
                if (movement == null)
                    approachPoint = GetApproachPoint(candidate.transform.position, SlotOf(worker), 1.15f);
                return true;
            }
            return false;
        }

        public bool TryClaimBuilder(WorkerController worker, out Vector2 approachPoint)
        {
            return TryClaimBuilder(worker, out _, out approachPoint);
        }

        public bool TryClaimPreparation(WorkerController worker, out ConstructionSite site, out TreeResource tree,
            out Vector3Int decorationCell, out Vector2 approachPoint)
        {
            site = null;
            tree = null;
            decorationCell = default;
            approachPoint = Vector2.zero;
            if (worker == null || !IsBuilder(worker) || worker.Carried > 0) return false;
            foreach (var candidate in constructions)
            {
                if (candidate == null || candidate.IsComplete || candidate.IsPrepared ||
                    !candidate.TryClaimPreparation(worker.WorkerId, out tree, out decorationCell, out approachPoint))
                    continue;
                site = candidate;
                CancelWaiting(worker);
                return true;
            }
            return false;
        }

        public bool TryClaimPreparation(WorkerController worker, out TreeResource tree,
            out Vector3Int decorationCell, out Vector2 approachPoint)
        {
            return TryClaimPreparation(worker, out _, out tree, out decorationCell, out approachPoint);
        }

        public void CancelWaiting(WorkerController worker)
        {
            if (worker != null) waitingWorkers.Remove(worker);
        }

        public Vector2 GetStorageApproach(WorkerController worker)
        {
            var index = worker == null ? 0 : SlotOf(worker);
            return storage == null ? Vector2.zero : GetApproachPoint(storage.transform.position, index, .85f);
        }

        public void ReleaseWorker(WorkerController worker)
        {
            if (worker == null) return;
            CancelWaiting(worker);
            var ownerId = worker.WorkerId;
            foreach (var tree in trees)
                if (tree != null) tree.ReleaseReservation(ownerId);
            foreach (var construction in constructions)
            {
                if (construction == null) continue;
                construction.ReleaseBuilder(ownerId);
                construction.ReleasePreparation(ownerId);
            }
        }

        private static Vector2 GetApproachPoint(Vector2 center, int workerIndex, float radius)
        {
            var angle = (workerIndex < 0 ? 0 : workerIndex) * (Mathf.PI * 2f / 5f);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
