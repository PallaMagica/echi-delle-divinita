using UnityEngine;

namespace Echi.Gameplay
{
    internal enum Ore { None, Copper, Iron }

    public sealed class VillageMining
    {
        private const int Wood = 6, Stone = 4;
        internal const float Cycle = 12;
        private readonly PrototypeBootstrap village;
        private readonly ExpeditionSites sites;
        private ExpeditionSite active;
        private VillageJobCoordinator Jobs => village.Jobs;
        private ResourceLedger Stock => village.Resources;
        private bool Affordable => Stock.StoredWood >= Wood && Stock.StoredStone >= Stone;
        private bool Staffed => Jobs.Staffed(Trade.Miner);
        public string Status { get; private set; } = "In attesa del minatore";

        internal VillageMining(PrototypeBootstrap village, ExpeditionSites sites)
        {
            this.village = village;
            this.sites = sites;
        }

        internal void Restore()
        {
            foreach (var site in sites.Found)
                if (site.selected) active = site;
        }

        public System.Collections.Generic.IEnumerable<Vector2Int> KnownDeposits
        {
            get
            {
                foreach (var site in sites.Found)
                    if (site.IsDeposit && !site.pending) yield return site.cell;
            }
        }

        public bool Open(Vector2Int cell)
        {
            var site = sites.At(cell);
            if (village.Development == null || village.Development.Era < 2 || site == null || site.pending || !site.IsDeposit ||
                site.open || !Affordable || !Reachable(site)) return false;
            Stock.TryConsume(Wood, "mine");
            Stock.TryConsumeStone(Stone, "mine");
            site.open = true;
            ExpeditionSites.ShowMine(site);
            village.Reports.Record("player_decision", "mine_open", site.kind.ToString());
            return true;
        }

        private bool Reachable(ExpeditionSite site)
        {
            var depot = Jobs.SharedStorage;
            if (!depot.TryGetComponent<WorkerMovement>(out var routes))
                routes = depot.gameObject.AddComponent<WorkerMovement>();
            return routes.CanReachFieldCell((Vector3Int)site.cell);
        }

        public bool Assign(Vector2Int cell)
        {
            var site = sites.At(cell);
            if (site == null || !site.open || !Reachable(site) || (!Staffed && !Jobs.SetTrade(Trade.Miner, true))) return false;
            if (active != null) active.selected = false;
            active = site;
            active.selected = true;
            Status = "Va alla miniera";
            village.Reports.Record("player_decision", "miner", site.kind.ToString());
            return true;
        }

        internal bool SetStaff(bool enable) => (!enable || active != null) && Jobs.SetTrade(Trade.Miner, enable);

        internal Ore Work(WorkerMovement movement, float speed, out bool mining, float workSeconds)
        {
            mining = false;
            if (active == null) return Ore.None;
            if (!movement.MoveTo(sites.Position(active), speed))
            {
                Status = movement.Unreachable ? "Miniera irraggiungibile" : "Va alla miniera";
                return Ore.None;
            }
            mining = true;
            active.work += workSeconds * Stock.WorkRate(ForgedTool.Picks);
            Status = "Estrae minerale";
            if (active.work < Cycle) return Ore.None;
            active.work = 0;
            Status = "Consegna al deposito";
            return active.kind == SiteKind.Copper ? Ore.Copper : Ore.Iron;
        }

        internal void Draw()
        {
            GUILayout.Label("Miniere", VillageUITheme.Title);
            bool any = false;
            foreach (var site in sites.Found)
            {
                if (!site.IsDeposit || site.pending) continue;
                any = true;
                var position = sites.Position(site);
                string metal = site.kind == SiteKind.Copper ? "Rame" : "Ferro";
                var distance = Mathf.RoundToInt(Vector2.Distance(position, village.VillageCenter));
                if (GUILayout.Button($"{metal} · {distance} celle · Mostra", VillageUITheme.QuietButton))
                    Camera.main.GetComponent<WorldCameraController>()?.FocusVillage(position);
                bool assigned = active == site && Staffed;
                if (site.open)
                    GUILayout.Label((assigned ? Status : "Miniera aperta") + $" · {Mathf.FloorToInt(100 * site.work / Cycle)}%", VillageUITheme.Body);
                bool previous = GUI.enabled;
                GUI.enabled = previous && (site.open ? Staffed || Jobs.Unassigned > 0 : Affordable);
                string action = !site.open ? $"Apri · {Wood} legni e {Stone} pietre" :
                    assigned ? "Libera minatore" : Staffed ? "Sposta qui il minatore" : "Assegna minatore";
                if (GUILayout.Button(action, assigned ? VillageUITheme.QuietButton : VillageUITheme.Button))
                {
                    bool ok = !site.open ? Open(site.cell) : assigned ? SetStaff(false) : Assign(site.cell);
                    if (!ok) village.GetComponent<VillageMessenger>().Report("Miniera irraggiungibile",
                        "Manca un percorso dal deposito al giacimento.", position, false);
                    GUIUtility.ExitGUI();
                }
                GUI.enabled = previous;
            }
            GUILayout.Label(any ? "Il minatore porta 2 unità al deposito per viaggio." :
                "Attendi il rapporto su un giacimento di rame o ferro.", VillageUITheme.Muted);
        }
    }
}
