using UnityEngine;

namespace Echi.Gameplay
{
    // The local animation uses free space along existing roads. It never reserves simulation cells.
    internal sealed class CaravanVisuals
    {
        private const int Columns = 12, Cities = 3, Width = 80, Height = 24;
        private const float Approach = 2f;
        private static readonly Sprite[,] Frames = new Sprite[Cities * 4, Columns];
        private readonly SpriteRenderer[] trains = new SpriteRenderer[Cities];

        internal enum Ground { Blocked, Open, Road }
        internal const int Radius = 6;
        private const int Size = 2 * Radius + 1;
        private readonly Stop?[] stops = new Stop?[Cities];
        private struct Stop
        {
            public Vector3 center;
            public float range;
            public bool compact;
        }

        internal Vector3? DonkeyStop { get; private set; }
        internal float DonkeyRange { get; private set; }

        private const int Itinerant = 1 << Cities;
        internal static int VisibleVisitors(CaravanTrade trade)
        {
            int mask = trade.VisitorRemaining > 0 ? Itinerant : 0;
            for (int city = 0; city < Cities; city++)
            {
                var elapsed = trade.MarketTime(city);
                if (elapsed > -Approach && elapsed < CaravanTrade.Visit + Approach) mask |= 1 << city;
            }
            return mask;
        }

        internal void Plan(Ground[,] cells, int visitors)
        {
            // Reserve the entire swept strip, including the first and last walking frames.
            var occupied = new bool[Size, Size];
            Stop? Find(bool compact)
            {
                int width = compact ? 1 : 4;
                int best = int.MaxValue, left = 0, right = 0, line = 0;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool road = false;
                    for (int end = x; end < Size && end < x + width + 5; end++)
                    {
                        if (occupied[end, y] || cells[end, y] == Ground.Blocked) break;
                        road |= cells[end, y] == Ground.Road;
                        int spare = end - x + 1 - width;
                        if (spare < 0 || !road) continue;
                        int score = Mathf.Abs(x + end - 2 * Radius) + 2 * Mathf.Abs(y - Radius) -
                            3 * Mathf.Min(spare, compact ? 2 : 5);
                        if (score >= best) continue;
                        (best, left, right, line) = (score, x, end, y);
                    }
                }
                if (best == int.MaxValue) return null;
                for (int x = left; x <= right; x++)
                for (int y = Mathf.Max(0, line - 1); y <= Mathf.Min(Size - 1, line + 1); y++)
                    occupied[x, y] = true;
                return new Stop
                {
                    center = new Vector3((left + right) * .5f - Radius, line - Radius - .375f, 0),
                    range = (right - left + 1 - width) * .5f,
                    compact = compact
                };
            }

            var visitor = (visitors & Itinerant) != 0 ? Find(true) : null;
            DonkeyStop = visitor?.center;
            DonkeyRange = visitor?.range ?? 0;
            for (int city = 0; city < Cities; city++)
                stops[city] = (visitors & (1 << city)) != 0 ? Find(false) ?? Find(true) : null;
        }

        private static Sprite Pose(int row, int column, bool compact)
        {
            int index = compact ? row + Cities * 2 : row;
            if (Frames[index, column] == null)
            {
                var atlas = Resources.Load<Texture2D>("caravans");
                // The pack animal occupies columns 1–16 of every partner's frame.
                var rect = new Rect(column * Width + (compact ? 1 : 0), (Cities * 2 - 1 - row) * Height,
                    compact ? 16 : Width, Height);
                Frames[index, column] = Sprite.Create(atlas, rect, new Vector2(.5f, 1f / Height),
                    16, 0, SpriteMeshType.FullRect);
            }
            return Frames[index, column];
        }

        internal void Display(Transform market, CaravanTrade trade)
        {
            for (int city = 0; city < Cities; city++)
            {
                var train = trains[city];
                var elapsed = trade.MarketTime(city);
                if (!stops[city].HasValue || !elapsed.HasValue || elapsed <= -Approach || elapsed >= CaravanTrade.Visit + Approach)
                {
                    if (train != null) train.enabled = false;
                    continue;
                }

                if (train == null)
                {
                    trains[city] = train = new GameObject("Carovana " + city).AddComponent<SpriteRenderer>();
                    train.transform.SetParent(market, false);
                    train.transform.localScale = Vector3.one * .8f;
                    train.sortingOrder = 31 + city;
                    train.flipX = true;
                }

                var stop = stops[city].Value;
                float time = (float)elapsed.Value;
                bool moving = stop.range > 0 && (time < 0 || time >= CaravanTrade.Visit);
                float travel = time - Mathf.Clamp(time, 0, CaravanTrade.Visit);
                float phase = moving ? (travel + Approach) * 8 : Mathf.Max(0, time) * 4 + city * 3;
                train.sprite = Pose(city * 2 + (moving ? 1 : 0), (int)phase % Columns, stop.compact);
                float x = Mathf.Round(-travel / Approach * stop.range * 16) / 16;
                train.transform.localPosition = stop.center + Vector3.right * x;
                train.color = new Color(1, 1, 1, Mathf.Clamp01((Approach - Mathf.Abs(travel)) * 3));
                train.enabled = true;
            }
        }
    }
}
