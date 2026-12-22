using System;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Village-wide sentiment, advanced by the same simulation steps as meals and arrivals.</summary>
    public sealed class VillageMorale
    {
        private readonly VillagePopulation population;
        private double trust = 50;
        private double unrest;
        private bool warned;
        public bool Active { get; private set; }
        public double Trust => Math.Clamp(trust + population.FoodTrust, 0, 100);
        public double Unrest => unrest;
        public int Shelter => population.Current == 0 ? 50 :
            Mathf.RoundToInt(50f * Mathf.Min(population.Capacity, population.Current) / population.Current);
        public int Nutrition => population.Hungry ? 0 : population.RecoverySecondsRemaining > 0 ? 15 :
            population.FoodState == FoodSupplyState.LowStocks ? 35 : 50;
        public int Wellbeing => Shelter + Nutrition;
        public double ArrivalRate => !Active ? 1 :
            unrest >= 60 || Trust <= 35 ? .75 :
            Trust >= 65 && unrest < 25 && Wellbeing == 100 ? 1.2 : 1;

        public VillageMorale(VillagePopulation owner) { population = owner; }
        internal void Activate() => Active = true;

        internal void Decide(bool accepted)
        {
            if (!Active) return;
            trust = Math.Clamp(trust + (accepted ? 8 : -8), 0, 100);
            unrest = Math.Clamp(unrest + (accepted ? -6 : 12), 0, 100);
            CheckWarning();
        }

        internal void Advance(double seconds)
        {
            if (!Active) return;
            var exposure = population.UnhousedResidents / (double)Math.Max(1, population.Current);
            if (population.Hungry || exposure > 0)
            {
                var strain = (population.Hungry ? 1 : 0) + exposure;
                unrest = Math.Min(100, unrest + seconds * strain);
                trust = Math.Max(0, trust - seconds * strain * .2);
            }
            else if (population.RecoverySecondsRemaining <= 0)
            {
                unrest = Math.Max(0, unrest - seconds * .5);
                if (trust < 50) trust = Math.Min(50, trust + seconds * .1);
            }
            CheckWarning();
        }

        private void CheckWarning()
        {
            if (warned && unrest < 40 && Trust > 40) warned = false;
            if (warned || ArrivalRate >= 1) return;
            warned = true;
            var village = population.GetComponent<PrototypeBootstrap>();
            if (village == null) return;
            population.GetComponent<VillageMessenger>()?.Report("Il villaggio è inquieto",
                "I nuovi arrivi rallentano. In Comunità puoi vedere cosa manca agli abitanti.",
                village.VillageCenter, false);
        }

        internal void Capture(VillageSnapshot data)
        {
            data.hasMorale = Active;
            data.trust = trust;
            data.unrest = unrest;
            data.moraleWarning = warned;
        }

        internal void Restore(VillageSnapshot data)
        {
            Active = data.era >= 2;
            if (!data.hasMorale) return;
            trust = Math.Clamp(data.trust, 0, 100);
            unrest = Math.Clamp(data.unrest, 0, 100);
            warned = data.moraleWarning;
        }

        internal void DrawPanel()
        {
            GUILayout.Label("Comunità", VillageUITheme.Title);
            VillageUITheme.ProgressBar("Benessere", Wellbeing, 100);
            GUILayout.Label("Riparo " + Shelter + "/50 · Cibo " + Nutrition + "/50", VillageUITheme.Muted);
            GUILayout.Label(population.UnhousedResidents == 0 ? "Tutti hanno un tetto." :
                "Senza riparo: " + population.UnhousedResidents + ". Servono nuove case o miglioramenti.", VillageUITheme.Body);
            GUILayout.Label(population.Hungry ? "Razioni in attesa: " + population.PendingRations + ". Rafforza la raccolta." :
                population.RecoverySecondsRemaining > 0 ? "La comunità si sta riprendendo dalla fame." :
                population.FoodStatus, VillageUITheme.Body);
            GUILayout.Space(6);
            VillageUITheme.ProgressBar("Fiducia", Trust < 50 ? (int)Math.Ceiling(Trust) : (int)Trust, 100);
            GUILayout.Label($"Fiducia di base {trust:0} · Tavola {population.FoodTrust:+0;-0;0} · {population.Variety} alimenti negli ultimi 120 s", VillageUITheme.Muted);
            VillageUITheme.ProgressBar("Malcontento", (int)unrest, 100, true);
            GUILayout.Label(population.Hungry || population.UnhousedResidents > 0 ?
                "La fiducia cala e il malcontento cresce finché mancano pasti o ripari." :
                population.RecoverySecondsRemaining > 0 ? "Gli abitanti attendono forniture regolari." :
                "Con pasti e ripari garantiti il malcontento si attenua e la fiducia di base risale fino a 50.", VillageUITheme.Muted);
            GUILayout.BeginVertical(VillageUITheme.Card);
            GUILayout.Label(ArrivalRate < 1 ? "Arrivi rallentati · −25%" : ArrivalRate > 1 ?
                "Arrivi accelerati · +20%" : "Arrivi a ritmo normale", VillageUITheme.Body);
            GUILayout.Label(population.ArrivalStatus, VillageUITheme.Muted);
            GUILayout.Label("Il ritmo cala con fiducia ≤ 35 o malcontento ≥ 60. Aumenta con benessere 100, fiducia ≥ 65 e malcontento sotto 25.", VillageUITheme.Muted);
            GUILayout.EndVertical();
        }
    }
}
