using System.Globalization;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class VillageMarket
    {
        private string minimumText = "", maximumText = "", fixedText = "";

        private static string Amount(long cents) =>
            cents == 0 ? "" : $"{cents / 100},{cents % 100:00}";

        private void ResetDraft()
        {
            minimumText = Amount(state.next.minimum);
            maximumText = Amount(state.next.maximum);
            fixedText = Amount(state.next.fixedPrice);
        }

        private static string Describe(Prices prices)
        {
            if (prices.fixedPrice > 0) return "fisso " + Amount(prices.fixedPrice);
            if (prices.minimum == 0 && prices.maximum == 0) return "libero";
            string min = prices.minimum > 0 ? "min " + Amount(prices.minimum) : "";
            string max = prices.maximum > 0 ? "max " + Amount(prices.maximum) : "";
            return (min + " " + max).Trim();
        }

        private static bool DrawAmount(string label, ref string value, out long? cents)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Body, GUILayout.Width(Px(100)));
            value = GUILayout.TextField(value, 20, GUILayout.Height(Px(30)));
            GUILayout.EndHorizontal();

            cents = null;
            if (value.Length == 0) return true;
            if (!decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal amount) || amount <= 0 ||
                amount > long.MaxValue / 100m || amount * 100 != decimal.Truncate(amount * 100))
                return false;
            cents = (long)(amount * 100);
            return true;
        }

        public void DrawPanel()
        {
            VillageUITheme.Ensure();
            GUILayout.Label("Pane extra · " + Amount(PriceCents) + " dracme", Title);
            GUILayout.Label($"Oggi · {Describe(state.current)} · mercato {Amount(state.market)}", Body);
            GUILayout.Label($"Venduti {Sales} · Possono pagare {Sales + BlockedByStock}", Muted);
            GUILayout.Label($"In attesa per prezzo {BlockedByPrice} · per scorte {BlockedByStock}", Muted);
            GUILayout.Label("Un pane a persona al giorno. La stima cambia all’alba con le scorte e la domanda.", Muted);

            GUILayout.Label("Dalla prossima alba · " + Describe(state.next), Body);
            GUILayout.Label("Indica i limiti in dracme o solo il prezzo fisso. Lascia vuoti i vincoli da togliere.", Muted);
            bool valid = DrawAmount("Minimo", ref minimumText, out var min);
            valid &= DrawAmount("Massimo", ref maximumText, out var max);
            valid &= DrawAmount("Fisso", ref fixedText, out var fixedPrice);
            var draft = new Prices { minimum = min ?? 0, maximum = max ?? 0, fixedPrice = fixedPrice ?? 0 };
            valid &= draft.Valid;
            GUILayout.Label(!valid ? "Usa importi positivi al centesimo, minimo ≤ massimo o solo il fisso." :
                $"Con la stima di oggi · {Amount(draft.Apply(state.market))} dracme", Muted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Libero", QuietButton))
                minimumText = maximumText = fixedText = "";
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && valid;
            if (GUILayout.Button("Conferma", Button)) TrySchedulePrices(min, max, fixedPrice);
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
        }
    }
}
