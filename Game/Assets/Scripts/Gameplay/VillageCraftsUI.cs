using System;
using System.Collections.Generic;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;
using B = Echi.Gameplay.VillageBuilding;
using G = Echi.Gameplay.Good;

namespace Echi.Gameplay
{
    public sealed partial class VillageCrafts
    {
        private static string TimeLeft(double life) => life > 0 ? $" · scade fra {Math.Ceiling(life)} s" : "";

        private static string Lot(int id)
        {
            var r = Find(id);
            return $"{r.amount} {CityGoods.Name(r.product)}" + (r.product == G.Honey ? " + 1 Cera" : "");
        }

        public string Status(B kind)
        {
            if ((uint)Index(kind) >= Sites) return "";
            var site = Workshop(kind);
            if (site.output != 0) return "Da ritirare · " + Lot(site.output) + TimeLeft(site.life);
            if (Crop(kind) && !site.planted) return "Attende le prime cure";
            if (Crop(kind) && site.growth < Day) return $"In crescita · {Math.Ceiling(Day - site.growth)} s";
            if (!InSeason(kind)) return kind == B.OliveGrove ? "Raccolta in autunno" :
                kind == B.Vineyard ? "Vendemmia in estate" : "Raccolta in primavera ed estate";
            if (site.active != 0)
            {
                var r = Find(site.active);
                return site.progress >= r.seconds ? "Attende il recipiente" :
                    $"{CityGoods.Name(r.product)} · {Math.Ceiling(r.seconds - site.progress)} s";
            }
            if (kind == B.Winery && data.vat) return "Fermentazione";
            double wait = double.PositiveInfinity;
            foreach (var r in Recipes)
                if (r.site == kind && Stock(r.product).priority > 0 && !Full(r))
                    wait = Math.Min(wait, Stock(r.product).recovery);
            if (double.IsInfinity(wait)) return "Limite raggiunto o ricette sospese";
            if (wait > 0) return $"Recupero · {Math.Ceiling(wait)} s";
            return "Attende lavoro o materiali";
        }

        private static void Adjust(string label, ref int value, int max = Capacity)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label} · {value}", Body);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("−", QuietButton, GUILayout.Width(Px(36))) && value > 0) value--;
            if (GUILayout.Button("+", QuietButton, GUILayout.Width(Px(36))) && value < max) value++;
            GUILayout.EndHorizontal();
        }

        private static string Ingredients(Recipe r)
        {
            var parts = new List<string>();
            for (int i = 0; i < r.inputs.Length;)
            {
                int start = i;
                G good = r.inputs[i++];
                while (i < r.inputs.Length && r.inputs[i] == good) i++;
                parts.Add($"{i - start} {CityGoods.Name(good)}");
            }
            if (r.wood > 0) parts.Add($"{r.wood} Legno");
            if (r.copper) parts.Add("1 Rame grezzo");
            if (r.ingot) parts.Add("1 Lingotto di rame");
            if (r.product == G.Honey) parts.Add("2 Favi");
            return parts.Count == 0 ? "" : string.Join(" + ", parts) + " → ";
        }

        public void DrawSite(B kind)
        {
            GUILayout.Label(Status(kind), Body);
            if (kind == B.Winery)
                GUILayout.Label(data.vat ? $"Recipiente occupato · {Math.Ceiling(data.fermentation)} s" :
                    $"Fermentazione · {Day} s", Muted);
            GUILayout.Label("Priorità da 1 a 3 · 0 sospende i nuovi lotti", Muted);
            foreach (var r in Recipes)
            {
                if (r.site != kind) continue;
                var item = Stock(r.product);
                GUILayout.Label($"{Ingredients(r)}{Lot(r.Id)} · {r.seconds} s", Body);
                if (item.recovery > 0) GUILayout.Label($"Recupero · {Math.Ceiling(item.recovery)} s", Muted);
                Adjust("Priorità", ref item.priority, 3);
                Adjust($"Deposito {item.count} · limite", ref item.limit);
                if (r.product == G.Honey) Adjust($"Cera {Count(G.Wax)} · limite", ref Stock(G.Wax).limit);
            }
        }

        internal static B Producer(G good)
        {
            if (good == G.Wax) return B.Apiary;
            if (good == G.Ash) return B.Kiln;
            foreach (var recipe in Recipes)
                if (recipe.product == good) return recipe.site;
            throw new ArgumentOutOfRangeException(nameof(good));
        }

        public void DrawStock()
        {
            GUILayout.Label("Riserve per gli usi essenziali", Title);
            Adjust("Legno per le case", ref data.wood);
            Adjust("Tessuto per tuniche", ref data.cloth);
            Adjust("Olio per la tavola", ref data.oil);
            Adjust("Rame per utensili", ref data.copper);
            Adjust("Lingotti di rame per utensili", ref data.ingots);
            GUILayout.Label("Deposito delle botteghe", Title);
            if (HasCargo) GUILayout.Label("In viaggio · " + Lot(data.cargo) + TimeLeft(data.cargoLife), Body);
            GUILayout.Label("Il limite comprende i lotti in corso e in viaggio.", Muted);
            for (int i = 0; i < Goods; i++)
            {
                G good = (G)i;
                var item = Stock(good);
                Adjust($"{CityGoods.Name(good)} {item.count} · limite", ref item.limit);
                string info = $"Lavoro {Math.Floor(item.labor)} s";
                if (Lifetime(good) > 0) info += $" · perdite {item.lost}" +
                    (item.count > 0 ? TimeLeft(item.life[0] * (good == G.Cheese && data.granary ? 2 : 1)) : "");
                if (good != G.Ash && good != G.Wax) GUILayout.Label(info, Muted);
            }
        }
    }
}
