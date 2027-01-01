using System.Collections.Generic;
using UnityEngine;
using static Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    // One snapshot per order, including pending sites in construction order.
    public sealed class VillagePlanning
    {
        private readonly VillageBuilding kind;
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
            if (building == House) homes.Add(entrance);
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
            var nearest = int.MaxValue;
            foreach (var cell in partners) nearest = Mathf.Min(nearest, Radius(cell - fire));
            foreach (var cell in crops) nearest = Mathf.Min(nearest, Radius(cell - fire));
            return nearest == int.MaxValue ? 0 : nearest + 2;
        }

        private static int Radius(Vector3Int delta) => Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));

        internal void Prepare(Dictionary<Vector3Int, float> reachable, Vector3Int fire)
        {
            costs.Clear();
            Influence(partners, 14, -2f, reachable);
            Influence(crops, 14, kind == Granary ? -2f : -1f, reachable);
            if (kind == House) Influence(industry, 9, 2f, reachable);
            if (Noisy(kind) || kind == Barracks) Influence(homes, 8, 2f, reachable);
            if (kind == Market || kind == Infirmary || kind == Well || kind == Fountain || kind == Latrine)
                Influence(homes, 12, -1f, reachable);
            if (kind == Market || kind == ResearchHall)
                Influence(AutomaticVillageLayout.GetCampfireRing(fire), 12, -1f, reachable);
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
