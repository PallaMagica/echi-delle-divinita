using UnityEngine;

namespace Echi.Gameplay
{
    // One lane per partner, below the itinerant visitor. Only the local stretch is visible.
    internal sealed class CaravanVisuals
    {
        private const int Columns = 12, Cities = 3, Width = 80, Height = 24;
        private const float Approach = 2f;
        private static readonly Sprite[,] Frames = new Sprite[Cities * 2, Columns];
        private readonly SpriteRenderer[] trains = new SpriteRenderer[Cities];

        private static Sprite Pose(int row, int column)
        {
            if (Frames[row, column] == null)
            {
                var atlas = Resources.Load<Texture2D>("caravans");
                var rect = new Rect(column * Width, (Cities * 2 - 1 - row) * Height, Width, Height);
                Frames[row, column] = Sprite.Create(atlas, rect, new Vector2(.5f, 1f / Height),
                    16, 0, SpriteMeshType.FullRect);
            }
            return Frames[row, column];
        }

        internal void Display(Transform market, CaravanTrade trade)
        {
            for (int city = 0; city < Cities; city++)
            {
                var train = trains[city];
                var elapsed = trade.MarketTime(city);
                if (!elapsed.HasValue || elapsed <= -Approach || elapsed >= CaravanTrade.Visit + Approach)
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

                float time = (float)elapsed.Value;
                bool moving = time < 0 || time >= CaravanTrade.Visit;
                float travel = time - Mathf.Clamp(time, 0, CaravanTrade.Visit);
                float phase = moving ? (travel + Approach) * 8 : time * 4 + city * 3;
                train.sprite = Pose(city * 2 + (moving ? 1 : 0), (int)phase % Columns);
                float x = Mathf.Round(22 - travel * 20) / 16;
                train.transform.localPosition = new Vector3(x, -1.75f - city * 1.25f, 0);
                train.color = new Color(1, 1, 1, Mathf.Clamp01((Approach - Mathf.Abs(travel)) * 3));
                train.enabled = true;
            }
        }
    }
}
