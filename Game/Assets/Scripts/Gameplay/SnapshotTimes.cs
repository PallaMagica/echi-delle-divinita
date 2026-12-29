using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Echi.Gameplay
{
    // JsonUtility can change the last digit of a double during a round trip. Only
    // tolerate this for named timers. Currency, identifiers and structure stay exact.
    public static class SnapshotTimes
    {
        private static readonly Regex Timer = new Regex(
            @"(""(?:time|weightedSeconds|cargoLife|fermentation|wear|soap|scent|waiting|cold|duration|progress|winter|work|life|growth|labor|recovery|age|travel|cleaning|repairs)"":)([0-9]+\.[0-9]+(?:[Ee][+-]?[0-9]+)?)");

        // Each perishable unit has its own timer. Keep the brackets and the
        // position of every element so that adding or moving stock still fails.
        private static readonly Regex ShelfLives = new Regex(@"""life"":\[([0-9.Ee+,\-]+)\]");

        private static string MarkShelfLives(string json) => ShelfLives.Replace(json, m =>
            @"""life"":[""life"":" + m.Groups[1].Value.Replace(",", @",""life"":") + "]");

        public static bool Match(string original, string restored)
        {
            if (original == restored) return true;
            if (original == null || restored == null) return false;
            if (original.Contains("\"life\":[") || restored.Contains("\"life\":["))
            {
                original = MarkShelfLives(original);
                restored = MarkShelfLives(restored);
            }
            var a = Timer.Matches(original);
            var b = Timer.Matches(restored);
            if (a.Count != b.Count || Timer.Replace(original, "$1#") != Timer.Replace(restored, "$1#")) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!double.TryParse(a[i].Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                    !double.TryParse(b[i].Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var y) ||
                    double.IsInfinity(x) || double.IsInfinity(y) || Math.Abs(x - y) > Math.Abs(x) * 1e-14) return false;
            }
            return true;
        }
    }
}
