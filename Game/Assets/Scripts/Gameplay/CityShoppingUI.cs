using System.Collections.Generic;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class CityShopping
    {
        private Policy draft;
        private int selected;
        private static readonly string[] Policies = { "Mercato libero", "Sussidio invernale", "Distribuzione pubblica" };
        private static string Money(long cents) => $"{cents / 100},{cents % 100:00}";

        public string Comfort(int id)
        {
            if (!people.TryGetValue(id, out var p) || !homes.TryGetValue(p.home, out var home)) return "";
            var names = new List<string>();
            for (int i = 0; i < Furniture.Length; i++)
                if ((home.items & (1 << i)) != 0) names.Add(CityGoods.Name(Furniture[i]));
            return $"Comfort {names.Count}/4 · " + (names.Count == 0 ? "Nessun arredo" : string.Join(", ", names)) +
                (home.goal == 0 ? "" : $" · Per {CityGoods.Name(Furniture[home.goal - 1])} {Money(home.saving)}");
        }

        public string Describe(int id)
        {
            if (!people.TryGetValue(id, out var p)) return "";
            string label = p.wear > 0 ? (p.robe ? "Abito ricamato" : "Tunica") + $" · {p.wear / Day:0.0} giorni" :
                "Abiti di base · " + (p.shortOfFunds ? "fondi insufficienti" : "attende scorte");
            if (p.soap > 0) label += $" · Sapone {p.soap / Day:0.0} g";
            if (p.scent > 0) label += (p.balm ? " · Unguento" : " · Profumo") + $" {p.scent / Day:0.0} g";
            if (p.bracelet) label += " · Bracciale";
            else if (p.saving > 0) label += " · Per il bracciale " + Money(p.saving);
            return label + "\n" + Comfort(id);
        }

        public void Draw(VillageEconomy e, Season season)
        {
            GUILayout.Label("Vestiario · " + Policies[(int)Clothing], Title);
            if (!e.WagesActive) GUILayout.Label("Attiva le paghe in Stipendi per aprire gli acquisti.", Muted);
            else if (!e.Open) GUILayout.Label("Banco chiuso · la stima vale alla riapertura.", Muted);
            GUILayout.Label("In autunno e inverno il sussidio copre fino al 50%. La distribuzione offre tuniche gratuite. Nelle altre stagioni vale il prezzo intero.", Muted);
            for (int i = 0; i < Policies.Length; i++)
                if (GUILayout.Button(Policies[i], (int)draft == i ? Button : QuietButton)) draft = (Policy)i;
            var copy = new VillageHouseholds();
            copy.TryRestore(e.Families.ExportJson());
            int stock = e.Crafts.Count(Good.Tunic), served = 0, missing = 0;
            long income = 0;
            var line = new List<Person>(state.people);
            line.Sort(Compare);
            int robes = e.Crafts.Count(Good.Robe);
            foreach (var p in line)
            {
                if (p.wear > 0) continue;
                missing++;
                long funds = copy.Available(p.id);
                if (p.group == 2 && robes > 0 && funds >= markets[Good.Robe].PriceCents) { robes--; continue; }
                long due = Due(draft, season, markets[Good.Tunic].PriceCents, funds);
                if (served == stock || due > 0 && !copy.TrySpend(p.id, due)) continue;
                served++;
                income += due;
            }
            GUILayout.Label($"Senza capo {missing} · Tuniche {stock}\nAl banco aperto · {served} consegne · {Money(income)} dracme", Body);
            if (GUILayout.Button("Conferma · " + Policies[(int)draft], Button)) Clothing = draft;
            GUILayout.Label($"Tuniche · incassi {Money(Receipts)} · sconti {Money(Discounts)}", Muted);
            GUILayout.Label("Prezzi delle botteghe", Title);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", QuietButton)) selected = (selected + Products.Length - 1) % Products.Length;
            GUILayout.Label($"{selected + 1} / {Products.Length}", Body);
            if (GUILayout.Button("›", QuietButton)) selected = (selected + 1) % Products.Length;
            GUILayout.EndHorizontal();
            var g = Products[selected];
            GUILayout.Label($"Scorta {e.Crafts.Count(g)} · Un solo extra alimentare al giorno, pane incluso.", Muted);
            markets[g].DrawPanel(CityGoods.Name(g));
        }
    }
}
