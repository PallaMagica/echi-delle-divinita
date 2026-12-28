using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class VillageHouseholds
    {
        // Each couple has one child. Its ID identifies the fund even after a death.
        [Serializable]
        private sealed class Account
        {
            public int id, childId;
            public bool dead, minor, retired;
            public long personal, originFund, lastContribution;
            public bool extraToFamily, extraToNewFund;
            [NonSerialized] public int livingParents;
            [NonSerialized] public Account lastParent;
            public bool Open => livingParents + (dead ? 0 : 1) >= 2;

            public void AddParent(Account parent)
            {
                livingParents++;
                lastParent = parent;
            }
        }

        [Serializable]
        private sealed class Register
        {
            public List<Account> accounts = new List<Account>();
        }

        private Dictionary<int, Account> accounts = new Dictionary<int, Account>();
        public long TotalCents { get; private set; }

        public void Sync(IReadOnlyList<WorkerController> residents, VillageTreasury treasury)
        {
            var names = new Dictionary<string, int>();
            var living = new HashSet<int>();
            foreach (var worker in residents)
            {
                var person = worker.Routine;
                int id = person.EconomyId;
                if (id <= 0 || !living.Add(id) || (accounts.TryGetValue(id, out var old) && old.dead))
                    throw new InvalidOperationException("Identificativo economico non valido o riutilizzato.");
                names.Add(person.Name, id);
            }

            foreach (var account in accounts.Values)
            {
                account.livingParents = 0;
                account.lastParent = null;
            }
            foreach (var worker in residents)
            {
                var person = worker.Routine;
                int id = person.EconomyId;
                if (!accounts.TryGetValue(id, out var account))
                    accounts.Add(id, account = new Account { id = id });
                account.minor = person.IsChild;
                account.retired = person.Retired;
                if (account.childId == 0 && !string.IsNullOrEmpty(person.ChildName))
                    names.TryGetValue(person.ChildName, out account.childId);
            }

            // Resolve simultaneous deaths against the same set of survivors.
            foreach (var account in accounts.Values)
            {
                if (account.dead) continue;
                if (living.Contains(account.id))
                {
                    if (account.childId != 0) accounts[account.childId].AddParent(account);
                    continue;
                }
                account.dead = true;
                if (!living.Contains(account.childId)) account.childId = 0;
                Inherit(account, account.personal, treasury);
                account.personal = 0;
            }

            foreach (var account in accounts.Values)
            {
                if (account.Open || account.originFund == 0) continue;
                var survivor = account.dead ? account.lastParent : account;
                if (survivor == null) ReturnToVillage(account.originFund, treasury);
                else survivor.personal += account.originFund;
                account.originFund = 0;
            }
        }

        private void ReturnToVillage(long cents, VillageTreasury treasury)
        {
            if (!treasury.TryCredit(cents, "Eredità senza eredi"))
                throw new InvalidOperationException("Eredità non accreditata alla tesoreria.");
            TotalCents -= cents;
        }

        private void Inherit(Account deceased, long cents, VillageTreasury treasury)
        {
            if (cents == 0) return;
            // A claim on unpaid wages follows the heir's own succession.
            while (deceased.childId != 0)
            {
                var heir = accounts[deceased.childId];
                if (!heir.dead)
                {
                    heir.personal += cents;
                    return;
                }
                deceased = heir;
            }
            ReturnToVillage(cents, treasury);
        }

        private Account NewFund(Account account) =>
            account.childId != 0 && accounts[account.childId].Open ? accounts[account.childId] : null;

        private static long SecondHalf(long cents, ref bool extraToSecond)
        {
            if (cents % 2 == 0) return cents / 2;
            long share = cents / 2 + (extraToSecond ? 1 : 0);
            extraToSecond = !extraToSecond;
            return share;
        }

        public void Pay(int id, long netCents, VillageTreasury treasury)
        {
            if (netCents <= 0) return;
            var account = accounts[id];
            TotalCents = checked(TotalCents + netCents);
            if (account.dead)
            {
                Inherit(account, netCents, treasury);
                return;
            }

            var next = NewFund(account);
            long contribution = account.Open || next != null
                ? SecondHalf(netCents, ref account.extraToFamily) : 0;
            account.lastContribution = contribution;
            account.personal += netCents - contribution;
            if (next != null)
            {
                long share = account.Open ? SecondHalf(contribution, ref account.extraToNewFund) : contribution;
                next.originFund += share;
                contribution -= share;
            }
            account.originFund += contribution;
        }

        internal bool Contains(int id) => accounts.ContainsKey(id);
        internal bool Matches(VillageSnapshot.Resident[] residents)
        {
            if (residents == null) return false;
            int living = 0;
            foreach (var a in accounts.Values) if (!a.dead) living++;
            var seen = new HashSet<int>();
            foreach (var person in residents)
                if (person == null || !seen.Add(person.identity) ||
                    !accounts.TryGetValue(person.identity, out var a) || a.dead) return false;
            return living == residents.Length;
        }

        // Shadow only the shared portions of unmet requests, without actually debiting the family.
        internal long QuoteDemand(int id, long price, Dictionary<int, long> earmarked)
        {
            var a = accounts[id];
            if (!a.minor && !a.retired) return a.personal;
            var next = NewFund(a);
            earmarked.TryGetValue(id, out var used);
            long other = 0;
            if (next != null) earmarked.TryGetValue(next.id, out other);
            long available = Available(id) - used - other;
            if (available < price) return available;
            long first = Math.Min(price, a.originFund - used);
            earmarked[id] = used + first;
            if (next != null) earmarked[next.id] = other + Math.Min(price - first, next.originFund - other);
            return available;
        }

        internal int Home(int id)
        {
            var a = accounts[id];
            return NewFund(a)?.id ?? (a.Open ? id : -id);
        }

        internal long HomeBalance(int home) => home > 0 ? accounts[home].originFund : Available(-home);

        internal bool Furnish(int home, long price)
        {
            if (home < 0) return TrySpend(-home, price);
            if (price <= 0 || price > HomeBalance(home)) return false;
            accounts[home].originFund -= price;
            TotalCents -= price;
            return true;
        }

        public long Available(int id)
        {
            if (!accounts.TryGetValue(id, out var account) || account.dead) return 0;
            long personal = account.minor ? 0 : account.personal;
            if (!account.minor && !account.retired) return personal;
            return personal + account.originFund + (NewFund(account)?.originFund ?? 0);
        }

        public bool TrySpend(int id, long cents)
        {
            if (cents <= 0 || cents > Available(id)) return false;
            var account = accounts[id];
            TotalCents -= cents;
            if (account.minor || account.retired)
            {
                cents -= Withdraw(account, cents);
                var next = NewFund(account);
                if (next != null) cents -= Withdraw(next, cents);
            }
            account.personal -= cents;
            return true;
        }

        private static long Withdraw(Account fund, long cents)
        {
            long payment = Math.Min(cents, fund.originFund);
            fund.originFund -= payment;
            return payment;
        }

        private static string Money(long cents) => $"{cents / 100},{cents % 100:00}";

        public string Describe(int id)
        {
            if (!accounts.TryGetValue(id, out var account) || account.dead) return "";
            string label = account.minor ? "Accantonato" : "Borsellino";
            string text = $"{label} {Money(account.personal)} dracme";
            if (account.Open) text += $" · Fondo d'origine {Money(account.originFund)}";
            var next = NewFund(account);
            if (next != null) text += $" · Fondo familiare {Money(next.originFund)}";
            return text + $" · Ultima quota {Money(account.lastContribution)}";
        }

        public string ExportJson() =>
            JsonUtility.ToJson(new Register { accounts = new List<Account>(accounts.Values) });

        public static bool IsValid(string json) => new VillageHouseholds().TryRestore(json);

        public bool TryRestore(string json)
        {
            var restored = new Dictionary<int, Account>();
            long total = 0;
            if (!string.IsNullOrEmpty(json))
            {
                Register saved;
                try { saved = JsonUtility.FromJson<Register>(json); }
                catch (ArgumentException) { return false; }
                if (saved?.accounts == null || JsonUtility.ToJson(saved) != json) return false;
                foreach (var a in saved.accounts)
                {
                    if (a == null || a.id <= 0 || restored.ContainsKey(a.id) || a.childId < 0 ||
                        (a.minor && (a.retired || a.childId != 0)) || (a.dead && a.personal != 0) ||
                        a.personal < 0 || a.originFund < 0 || a.lastContribution < 0 ||
                        a.personal > long.MaxValue - total || a.originFund > long.MaxValue - total - a.personal)
                        return false;
                    total += a.personal + a.originFund;
                    restored.Add(a.id, a);
                }

                var verified = new HashSet<int>();
                var path = new HashSet<int>();
                foreach (var a in restored.Values)
                {
                    if (a.childId == 0) continue;
                    if (!restored.TryGetValue(a.childId, out var child)) return false;
                    if (!a.dead) child.AddParent(a);
                    path.Clear();
                    for (var current = a; current.childId != 0 && !verified.Contains(current.id);)
                    {
                        if (!path.Add(current.id) || !restored.TryGetValue(current.childId, out current))
                            return false;
                    }
                    verified.UnionWith(path);
                }
                foreach (var a in restored.Values)
                    if (a.livingParents > 2 || (!a.Open && a.originFund != 0)) return false;
            }
            accounts = restored;
            TotalCents = total;
            return true;
        }
    }
}
