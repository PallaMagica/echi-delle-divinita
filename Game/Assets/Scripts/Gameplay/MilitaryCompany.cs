using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum Infantry { Spearmen, Swordsmen, Heavy, Archers, Cavalry }
    public enum Formation { Line, Column, Wedge, Square, Open, ShieldWall }
    public enum CompanyOrder { Garrison, Hold, Patrol, Flank }

    public sealed partial class MilitaryCompany
    {
        public const int Capacity = 8;
        [System.Serializable]
        internal sealed class Record
        {
            public Trade role;
            public int number, turns, armySlot;
            public int afternoon, night, duty;
            public int moraleDelta;
            public int provisions, inTransit, deliverySeconds, rationWork;
            public bool manualSupply;
            public bool rallying, defendedRaid, conscripted;
            public Formation formation;
            public Infantry infantry;
            public CompanyOrder order;
            public Vector3Int first, second;
            public bool returning, engaged, charge;
            public Skirmish.Encounter encounter;
            // One-based specialist positions. Zero is a vacancy, including after retirement.
            public int[] seats = new int[Capacity];
        }

        private readonly Record data;
        internal Skirmish Battle { get; set; }
        internal void RestoreBattle(Skirmish battle)
        {
            if (data.engaged) battle.Begin(this, data.encounter);
        }
        private readonly WorkerController[] members = new WorkerController[Capacity];
        public GuardWatch Watch { get; internal set; }
        public Trade Role => data.role;
        public bool Conscripted => data.conscripted;
        public int Number => data.number;
        public int ArmySlot => data.armySlot;
        public int Regiment => (ArmySlot - 1) / 4 + 1;
        public int Battalion => (Regiment - 1) / 4 + 1;
        public int Count { get; private set; }
        public Infantry Specialty => data.infantry;

        public string SpecialtyName => Specialty switch
        {
            Infantry.Swordsmen => "Spadaccini",
            Infantry.Heavy => "Fanteria pesante",
            Infantry.Archers => "Arcieri",
            Infantry.Cavalry => "Cavalleria",
            _ => "Lancieri"
        };

        public string Readiness => Specialty == Infantry.Archers
            ? $"Arcieri · Pronti {Equipped}/{Count} · {Arrows} frecce"
            : Specialty == Infantry.Cavalry ? $"In sella {Mounted}/{Count} · Con lancia {Equipped}"
            : $"{SpecialtyName} · Equipaggiati {Equipped}/{Count}";

        public bool ChargeEnabled => data.charge;

        public bool SetCharge(bool enabled)
        {
            if (enabled && (Order != CompanyOrder.Hold || Specialty != Infantry.Cavalry || Equipped == 0)) return false;
            data.charge = enabled;
            return true;
        }

        public int Mounted
        {
            get
            {
                int count = 0;
                foreach (var member in members)
                    if (member != null && member.Mounted) count++;
                return count;
            }
        }

        public int Arrows
        {
            get
            {
                int count = 0;
                foreach (var member in members)
                    if (member != null) count += member.Arrows;
                return count;
            }
        }

        public int Equipped
        {
            get
            {
                int count = 0;
                foreach (var member in members)
                    if (member != null && member.EquippedForRole) count++;
                return count;
            }
        }

        public bool Specialize(Infantry specialty)
        {
            if (Order != CompanyOrder.Garrison || (uint)specialty > (uint)Infantry.Cavalry) return false;
            data.infantry = specialty;
            return true;
        }

        public Formation Shape => data.formation;
        public int Turns => data.turns;
        public CompanyOrder Order => data.order;
        public Vector3Int First => data.first;
        public Vector3Int Second => data.second;
        public Vector3Int Destination => data.returning ? First : Order == CompanyOrder.Patrol ? Second : First;
        public string Name => (Conscripted ? "Leva " : Role == Trade.Militia ? "Milizia " : "Guardie ") + Number;
        public string Status => Battle != null ? "In battaglia" : Order == CompanyOrder.Patrol ? "Pattuglia" :
            Order == CompanyOrder.Flank ? "Aggiramento" : Order == CompanyOrder.Hold ? "Schieramento" : "Presidio";
        internal bool NeedsRecovery
        {
            get
            {
                foreach (var member in members)
                    if (member != null && member.Recovering) return true;
                return false;
            }
        }

        public WorkerController Member(int seat) => members[seat];

        internal MilitaryCompany(Record record) => data = record;

        internal void Join(WorkerController person, int seat)
        {
            members[seat] = person;
            person.Company = this;
            person.CompanySeat = seat;
            Count++;
        }

        internal void Leave(WorkerController person)
        {
            Watch?.Unlink();
            members[person.CompanySeat] = null;
            person.Company = null;
            if (--Count == 0) Battle?.End("Compagnia dispersa");
        }

        internal Record Capture(int regularJobs)
        {
            for (int i = 0; i < Capacity; i++)
                data.seats[i] = members[i] == null ? 0 : members[i].WorkforceSlot - regularJobs + 1;
            data.afternoon = data.night = data.duty = 0;
            if (Watch?.Morning == this) Watch.Capture(data);
            data.engaged = Battle != null;
            data.encounter = Battle?.Capture();
            return data;
        }

        internal static bool Valid(Record[] records, Trade[] staff)
        {
            if (records == null || records.Length == 0) return true; // Pre-company saves.
            if (staff == null) return false;
            bool fighting = false;
            var used = new HashSet<int>();
            var slots = new HashSet<int>();
            var names = new HashSet<(Trade, int)>();
            foreach (var r in records)
            {
                if (r == null || !ValidSupply(r) || !VillageProduction.Military(r.role) || r.number < 1 || r.conscripted && r.role != Trade.Militia ||
                    r.moraleDelta is < -Baseline or > 100 - Baseline || r.rallying && r.order != CompanyOrder.Garrison ||
                    (uint)r.infantry > (uint)Infantry.Cavalry || r.armySlot < 0 || r.armySlot > 0 && !slots.Add(r.armySlot) ||
                    !names.Add((r.role, r.number)) || r.seats?.Length != Capacity ||
                    (uint)r.order > (uint)CompanyOrder.Flank || (uint)r.formation > (uint)Formation.ShieldWall || (uint)r.turns > 3 ||
                    r.first.z != 0 || r.second.z != 0 || r.returning && r.order != CompanyOrder.Patrol ||
                    r.charge && (r.order != CompanyOrder.Hold || r.infantry != Infantry.Cavalry) ||
                    r.order == CompanyOrder.Flank && r.infantry != Infantry.Cavalry ||
                    (r.order is CompanyOrder.Patrol or CompanyOrder.Flank) && r.first == r.second) return false;
                if (r.engaged)
                {
                    if (fighting || r.order != CompanyOrder.Hold || r.encounter == null || !r.encounter.Valid) return false;
                    fighting = true;
                }
                int before = used.Count;
                foreach (int slot in r.seats)
                    if (slot != 0 && (slot < 1 || slot > staff.Length || staff[slot - 1] != r.role || !used.Add(slot))) return false;
                if (used.Count == before) return false;
            }
            return (slots.Count == 0 || slots.Count == records.Length) && GuardWatch.Valid(records) &&
                used.Count == System.Array.FindAll(staff, VillageProduction.Military).Length;
        }

        // Grow from the centre out so adding a recruit never shifts an existing position.
        public static Vector3Int Offset(Formation shape, int seat, int turns = 0)
        {
            int side = (seat + 1) / 2 * (seat % 2 == 0 ? 1 : -1);
            var offset = shape switch
            {
                Formation.Column => new Vector3Int(0, side),
                Formation.Wedge => new Vector3Int(side, -Mathf.Abs(side)),
                Formation.Square => Square[seat],
                Formation.ShieldWall => new Vector3Int(seat % 4 - 1, -(seat / 4)),
                Formation.Open => new Vector3Int(side % 3 * 2, side / 3 * 2),
                _ => new Vector3Int(side, 0)
            };
            for (int i = 0; i < turns; i++) offset = new Vector3Int(offset.y, -offset.x);
            return offset;
        }

        private static readonly Vector3Int[] Square =
        {
            Vector3Int.up, new(-1, 1), new(1, 1), Vector3Int.left,
            Vector3Int.right, Vector3Int.down, new(-1, -1), new(1, -1)
        };

        public Vector3Int Target(int seat) => Destination + Offset(Shape, seat, Turns);

        public bool CanStand(Vector3Int center, Formation shape, int turns = 0)
        {
            if ((uint)shape > (uint)Formation.ShieldWall || (uint)turns > 3) return false;
            for (int i = 0; i < Capacity; i++)
                if (members[i] != null && !members[i].CanStand(center + Offset(shape, i, turns))) return false;
            return Count > 0;
        }

        public bool Deploy(Formation shape, Vector3Int first, Vector3Int? second = null, int turns = 0)
        {
            if (!CanDeploy(shape, first, second, turns)) return false;
            ApplyOrder(shape, first, second, turns);
            return true;
        }

        internal bool CanDeploy(Formation shape, Vector3Int first, Vector3Int? second, int turns)
        {
            if (Rallying || !CanStand(first, shape, turns) ||
                second.HasValue && (first == second.Value || !CanStand(second.Value, shape, turns))) return false;
            for (int i = 0; i < Capacity; i++)
            {
                var member = members[i];
                if (member == null) continue;
                var offset = Offset(shape, i, turns);
                if (!member.CanMarch(first + offset, second + offset)) return false;
            }
            return true;
        }

        internal void ApplyOrder(Formation shape, Vector3Int first, Vector3Int? second, int turns, bool flank = false)
        {
            Watch?.Stop();
            TakePost(shape, first, second, turns, flank);
        }

        internal void TakePost(Formation shape, Vector3Int first, Vector3Int? second, int turns, bool flank)
        {
            data.formation = shape;
            data.turns = turns;
            data.order = flank ? CompanyOrder.Flank : second.HasValue ? CompanyOrder.Patrol : CompanyOrder.Hold;
            data.first = first;
            data.second = second ?? first;
            data.returning = !flank && second.HasValue;
            ResumeMarch();
        }

        public void Recall()
        {
            Watch?.Stop();
            ReturnToGarrison();
        }

        internal void ReturnToGarrison()
        {
            FieldStrength = FieldDistance = 0;
            Pressure = 0;
            data.order = CompanyOrder.Garrison;
            data.returning = false;
            ResumeMarch();
        }

        private void ResumeMarch()
        {
            data.charge = false;
            Battle?.End("Ritirata");
            foreach (var member in members) if (member != null) member.ResumeMarch();
        }

        internal void Arrived()
        {
            if (Order is not (CompanyOrder.Patrol or CompanyOrder.Flank)) return;
            foreach (var member in members)
                if (member != null && !member.Routine.ShouldRest && member.ActiveTrade != Role) return;
            if (Order == CompanyOrder.Flank)
            {
                data.first = data.second;
                data.order = CompanyOrder.Hold;
            }
            else data.returning = !data.returning;
            ResumeMarch();
        }
    }
}
