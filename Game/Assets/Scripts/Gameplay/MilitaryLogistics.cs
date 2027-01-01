using System.Linq;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class MilitaryCompany
    {
        // Field provisions supplement the meals already charged to all residents.
        public const int SupplyRadius = 10, SecondsPerRation = 120;
        public int FieldStrength { get; private set; }
        public int FieldDistance { get; private set; }
        public int Provisions => data.provisions;
        public int InTransit => data.inTransit;
        public int DeliverySeconds => data.deliverySeconds;
        public bool AutomaticSupply { get => !data.manualSupply; set => data.manualSupply = !value; }
        public bool OutOfSupply => FieldStrength > 0 && data.rationWork == SecondsPerRation;
        public int Autonomy => FieldStrength == 0 ? 0 :
            ((Provisions + 1) * SecondsPerRation - data.rationWork) / FieldStrength;

        private static bool ValidSupply(Record r) =>
            r.provisions >= 0 && r.inTransit >= 0 && r.inTransit <= Capacity && r.provisions <= Capacity - r.inTransit &&
            r.rationWork is >= 0 and <= SecondsPerRation && r.deliverySeconds is >= 0 and <= 120 &&
            (r.deliverySeconds == 0) == (r.inTransit == 0);

        internal void MeasureDeployment(PrototypeBootstrap village)
        {
            FieldStrength = FieldDistance = 0;
            if (Order == CompanyOrder.Garrison) return;
            foreach (var soldier in members)
            {
                if (soldier == null || soldier.Routine.ShouldRest || soldier.Routine.Resting) continue;
                float distance = Vector2.Distance(soldier.transform.position, village.VillageCenter);
                if (distance <= SupplyRadius) continue;
                FieldStrength++;
                FieldDistance = Mathf.Max(FieldDistance, Mathf.CeilToInt(distance));
            }
        }

        public bool CanPack
        {
            get
            {
                if (Order != CompanyOrder.Garrison || Provisions >= Count || InTransit > 0) return false;
                foreach (var soldier in members)
                    if (soldier != null && soldier.ActiveTrade == Role && !soldier.Routine.Resting) return true;
                return false;
            }
        }

        public int DispatchSupplies(PrototypeBootstrap village)
        {
            if (InTransit > 0 || !village.Jobs.Companies.Contains(this)) return 0;
            MeasureDeployment(village);
            if (Order == CompanyOrder.Garrison)
            {
                if (!CanPack) return 0;
                int load = Mathf.Min(Count - Provisions, village.Population.AvailableForArmy);
                if (load <= 0 || !village.Population.SendProvisions(load)) return 0;
                data.provisions += load;
                return load;
            }
            return Dispatch(village);
        }

        private int Dispatch(PrototypeBootstrap village)
        {
            int amount = Mathf.Min(FieldStrength - Provisions, village.Population.AvailableForArmy);
            if (amount <= 0 || !village.Population.SendProvisions(amount)) return 0;
            data.inTransit = amount;
            data.deliverySeconds = Mathf.Clamp(FieldDistance, 1, 120);
            return amount;
        }

        internal void AdvanceSupply(PrototypeBootstrap village)
        {
            if (InTransit > 0 && --data.deliverySeconds == 0)
            {
                data.provisions += InTransit;
                data.inTransit = 0;
            }
            MeasureDeployment(village);
            if (FieldStrength == 0) return;
            bool shortage = OutOfSupply;
            data.rationWork += FieldStrength;
            if (data.rationWork >= SecondsPerRation)
            {
                if (data.provisions > 0)
                {
                    data.provisions--;
                    data.rationWork -= SecondsPerRation;
                }
                else data.rationWork = SecondsPerRation;
            }
            if (AutomaticSupply && InTransit == 0 && Provisions < FieldStrength) Dispatch(village);
            if (!shortage && OutOfSupply)
                village.GetComponent<VillageMessenger>()?.Report("Razioni da campo esaurite",
                    $"{Name} · Verifica i rifornimenti in Difesa o richiama la compagnia.",
                    village.Terrain.GroundTilemap.GetCellCenterWorld(Destination), false);
        }
    }

    public sealed partial class VillageProduction
    {
        private void DrawLogistics()
        {
            int militiaCount = 0, guardCount = 0, abroad = 0, food = 0, travelling = 0, unpaid = 0;
            foreach (var group in Jobs.Companies)
            {
                if (group.Role == Trade.Guard) guardCount += group.Count;
                else militiaCount += group.Count;
                abroad += group.FieldStrength;
                food += group.Provisions;
                travelling += group.InTransit;
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                    if (group.Member(i)?.Unpaid == true) unpaid++;
            }
            var pop = village.Population;
            int total = militiaCount + guardCount;
            GUILayout.Label($"Logistica · {total} soldati · {abroad} lontani", VillageUITheme.Title);
            if (village.Economy.WagesActive)
            {
                var pay = village.Economy.Payroll;
                long gross = pay.MilitaryPay(militiaCount, guardCount, false);
                long net = pay.MilitaryPay(militiaCount, guardCount, true);
                GUILayout.Label($"Paghe al giorno · lordo {gross / 100m:F2} · netto {net / 100m:F2} dracme · {unpaid} con arretrati", VillageUITheme.Body);
                GUILayout.Label("Previsione a organico invariato. Modifica le paghe in Stipendi.", VillageUITheme.Muted);
            }
            else GUILayout.Label("Paghe inattive · Nessun costo in dracme.", VillageUITheme.Muted);
            GUILayout.Label($"Razioni al giorno · {total * VillageLife.DaySeconds / pop.FoodConsumptionIntervalSeconds:0.#} già nei pasti del villaggio + {abroad * VillageLife.DaySeconds / MilitaryCompany.SecondsPerRation} da campo", VillageUITheme.Body);
            GUILayout.Label($"Scorte delle compagnie · {food} disponibili · {travelling} in viaggio. Deposito · {pop.AvailableForArmy} inviabili.", VillageUITheme.Muted);
            GUILayout.Label("Oltre 10 caselle dal falò ogni soldato richiede una razione extra ogni 120 s. Il deposito conserva 30 s di pasti ordinari.", VillageUITheme.Muted);
            if (Barracks?.IsComplete == true)
                GUILayout.Label($"Caserma · {Mathf.Min(guardCount, MilitaryCompany.Capacity)}/{MilitaryCompany.Capacity} letti assegnati alle guardie · +40% recupero nel sonno", VillageUITheme.Muted);
        }

        private void DrawSupply(MilitaryCompany group)
        {
            if (group.FieldStrength > 0)
                GUILayout.Label($"In missione · {group.FieldStrength} oltre il limite · " +
                    (group.OutOfSupply ? "Senza razioni · −10 morale, +25% fatica" : $"Autonomia {group.Autonomy} s"), VillageUITheme.Body);
            GUILayout.Label($"Razioni da campo · {group.Provisions}" + (group.InTransit > 0 ?
                $" · In arrivo {group.InTransit} tra {group.DeliverySeconds} s" : ""), VillageUITheme.Muted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(group.AutomaticSupply ? "Rifornimento automatico" : "Rifornimento manuale", VillageUITheme.QuietButton))
            {
                group.AutomaticSupply = !group.AutomaticSupply;
                GUIUtility.ExitGUI();
            }
            bool home = group.Order == CompanyOrder.Garrison;
            if ((home ? group.CanPack : group.FieldStrength > group.Provisions) && group.InTransit == 0 &&
                village.Population.AvailableForArmy > 0 &&
                GUILayout.Button(home ? "Prepara razioni" : "Invia razioni", VillageUITheme.Button))
            {
                group.DispatchSupplies(village);
                GUIUtility.ExitGUI();
            }
            GUILayout.EndHorizontal();
        }
    }
}
