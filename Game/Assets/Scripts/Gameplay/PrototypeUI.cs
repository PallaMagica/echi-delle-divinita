using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class PrototypeUI : MonoBehaviour
        {
            private WorkerController worker;
            private ResourceLedger ledger;
            private ConstructionSite construction;
            private TreeResource[] trees;
            public void Initialize(WorkerController villager, ResourceLedger resources, ConstructionSite site, TreeResource[] sources)
            { worker = villager; ledger = resources; construction = site; trees = sources; }
            private void OnGUI()
            {
                if (worker == null || ledger == null || construction == null) return;
                GUILayout.BeginArea(new Rect(12, 12, 330, 170), GUI.skin.box);
                GUILayout.Label("ECHI DELLE DIVINITÀ — PROTOTIPO 01");
                GUILayout.Label("Legno deposito: " + ledger.StoredWood + " | Trasportato: " + worker.Carried + "/2");
                GUILayout.Label("Abitante: " + worker.State + " | Destinazione: " + worker.TargetName);
                GUILayout.Label("Alberi: " + (trees[0] != null ? trees[0].Remaining : 0) + " / " + (trees[1] != null ? trees[1].Remaining : 0));
                GUILayout.Label(construction.IsComplete ? "Casa completata" : "Casa: " + Mathf.RoundToInt(construction.Progress * 100) + "% (costo 4 legni)");
                GUILayout.Label("Ciclo automatico attivo");
                GUILayout.EndArea();
            }
        }
}
