using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class VillageLife
    {
        private static readonly string[] Names = { "Altea", "Nereo", "Ione", "Leandro", "Clio", "Elio",
            "Dafne", "Iason", "Lidia", "Teseo", "Iris", "Damone", "Cloe", "Aristeo", "Melia", "Filone" };
        private static readonly string[] Origins = { "del Porto", "dei Mirti", "del Colle", "della Fonte",
            "degli Ulivi", "del Faro", "delle Saline", "del Guado", "dei Cedri", "della Piana" };
        private readonly uint seed;
        internal readonly PrototypeBootstrap Village;
        public double Elapsed { get; private set; }
        public const int DaySeconds = 360;
        public VillageClimate Climate { get; }
        public VillageClimate.Forecast Forecast => Climate.At(Elapsed);
        internal bool SeasonalGrowth => Village.Resources != null && Village.Resources.TotalGrainDeposited > 0;
        public float Hour => (float)((6 + Elapsed * 24 / DaySeconds) % 24);
        public string Clock
        {
            get
            {
                int minutes = (int)((Elapsed % DaySeconds) * 1440 / DaySeconds + 360) % 1440;
                return $"Giorno {Forecast.Day} · {minutes / 60:00}:{minutes % 60:00}";
            }
        }

        internal VillageLife(PrototypeBootstrap village, int worldSeed)
        {
            Village = village;
            seed = (uint)worldSeed;
            Climate = new VillageClimate(worldSeed);
        }

        public double FamilyProgress { get; private set; }
        public int Deaths { get; private set; }
        public int Retirees { get; private set; }
        public int Children => Village.Population.Current - Village.Jobs.Workers.Count - Retirees;
        private readonly List<string> memorial = new List<string>();
        public IReadOnlyList<string> Memorial => memorial;
        private bool Harvested => Village.Development.Era >= 2 && Village.Resources.TotalGrainDeposited > 0;
        private bool EnoughFood => Village.Population.RecoverySecondsRemaining <= 0 && !Village.Population.Hungry &&
            Village.Resources.StoredFood >= Math.Ceiling(Village.Population.RequiredFoodPerMinute +
                60 / Village.Population.FoodConsumptionIntervalSeconds);

        internal void Advance(float seconds)
        {
            if (seconds <= 0) return;
            var before = (long)Elapsed;
            int previousDay = Forecast.Day;
            if (Village.Development != null && Village.Development.Fields.Count > 0)
            {
                float growth = SeasonalGrowth ? Climate.Growth(Elapsed, seconds) : seconds;
                foreach (var field in Village.Development.Fields) field.AdvanceGrowth(growth);
            }
            if (Village.Development != null && Village.Development.Era >= 3)
            {
                Village.Health.Advance(Elapsed, seconds);
                Village.Hygiene.Advance(Elapsed, seconds);
                Village.Economy.Advance(Elapsed, seconds);
            }
            if (Village.Development != null && Village.Development.Era >= 2)
                Village.Commerce.Advance(Elapsed, seconds);
            Elapsed += seconds;
            if (previousDay != Forecast.Day)
                Village.GetComponent<VillageMessenger>()?.Report("Inizia la stagione · " + Forecast.SeasonName,
                    Forecast.Conditions + ". Seleziona l’orologio per consultare le previsioni e pianificare i raccolti.",
                    Village.VillageCenter, false);
            if (Harvested) FamilyProgress = Math.Min(DaySeconds, FamilyProgress + seconds);
            if ((long)Elapsed == before) return;
            var residents = Village.Residents;
            for (var i = 0; i < residents.Count; i++) residents[i].Routine.Grow();
            foreach (var resident in residents)
            {
                var person = resident.Routine;
                if (!person.Retired && person.Age >= ResidentRoutine.RetirementAge)
                {
                    person.Retired = true;
                    Retirees++;
                    var change = Village.Jobs.Retire(resident, Village.Development);
                    if (person.Age < person.Lifespan)
                        Announce(resident, "Pensionamento", person.Name + " lascia il lavoro." + change);
                }
                if (person.Age < person.Lifespan) continue;
                Remember(person, "");
                Retirees--;
                Announce(resident, "In ricordo di " + person.Name, $"Il villaggio dà l’ultimo saluto a {person.Name}. Aveva {person.Age} anni.");
                Village.LoseResident(resident);
            }
            residents = Village.Residents;
            if (FamilyProgress < DaySeconds || !EnoughFood || Village.Population.AvailableHousing == 0) return;
            var beds = 0;
            foreach (var house in Village.Houses) beds += house.Beds;
            if (beds <= residents.Count) return;
            for (var i = 0; i < residents.Count; i++)
            {
                var first = residents[i].Routine;
                if (!first.CanStartFamily) continue;
                for (var j = i + 1; j < residents.Count; j++)
                {
                    var second = residents[j].Routine;
                    // Each adult joins one pair and raises one child, so eligible adults have disjoint family trees.
                    if (!second.CanStartFamily) continue;
                    var baby = Village.AddNewborn();
                    baby.Routine.BornTo(first, second);
                    VillageReactions.Nearby(Village, baby.transform.position, Gesture.Welcome, 3, 4f, baby);
                    FamilyProgress = 0;
                    Announce(baby, "Una nascita", $"{baby.Routine.Name} entra nella famiglia di {first.Name} e {second.Name}.", VillageMessenger.Kind.Birth);
                    return;
                }
            }
        }

        private void Remember(ResidentRoutine person, string cause)
        {
            memorial.Insert(0, $"{person.Name} · {person.Age} anni{cause}");
            if (memorial.Count > 20) memorial.RemoveAt(20);
            Deaths++;
        }

        internal void Fallen(WorkerController resident)
        {
            resident.Company?.LostSoldier();
            Village.Jobs.Retire(resident, Village.Development);
            Remember(resident.Routine, " · In battaglia");
            Announce(resident, "Caduti in battaglia", resident.Routine.Name + " ha perso la vita difendendo il villaggio.");
            Village.LoseResident(resident);
        }

        internal void Announce(WorkerController resident, string title, string detail, VillageMessenger.Kind kind = VillageMessenger.Kind.Village)
        {
            Village.GetComponent<VillageMessenger>()?.Report(title, detail, resident.transform.position, false, kind);
        }

        internal string FamilyStatus => !Harvested ? "Le nascite iniziano dopo la prima consegna di grano." :
            FamilyProgress < DaySeconds ? $"Prossima possibilità di nascita fra {Math.Ceiling(DaySeconds - FamilyProgress)} s." :
            Village.Population.AvailableHousing == 0 ? "Per una nascita serve un posto libero." :
            !EnoughFood ? "Servono scorte per un minuto, compreso il nuovo nato." :
            "In attesa di due adulti disponibili.";

        internal string NameFor(int index)
        {
            var first = Names[(seed % Names.Length + index * 7) % Names.Length];
            var origin = Origins[((seed >> 8) % Origins.Length + index + index / Names.Length) % Origins.Length];
            var generation = index / (Names.Length * Origins.Length);
            return first + " " + origin + (generation == 0 ? "" : " " + (generation + 1));
        }

        internal void Restore(VillageSnapshot data, WorkerController[] workers)
        {
            Elapsed = data.elapsedDaysSeconds;
            FamilyProgress = data.familyProgress;
            Deaths = data.deaths;
            if (data.memorial != null) memorial.AddRange(data.memorial);
            AssignHomes(workers);
            foreach (var worker in workers)
            {
                worker.Routine.Resume();
                if (worker.Routine.Retired) Retirees++;
            }
            SettleFamilies();
        }

        internal void AssignHomes(WorkerController[] workers)
        {
            var houses = Village.Houses;
            var beds = new int[houses.Count];
            for (var i = 0; i < beds.Length; i++)
                beds[i] = houses[i].Beds;
            foreach (var worker in workers)
            {
                var room = worker.Routine.HouseNumber - 1;
                if (room >= 0 && room < beds.Length && beds[room] > 0) beds[room]--;
                else worker.Routine.HouseNumber = 0;
            }
            var next = 0;
            foreach (var worker in workers)
            {
                if (worker.Routine.HouseNumber != 0) continue;
                while (next < beds.Length && beds[next] == 0) next++;
                if (next == beds.Length) break;
                worker.Routine.HouseNumber = next + 1;
                beds[next]--;
            }
        }

        internal int HouseNumber(ConstructionSite site)
        {
            for (var i = 0; i < Village.Houses.Count; i++)
                if (Village.Houses[i] == site) return i + 1;
            return 0;
        }

        internal ResidentRoutine CoResidentParent(ResidentRoutine minor)
        {
            if (!minor.IsChild || minor.HouseNumber == 0) return null;
            foreach (var resident in Village.Residents)
                if (resident.Routine.ChildName == minor.Name && resident.Routine.HouseNumber == minor.HouseNumber)
                    return resident.Routine;
            return null;
        }

        internal void SettleFamilies()
        {
            // A stone house has exactly two beds. Keep existing parent-child pairs intact.
            var houses = Village.Houses;
            var occupants = new List<ResidentRoutine>[houses.Count + 1];
            for (var i = 0; i < occupants.Length; i++) occupants[i] = new List<ResidentRoutine>(2);
            var parents = new Dictionary<string, List<ResidentRoutine>>();
            foreach (var resident in Village.Residents)
            {
                var person = resident.Routine;
                occupants[person.HouseNumber].Add(person);
                if (string.IsNullOrEmpty(person.ChildName)) continue;
                if (!parents.TryGetValue(person.ChildName, out var pair))
                    parents[person.ChildName] = pair = new List<ResidentRoutine>(2);
                pair.Add(person);
            }
            foreach (var resident in Village.Residents)
            {
                var minor = resident.Routine;
                if (!minor.IsChild || minor.HouseNumber == 0 || !parents.TryGetValue(minor.Name, out var pair) ||
                    pair.Exists(p => p.HouseNumber == minor.HouseNumber)) continue;
                var best = 0;
                var score = -1;
                ResidentRoutine parent = null;
                for (var i = 1; i < occupants.Length; i++)
                {
                    if (houses[i - 1].Beds != 2) continue;
                    var room = occupants[i];
                    if (room.Count == 2 && ((room[0].IsChild && room[1].ChildName == room[0].Name) ||
                        (room[1].IsChild && room[0].ChildName == room[1].Name))) continue;
                    foreach (var adult in pair)
                    {
                        if (adult.HouseNumber == 0) continue;
                        var present = minor.HouseNumber == i || adult.HouseNumber == i;
                        var priority = (present ? 3 : 0) - room.Count + 2;
                        if (priority <= score) continue;
                        best = i;
                        score = priority;
                        parent = adult;
                    }
                }
                if (best == 0) continue;
                // Every incoming occupant offers their old bed to a displaced resident.
                var destination = occupants[best];
                foreach (var incoming in new[] { minor, parent })
                {
                    var from = incoming.HouseNumber;
                    if (from == best) continue;
                    occupants[from].Remove(incoming);
                    if (destination.Count == 2)
                    {
                        var other = destination[0] == minor || destination[0] == parent ? destination[1] : destination[0];
                        destination.Remove(other);
                        occupants[from].Add(other);
                        other.Relocate(from);
                    }
                    destination.Add(incoming);
                    incoming.Relocate(best);
                }
            }
        }
    }

    public sealed class ResidentRoutine
    {
        private readonly VillageLife life;
        private readonly WorkerController worker;
        private int index;
        public int EconomyId => index + 1;
        private readonly SpriteRenderer sprite;
        private Vector2 destination;
        private bool walking, indoors, barracks;
        public bool InBarracks => SleepingInside && barracks;
        private ConstructionSite Quarters => life.Village.Development.Production.Barracks;
        internal void LeaveBarracks()
        {
            if (barracks) Wake();
        }
        public string Name { get; private set; }
        private double birthTime;
        private int parentA, parentB;
        private string partner, child;
        public const int RetirementAge = 65;
        public bool Retired { get; internal set; }
        internal int Lifespan => 78 + index * 7 % 13;
        internal int WorkOrder { get; private set; }
        internal bool Hungry => life.Village.Population.Hungry;
        public bool BornHere => !string.IsNullOrEmpty(Parents);
        public bool HasFamily => BornHere || !string.IsNullOrEmpty(child);
        internal string ChildName => child;
        public string Parents { get; private set; } = "";
        public int Age => Math.Max(0, (int)Math.Floor((life.Elapsed - birthTime) / VillageLife.DaySeconds));
        public bool IsChild { get; private set; }
        internal bool CanStartFamily => !IsChild && Age <= 45 && HouseNumber > 0 && string.IsNullOrEmpty(child);
        private ResidentRoutine Parent(int number) => life.Village.Residents[number - 1].Routine;
        private int lastAge = -1;
        private int lastTrip = -1;
        public int HouseNumber { get; internal set; }
        public bool Resting { get; private set; }
        internal bool SleepingInside => Resting && indoors;
        public bool Returning => walking;
        private ConstructionSite Home => HouseNumber == 0 ? null : life.Village.Houses[HouseNumber - 1];
        private VillageJobCoordinator Jobs => life.Village.Jobs;
        internal bool Sheltered => Resting || worker.UnderRoof;
        internal bool Sick => worker.Recovering || life.Village?.Health?.Resting(EconomyId) == true;
        internal float OutdoorRate => life.Village?.Health?.OutdoorRate(EconomyId) ?? 1f;
        public bool ShouldRest
        {
            get
            {
                if (Sick || worker.NeedsSleep) return true;
                // Field orders continue overnight. Recall restores the normal sleep schedule.
                if (worker.Deployed || worker.AlertDuty) return false;
                var hour = life.Hour - index % 6 * .2f;
                if (hour < 21 && hour >= 4) return false;
                // Keep emergency food supply running through the night.
                return life.Village.Population.FoodState == FoodSupplyState.Regular ||
                    (!Jobs.IsGatherer(worker) && !Jobs.IsFarmer(worker));
            }
        }

        internal ResidentRoutine(VillageLife owner, int id, WorkerController citizen)
        {
            life = owner;
            index = id;
            worker = citizen;
            sprite = worker.GetComponent<SpriteRenderer>();
            Name = owner.NameFor(id);
            birthTime = owner.Elapsed - (20 + id * 5 % 14) * VillageLife.DaySeconds;
        }

        internal void BornTo(ResidentRoutine first, ResidentRoutine second)
        {
            LinkFamily(first, second);
            birthTime = life.Elapsed;
            Grow();
            life.SettleFamilies();
            var movement = worker.GetComponent<WorkerMovement>();
            if (movement.TryGetSouthEntranceApproach(Home.transform.position, out var entrance) ||
                movement.TryGetConstructionApproach(Home.transform.position, out entrance))
                worker.transform.position = entrance;
            Resume();
        }

        internal void Grow()
        {
            var age = Age;
            if (lastAge == age) return;
            var refresh = lastAge < 0 || age == 5 || age == 12 || age == 18 || age == RetirementAge || age > lastAge + 1;
            lastAge = age;
            var wasChild = IsChild;
            IsChild = age < 18;
            if (refresh) worker.GetComponent<VillagerVisual>()?.RefreshAppearance();
            if (wasChild && !IsChild)
            {
                Jobs.RegisterWorker(worker);
                life.Announce(worker, "Maggiore età", Name + " ha compiuto 18 anni. Puoi assegnare un incarico.");
            }
        }

        internal void Play(WorkerMovement movement)
        {
            if (Home == null) return;
            if (Age < 5)
            {
                if (lastTrip < 0)
                {
                    if (!movement.TryGetSouthEntranceApproach(Home.transform.position, out destination) &&
                        !movement.TryGetConstructionApproach(Home.transform.position, out destination)) return;
                    lastTrip = 0;
                }
                movement.MoveTo(destination, 1.65f);
                return;
            }
            var trip = (int)(life.Elapsed / 30);
            if (lastTrip != trip)
            {
                lastTrip = trip;
                if ((trip + index) % 2 == 0)
                {
                    var angle = index * 2.4f;
                    destination = life.Village.VillageCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.3f;
                }
                else if (!movement.TryGetConstructionApproach(Home.transform.position, out destination))
                    destination = worker.transform.position;
            }
            movement.MoveTo(destination, 1.65f);
        }

        internal void Capture(VillageSnapshot.Resident data)
        {
            data.citizenName = Name;
            data.hasAge = true;
            data.birthTime = birthTime;
            data.identity = index + 1;
            data.retired = Retired;
            data.parents = Parents;
            data.partner = partner;
            data.child = child;
            data.workOrder = Jobs.SlotOf(worker);
            data.houseNumber = HouseNumber;
            data.resting = Resting;
            data.sleepingInside = Resting && indoors;
            data.inBarracks = InBarracks;
        }

        internal void Restore(VillageSnapshot.Resident data)
        {
            if (!string.IsNullOrEmpty(data.citizenName)) Name = data.citizenName;
            if (data.hasAge) birthTime = data.birthTime;
            if (data.identity > 0) index = data.identity - 1;
            Retired = data.retired;
            Parents = data.parents ?? "";
            partner = data.partner;
            child = data.child;
            parentA = data.parentA;
            parentB = data.parentB;
            WorkOrder = data.workOrder;
            HouseNumber = data.houseNumber;
            Resting = data.resting;
            indoors = data.sleepingInside;
            barracks = data.inBarracks;
        }

        private void LinkFamily(ResidentRoutine a, ResidentRoutine b)
        {
            Parents = $"{a.Name} e {b.Name}";
            a.partner = b.Name;
            b.partner = a.Name;
            a.child = b.child = Name;
        }

        internal void Resume()
        {
            // Older saves stored one-based array positions. Resolve once before anyone can leave.
            if (parentA > 0) LinkFamily(Parent(parentA), Parent(parentB));
            if (!BornHere && birthTime > life.Elapsed - 18 * VillageLife.DaySeconds)
                birthTime = life.Elapsed - 20 * VillageLife.DaySeconds;
            Grow();
            if (!Resting) return;
            indoors = indoors && (barracks ? Quarters?.IsComplete == true : Home != null);
            sprite.enabled = !indoors;
        }

        public bool ShareWith(ResidentRoutine parent)
        {
            if (parent == null || parent.HouseNumber == 0 || parent.ChildName != Name || parent.life != life) return false;
            var current = life.CoResidentParent(this);
            if (current == null || current == parent) return false;
            current.Relocate(parent.HouseNumber);
            parent.Relocate(HouseNumber);
            return true;
        }

        internal void Relocate(int number)
        {
            if (HouseNumber == number) return;
            HouseNumber = number;
            lastTrip = -1;
            if (walking || Resting)
            {
                Wake();
                worker.GetComponent<WorkerMovement>().ClearRoute();
            }
        }

        internal void Wake()
        {
            if (indoors) sprite.enabled = true;
            barracks = indoors = walking = Resting = false;
        }

        internal void ReturnHome(WorkerMovement movement)
        {
            if (Resting) return;
            if (!walking)
            {
                Jobs.CancelWaiting(worker);
                barracks = worker.Company?.Role == Trade.Guard && worker.PostIndex < MilitaryCompany.Capacity &&
                    Quarters?.IsComplete == true && !Sick;
                var home = barracks ? Quarters : Home;
                indoors = home != null && (movement.TryGetSouthEntranceApproach(home.transform.position, out destination)
                    || movement.TryGetConstructionApproach(home.transform.position, out destination));
                if (!indoors)
                {
                    var angle = index * 2.4f;
                    destination = life.Village.VillageCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.15f;
                }
                walking = true;
            }
            if (!movement.MoveTo(destination, 2.2f, marching: worker.Company != null))
            {
                if (!movement.Unreachable) return;
                indoors = false;
            }
            movement.ClearRoute();
            walking = false;
            Resting = true;
            if (indoors) sprite.enabled = false;
        }

        internal string Role => Retired ? "In pensione" : IsChild ? (Age < 12 ? "Infanzia" : "Adolescenza") :
            Jobs.IsLumberjack(worker) ? "Boschi" : Jobs.IsBuilder(worker) ? "Costruzioni" :
            Jobs.IsGatherer(worker) ? "Raccolta" : Jobs.IsStoneGatherer(worker) ? "Rocce" :
            Jobs.IsFarmer(worker) ? "Campi" : Jobs.IsResearcher(worker) ? "Ricerca" : VillageProduction.Role(Jobs.TradeOf(worker));

        internal string AgeLabel => Age == 0 ? "Meno di un anno" : Age == 1 ? "1 anno" : Age + " anni";

        internal string Activity(bool compact)
        {
            if (worker.Recovering) return "In convalescenza";
            if (worker.NeedsSleep) return Resting ? "Recupera energie" : "Rientra per sfinimento";
            if (InBarracks) return "Riposa in caserma";
            if (Resting) return compact ? "Riposa" : indoors ? "Dorme in casa" : "Riposa all’aperto";
            if (walking && barracks && indoors) return "Rientra in caserma";
            if (walking) return indoors ? "Rientra a casa" : "Va al falò";
            if (ShouldRest) return "Conclude il turno";
            if (worker.State == WorkerState.ImproveRoad) return "Migliora il sentiero";
            if (worker.State == WorkerState.MoveToRoad) return "Va al sentiero";
            if (worker.State == WorkerState.Clearing) return "Sgombera";
            switch (worker.VisualWork)
            {
                case VillagerActivity.Build: return "Costruisce";
                case VillagerActivity.ChopWood: return "Taglia legna";
                case VillagerActivity.GatherFood: return "Cerca cibo";
                case VillagerActivity.GatherPebbles: return "Raccoglie ciottoli";
                case VillagerActivity.MineStone: return "Scava";
                case VillagerActivity.PrepareField: return "Prepara il terreno";
                case VillagerActivity.SowField: return "Semina";
                case VillagerActivity.HarvestField:
                    var field = compact ? null : life.Village.Development.AssignedField(worker);
                    return field == null ? "Miete" : "Miete · " + field.name;
            }
            if (worker.GetComponent<VillagerVisual>()?.Activity == VillagerActivity.Walk) return "In cammino";
            if (Retired) return "Tempo libero";
            if (IsChild) return Age < 5 ? "Vicino a casa" : "Gioca";
            string task = life.Village.Development.Production.Activity(worker);
            if (task != null) return task;
            return Jobs.IsResearcher(worker) && !sprite.enabled ? "Nella casa del sapere" : "In attesa";
        }

        internal void Focus()
        {
            if (Camera.main != null && Camera.main.TryGetComponent<WorldCameraController>(out var camera))
                camera.FocusVillage(InBarracks ? Quarters.transform.position : SleepingInside && Home != null ? Home.transform.position : worker.transform.position);
        }

        internal void Draw()
        {
            var home = Home == null ? "Senza alloggio" : $"Casa {HouseNumber} · {(Home.IsStone ? "pietra" : "legno")}";
            GUILayout.BeginVertical(VillageUITheme.Card);
            GUILayout.Label(Name + " · " + AgeLabel, VillageUITheme.Body);
            if (life.Village.Development.Era >= 3)
            {
                GUILayout.Label(life.Village.Health.Describe(EconomyId), VillageUITheme.Muted);
                GUILayout.Label(life.Village.Hygiene.Describe(EconomyId), VillageUITheme.Muted);
            }
            if (life.Village.Economy.WagesActive)
            {
                GUILayout.Label(life.Village.Economy.Families.Describe(EconomyId), VillageUITheme.Muted);
                GUILayout.Label(life.Village.Economy.Shopping.Describe(EconomyId), VillageUITheme.Muted);
                if (!IsChild) GUILayout.Label(life.Village.Economy.Payroll.Describe(EconomyId), VillageUITheme.Muted);
            }
            if (worker.Vitality < 100) GUILayout.Label($"Ferite · Salute {worker.Vitality}/100", VillageUITheme.Body);
            if (BornHere) GUILayout.Label("Genitori · " + Parents, VillageUITheme.Muted);
            if (IsChild)
            {
                var current = life.CoResidentParent(this);
                GUILayout.Label(current == null ? "Nessun genitore in casa" : "Vive con " + current.Name, VillageUITheme.Muted);
                if (current != null)
                    foreach (var resident in life.Village.Residents)
                    {
                        var other = resident.Routine;
                        if (other == current || other.ChildName != Name || other.HouseNumber == 0) continue;
                        if (GUILayout.Button("Scambia i letti dei genitori", VillageUITheme.QuietButton) && ShareWith(other))
                            GUIUtility.ExitGUI();
                    }
            }
            if (!string.IsNullOrEmpty(child)) GUILayout.Label($"Famiglia · {partner} e {child}", VillageUITheme.Muted);
            GUILayout.Label(home + "\n" + Role + " · " + Activity(false), VillageUITheme.Muted);
            if (GUILayout.Button("Mostra", VillageUITheme.QuietButton)) Focus();
            GUILayout.EndVertical();
        }
    }
}
