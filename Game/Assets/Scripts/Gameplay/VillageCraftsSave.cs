using System;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using G = Echi.Gameplay.Good;

namespace Echi.Gameplay
{
    public sealed partial class VillageCrafts
    {
        public string ExportJson() => JsonUtility.ToJson(data);
        public static bool IsValid(string json) => Decode(json) != null;

        public bool TryRestore(string json)
        {
            var restored = Decode(json);
            if (restored == null) return false;
            data = restored;
            return true;
        }

        private static State Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return new State(1);
            try
            {
                var state = JsonUtility.FromJson<State>(json);
                return state != null && new VillageCrafts { data = state }.Valid() ? state : null;
            }
            catch (ArgumentException) { return null; }
        }

        private static bool Range(double value, double max = Capacity) => value >= 0 && value <= max;

        private static bool ValidLot(int id, double life)
        {
            if (id == 0) return life == 0;
            var recipe = Find(id);
            if (recipe == null) return false;
            int max = Lifetime(recipe.product);
            return max == 0 ? life == 0 : life > 0 && life <= max;
        }

        private bool Valid()
        {
            if (data.version != 1 || data.items?.Length != Goods || data.sites?.Length != Sites ||
                (uint)data.season > (uint)Season.Winter || (uint)data.next >= Sites ||
                !Range(data.wood) || !Range(data.copper) || !Range(data.ingots) ||
                !Range(data.oil) || !Range(data.cloth) || !ValidLot(data.cargo, data.cargoLife) ||
                !Range(data.fermentation, data.vat ? Day : 0)) return false;

            for (int i = 0; i < Sites; i++)
            {
                var site = data.sites[i];
                B kind = B.Sheepfold + i;
                if (site == null || site.planted && !Crop(kind) ||
                    !Range(site.growth, site.planted ? Day : 0) ||
                    !ValidLot(site.output, site.life) ||
                    site.output != 0 && Find(site.output).site != kind ||
                    Crop(kind) && site.growth < Day && (site.active != 0 || site.output != 0)) return false;
                if (site.active == 0)
                {
                    if (site.progress != 0) return false;
                    continue;
                }
                var r = Find(site.active);
                if (r == null || r.site != kind || !Range(site.progress, r.seconds) ||
                    site.progress == 0 || site.output != 0 && kind != B.Winery ||
                    site.progress == r.seconds && (kind != B.Winery || !data.vat)) return false;
            }

            for (int i = 0; i < Goods; i++)
            {
                var item = data.items[i];
                int lifetime = Lifetime((G)i);
                if (item == null || !Range(item.count) || !Range(item.limit) || !Range(item.priority, 3) ||
                    item.lost < 0 || !Range(item.labor, double.MaxValue) ||
                    !Range(item.recovery, Find(i + 1)?.recovery ?? 0) ||
                    item.life?.Count != (lifetime == 0 ? 0 : item.count)) return false;
                double previous = 0;
                foreach (double life in item.life)
                {
                    if (!(life > 0 && life >= previous && life <= lifetime)) return false;
                    previous = life;
                }
            }

            // A lower target never discards a batch already paid for.
            foreach (var r in Recipes)
                if (Count(r.product) + Committed(r) * r.amount > Capacity ||
                    r.product == G.Honey && Count(G.Wax) + Committed(r) > Capacity) return false;
            return true;
        }
    }
}
