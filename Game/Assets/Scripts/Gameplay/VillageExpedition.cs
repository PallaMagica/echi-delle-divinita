using UnityEngine;

namespace Echi.Gameplay
{
    public enum ScoutDirection { Automatic, North, East, South, West }

    [System.Serializable]
    internal sealed class ExpeditionState
    {
        public ScoutDirection direction;
        public int resident, discovered, completed;
        public Vector2 target;
        public bool returning, reached;
        public float delay;

        internal bool Valid(int residents) =>
            (uint)direction <= (uint)ScoutDirection.West && resident >= 0 && resident <= residents &&
            discovered >= 0 && completed >= 0 && delay >= 0 && delay <= 30 &&
            float.IsFinite(target.x) && float.IsFinite(target.y);
    }

    // The trade is an assignment. A paid journey stays with the person who left,
    // even when a workforce change moves the trade to another adult.
    public sealed class VillageExpedition
    {
        private static readonly string[] Names = { "Automatica", "Nord", "Est", "Sud", "Ovest" };
        private static readonly Vector3Int[] Bearings =
            { Vector3Int.zero, Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        private readonly PrototypeBootstrap village;
        private readonly VillageExploration exploration;
        private ExpeditionState state = new();
        private Vector3Int? surveyed;
        private float retryAt;
        private bool noDestination;
        private string waiting = "Va al deposito";
        public WorkerController Traveller { get; private set; }
        public ScoutDirection Direction => state.direction;
        public int Completed => state.completed;
        public Vector2 Target => state.target;
        public bool Returning => state.returning;
        public int Discovered => state.discovered;
        public bool CanPack => !village.Population.Hungry && village.Population.RecoverySecondsRemaining <= 0 &&
            village.Resources.StoredFood > village.Population.ArrivalReserve;
        public string Status => Traveller == null ? waiting :
            Traveller.Routine.Name + (Returning ? " rientra al deposito" : " esplora") + $" · {Discovered} nuove celle";
        private Vector2 Depot => village.Jobs.SharedStorage.transform.position;

        internal VillageExpedition(PrototypeBootstrap owner, VillageExploration map)
        {
            village = owner;
            exploration = map;
        }

        public bool Assign(bool enabled)
        {
            if (village.Development == null || village.Development.Era < 2 ||
                !village.Jobs.SetTrade(Trade.Explorer, enabled)) return false;
            if (!enabled && Traveller != null) state.returning = true;
            waiting = "Va al deposito";
            village.Reports.Record("player_decision", "explorer", enabled ? "assigned" : "released");
            return true;
        }

        public void SetDirection(ScoutDirection direction)
        {
            if ((uint)direction >= Names.Length || direction == Direction) return;
            state.direction = direction;
            if (noDestination) retryAt = 0;
            village.Reports.Record("player_decision", "exploration_direction", direction.ToString());
        }

        internal void Prepare(WorkerController worker, WorkerMovement movement, float speed)
        {
            if (Traveller != null || Time.time < retryAt) return;
            waiting = "Va al deposito";
            if (!movement.MoveTo(Depot, speed))
            {
                if (movement.Unreachable) Retry(movement, "Deposito irraggiungibile", 5);
                return;
            }
            noDestination = false;
            if (!CanPack)
            {
                Retry(movement, "Attende provviste per la partenza", 3);
                return;
            }
            if (!movement.TrySurveyTarget(exploration, Bearings[(int)Direction], out var destination))
            {
                noDestination = true;
                Retry(movement, "Nessuna nuova meta raggiungibile. Prova un'altra direzione.", 30);
                return;
            }
            if (!village.Resources.ConsumeFood(1, null, "expedition")) return;
            Traveller = worker;
            state.target = destination;
            state.discovered = 0;
            state.returning = state.reached = false;
            surveyed = null;
            village.Reports.Record("expedition", worker.Routine.Name, "departed");
        }

        private void Retry(WorkerMovement movement, string message, float delay)
        {
            waiting = message;
            retryAt = Time.time + delay;
            movement.ClearRoute();
        }

        internal void Travel(WorkerController worker, WorkerMovement movement, float speed, bool recall)
        {
            if (recall || village.Population.Hungry) state.returning = true;
            var cell = movement.CurrentGroundCell;
            if (surveyed != cell)
            {
                state.discovered += exploration.Survey(cell);
                surveyed = cell;
            }
            if (Time.time < retryAt) return;
            if (!movement.MoveTo(Returning ? Depot : Target, speed))
            {
                if (movement.Unreachable)
                {
                    state.returning = true;
                    Retry(movement, "Ricalcola il rientro", 2);
                }
                return;
            }
            if (!Returning)
            {
                state.reached = state.returning = true;
                return;
            }
            if (state.reached) state.completed++;
            village.Reports.Record("expedition", worker.Routine.Name, state.reached ? "completed" : "recalled", Discovered);
            if (Discovered > 0)
                village.GetComponent<VillageMessenger>().Report("Rientro dalla spedizione",
                    $"{worker.Routine.Name} ha cartografato " + (Discovered == 1 ? "una nuova cella." : $"{Discovered} nuove celle."),
                    state.reached ? Target : (Vector2)worker.transform.position, false, VillageMessenger.Kind.Expedition);
            exploration.Sites.Report(worker.Routine.Name);
            Traveller = null;
            state.reached = state.returning = false;
            Retry(movement, "Prepara la prossima spedizione", 10);
        }

        internal void Capture(VillageSnapshot data)
        {
            state.resident = 0;
            if (Traveller != null)
                for (int i = 0; i < village.Residents.Count; i++)
                    if (village.Residents[i] == Traveller) state.resident = i + 1;
            state.delay = Mathf.Clamp(retryAt - Time.time, 0, 30);
            data.expedition = state;
            data.discoveries = exploration.Sites.Capture();
        }

        internal void Restore(VillageSnapshot data)
        {
            state = data.expedition ?? new ExpeditionState();
            exploration.Sites.Restore(data.discoveries);
            Traveller = state.resident == 0 ? null : village.Residents[state.resident - 1];
            retryAt = Time.time + state.delay;
        }

        internal void Draw()
        {
            GUILayout.Space(6);
            GUILayout.Label("Esplorazione", VillageUITheme.Title);
            if (GUILayout.Button("Prossima meta · " + Names[(int)Direction], VillageUITheme.QuietButton))
            {
                SetDirection((ScoutDirection)(((int)Direction + 1) % Names.Length));
                GUIUtility.ExitGUI();
            }
            bool assigned = village.Jobs.Staffed(Trade.Explorer);
            bool previous = GUI.enabled;
            GUI.enabled = previous && (assigned || village.Jobs.Unassigned > 0);
            if (GUILayout.Button(assigned ? (Traveller == null ? "Libera esploratore" : "Richiama esploratore") : "Assegna esploratore",
                assigned ? VillageUITheme.QuietButton : VillageUITheme.Button))
            {
                Assign(!assigned);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = previous;
            GUILayout.Label("Una razione extra a spedizione. Restano almeno 30 s di scorte alla partenza.", VillageUITheme.Muted);
            if (!assigned && Traveller == null) return;
            GUILayout.Label(Status, VillageUITheme.Body);
            if (Traveller != null && GUILayout.Button("Mostra esploratore", VillageUITheme.QuietButton))
                Camera.main.GetComponent<WorldCameraController>()?.FocusVillage(Traveller.transform.position);
        }
    }
}
