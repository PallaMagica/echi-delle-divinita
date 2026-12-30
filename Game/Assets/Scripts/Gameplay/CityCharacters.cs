using UnityEngine;

namespace Echi.Gameplay
{
    // Rows follow cast.png after the two reference figures. Each cycle has four poses.
    internal static class CityCharacters
    {
        internal const int Columns = 12, Rows = 6;
        private static readonly Sprite[,] Frames = new Sprite[Rows, Columns];
        private static Texture2D sheet;
        internal static Texture2D Sheet => sheet != null ? sheet : sheet = Resources.Load<Texture2D>("city_characters");

        internal static int Row(Trade role) => role switch
        {
            Trade.Merchant => 0,
            Trade.Doctor => 1,
            Trade.Explorer => 2,
            Trade.Smith => 3,
            Trade.Porter or Trade.CraftPorter => 4,
            _ => -1
        };

        internal static Sprite Frame(int row, int column)
        {
            if (Frames[row, column] == null)
            {
                var cell = new Rect(column * 16, (Rows - row - 1) * 16, 16, 16);
                var sprite = Sprite.Create(Sheet, cell, new Vector2(.5f, 1f / 16), 16, 0, SpriteMeshType.FullRect);
                sprite.name = $"City_{row}_{column}";
                Frames[row, column] = sprite;
            }
            return Frames[row, column];
        }

        internal static Sprite Resident(Trade role, bool walk, bool working, float time, int step)
        {
            int row = Row(role);
            if (walk) return Frame(row, (working && row == 4 ? 8 : 4) + step);
            if (working && role is Trade.Merchant or Trade.Doctor or Trade.Smith)
                return Frame(row, 8 + (int)(time * (role == Trade.Smith ? 6 : 4)) % 4);
            var phase = (int)(time * 4) % 24;
            if (role == Trade.Explorer && phase >= 20) return Frame(row, 8 + phase - 20);
            return Frame(row, (phase / 2) % 4);
        }
    }
}
