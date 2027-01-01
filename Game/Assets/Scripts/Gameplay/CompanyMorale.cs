using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class MilitaryCompany
    {
        // The stored offset is zero in older saves. Temporary penalties are
        // derived from living soldiers, never permanently subtracted on load.
        private const int Baseline = 70;
        public const int RetreatAt = 15, RallyAt = 40;
        public bool Rallying => data.rallying;
        public int FatiguePenalty
        {
            get
            {
                if (Count == 0) return 0;
                int deficit = 0;
                foreach (var member in members)
                    if (member != null) deficit += Mathf.Max(0, 60 - member.Energy);
                return Mathf.RoundToInt(deficit / (3f * Count));
            }
        }
        public int EquipmentBonus => Count == 0 ? 0 : Mathf.RoundToInt(5f * Equipped / Count);
        public int SupplyPenalty
        {
            get
            {
                if (Count == 0) return 0;
                int penalty = 0;
                foreach (var member in members)
                    if (member != null) penalty += (member.Routine.Hungry ? 5 : 0) + (member.Unpaid ? 10 : 0);
                return Mathf.RoundToInt((float)penalty / Count) + (OutOfSupply ? 10 : 0);
            }
        }
        public int Morale => Mathf.Clamp(Baseline + data.moraleDelta + EquipmentBonus - FatiguePenalty - SupplyPenalty, 0, 100);
        public int BattleRecord => data.moraleDelta;
        public string MoraleState => Rallying ? "Riordino" : Morale switch
        {
            <= RetreatAt => "In rotta", < RallyAt => "Vacillante", < 80 => "Saldo", _ => "Fiducioso"
        };
        public int Pressure { get; private set; }
        private bool moraleChanged;

        private void AdjustMorale(int points)
        {
            data.moraleDelta = Mathf.Clamp(data.moraleDelta + points, -Baseline, 100 - Baseline);
            moraleChanged = true;
        }

        internal void LostSoldier() => AdjustMorale(-15);
        internal void WonBattle() => AdjustMorale(10);
        internal void DefendingRaid() => data.defendedRaid = true;

        internal void RaidEnded(bool victory, bool looted)
        {
            Pressure = 0;
            if (!data.defendedRaid) return;
            data.defendedRaid = false;
            if (victory) WonBattle();
            else if (looted) AdjustMorale(-10);
        }

        // Sample once per simulation second around the first ready member.
        // Nearby allied companies contribute even when they have separate orders.
        private int LocalPressure(PrototypeBootstrap village)
        {
            var raid = village.Commerce.Raid;
            if (Order != CompanyOrder.Hold || raid == null) return 0;
            foreach (var member in members)
            {
                if (!Skirmish.Ready(member)) continue;
                Vector2 center = member.transform.position;
                const float range = BattlePositions.Radius * BattlePositions.Radius;
                int enemies = 0, allies = 0;
                foreach (var enemy in raid.Data.troops)
                    if (enemy.delay <= 0 && enemy.health > 0 && (enemy.position - center).sqrMagnitude <= range) enemies++;
                if (enemies < 2) return 0;
                foreach (var entry in village.Front.Near(center))
                    if (entry.Soldier.Company != null && (entry.Position - center).sqrMagnitude <= range) allies++;
                return enemies * 2 >= allies * 3 ? Mathf.Clamp(enemies - allies, 0, 3) : 0;
            }
            return 0;
        }

        internal void AdvanceMorale(PrototypeBootstrap village, bool second)
        {
            if (!second && !moraleChanged) return;
            if (second)
            {
                Pressure = LocalPressure(village);
                if (Pressure > 0) AdjustMorale(-Pressure);
                if (Order == CompanyOrder.Garrison && data.moraleDelta < 0) AdjustMorale(1);
            }
            moraleChanged = false;
            int morale = Morale;
            if (Rallying)
            {
                if (morale < RallyAt) return;
                data.rallying = false;
                village.GetComponent<VillageMessenger>()?.Report("Compagnia riordinata",
                    $"{Name} · Morale {morale}. Puoi assegnare nuovi ordini.", village.VillageCenter, false);
                return;
            }
            if (morale > RetreatAt) return;
            data.rallying = true;
            if (Order == CompanyOrder.Garrison) return;
            Vector2 location = village.Terrain.GroundTilemap.GetCellCenterWorld(Destination);
            string watch = Watch == null ? "" : " Turni interrotti.";
            // A relief already marching to this post must not be recalled too.
            Watch?.Unlink();
            Recall();
            village.GetComponent<VillageMessenger>()?.Report("Ritirata per morale basso",
                $"{Name} · Morale {morale}. La squadra si ritira e torna disponibile a {RallyAt}.{watch}",
                location, true);
        }
    }
}
