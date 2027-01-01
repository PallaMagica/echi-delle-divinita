using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageJobCoordinator
    {
        private bool Eligible(int slot, bool crews) =>
            (slot >= RegularJobs + trades.Count || crews && slot < RegularJobs - Researchers) &&
            !workers[slot].Routine.Sick && !workers[slot].NeedsSleep;

        public int AvailableForLevy(bool crews)
        {
            int count = 0;
            for (int i = 0; i < workers.Count; i++)
                if (Eligible(i, crews)) count++;
            return count;
        }

        public int Mobilize(bool crews)
        {
            var village = GetComponent<PrototypeBootstrap>();
            if (village.Population.Alert < MilitaryAlert.Mobilization) return 0;
            var recruits = new List<WorkerController>();
            // Work backwards so each worker still has the original slot and field.
            for (int i = workers.Count - 1; i >= 0; i--)
            {
                if (!Eligible(i, crews)) continue;
                var worker = workers[i];
                if (i < RegularJobs)
                {
                    if (IsLumberjack(worker)) Lumberjacks--;
                    else if (IsBuilder(worker)) Builders--;
                    else if (IsGatherer(worker)) Gatherers--;
                    else if (IsStoneGatherer(worker)) StoneGatherers--;
                    else if (IsFarmer(worker))
                    {
                        village.Development.AssignedField(worker).WorkersAssigned--;
                        Farmers--;
                    }
                    ReleaseWorker(worker);
                }
                recruits.Add(worker);
                workers.RemoveAt(i);
            }
            if (recruits.Count == 0) return 0;
            recruits.Reverse();
            workers.InsertRange(RegularJobs + trades.Count, recruits);
            foreach (var worker in recruits)
            {
                trades.Add(Trade.Militia);
                Enlist(worker, Trade.Militia, true);
            }
            FinishLevy();
            return recruits.Count;
        }

        public int Demobilize()
        {
            int released = 0;
            for (int i = trades.Count - 1; i >= 0; i--)
            {
                int slot = RegularJobs + i;
                var worker = workers[slot];
                var unit = worker.Company;
                if (unit == null || !unit.Conscripted || unit.Order != CompanyOrder.Garrison ||
                    unit.Watch != null || worker.InCombat) continue;
                DisbandMember(worker);
                worker.ReturnEquipment();
                trades.RemoveAt(i);
                workers.RemoveAt(slot);
                workers.Add(worker);
                released++;
            }
            if (released > 0) FinishLevy();
            return released;
        }

        private void FinishLevy()
        {
            Reindex();
            UpdatePosts();
            waitingWorkers.Clear();
            AssignmentsChanged?.Invoke();
        }
    }

    public sealed partial class VillageProduction
    {
        private static readonly string[] AlertNames = { "Pace", "Vigilanza", "Mobilitazione", "Guerra", "Assedio" };
        private static readonly string[] AlertEffects =
        {
            "Turni e addestramento ordinari. Gli ordini sul campo restano validi.",
            "Le guardie libere dai turni restano sveglie anche di notte.",
            "Leva disponibile. Anche la milizia resta pronta. Esercitazioni sospese.",
            "Come in mobilitazione. I soldati al presidio difendono anche il villaggio dagli incursori.",
            "Difesa di guerra e razionamento obbligatorio per tutti (−25% consumo)."
        };
        private bool includeCrews;
        private void DrawAlert()
        {
            var population = village.Population;
            var level = population.Alert;
            GUILayout.Label("Allerta · " + AlertNames[(int)level], VillageUITheme.Title);
            for (int i = 0; i < AlertNames.Length; i++)
            {
                if (i == 0 || i == 2) GUILayout.BeginHorizontal();
                if (GUILayout.Button(AlertNames[i], (int)level == i ? VillageUITheme.Button : VillageUITheme.QuietButton))
                {
                    population.SetAlert((MilitaryAlert)i);
                    includeCrews = false;
                    GUIUtility.ExitGUI();
                }
                if (i == 1 || i == 4) GUILayout.EndHorizontal();
            }
            GUILayout.Label(AlertEffects[(int)level], VillageUITheme.Muted);
            if (level >= MilitaryAlert.Mobilization)
            {
                int free = Jobs.AvailableForLevy(false);
                int crews = Jobs.AvailableForLevy(true) - free;
                includeCrews = GUILayout.Toggle(includeCrews, $"Includi {crews} lavoratori di boschi, cantieri, raccolta, pietra e campi");
                int total = free + (includeCrews ? crews : 0);
                if (includeCrews)
                    GUILayout.Label("La produzione può fermarsi. Dopo il congedo dovrai riassegnare i lavori.", VillageUITheme.Muted);
                if (total > 0 && GUILayout.Button($"Mobilita {total} adulti · {free} liberi", VillageUITheme.Button))
                {
                    Jobs.Mobilize(includeCrews);
                    includeCrews = false;
                    GUIUtility.ExitGUI();
                }
                if (total == 0) GUILayout.Label("Nessun adulto disponibile per la leva.", VillageUITheme.Muted);
            }
            int drafted = 0;
            foreach (var unit in Jobs.Companies) if (unit.Conscripted) drafted += unit.Count;
            if (drafted == 0) return;
            GUILayout.Label($"Leva · {drafted} in servizio. Richiama le squadre e interrompi i turni prima del congedo.", VillageUITheme.Muted);
            if (GUILayout.Button("Congeda la leva libera al presidio", VillageUITheme.QuietButton))
            {
                Jobs.Demobilize();
                GUIUtility.ExitGUI();
            }
        }
    }
}
