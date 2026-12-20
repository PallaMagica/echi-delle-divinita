using System;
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
        public float Hour => (float)((6 + Elapsed * 24 / DaySeconds) % 24);
        public string Clock => $"Giorno {1 + (int)((Elapsed + DaySeconds / 4) / DaySeconds)} · {(int)Hour:00}:{(int)(Hour * 60) % 60:00}";

        internal VillageLife(PrototypeBootstrap village, int worldSeed)
        {
            Village = village;
            seed = (uint)worldSeed;
        }

        internal void Advance(float seconds) => Elapsed += seconds;

        internal string NameFor(int index)
        {
            var first = Names[(seed % Names.Length + index * 7) % Names.Length];
            var origin = Origins[((seed >> 8) % Origins.Length + index + index / Names.Length) % Origins.Length];
            var generation = index / (Names.Length * Origins.Length);
            return first + " " + origin + (generation == 0 ? "" : " " + (generation + 1));
        }

        internal void Restore(double seconds, WorkerController[] workers)
        {
            Elapsed = seconds;
            AssignHomes(workers);
            foreach (var worker in workers) worker.Routine.Resume();
        }

        internal void AssignHomes(WorkerController[] workers)
        {
            var houses = Village.Houses;
            var beds = new int[houses.Count];
            for (var i = 0; i < beds.Length; i++)
                beds[i] = houses[i].IsStone ? 2 : houses[i].HasBaseHouse ? 1 : 0;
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

        internal void DrawSky()
        {
            var distance = Mathf.Abs(Hour - 12);
            if (distance <= 4 || (Camera.main != null && Camera.main.TryGetComponent<WorldCameraController>(out var camera)
                && camera.IsMapView)) return;
            var night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5, 9, distance));
            var tint = Color.Lerp(new Color(.83f, .34f, .12f, .14f), new Color(.035f, .065f, .22f, .48f), night);
            tint.a *= Mathf.Clamp01(distance - 4);
            var depth = GUI.depth;
            GUI.depth = 100;
            VillageUITheme.Fill(new Rect(0, 0, Screen.width, Screen.height), tint);
            GUI.depth = depth;
        }
    }

    public sealed class ResidentRoutine
    {
        private readonly VillageLife life;
        private readonly WorkerController worker;
        private readonly int index;
        private readonly SpriteRenderer sprite;
        private Vector2 destination;
        private bool walking, indoors;
        public string Name { get; private set; }
        public int HouseNumber { get; internal set; }
        public bool Resting { get; private set; }
        public bool Returning => walking;
        private ConstructionSite Home => HouseNumber == 0 ? null : life.Village.Houses[HouseNumber - 1];
        private VillageJobCoordinator Jobs => life.Village.Jobs;
        public bool ShouldRest
        {
            get
            {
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
        }

        internal void Capture(VillageSnapshot.Resident data)
        {
            data.citizenName = Name;
            data.houseNumber = HouseNumber;
            data.resting = Resting;
            data.sleepingInside = Resting && indoors;
        }

        internal void Restore(VillageSnapshot.Resident data)
        {
            if (!string.IsNullOrEmpty(data.citizenName)) Name = data.citizenName;
            HouseNumber = data.houseNumber;
            Resting = data.resting;
            indoors = data.sleepingInside;
        }

        internal void Resume()
        {
            if (!Resting) return;
            indoors = indoors && Home != null;
            sprite.enabled = !indoors;
        }

        internal void Wake()
        {
            if (indoors) sprite.enabled = true;
            indoors = walking = Resting = false;
        }

        internal void ReturnHome(WorkerMovement movement)
        {
            if (Resting) return;
            if (!walking)
            {
                Jobs.CancelWaiting(worker);
                var home = Home;
                indoors = home != null && (movement.TryGetSouthEntranceApproach(home.transform.position, out destination)
                    || movement.TryGetConstructionApproach(home.transform.position, out destination));
                if (!indoors)
                {
                    var angle = index * 2.4f;
                    destination = life.Village.VillageCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.15f;
                }
                walking = true;
            }
            if (!movement.MoveTo(destination, 2.2f))
            {
                if (!movement.Unreachable) return;
                indoors = false;
            }
            movement.ClearRoute();
            walking = false;
            Resting = true;
            if (indoors) sprite.enabled = false;
        }

        internal void Draw()
        {
            var role = Jobs.IsLumberjack(worker) ? "Boschi" : Jobs.IsBuilder(worker) ? "Costruzioni" :
                Jobs.IsGatherer(worker) ? "Raccolta" : Jobs.IsStoneGatherer(worker) ? "Pietra" :
                Jobs.IsFarmer(worker) ? "Campi" : Jobs.IsResearcher(worker) ? "Ricerca" : "Nessun incarico";
            var home = Home == null ? "Senza alloggio" : $"Casa {HouseNumber} · {(Home.IsStone ? "pietra" : "legno")}";
            var action = Resting ? (indoors ? "Dorme in casa" : "Riposa all’aperto") :
                walking ? (indoors ? "Rientra a casa" : "Va al falò") :
                ShouldRest ? "Conclude il turno" : worker.State == WorkerState.Building ? "Costruisce" :
                worker.State == WorkerState.Clearing ? "Sgombera" : worker.VisualWork != VillagerActivity.Idle ? "Al lavoro" :
                worker.GetComponent<VillagerVisual>().Activity == VillagerActivity.Walk ? "In cammino" :
                Jobs.IsResearcher(worker) && !sprite.enabled ? "Nella casa del sapere" : "In attesa";
            GUILayout.BeginVertical(VillageUITheme.Card);
            GUILayout.Label(Name, VillageUITheme.Body);
            GUILayout.Label(home + "\n" + role + " · " + action, VillageUITheme.Muted);
            if (GUILayout.Button("Mostra", VillageUITheme.QuietButton) && Camera.main != null &&
                Camera.main.TryGetComponent<WorldCameraController>(out var camera))
                camera.FocusVillage(Resting && indoors ? Home.transform.position : worker.transform.position);
            GUILayout.EndVertical();
        }
    }
}
