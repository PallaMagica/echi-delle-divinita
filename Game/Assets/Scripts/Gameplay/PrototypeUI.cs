using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class PrototypeUI : MonoBehaviour
    {
        private WorkerController[] workers;
        private ResourceLedger ledger;
        private ConstructionSite construction;
        private TreeResource[] trees;
        private VillageJobCoordinator coordinator;

        public void Initialize(WorkerController[] villagers, ResourceLedger resources, ConstructionSite site,
            TreeResource[] sources, VillageJobCoordinator jobCoordinator)
        {
            workers = villagers;
            ledger = resources;
            construction = site;
            trees = sources;
            coordinator = jobCoordinator;
        }

        private void OnGUI()
        {
            if (workers == null || ledger == null || construction == null) return;

            GUILayout.BeginArea(new Rect(12, 12, 470, 280), GUI.skin.box);
            GUILayout.Label("ECHI DELLE DIVINITÀ — VILLAGGIO (5 ABITANTI)");
            GUILayout.Label("Legno deposito: " + ledger.StoredWood + " | Depositato: " + ledger.TotalDeposited +
                " | Consumato: " + ledger.TotalConsumed);

            if (trees != null)
            {
                for (var i = 0; i < trees.Length; i++)
                {
                    var tree = trees[i];
                    GUILayout.Label(tree == null
                        ? "Albero " + (i + 1) + ": non disponibile"
                        : tree.name + ": scorte " + tree.Remaining + " disponibili " + tree.AvailableWood +
                          " prenotati " + tree.ReservedWood);
                }
            }

            for (var i = 0; i < workers.Length; i++)
            {
                var worker = workers[i];
                GUILayout.Label(worker == null
                    ? "Abitante " + (i + 1) + ": non disponibile"
                    : worker.name + ": " + worker.State + " | carico " + worker.Carried + "/2 | " + worker.TargetName);
            }

            var builder = construction.BuilderId == 0 ? "nessuno" : construction.BuilderId.ToString();
            GUILayout.Label("Cantiere: " + construction.State + " | " + Mathf.RoundToInt(construction.Progress * 100) +
                "% | costruttore ID " + builder);
            GUILayout.Label("Lavoratori registrati: " + (coordinator == null ? 0 : coordinator.Workers.Count));
            GUILayout.EndArea();
        }
    }
}
