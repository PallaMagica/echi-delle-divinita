using System;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class VillageHealth
    {
        private static readonly string[] Policies = { "Pubblica", "Sovvenzionata", "Privata" };
        private bool confirming;

        public string Describe(int id)
        {
            if (!people.TryGetValue(id, out var p) || p.cold == 0) return "In salute";
            string condition = p.resting ? "A riposo per freddo" : p.cold >= 8 ?
                "Infreddolito · lavoro all’aperto al 90%" : "In salute";
            string detail = $"{condition} · esposizione {p.cold:0.0}";
            if (p.cold < 8) return detail;
            detail += $" · al riparo ancora {Math.Floor((p.cold - 8) * 60 / p.Recovery) + 1:0} min";
            if (!p.resting) return detail;
            if (p.care > 0) return detail + (p.care == 2 ? " · assistito con rimedio" : " · assistito");
            if (state.patient == id)
                return detail + (state.progress == 0 ? " · medico in viaggio" :
                    $" · in cura {state.progress * 60 / Hour:0}/30 min");
            if (Excluded(p)) return detail + " · fondi insufficienti";
            return detail + (p.worker != null && !p.worker.Routine.Sheltered ? " · cerca riparo" :
                $" · in attesa da {p.waiting / Hour:0.0} ore");
        }

        private void DrawService()
        {
            int waiting = 0, excluded = 0, assisted = 0, doctors = 0;
            foreach (var p in state.people)
            {
                if (Waiting(p))
                {
                    waiting++;
                    if (Excluded(p)) excluded++;
                }
                if (p.care != 0) assisted++;
            }
            foreach (var worker in village.Residents)
                if (village.Jobs.TradeOf(worker) == Trade.Doctor && !Resting(worker.Routine.EconomyId)) doctors++;
            GUILayout.Label($"A riposo {waiting + assisted + (state.patient == 0 ? 0 : 1)} · in attesa {waiting} " +
                $"(senza fondi {excluded}) · assistiti {assisted}", Body);
            GUILayout.Label($"Medici disponibili {doctors} · dosi in sede {state.doses} · in viaggio {(state.carrying ? 1 : 0)}", Body);
            if (village.Development.Production.Site(Trade.Doctor)?.IsComplete != true)
                GUILayout.Label("Completa l’infermeria per avviare le visite.", Muted);
            else if (doctors == 0)
            {
                if (!village.Jobs.Staffed(Trade.Doctor)) GUILayout.Label("Assegna un medico all’infermeria.", Muted);
                else
                {
                    var substitute = village.Jobs.SubstituteDoctor();
                    GUILayout.Label(substitute == null ? "Medico indisposto. Libera un adulto in salute." :
                        "Medico indisposto. Un adulto libero può sostituirlo.", Muted);
                    if (substitute != null && GUILayout.Button("Sostituisci con " + substitute.Routine.Name, Button))
                    {
                        village.Jobs.ReplaceDoctor();
                        GUIUtility.ExitGUI();
                    }
                }
            }
            if (!village.Jobs.Staffed(Trade.Apothecary))
                GUILayout.Label("Manca uno speziale. Il medico può visitare anche senza rimedi.", Muted);
            if (state.patient != 0)
                GUILayout.Label($"Visita in corso · quota prenotata {Families.VisitFee / 100d:0.00} dracme", Muted);
        }

        public void DrawHealth()
        {
            GUILayout.Label(Emergency ? "Emergenza sanitaria" : "Assistenza " + Policies[(int)state.policy].ToLowerInvariant(), Title);
            DrawService();
            GUILayout.Label("A 8 punti il lavoro all’aperto rallenta. A 16 si rientra fino a scendere sotto 8. " +
                "Al riparo si recuperano 4 punti l’ora, 6 dopo la visita o 8 con rimedio.", Muted);
            foreach (var worker in village.Residents)
            {
                int id = worker.Routine.EconomyId;
                if (OutdoorRate(id) < 1)
                    GUILayout.Label(worker.Routine.Name + " · " + Describe(id), Body);
            }
        }

        public void DrawPolicy()
        {
            GUILayout.Label("Assistenza ordinaria", Title);
            GUILayout.Label("Visita con o senza rimedio · pubblica gratuita, sovvenzionata fino a 1 dracma secondo i fondi, privata 1 dracma. " +
                "La scelta vale dalla prossima partenza.", Muted);
            for (int i = 0; i < Policies.Length; i++)
            {
                bool selected = (int)state.policy == i;
                if (Emergency && !selected) continue;
                if (GUILayout.Button(Policies[i], selected ? Button : QuietButton)) state.policy = (Policy)i;
            }
            GUILayout.Label(Emergency ? "Emergenza attiva" : "Emergenza sanitaria", Title);
            DrawService();
            GUILayout.Label("Visite gratuite, comprese quelle in corso. Le erbe disponibili vanno prima all’erboristeria.", Muted);
            state.automatic = GUILayout.Toggle(state.automatic, "Termina quando non restano visite in corso o in attesa", Toggle);
            if (Emergency)
            {
                if (GUILayout.Button("Revoca emergenza", Button)) SetEmergency(false);
            }
            else if (!confirming)
            {
                if (GUILayout.Button("Dichiara emergenza", Button)) confirming = true;
            }
            else
            {
                if (GUILayout.Button("Conferma gratuità e priorità alle cure", Button))
                {
                    confirming = false;
                    SetEmergency(true);
                }
                if (GUILayout.Button("Annulla", QuietButton)) confirming = false;
            }
        }

        private bool OutdoorJob(WorkerController worker)
        {
            var jobs = village.Jobs;
            return jobs.IsBuilder(worker) || jobs.IsFarmer(worker) || jobs.IsLumberjack(worker) ||
                jobs.IsGatherer(worker) || jobs.IsStoneGatherer(worker) || jobs.TradeOf(worker) is
                    Trade.Explorer or Trade.Porter or Trade.Miner or Trade.Shepherd or Trade.OliveGrower or
                    Trade.VineGrower or Trade.Beekeeper or Trade.ClayDigger or Trade.Herbalist or
                    Trade.CraftPorter or Trade.Doctor or Trade.Breeder or Trade.Caretaker or Trade.Militia or Trade.Guard;
        }

        public void DrawForecast()
        {
            if (state.winter == 0)
            {
                GUILayout.Label("Il freddo avrà effetto dal primo inverno che inizia almeno 8 giorni dopo l’apertura del mercato con paghe attive.", Muted);
                return;
            }
            var life = village.Life;
            GUILayout.Label($"Esposizione al freddo dal giorno {life.Climate.At(state.winter).Day} · ore 00:00", Body);
            if (life.Forecast.Season != Season.Autumn) return;
            double winter = life.Forecast.EndsAt;
            while (life.Climate.At(winter).Season != Season.Winter) winter += VillageClimate.PeriodSeconds;
            int missing = 0, total = 0;
            foreach (var worker in village.Residents)
            {
                if (!OutdoorJob(worker)) continue;
                total++;
                if (village.Economy.Shopping.WearRemaining(worker.Routine.EconomyId) <= winter - life.Elapsed) missing++;
            }
            GUILayout.Label($"All’aperto · {missing} su {total} senza protezione all’inizio dell’inverno, inclusi i capi in scadenza." +
                (winter < state.winter ? " Questo inverno è ancora senza effetti." : " Potenzia la sartoria o sposta addetti al coperto."), Body);
        }
    }
}
