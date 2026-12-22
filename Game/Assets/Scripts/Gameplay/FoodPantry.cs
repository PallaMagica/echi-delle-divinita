using System;
using System.Collections.Generic;

namespace Echi.Gameplay
{
    // One FIFO per food. Storage time advances more slowly under a completed granary.
    internal sealed class FoodPantry
    {
        internal const int Grain = 4;
        internal static readonly string[] Names = { "bacche", "funghi", "uova", "pane", "grano" };
        private static readonly int[] Lifetime = { 180, 120, 300, 240, 720 };
        private readonly Queue<double>[] stock = new Queue<double>[VillagePopulation.FoodKinds];
        private double clock;
        internal bool Protected { get; set; }
        internal int Count(int kind) => stock[kind].Count;
        internal FoodPantry()
        {
            for (int i = 0; i < stock.Length; i++) stock[i] = new Queue<double>();
        }

        internal void Deposit(int kind, int amount)
        {
            for (int i = 0; i < amount; i++) stock[kind].Enqueue(clock + Lifetime[kind]);
        }

        internal void Take(int kind, int amount)
        {
            for (int i = 0; i < amount; i++) stock[kind].Dequeue();
        }

        internal void Advance(double seconds) => clock += Protected ? seconds * .5 : seconds;
        internal int Expire(int kind)
        {
            var queue = stock[kind];
            int before = queue.Count;
            while (queue.Count > 0 && queue.Peek() <= clock) queue.Dequeue();
            return before - queue.Count;
        }

        internal int NextExpiry(out int kind, out int units)
        {
            kind = -1;
            units = 0;
            double first = double.PositiveInfinity;
            for (int i = 0; i < stock.Length; i++)
            {
                if (stock[i].Count == 0 || stock[i].Peek() >= first) continue;
                first = stock[i].Peek();
                kind = i;
            }
            if (kind < 0) return int.MaxValue;
            foreach (double expiry in stock[kind])
            {
                if (expiry != first) break;
                units++;
            }
            return (int)Math.Ceiling((first - clock) * (Protected ? 2 : 1));
        }

        internal void Capture(VillageSnapshot data)
        {
            data.shelfLife = new double[data.berries + data.mushrooms + data.eggs + data.bread + data.grainStock];
            int index = 0;
            foreach (var queue in stock)
                foreach (double expiry in queue) data.shelfLife[index++] = expiry - clock;
        }

        internal static bool Valid(VillageSnapshot data)
        {
            if (data.spoiled < 0) return false;
            if (data.shelfLife == null || data.shelfLife.Length == 0) return true;
            var counts = Counts(data);
            int expected = 0;
            foreach (var count in counts) expected += count;
            if (expected != data.shelfLife.Length) return false;
            int index = 0;
            for (int kind = 0; kind < counts.Length; kind++)
            {
                double previous = 0;
                for (int i = 0; i < counts[kind]; i++)
                {
                    var time = data.shelfLife[index++];
                    if (!(time > 0 && time >= previous && time <= Lifetime[kind])) return false;
                    previous = time;
                }
            }
            return true;
        }

        private static int[] Counts(VillageSnapshot data) =>
            new[] { data.berries, data.mushrooms, data.eggs, data.bread, data.grainStock };

        internal void Restore(VillageSnapshot data)
        {
            clock = 0;
            int index = 0;
            var counts = Counts(data);
            for (int kind = 0; kind < counts.Length; kind++)
            {
                stock[kind].Clear();
                if (data.shelfLife == null || data.shelfLife.Length == 0) Deposit(kind, counts[kind]);
                else for (int i = 0; i < counts[kind]; i++) stock[kind].Enqueue(data.shelfLife[index++]);
            }
        }
    }
}
