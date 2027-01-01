using System.Collections.Generic;
using UnityEngine;
using static Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    // One snapshot per order, including pending sites in construction order.
    public sealed class VillagePlanning
    {
        private const int HomesPerCluster = 8;
        private const int ClusterRadius = 5;

        private sealed class Cluster
        {
            public Vector3Int FirstLot, Entrance;
            public int Count;
        }

        private readonly List<Cluster> clusters = new List<Cluster>();
        private Cluster Active => clusters.Count == 0 ? null : clusters[clusters.Count - 1];
        private readonly List<Vector3Int> services = new List<Vector3Int>();
        private readonly HashSet<Vector3Int> serviceLots = new HashSet<Vector3Int>();
        private readonly VillageBuilding kind;
        private static bool Service(VillageBuilding building) =>
            building == Well || building == Fountain || building == Latrine || building == Infirmary;

        private readonly List<Vector3Int> partners = new List<Vector3Int>();
        private readonly List<Vector3Int> homes = new List<Vector3Int>();
        private readonly List<Vector3Int> industry = new List<Vector3Int>();
        private readonly List<Vector3Int> crops = new List<Vector3Int>();
        private readonly Dictionary<Vector3Int, float> costs = new Dictionary<Vector3Int, float>();
        private static readonly Vector3Int[] Steps = { Vector3Int.down, Vector3Int.left, Vector3Int.right, Vector3Int.up };

        public VillagePlanning(VillageBuilding kind) => this.kind = kind;

        // Only direct links, so the two ends of a long supply chain need not be neighbours.
        private static readonly (VillageBuilding, VillageBuilding)[] Links =
        {
            (Granary, Mill), (Mill, Bakery), (Granary, Coop), (Bakery, Market),
            (Kiln, Foundry), (Foundry, Forge), (Foundry, Jeweller), (Forge, Armory),
            (Sheepfold, Dairy), (Sheepfold, Weaver), (Weaver, Tailor),
            (OliveGrove, OilPress), (Vineyard, Winery), (ClayPit, Pottery),
            (HerbGarden, Apothecary), (Apothecary, Infirmary), (HerbGarden, Perfumer),
            (OilPress, SoapWorks), (Kiln, SoapWorks), (OilPress, Perfumer),
            (Apiary, Perfumer), (Tailor, Jeweller), (Carpenter, Market), (Barracks, Armory),
            (Barracks, TrainingGround), (Barracks, Stable), (Armory, TrainingGround),
            (House, Well), (House, Fountain), (House, Market)
        };

        private static bool Noisy(VillageBuilding building) =>
            building == Foundry || building == Kiln || building == Forge || building == ClayPit;

        public void AddSite(VillageBuilding building, Vector3Int lot, Vector3Int entrance)
        {
            if (building == House)
            {
                homes.Add(entrance);
                // Replaying the saved site order reconstructs even a cluster cut short by terrain.
                if (Active == null || Active.Count >= HomesPerCluster || Radius(lot - Active.FirstLot) > ClusterRadius)
                    clusters.Add(new Cluster { FirstLot = lot, Entrance = entrance });
                Active.Count++;
            }
            if (Service(building)) services.Add(lot);
            if (Noisy(building)) industry.Add(entrance);
            foreach (var (a, b) in Links)
                if ((kind == a && building == b) || (kind == b && building == a))
                {
                    partners.Add(entrance);
                    break;
                }
        }

        public void AddField(IReadOnlyList<Vector3Int> cells)
        {
            if (kind != Granary && kind != Mill && kind != Coop) return;
            foreach (var cell in cells)
                foreach (var step in Steps) crops.Add(cell + step);
        }

        internal int MinimumRadius(Vector3Int fire)
        {
            // Do not settle for an unrelated inner lot when the whole chain lies outside it.
            if (kind == House && Active != null)
                return Radius(Active.FirstLot - fire) + ClusterRadius;
            var nearest = int.MaxValue;
            foreach (var cell in partners) nearest = Mathf.Min(nearest, Radius(cell - fire));
            foreach (var cell in crops) nearest = Mathf.Min(nearest, Radius(cell - fire));
            return nearest == int.MaxValue ? 0 : nearest + 2;
        }

        private static int Radius(Vector3Int delta) => Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));

        internal void Prepare(Dictionary<Vector3Int, float> reachable, Vector3Int fire)
        {
            costs.Clear();
            Influence(partners, 14, kind == House ? -.5f : -2f, reachable);
            Influence(crops, 14, kind == Granary ? -2f : -1f, reachable);
            if (kind == House)
            {
                Influence(industry, 9, 2f, reachable);
                if (Active != null && Active.Count < HomesPerCluster)
                    Influence(new List<Vector3Int> { Active.Entrance }, 10, -1.5f, reachable);
                else
                    Influence(homes, 6, 2f, reachable);
            }
            if (Noisy(kind) || kind == Barracks) Influence(homes, 8, 2f, reachable);
            if (kind == Market || Service(kind))
                Influence(homes, 12, -1f, reachable);
            if (kind == Market || kind == ResearchHall)
                Influence(AutomaticVillageLayout.GetCampfireRing(fire), 12, -1f, reachable);
        }

        // Find an accessible frontage for each unserved group. The shortlist comes from
        // the actual eligible lots, so a saved road, field or protected depot gate always wins.
        internal void ReserveServices(HashSet<Vector3Int> frontage, Dictionary<Vector3Int, float> reachable)
        {
            serviceLots.Clear();
            foreach (var cluster in clusters)
            {
                if (cluster.Count < 3 || services.Exists(lot => Radius(lot - cluster.FirstLot) <= ClusterRadius))
                    continue;
                ReserveFrontage(cluster.FirstLot, frontage, reachable);
            }
        }

        private void ReserveFrontage(Vector3Int center, HashSet<Vector3Int> frontage,
            Dictionary<Vector3Int, float> reachable)
        {
            for (var r = 2; r <= ClusterRadius; r++)
            for (var y = -r; y <= r; y++)
            for (var x = -r; x <= r; x++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r) continue;
                var lot = center + new Vector3Int(x, y, 0);
                if (!frontage.Contains(lot) || !AutomaticVillageLayout.HasHouseSpacing(lot, serviceLots) ||
                    !AutomaticVillageLayout.PreservesAccess(lot, reachable)) continue;
                serviceLots.Add(lot);
                return;
            }
        }

        internal float StreetCost(Vector3Int lot, Vector3Int door, HashSet<Vector3Int> roads)
        {
            var cost = Service(kind) ? (serviceLots.Contains(lot) ? -12f : 0f) :
                AutomaticVillageLayout.HasHouseSpacing(lot, serviceLots) ? 0f : 32f;
            // Keep the end of a straight street open. Prefer doors on its flanks.
            var outward = lot - door;
            if (roads.Contains(door) && roads.Contains(door - outward)) cost += 4f;
            var along = new Vector3Int(-outward.y, outward.x, 0);
            if (roads.Contains(door)) return cost - 2f;
            if ((roads.Contains(door + along) && roads.Contains(door + along * 2)) ||
                (roads.Contains(door - along) && roads.Contains(door - along * 2))) return cost - 1.5f;
            return cost;
        }

        internal bool CrossesServiceLot(List<Vector3Int> route) => serviceLots.Overlaps(route);

        internal float LotCost(Vector3Int lot)
        {
            if (kind != House || Active == null) return 0f;
            var distance = Radius(lot - Active.FirstLot);
            if (Active.Count < HomesPerCluster)
                return distance <= ClusterRadius ? -6f : 0f;
            // Start the next street beyond the previous group, without forbidding infill on small islands.
            return Mathf.Abs(distance - 8) * 1.5f;
        }

        internal float EntranceCost(Vector3Int entrance) => costs.TryGetValue(entrance, out var cost) ? cost : 0f;

        // Multi-source flood over buildable routes. Only the nearest source in each group counts.
        private void Influence(List<Vector3Int> sources, int range, float weight, Dictionary<Vector3Int, float> reachable)
        {
            if (sources.Count == 0) return;
            var seen = new HashSet<Vector3Int>();
            var queue = new Queue<Vector3Int>();
            foreach (var source in sources)
                if (reachable.ContainsKey(source) && seen.Add(source)) queue.Enqueue(source);
            for (var remaining = range; remaining > 0 && queue.Count > 0; remaining--)
            for (var count = queue.Count; count > 0; count--)
            {
                var cell = queue.Dequeue();
                costs[cell] = EntranceCost(cell) + remaining * weight;
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (reachable.ContainsKey(next) && seen.Add(next)) queue.Enqueue(next);
                }
            }
        }
    }
}
