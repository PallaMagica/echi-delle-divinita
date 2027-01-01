using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // One fixed post. The morning company's record owns the schedule, regardless
    // of which company holds the post or is currently walking to relieve it.
    public sealed class GuardWatch
    {
        private readonly MilitaryCompany[] shifts = new MilitaryCompany[3];
        private int duty;
        private double retryAt;
        public MilitaryCompany Morning => shifts[0];
        public MilitaryCompany Afternoon => shifts[1];
        public MilitaryCompany Night => shifts[2];
        public MilitaryCompany Duty => shifts[duty];
        public MilitaryCompany Relief { get; private set; }
        public string Status { get; private set; }

        internal static int Shift(float hour) => hour is >= 6 and < 14 ? 0 : hour is >= 14 and < 22 ? 1 : 2;
        internal static string Hours(int shift) => shift == 0 ? "06–14" : shift == 1 ? "14–22" : "22–06";

        internal static bool Compatible(MilitaryCompany post, MilitaryCompany reserve)
        {
            if (post == null || reserve == null || post.Order != CompanyOrder.Hold || post.Watch != null ||
                reserve.Order != CompanyOrder.Garrison || reserve.Rallying || reserve.Watch != null || post.Count != reserve.Count) return false;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
                if ((post.Member(i) == null) != (reserve.Member(i) == null)) return false;
            return true;
        }

        internal static GuardWatch Start(MilitaryCompany post, MilitaryCompany next, MilitaryCompany last, float hour)
        {
            if (next == last || !Compatible(post, next) || !Compatible(post, last)) return null;
            var watch = new GuardWatch { duty = Shift(hour) };
            watch.shifts[watch.duty] = post;
            watch.shifts[(watch.duty + 1) % 3] = next;
            watch.shifts[(watch.duty + 2) % 3] = last;
            watch.Link();
            return watch;
        }

        private void Link()
        {
            foreach (var group in shifts)
            {
                group.Watch = this;
                if (group != Duty && group.Order == CompanyOrder.Hold) Relief = group;
            }
            Status = Relief == null ? "In servizio" : "Cambio in marcia";
        }

        // Break links before issuing any new orders. A casualty must never
        // withdraw a second company that is already defending the same ground.
        internal void Unlink()
        {
            foreach (var group in shifts) group.Watch = null;
        }

        public void Stop()
        {
            if (Morning.Watch != this) return;
            Unlink();
            if (Relief != null && !Fighting(Relief)) Relief.Recall();
        }

        private static bool Fighting(MilitaryCompany group)
        {
            if (group.Battle != null) return true;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
                if (group.Member(i) is { } w && (w.InCombat || w.Charging)) return true;
            return false;
        }

        private bool Threatened(PrototypeBootstrap village)
        {
            if (Fighting(Duty) || Relief != null && Fighting(Relief)) return true;
            var raid = village.Commerce.Raid;
            if (raid == null) return false;
            var map = village.Terrain.GroundTilemap;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                if (Duty.Member(i) == null) continue;
                Vector2 post = map.GetCellCenterWorld(Duty.Target(i));
                foreach (var enemy in raid.Data.troops)
                    if (enemy.health > 0 && enemy.delay <= 0 &&
                        (enemy.position - post).sqrMagnitude <= BattlePositions.Radius * BattlePositions.Radius) return true;
            }
            return false;
        }

        internal void Advance(PrototypeBootstrap village)
        {
            int due = Shift(village.Life.Hour);
            if (due == duty && Relief == null) { Status = "In servizio"; return; }
            if (Threatened(village)) { Status = "Cambio sospeso per combattimento"; return; }
            var next = shifts[due];
            if (Relief != null && Relief != next)
            {
                // A long obstruction or battle can outlast the entire shift.
                Relief.ReturnToGarrison();
                Relief = null;
                if (due == duty) { Status = "In servizio"; return; }
            }
            if (next.Rallying) { Status = "Riserva in riordino"; return; }
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                var member = next.Member(i);
                if (member == null) continue;
                if (member.NeedsSleep || member.Routine.Sick)
                {
                    Status = "Cambio in attesa di recupero";
                    return;
                }
                if (Relief == null) continue;
                if (member.PostBlocked) { Status = "Percorso bloccato"; return; }
                if (!Skirmish.Ready(member) || !member.AtWatchPost)
                {
                    Status = "Cambio in marcia";
                    return;
                }
            }
            if (Relief == null)
            {
                if (village.Life.Elapsed < retryAt) return;
                if (!village.Jobs.TryPlanRelief())
                {
                    Status = "Cambio in preparazione";
                    return;
                }
                if (!next.CanDeploy(Duty.Shape, Duty.First, null, Duty.Turns))
                {
                    retryAt = village.Life.Elapsed + 2;
                    Status = "Percorso bloccato";
                    return;
                }
                next.TakePost(Duty.Shape, Duty.First, null, Duty.Turns, false);
                Relief = next;
                Status = "Cambio in marcia";
                return;
            }
            Duty.ReturnToGarrison();
            duty = due;
            Relief = null;
            Status = "In servizio";
        }

        internal void Capture(MilitaryCompany.Record record)
        {
            record.afternoon = Afternoon.ArmySlot;
            record.night = Night.ArmySlot;
            record.duty = duty;
        }

        internal static bool Valid(MilitaryCompany.Record[] records)
        {
            Dictionary<int, MilitaryCompany.Record> slots = null;
            var used = new HashSet<int>();
            foreach (var morning in records)
            {
                if (morning.afternoon == 0 && morning.night == 0 && morning.duty == 0) continue;
                if (slots == null)
                {
                    slots = new Dictionary<int, MilitaryCompany.Record>();
                    foreach (var record in records) slots[record.armySlot] = record;
                }
                if (morning.armySlot <= 0 || (uint)morning.duty > 2 ||
                    !slots.TryGetValue(morning.afternoon, out var afternoon) ||
                    !slots.TryGetValue(morning.night, out var night)) return false;
                var groups = new[] { morning, afternoon, night };
                var post = groups[morning.duty];
                if (post.order != CompanyOrder.Hold) return false;
                int deployed = 0;
                foreach (var group in groups)
                {
                    if (!used.Add(group.armySlot)) return false;
                    for (int i = 0; i < MilitaryCompany.Capacity; i++)
                        if ((post.seats[i] == 0) != (group.seats[i] == 0)) return false;
                    if (group.order == CompanyOrder.Garrison) continue;
                    if (group.order != CompanyOrder.Hold || ++deployed > 2 || group.first != post.first ||
                        group.formation != post.formation || group.turns != post.turns) return false;
                }
            }
            return true;
        }

        internal static void Restore(MilitaryCompany.Record[] records, List<MilitaryCompany> companies)
        {
            Dictionary<int, MilitaryCompany> slots = null;
            foreach (var r in records)
            {
                if (r.afternoon == 0) continue;
                if (slots == null)
                {
                    slots = new Dictionary<int, MilitaryCompany>();
                    foreach (var group in companies) slots.Add(group.ArmySlot, group);
                }
                var watch = new GuardWatch { duty = r.duty };
                watch.shifts[0] = slots[r.armySlot];
                watch.shifts[1] = slots[r.afternoon];
                watch.shifts[2] = slots[r.night];
                watch.Link();
            }
        }
    }
}
