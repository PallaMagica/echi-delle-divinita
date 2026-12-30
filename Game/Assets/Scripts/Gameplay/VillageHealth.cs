using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageHealth
    {
        private const double Hour = VillageLife.DaySeconds / 24d;
        private const int Capacity = 12;
        private enum Policy { Public, Subsidized, Private }

        [Serializable]
        private sealed class Person
        {
            public int id, care;
            public double cold, waiting;
            public bool resting;
            [NonSerialized] public WorkerController worker;
            public int Recovery => 4 + 2 * care;

            public void Step(double seconds, int exposure, double wear)
            {
                if (exposure == 0) cold = Math.Max(0, cold - seconds * Recovery / Hour);
                else cold += exposure * (seconds - Math.Min(seconds, Math.Max(0, wear)) / 2) / Hour;
                if (cold < 8)
                {
                    resting = false;
                    care = 0;
                    waiting = 0;
                }
                else if (resting && care == 0) waiting += seconds;
                else if (!resting && cold >= 16)
                {
                    resting = true;
                    // Count only time after crossing the threshold, including a mid-step expiry.
                    double excess = (cold - 16) * Hour / exposure;
                    double uncovered = Math.Max(0, seconds - Math.Max(0, wear));
                    waiting = excess + Math.Max(0, excess - uncovered);
                }
            }
        }

        [Serializable]
        private sealed class State
        {
            public int version = 1, doses, doctor, patient, visits, used;
            public Policy policy;
            public long fee;
            public bool emergency, automatic, carrying;
            public double duration, progress, winter;
            public List<Person> people = new List<Person>();
        }

        private readonly PrototypeBootstrap village;
        private State state = new State();
        private readonly Dictionary<int, Person> people = new Dictionary<int, Person>();
        private IReadOnlyList<WorkerController> residents;
        private VillageHouseholds Families => village.Economy.Families;
        public VillageHealth(PrototypeBootstrap village) => this.village = village;
        public event Action<bool> VisitCompleted;
        public bool Emergency => state.emergency;
        // The dispensary uses this total to stop production even while a dose is on the road.
        internal bool CarriesDose(int resident) => state.carrying && state.doctor == resident;
        public int Doses => state.doses + (state.carrying ? 1 : 0);
        public bool AddDose()
        {
            if (Doses >= Capacity) return false;
            state.doses++;
            return true;
        }

        public bool Resting(int id) => people.TryGetValue(id, out var p) && p.resting;
        public float OutdoorRate(int id) => people.TryGetValue(id, out var p) && p.cold >= 8 ? .9f : 1f;

        private void Sync()
        {
            if (residents == village.Residents) return;
            residents = village.Residents;
            foreach (var p in state.people) p.worker = null;
            foreach (var worker in residents)
            {
                int id = worker.Routine.EconomyId;
                if (!people.TryGetValue(id, out var p))
                {
                    p = new Person { id = id };
                    people.Add(id, p);
                    state.people.Add(p);
                }
                p.worker = worker;
            }
            for (int i = state.people.Count - 1; i >= 0; i--)
            {
                var p = state.people[i];
                if (p.worker != null) continue;
                people.Remove(p.id);
                state.people.RemoveAt(i);
            }
        }

        private static double FirstWinter(double opened)
        {
            const double year = 4 * VillageLife.DaySeconds;
            const double winter = 66 * Hour; // Day four at midnight, founded at 06:00.
            return winter + year * Math.Ceiling((opened + 8 * VillageLife.DaySeconds - winter) / year);
        }

        internal void Advance(double elapsed, double seconds)
        {
            if (seconds <= 0) return;
            if (state.emergency) state.duration += seconds;
            if (state.winter == 0 && village.Economy.WagesActive && village.Economy.Open)
                state.winter = FirstWinter(elapsed);
            double end = elapsed + seconds;
            if (state.winter > 0 && end > state.winter)
            {
                Sync();
                double time = Math.Max(elapsed, state.winter);
                while (time < end)
                {
                    var weather = village.Life.Climate.At(time);
                    double next = Math.Min(end, weather.EndsAt);
                    int rate = weather.Season != Season.Winter ? 0 : weather.Weather == Weather.Snow ? 2 : 1;
                    foreach (var p in state.people)
                    {
                        bool wasResting = p.resting;
                        p.Step(next - time, p.worker.Routine.Sheltered ? 0 : rate,
                            village.Economy.Shopping.WearRemaining(p.id) - (time - elapsed));
                        if (!wasResting && p.resting)
                            village.Life.Announce(p.worker, "Malessere da freddo", p.worker.Routine.Name +
                                " cerca riparo. Controlla le visite in Comunità → Salute.");
                    }
                    if (state.patient != 0 && (!Resting(state.patient) || !DoctorAvailable(state.doctor)))
                        Cancel();
                    time = next;
                }
            }
            CheckEnd();
        }

        private bool DoctorAvailable(int id) => people.TryGetValue(id, out var p) && !p.resting &&
            p.worker != null && village.Jobs.TradeOf(p.worker) == Trade.Doctor;

        internal Vector3? Destination
        {
            get
            {
                if (state.patient == 0) return null;
                Sync();
                if (Resting(state.patient) && DoctorAvailable(state.doctor))
                    return people[state.patient].worker.transform.position;
                Cancel();
                return null;
            }
        }

        private long Fee(Person p) => Emergency || state.policy == Policy.Public ? 0 :
            state.policy == Policy.Private ? 100 : Math.Min(100, Families.Available(p.id));

        private bool Waiting(Person p) => p.resting && p.care == 0 && p.id != state.patient;
        private bool Excluded(Person p) => Fee(p) > Families.Available(p.id);

        private void Dispatch()
        {
            Person doctor = null, patient = null;
            foreach (var p in state.people)
            {
                if (doctor == null && DoctorAvailable(p.id)) doctor = p;
                if (!Waiting(p) || !p.worker.Routine.Sheltered || Excluded(p)) continue;
                if (patient == null || p.cold > patient.cold ||
                    p.cold == patient.cold && p.waiting > patient.waiting) patient = p;
            }
            if (doctor == null || patient == null) return;
            long fee = Fee(patient);
            if (fee > 0 && !Families.ReserveVisit(patient.id, fee)) return;
            state.fee = fee;
            state.doctor = doctor.id;
            state.patient = patient.id;
            state.carrying = Doses > 0;
            if (state.carrying) state.doses--;
        }

        internal void DoctorWork(float seconds)
        {
            if (seconds <= 0 || state.winter == 0) return;
            Sync();
            if (state.patient == 0)
            {
                Dispatch();
                return;
            }
            if (!Resting(state.patient) || !DoctorAvailable(state.doctor)) { Cancel(); return; }
            var patient = people[state.patient];
            if (!patient.worker.Routine.Sheltered) return;
            village.Development?.Production.Infirmary?.Workshop?.MarkWorking();
            state.progress += seconds;
            if (state.progress < Hour / 2) return;
            if (Families.VisitFee != state.fee || state.fee > 0 && (Families.Patient != state.patient ||
                !Families.CompleteVisit(village.TradeOffer.Treasury)))
            {
                Cancel();
                return;
            }
            patient.care = state.carrying ? 2 : 1;
            VisitCompleted?.Invoke(state.carrying);
            if (Emergency)
            {
                state.visits++;
                if (state.carrying) state.used++;
            }
            ClearVisit();
            CheckEnd();
        }

        private void Cancel()
        {
            Families.ReleaseVisit();
            if (state.carrying) state.doses++;
            ClearVisit();
        }

        private void ClearVisit()
        {
            state.fee = 0;
            state.carrying = false;
            state.progress = state.patient = state.doctor = 0;
        }

        private void CheckEnd()
        {
            if (Emergency && state.automatic && state.patient == 0 && !state.people.Exists(Waiting))
                SetEmergency(false);
        }

        private void SetEmergency(bool enabled)
        {
            if (Emergency == enabled) return;
            state.emergency = enabled;
            if (enabled)
            {
                Families.ReleaseVisit();
                state.fee = 0;
                state.duration = state.visits = state.used = 0;
                return;
            }
            village.GetComponent<VillageMessenger>()?.Report("Emergenza sanitaria conclusa",
                $"{state.duration / Hour:0.0} ore · {state.visits} visite gratuite · {state.used} dosi usate · " +
                $"{state.people.FindAll(Waiting).Count} in attesa. Ripristinate priorità e assistenza {Policies[(int)state.policy].ToLowerInvariant()}.",
                village.VillageCenter, false);
        }

        internal bool Matches(VillageHouseholds accounts) => state.fee == accounts.VisitFee &&
            (state.fee == 0 || state.patient == accounts.Patient);

        internal void Reconcile()
        {
            if (state.patient == 0) return;
            Sync();
            if (!DoctorAvailable(state.doctor) || !Resting(state.patient) || !Matches(Families)) Cancel();
        }

        public string ExportJson() => JsonUtility.ToJson(state);
        public static bool IsValid(string json) => new VillageHealth(null).TryRestore(json);

        public bool TryRestore(string json)
        {
            State saved;
            try { saved = string.IsNullOrEmpty(json) ? new State() : JsonUtility.FromJson<State>(json); }
            catch (ArgumentException) { return false; }
            if (saved == null || !string.IsNullOrEmpty(json) && !SnapshotTimes.Match(json, JsonUtility.ToJson(saved)) ||
                saved.fee < 0 || saved.fee > 100 || (saved.emergency || saved.patient == 0) && saved.fee != 0 ||
                saved.version != 1 || saved.people == null ||
                (uint)saved.policy > (uint)Policy.Private || saved.doses < 0 ||
                saved.doses > Capacity - (saved.carrying ? 1 : 0) ||
                !(saved.progress >= 0 && saved.progress < Hour / 2) ||
                !(saved.duration >= 0 && saved.duration < double.PositiveInfinity) ||
                !(saved.winter >= 0 && saved.winter < double.PositiveInfinity) ||
                saved.used < 0 || saved.visits < saved.used) return false;
            var index = new Dictionary<int, Person>();
            foreach (var p in saved.people)
            {
                if (p == null || p.id <= 0 || index.ContainsKey(p.id) ||
                    !(p.cold >= 0 && p.cold < double.PositiveInfinity) ||
                    !(p.waiting >= 0 && p.waiting < double.PositiveInfinity) ||
                    p.care < 0 || p.care > 2 || (p.resting ? p.cold < 8 :
                        p.cold >= 16 || p.care != 0 || p.waiting != 0)) return false;
                index.Add(p.id, p);
            }
            if (saved.winter == 0 && saved.people.Exists(p => p.cold > 0)) return false;
            if (saved.patient == 0)
            {
                if (saved.doctor != 0 || saved.progress != 0 || saved.carrying) return false;
            }
            else if (!index.TryGetValue(saved.patient, out var patient) || !patient.resting || patient.care != 0 ||
                !index.TryGetValue(saved.doctor, out var doctor) || doctor.resting) return false;
            state = saved;
            residents = null;
            people.Clear();
            foreach (var p in state.people) people.Add(p.id, p);
            return true;
        }
    }
}
