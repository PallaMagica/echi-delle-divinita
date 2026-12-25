using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Weather { Clear, Cloudy, Rain, Heat, Storm, Snow }

    // One calendar for the forecast, sky, simulation and harvest estimates.
    // Reconstruct it from the saved world seed and village clock.
    public readonly struct VillageClimate
    {
        public const int PeriodSeconds = VillageLife.DaySeconds / 4;
        private readonly int seed;
        public VillageClimate(int worldSeed) => seed = worldSeed;

        public readonly struct Forecast
        {
            public readonly int Period;
            public readonly Weather Weather;
            public int Day => Period / 4 + 1;
            public int Hour => Period % 4 * 6;
            public Season Season => (Season)(Period / 4 % 4);
            public double EndsAt => (double)Period * PeriodSeconds;
            public string SeasonName => Season switch
            {
                Season.Spring => "Primavera", Season.Summer => "Estate",
                Season.Autumn => "Autunno", _ => "Inverno"
            };
            public string Conditions => Weather switch
            {
                Weather.Clear => "Sereno", Weather.Cloudy => "Nuvoloso",
                Weather.Rain => "Pioggia", Weather.Heat => "Caldo intenso",
                Weather.Storm => "Temporale", _ => "Neve"
            };
            public int GrowthPercent => (Season switch
            {
                Season.Spring => 110, Season.Winter => 80, _ => 100
            }) + (Weather switch
            {
                Weather.Rain => 20, Weather.Heat => -25, Weather.Storm => -10,
                Weather.Snow => -20, _ => 0
            });

            internal Forecast(int period, Weather weather)
            {
                Period = period;
                Weather = weather;
            }
        }

        // The village is founded at 06:00, one period after midnight.
        public Forecast At(double elapsed)
        {
            int period = 1 + (int)(elapsed / PeriodSeconds);
            int day = period / 4, slot = period % 4;
            int roll = (int)(InfiniteBiomeWorld.Hash(day, slot, seed ^ 74123) % 100);
            Weather weather = (Season)(day % 4) switch
            {
                Season.Spring => roll < 35 ? Weather.Rain : roll < 55 ? Weather.Cloudy : Weather.Clear,
                Season.Summer => slot == 2 ? Weather.Heat : roll < 10 ? Weather.Rain :
                    roll < 25 ? Weather.Cloudy : Weather.Clear,
                Season.Autumn => roll < 25 ? Weather.Storm : roll < 60 ? Weather.Rain :
                    roll < 85 ? Weather.Cloudy : Weather.Clear,
                _ => roll < 45 || slot == 1 ? Weather.Snow : roll < 80 ? Weather.Cloudy : Weather.Clear
            };
            return new Forecast(period, period == 1 ? Weather.Clear : weather);
        }

        public float Growth(double elapsed, float seconds)
        {
            double total = 0, end = elapsed + seconds;
            while (elapsed < end)
            {
                var forecast = At(elapsed);
                double next = Math.Min(end, forecast.EndsAt);
                total += (next - elapsed) * forecast.GrowthPercent / 100;
                elapsed = next;
            }
            return (float)total;
        }

        public float TimeToGrow(double elapsed, float remaining)
        {
            double start = elapsed, units = remaining;
            while (units > 0)
            {
                var forecast = At(elapsed);
                double rate = forecast.GrowthPercent / 100d;
                double available = (forecast.EndsAt - elapsed) * rate;
                if (units <= available) return (float)(elapsed - start + units / rate);
                units -= available;
                elapsed = forecast.EndsAt;
            }
            return (float)(elapsed - start);
        }

        internal void DrawForecast(double elapsed, bool affectsCrops)
        {
            var now = At(elapsed);
            GUILayout.Label(now.SeasonName + " · " + now.Conditions, VillageUITheme.Title);
            GUILayout.Label($"Giorno {now.Day} · Nuova previsione fra {Math.Ceiling(now.EndsAt - elapsed)} s", VillageUITheme.Muted);
            GUILayout.Label(affectsCrops ? $"Velocità di crescita del grano · {now.GrowthPercent}%" :
                "Prima consegna di grano ancora da effettuare. Fino ad allora la crescita resta al 100%.", VillageUITheme.Body);
            GUILayout.Label("Prossime 24 ore", VillageUITheme.Title);
            for (int i = 0; i < 4; i++)
            {
                var next = At(now.EndsAt + i * PeriodSeconds);
                if (next.Hour == 0) GUILayout.Label($"Giorno {next.Day} · {next.SeasonName}", VillageUITheme.Eyebrow);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{next.Hour:00}:00   {next.Conditions}", VillageUITheme.Body);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"{next.GrowthPercent}%", VillageUITheme.Body);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Ogni stagione dura un giorno. Le percentuali indicano la velocità di crescita dopo la prima consegna. La resa resta invariata.", VillageUITheme.Muted);
        }
    }
}
