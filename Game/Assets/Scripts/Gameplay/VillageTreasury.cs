using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class VillageTreasury
    {
        private const int HistoryLimit = 20;

        [Serializable]
        private struct Movement
        {
            public long deltaCents;
            public string reason;
        }

        [Serializable]
        private sealed class Ledger
        {
            public long openingCents;
            public long balanceCents;
            public List<Movement> movements = new List<Movement>();
        }

        private Ledger ledger = new Ledger();

        public long BalanceCents => ledger.balanceCents;

        public bool TryCredit(long cents, string reason) =>
            cents > 0 && TryRecord(ledger, cents, reason);

        public bool TryDebit(long cents, string reason) =>
            cents > 0 && TryRecord(ledger, -cents, reason);

        private static bool TryRecord(Ledger target, long delta, string reason)
        {
            if (delta == 0 || delta < -target.balanceCents || delta > long.MaxValue - target.balanceCents ||
                string.IsNullOrWhiteSpace(reason) || reason.Length > 100)
                return false;
            foreach (char character in reason)
                if (char.IsControl(character)) return false;

            if (target.movements.Count == HistoryLimit)
            {
                target.openingCents += target.movements[0].deltaCents;
                target.movements.RemoveAt(0);
            }
            target.movements.Add(new Movement { deltaCents = delta, reason = reason.Trim() });
            target.balanceCents += delta;
            return true;
        }

        public string Summary
        {
            get
            {
                var entries = ledger.movements;
                if (entries.Count == 0) return "Nessun movimento";
                var text = new StringBuilder();
                for (int i = entries.Count - 1; i >= Math.Max(0, entries.Count - 3); i--)
                {
                    if (text.Length > 0) text.AppendLine();
                    var entry = entries[i];
                    long cents = Math.Abs(entry.deltaCents);
                    text.Append(entry.deltaCents > 0 ? '+' : '-').Append(cents / 100)
                        .Append(',').Append((cents % 100).ToString("00")).Append(" dracme · ")
                        .Append(entry.reason);
                }
                return text.ToString();
            }
        }

        public string ExportJson() => JsonUtility.ToJson(ledger);

        public static bool IsValid(string json) => TryRead(json, out _);

        public bool TryRestore(string json)
        {
            if (!TryRead(json, out var restored)) return false;
            ledger = restored;
            return true;
        }

        private static bool TryRead(string json, out Ledger restored)
        {
            restored = new Ledger();
            if (string.IsNullOrEmpty(json)) return true;

            Ledger saved;
            try
            {
                saved = JsonUtility.FromJson<Ledger>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (saved == null || saved.movements == null || saved.movements.Count > HistoryLimit ||
                saved.openingCents < 0 || (saved.movements.Count < HistoryLimit && saved.openingCents != 0))
                return false;

            restored.openingCents = restored.balanceCents = saved.openingCents;
            foreach (var movement in saved.movements)
                if (!TryRecord(restored, movement.deltaCents, movement.reason)) return false;

            // JsonUtility silently defaults missing fields and can coerce numeric values.
            return restored.balanceCents == saved.balanceCents && JsonUtility.ToJson(restored) == json;
        }
    }
}
