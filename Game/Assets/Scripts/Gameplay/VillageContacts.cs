using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageCommerce
    {
        [Serializable]
        internal sealed class Contact
        {
            public int id, distance;
            public Vector2Int cell;
            public string economy;
            public Lot[] lots;
            [NonSerialized] internal ForeignCity city;
            [NonSerialized] internal ExpeditionSite site;
        }

        private readonly Contact[] contacts = new Contact[3];
        private int visiting = -1;
        public int Visiting => visiting;
        public bool Known(int id) => (uint)id < contacts.Length && contacts[id]?.site?.pending == false;
        public int Distance(int id) => contacts[id].distance;
        public string Name(int id) => contacts[id].city.Name;
        public string Staples(int id) => contacts[id].city.Staples;
        public TradeCargo Dispatch(int id) => contacts[id].city.Dispatch();
        public void Return(int id, TradeCargo cargo) => contacts[id].city.Return(cargo);
        bool ITradePort.Known(int id) => Known(id) && !AtWar(id);
        public bool Visit(int id)
        {
            if (!Known(id) || AtWar(id) || visiting >= 0) return false;
            visiting = id;
            contacts[id].city.Advance(village.Life.Elapsed, 0, true);
            return true;
        }

        public void Leave()
        {
            if (visiting < 0) return;
            contacts[visiting].city.Advance(village.Life.Elapsed, 0, true);
            visiting = -1;
        }

        internal void Advance(double elapsed, double seconds)
        {
            while (seconds > 0)
            {
                double step = Math.Min(1, seconds);
                foreach (var c in contacts) c?.city?.Advance(elapsed, step, c.id == visiting);
                foreach (var contact in contacts)
                {
                    if (contact?.city == null || !Known(contact.id)) continue;
                    if (contact.city.DeclaresWar) Declare(contact.city, true);
                    if (contact.city.CanDepart &&
                        Raid == null && village.Battle.Company == null) Launch(contact);
                }
                if (village.Development.Era >= 3) Caravans.Advance(step, this);
                elapsed += step;
                seconds -= step;
            }
            DisplayVisitors();
        }

        private SpriteRenderer donkey;

        private readonly CaravanVisuals routeVisuals = new CaravanVisuals();

        private (int lots, int roads, int fields)? plannedLayout;
        private int plannedVisitors;

        private void DisplayVisitors()
        {
            var market = village.Development.Production.Market;
            if (market == null || !market.IsComplete) return;
            int visitors = CaravanVisuals.VisibleVisitors(Caravans);
            if (visitors != plannedVisitors || plannedLayout != village.MarketLayout)
            {
                if (visitors == 0) routeVisuals.Clear();
                else village.PlanVisitors(routeVisuals, market.transform.position, visitors);
                plannedVisitors = visitors;
                plannedLayout = village.MarketLayout;
            }
            routeVisuals.Display(market.transform, Caravans);

            var remaining = (float)Caravans.VisitorRemaining;
            if (remaining <= 0 || !routeVisuals.DonkeyStop.HasValue)
            {
                if (donkey != null) donkey.enabled = false;
                return;
            }
            if (donkey == null)
            {
                donkey = new GameObject("Asinello della carovana").AddComponent<SpriteRenderer>();
                donkey.transform.SetParent(market.transform, false);
                donkey.transform.localScale = Vector3.one * .8f;
                donkey.sortingOrder = 34;
            }
            // Derive arrival, grazing and departure from the saved visit clock.
            float elapsed = CaravanTrade.Visit - remaining;
            float approach = Mathf.Min(elapsed, remaining);
            bool walking = routeVisuals.DonkeyRange > 0 && approach < 2;
            int beat = (int)(elapsed * 4) % 24;
            int column = walking ? 4 + (int)(elapsed * 8) % 4 :
                beat >= 20 ? 8 + beat - 20 : beat / 2 % 4;
            donkey.enabled = true;
            donkey.flipX = remaining < 2;
            donkey.sprite = CityCharacters.Frame(5, column);
            float travel = Mathf.Round((approach / 2 - 1) * routeVisuals.DonkeyRange * 16) / 16;
            donkey.transform.localPosition = routeVisuals.DonkeyStop.Value + Vector3.right * travel;
        }

        internal bool NeedsSites => Array.IndexOf(contacts, null) >= 0;

        // Sample only land visited by the explorer's bounded breadth-first search.
        // The seed chooses among reachable sites, with enough separation for distinct markers.
        internal void Plan(List<(Vector3Int cell, int distance)> land)
        {
            var trees = DistrictTrees();
            var ranked = new List<(uint score, Vector2Int cell, int distance)>(8);
            for (int id = 0; id < contacts.Length; id++)
            {
                if (contacts[id] != null) continue;
                ranked.Clear();
                foreach (var candidate in land)
                {
                    var cell = (Vector2Int)candidate.cell;
                    bool near = false;
                    foreach (var other in contacts)
                        if (other != null && other.id != id && (cell - other.cell).sqrMagnitude < 18 * 18)
                        { near = true; break; }
                    if (near) continue;
                    uint score = InfiniteBiomeWorld.Hash(cell.x, cell.y, unchecked(seed + 397 * id + 5473));
                    if (ranked.Count == 8 && score <= ranked[7].score) continue;
                    if (ranked.Count == 8) ranked.RemoveAt(7);
                    int rank = ranked.Count;
                    while (rank > 0 && score > ranked[rank - 1].score) rank--;
                    ranked.Insert(rank, (score, cell, candidate.distance));
                }
                // Prefer a complete district, keeping the best available coast on small islands.
                int best = 0;
                for (int i = 0; i < ranked.Count; i++)
                {
                    var candidate = ranked[i];
                    int size = PlanDistrict(candidate.cell, trees);
                    if (size <= best) continue;
                    contacts[id] = new Contact { id = id, distance = candidate.distance, cell = candidate.cell };
                    best = size;
                    if (size == 14) break;
                }
            }
        }

        internal bool Planned(Vector2Int cell) => Array.Exists(contacts, c => c != null && c.cell == cell);

        internal Vector3Int? NextTarget(HashSet<Vector3Int> reachable, Vector3Int start, Vector3Int direction)
        {
            foreach (var contact in contacts)
            {
                if (contact == null || contact.site != null) continue;
                var cell = (Vector3Int)contact.cell;
                if (!reachable.Contains(cell)) continue;
                var delta = cell - start;
                if (delta.x * direction.x + delta.y * direction.y >= Mathf.Abs(delta.x * direction.y - delta.y * direction.x))
                    return cell;
            }
            return null;
        }

        internal void Survey(Vector3Int center, int radius, ExpeditionSites sites)
        {
            foreach (var c in contacts)
            {
                if (c == null || c.site != null || (c.cell - (Vector2Int)center).sqrMagnitude > radius * radius) continue;
                if (!village.ReserveDiscovery((Vector3Int)c.cell)) { contacts[c.id] = null; continue; }
                c.city = new ForeignCity(seed, c.id, village.Life.Elapsed);
                c.site = new ExpeditionSite { kind = SiteKind.City, cityId = c.id, cell = c.cell, pending = true };
                sites.Add(c.site);
                Settle(c);
            }
        }

        internal void Capture(VillageSnapshot data)
        {
            if (data.era < 2) return;
            var saved = new List<Contact>();
            foreach (var c in contacts)
            {
                if (c == null) continue;
                saved.Add(new Contact { id = c.id, cell = c.cell, distance = c.distance, lots = c.lots, economy = c.city?.ExportJson() });
            }
            data.contacts = saved.ToArray();
            data.raid = Raid?.Data;
            if (data.era >= 3) data.caravans = Caravans.ExportJson();
        }

        internal static bool Valid(VillageSnapshot data)
        {
            var routes = new CaravanTrade(data.seed);
            if (!routes.TryRestore(data.caravans)) return false;
            var entries = data.contacts ?? Array.Empty<Contact>();
            if (entries.Length > 3 || data.era < 2 && entries.Length > 0 ||
                data.era < 3 && !string.IsNullOrEmpty(data.caravans)) return false;
            bool raiding = data.raid?.troops?.Length > 0;
            if (!raiding && data.raid != null && data.raid.remaining != 0) return false;
            if (raiding && (data.raid.origin < 0 || data.raid.origin >= 3 ||
                Array.Exists(data.production?.companies ?? Array.Empty<MilitaryCompany.Record>(), r => r == null || r.engaged))) return false;
            var seen = new HashSet<Vector2Int>();
            var ids = new HashSet<int>();
            var cities = new ExpeditionSite[3];
            foreach (var site in data.discoveries ?? Array.Empty<ExpeditionSite>())
            {
                if (site.kind != SiteKind.City) continue;
                if ((uint)site.cityId >= 3 || cities[site.cityId] != null) return false;
                cities[site.cityId] = site;
            }
            foreach (var c in entries)
            {
                if (c == null || (uint)c.id >= 3 || !ids.Add(c.id) || !seen.Add(c.cell) || !ValidDistrict(c, seen) ||
                    c.distance < 1 || c.distance > 56) return false;
                var site = cities[c.id];
                if (site == null)
                {
                    if (!string.IsNullOrEmpty(c.economy)) return false;
                    continue;
                }
                var city = ForeignCity.Restore(c.economy);
                if (city == null || city.AtWar && (site.pending || routes.HasRoute(c.id)) ||
                    site.cell != c.cell || city.Id != c.id || city.Seed != data.seed ||
                    Math.Abs(city.TimeSeconds - data.elapsedDaysSeconds) > .00001) return false;
                if (raiding && data.raid.origin == c.id && (!city.AtWar || !ForeignRaid.Valid(data.raid, c.id, city.LevyLimit))) return false;
            }
            if (raiding && cities[data.raid.origin]?.pending != false) return false;
            for (int id = 0; id < cities.Length; id++)
                if (cities[id] != null && !ids.Contains(id) || routes.HasJourney(id) && cities[id]?.pending != false) return false;
            return true;
        }

        internal void Restore(VillageSnapshot data)
        {
            if (string.IsNullOrEmpty(data.caravans)) Caravans.Legacy(data.woodSold, data.stoneBought);
            else if (!Caravans.TryRestore(data.caravans)) throw new System.IO.InvalidDataException();
            DisplayVisitors();
            foreach (var c in data.contacts ?? Array.Empty<Contact>())
            {
                contacts[c.id] = c;
                if (string.IsNullOrEmpty(c.economy)) continue;
                c.city = ForeignCity.Restore(c.economy);
                c.site = village.Exploration.Sites.At(c.cell);
                Settle(c);
                c.city.DisplayGate(c.site.marker);
            }
            if (data.raid?.troops?.Length > 0) Raid = new ForeignRaid(village, City(data.raid.origin), data.raid);
        }
    }
}
