using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class ForeignCity
    {
        private static int StrengthOfGate(int id) => id == 1 ? 300 : id == 0 ? 240 : 200;
        public int FortStrength => StrengthOfGate(Id);
        public int FortHealth => FortStrength - s.siegeDamage;
        public bool Besieged => s.besieged;
        private SpriteRenderer gate;
        private float flash;

        internal void DisplayGate(Transform market)
        {
            if (gate != null) gate.enabled = AtWar;
            if (!AtWar) return;
            if (gate == null)
            {
                gate = new GameObject("Porta di " + Name).AddComponent<SpriteRenderer>();
                gate.transform.SetParent(market, false);
                gate.transform.localPosition = Vector3.down * .7f;
                gate.sortingOrder = 33;
                gate.sprite = Resources.Load<Sprite>("Buildings/gatehouse");
            }
            gate.color = Time.time < flash ? new Color(1, .5f, .35f) : Color.white;
        }

        internal void SetSiege(bool active)
        {
            s.besieged = active;
            if (s.volley <= 0) s.volley = 2;
            if (!AtWar) { s.siegeDamage = 0; s.volley = 0; }
        }

        internal bool Breach(int damage)
        {
            flash = Time.time + .2f;
            s.siegeDamage += damage;
            return FortHealth <= 0;
        }

        internal bool Volley(float dt)
        {
            s.volley -= dt;
            if (s.volley > 0) return false;
            s.volley = 2;
            return true;
        }
    }

    public sealed partial class VillageCommerce
    {
        public bool Besieged(int id) => AtWar(id) && City(id).Besieged;
        public int SiegeHealth(int id) => AtWar(id) ? City(id).FortHealth : 0;

        internal int NearbyEnemy(MilitaryCompany group)
        {
            if (group.Specialty == Infantry.Archers) return -1;
            foreach (var contact in contacts)
            {
                if (contact?.city == null || !contact.city.AtWar) continue;
                Vector2 gate = CityCenter(contact.id);
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = group.Member(i);
                    if (Skirmish.Ready(soldier) && !soldier.Bow && ((Vector2)soldier.transform.position - gate).sqrMagnitude <= 16.01f)
                        return contact.id;
                }
            }
            return -1;
        }

        internal bool SiegeActive => Besieged(0) || Besieged(1) || Besieged(2);

        public bool Siege(int id, bool enabled)
        {
            if (!AtWar(id) || City(id).Besieged == enabled) return false;
            if (enabled && (village.Battle.Company != null || village.Jobs.Workers.Count < 2 ||
                Assault(City(id), false) == null)) return false;
            City(id).SetSiege(enabled);
            village.GetComponent<VillageMessenger>().Report(enabled ? "Assedio di " + Name(id) : "Assedio interrotto",
                enabled ? "La guarnigione risponde al fuoco. Rientra per ritirarti." : "I danni alla porta restano fino alla pace.",
                CityCenter(id), false);
            return true;
        }

        private static bool CanAssault(WorkerController soldier) =>
            soldier.Company?.Order == CompanyOrder.Hold && soldier.Company.Battle == null &&
            soldier.Company.Specialty != Infantry.Archers && !soldier.Bow;

        private WorkerController Assault(ForeignCity city, bool attack)
        {
            Vector2 gate = CityCenter(city.Id);
            WorkerController first = null;
            float best = 16.01f;
            // The order can be issued while paused or before LateUpdate.
            if (!attack) village.Front.Refresh(village.Jobs.Companies);
            foreach (var entry in village.Front.Near(gate))
            {
                Vector2 delta = gate - entry.Position;
                if (delta.sqrMagnitude > 16.01f) continue;
                var soldier = entry.Soldier;
                if (!CanAssault(soldier)) continue;
                if (delta.sqrMagnitude < best) { best = delta.sqrMagnitude; first = soldier; }
                if (!attack || soldier.AttackDelay > 0) continue;
                soldier.Strike(delta.x);
                village.Forts.Bolt(entry.Position + Vector2.up * .5f, gate);
                if (city.Breach(soldier.GateDamage))
                {
                    var winners = new HashSet<MilitaryCompany>();
                    foreach (var ally in village.Front.Near(gate))
                        if ((ally.Position - gate).sqrMagnitude <= 16.01f && CanAssault(ally.Soldier) &&
                            winners.Add(ally.Soldier.Company)) ally.Soldier.Company.WonBattle();
                    city.Record(DiplomaticAction.Peace, 0);
                    city.DisplayGate(contacts[city.Id].site.marker);
                    if (Raid?.City == city) FinishRaid("Ritiro delle truppe");
                    village.GetComponent<VillageMessenger>().Report(city.Name + " si arrende",
                        "La guarnigione ha ceduto. La guerra è finita e le compagnie attendono ordini.", gate, true);
                    return null;
                }
            }
            return first;
        }

        internal void AdvanceSieges(float dt)
        {
            foreach (var contact in contacts)
            {
                var city = contact?.city;
                if (city == null || !city.AtWar) continue;
                city.DisplayGate(contact.site.marker);
                if (!city.Besieged) continue;
                var target = village.Jobs.Workers.Count < 2 ? null : Assault(city, true);
                if (target == null)
                {
                    if (city.AtWar) Siege(city.Id, false);
                    continue;
                }
                if (!city.Volley(dt)) continue;
                village.Forts.Bolt(CityCenter(city.Id), target.transform.position);
                if (Skirmish.Hit(target, 18)) village.Life.Fallen(target);
            }
        }
    }
}
