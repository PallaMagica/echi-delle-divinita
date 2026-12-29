using System;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class VillagePayroll
    {
        private static readonly string[] Titles = { "", "Boscaiolo", "Costruttore", "Raccoglitore di cibo",
            "Raccoglitore di pietra", "Contadino", "Ricercatore", "Mugnaio", "Fornaio", "Allevatore",
            "Trasportatore", "Esploratore", "Minatore", "Carbonaio", "Fonditore", "Fabbro", "Mercante" };
        private static readonly string[] TaxNames = { "Nessuna", "Uniforme 10%", "Progressiva" };
        private Policy draft;

        private static string Money(long cents) =>
            $"{(cents < 0 ? "−" : "")}{Math.Abs(cents / 100)},{Math.Abs(cents % 100):00}";

        public void DrawPanel(int[] counts) => DrawPanel(counts, lastTreasury);

        public void DrawPanel(int[] counts, VillageTreasury treasury)
        {
            if (draft == null) draft = state.next.Copy();
            GUILayout.Label("Stipendi e imposte", Title);
            GUILayout.Label($"Maturato {Money(accrued)} · arretrati {Money(overdue)}\n" +
                $"Riserva lorda {Money(ReservedCents)} dracme", Body);
            if (treasury != null && treasury.BalanceCents < ReservedCents)
                GUILayout.Label($"Mancano {Money(ReservedCents - treasury.BalanceCents)} dracme alla riserva", Eyebrow);

            GUILayout.Label($"Imposta in vigore · {TaxNames[(int)state.current.tax]}\n" +
                $"Dalla prossima alba · {TaxNames[(int)state.next.tax]}", Muted);
            for (int i = 0; i < TaxNames.Length; i++)
            {
                bool selected = (int)draft.tax == i;
                if (GUILayout.Button((selected ? "• " : "") + TaxNames[i], selected ? Button : QuietButton))
                    draft.tax = (Tax)i;
            }
            GUILayout.Label("Progressiva · esenti le prime 2 dracme, 20% sulla terza e 30% sulla parte restante.", Muted);

            GUILayout.Label("Tariffe per tutti gli incarichi", Title);
            GUILayout.Label("Modifica la proposta e confermala in fondo alla scheda. L’imposta selezionata resta invariata.", Muted);
            if (GUILayout.Button("Proponi 1 dracma per incarico", QuietButton))
                Array.Fill(draft.rates, 100, 1, draft.rates.Length - 1);
            if (GUILayout.Button("Proponi tariffe predefinite", QuietButton))
                Array.Copy(Defaults, draft.rates, Defaults.Length);

            long gross = 0, taxes = 0, currentNet = DailyNetCents(counts);
            bool changed = draft.tax != state.next.tax;
            for (int job = 1; job < Defaults.Length; job++)
            {
                long count = counts != null && job < counts.Length ? Math.Max(0, counts[job]) : 0;
                int rate = draft.rates[job];
                int current = state.current.rates[job];
                GUILayout.Space(Px(8));
                string title = job < Titles.Length ? Titles[job] : CityGoods.Role((Trade)(job - 6));
                GUILayout.Label($"{title} · {count} " + (count == 1 ? "addetto" : "addetti"), Body);
                GUILayout.Label($"Oggi {Money(current)} · all’alba {Money(state.next.rates[job])}", Muted);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("−", QuietButton, GUILayout.Width(Px(44)))) rate = Math.Max(0, rate - 100);
                GUILayout.Label(Money(rate), Number, GUILayout.Width(Px(75)));
                if (GUILayout.Button("+", QuietButton, GUILayout.Width(Px(44)))) rate = Math.Min(MaxRate, rate + 100);
                if (GUILayout.Button("Ripristina", QuietButton)) rate = Defaults[job];
                GUILayout.EndHorizontal();
                draft.rates[job] = rate;
                changed |= rate != state.next.rates[job];
                GUILayout.Label($"Costo proposto · {Money(rate * count)} al giorno", Muted);
                gross += rate * count;
                taxes += Withholding(rate, draft.tax) * count;
            }

            long net = gross - taxes;
            GUILayout.Label("Previsione giornaliera", Title);
            GUILayout.Label($"Organico invariato · lordo {Money(gross)}\nImposte {Money(taxes)} · netto {Money(net)}\n" +
                $"Variazione netta {(net > currentNet ? "+" : "")}{Money(net - currentNet)}", Body);
            if (treasury != null)
            {
                long liabilities = 0;
                foreach (var entry in state.today) liabilities += entry.Gross - Withholding(entry.Gross, state.current.tax);
                foreach (var day in state.days)
                    foreach (var claim in day.claims) liabilities += claim.Cost(claim.gross, day.tax);
                long remaining = treasury.BalanceCents - liabilities - net;
                GUILayout.Label((remaining >= 0 ? "Saldo previsto " : "Ammanco previsto ") + Money(Math.Abs(remaining)) +
                    " dracme, inclusi maturato e arretrati.", Muted);
            }
            if (GUILayout.Button(changed ? "Conferma per l’alba" : "In programma per l’alba", changed ? Button : QuietButton))
                state.next = draft.Copy();
            if (GUILayout.Button("Annulla proposta", QuietButton)) draft = state.next.Copy();
        }
    }
}
