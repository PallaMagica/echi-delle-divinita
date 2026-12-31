using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class ResourceLedger : MonoBehaviour
        {
            public event Action ResourcesDelivered;
            public event Action<string, int, int, string> Flow;
            internal void Capture(VillageSnapshot data)
            {
                data.wood = StoredWood;
                data.woodCapacity = WoodCapacity;
                data.stone = StoredStone;
                data.copper = Copper;
                data.iron = Iron;
                data.charcoal = Charcoal;
                data.copperIngots = CopperIngots;
                data.ironIngots = IronIngots;
                data.forge = Tools;
                data.food = FoodUnits;
                data.nextFood = nextFood;
                data.berries = Berries;
                data.mushrooms = Mushrooms;
                data.bread = Bread;
                data.eggs = Eggs;
                data.foodCapacity = CurrentFoodCapacity;
                data.foodLimits = (int[])foodLimits.Clone();
                data.deposited = TotalDeposited;
                data.consumed = TotalConsumed;
                data.pebbles = TotalPebblesDeposited;
                data.extracted = TotalExtractedStoneDeposited;
                data.foodDelivered = TotalFoodDeposited;
                data.grainDelivered = TotalGrainDeposited;
                data.grainStock = GrainStock;
                data.spoiled = Spoiled;
                pantry.Capture(data);
            }

            internal void Restore(VillageSnapshot data)
            {
                StoredWood = data.wood;
                WoodCapacity = data.woodCapacity;
                StoredStone = data.stone;
                Copper = data.copper;
                Iron = data.iron;
                Charcoal = data.charcoal;
                CopperIngots = data.copperIngots;
                IronIngots = data.ironIngots;
                Tools = data.forge ?? new ForgeState();
                FoodUnits = data.food;
                nextFood = data.nextFood;
                pantry.Restore(data);
                Spoiled = data.spoiled;
                NetHalfRations = 0;
                CurrentFoodCapacity = data.foodCapacity;
                for (int i = 0; i < foodLimits.Length; i++)
                    foodLimits[i] = data.foodLimits?.Length == foodLimits.Length ? data.foodLimits[i] : -1;
                TotalDeposited = data.deposited;
                TotalConsumed = data.consumed;
                TotalPebblesDeposited = data.pebbles;
                TotalExtractedStoneDeposited = data.extracted;
                TotalFoodDeposited = data.foodDelivered;
                TotalGrainDeposited = data.grainDelivered;
            }

            public int TotalPebblesDeposited { get; private set; }
            public int TotalExtractedStoneDeposited { get; private set; }
            public int Copper { get; private set; }
            public int Iron { get; private set; }
            public int Charcoal { get; private set; }
            public int CopperIngots { get; private set; }
            public int IronIngots { get; private set; }
            internal ForgeState Tools { get; private set; } = new();
            public float WorkRate(ForgedTool tool) => 1f + .25f * (int)Tools.Equipped(tool);

            public bool TryConsumeCopper(int amount, bool ingot)
            {
                if (amount <= 0) return false;
                int reserved = ingot && Tools.metal == ToolMetal.Copper ? 1 : 0;
                if ((ingot ? CopperIngots : Copper) - reserved < amount) return false;
                if (ingot) CopperIngots -= amount;
                else Copper -= amount;
                Flow?.Invoke(ingot ? "copper_ingot" : "copper", -amount, ingot ? CopperIngots : Copper, "craft");
                return true;
            }

            internal bool ForgeTools()
            {
                bool iron = Tools.metal == ToolMetal.Iron;
                if (Charcoal == 0 || (iron ? IronIngots : CopperIngots) == 0 ||
                    Tools.metal <= Tools.Equipped(Tools.order)) return false;
                switch (Tools.order)
                {
                    case ForgedTool.Axes: Tools.axes = Tools.metal; break;
                    case ForgedTool.Picks: Tools.picks = Tools.metal; break;
                    case ForgedTool.Sickles: Tools.sickles = Tools.metal; break;
                    case ForgedTool.Sword:
                    case ForgedTool.Spear:
                    case ForgedTool.Cuirass:
                        Tools.Store(Tools.order, Tools.metal);
                        break;
                    default: return false;
                }
                Charcoal--;
                if (iron) IronIngots--;
                else CopperIngots--;
                Flow?.Invoke("charcoal", -1, Charcoal, "forge");
                Flow?.Invoke(iron ? "iron_ingot" : "copper_ingot", -1, iron ? IronIngots : CopperIngots, "forge");
                return true;
            }

            internal const int CharcoalLimit = 8;
            internal bool CanBurnWood => StoredWood >= 6 && Charcoal <= CharcoalLimit - 2;

            internal bool BurnWood()
            {
                if (!CanBurnWood || !TryConsume(2, "kiln")) return false;
                Charcoal += 2;
                Flow?.Invoke("charcoal", 2, Charcoal, "kiln");
                return true;
            }

            internal bool Smelt(bool iron)
            {
                if (Charcoal < 1 || (iron ? Iron : Copper) < 2) return false;
                Charcoal--;
                if (iron) { Iron -= 2; IronIngots++; }
                else { Copper -= 2; CopperIngots++; }
                Flow?.Invoke("charcoal", -1, Charcoal, "foundry");
                Flow?.Invoke(iron ? "iron" : "copper", -2, iron ? Iron : Copper, "foundry");
                Flow?.Invoke(iron ? "iron_ingot" : "copper_ingot", 1, iron ? IronIngots : CopperIngots, "foundry");
                return true;
            }

            internal void ImportCopper(int amount)
            {
                Copper += amount;
                Flow?.Invoke("copper", amount, Copper, "trade");
            }

            internal void DeliverOre(Ore ore)
            {
                if (ore == Ore.Copper) Copper += 2;
                else if (ore == Ore.Iron) Iron += 2;
                else return;
                Flow?.Invoke(ore == Ore.Copper ? "copper" : "iron", 2, ore == Ore.Copper ? Copper : Iron, "mine");
                ResourcesDelivered?.Invoke();
            }

            public const int StoneCapacity = 30;
            public int StoredStone { get; private set; }
            public int FreeStoneSpace => StoneCapacity - StoredStone;
            public int DepositStone(int amount) => AddStone(amount, "supply");
            private int AddStone(int amount, string cause)
            {
                var deposited = Mathf.Clamp(amount, 0, FreeStoneSpace);
                StoredStone += deposited;
                if (deposited > 0) Flow?.Invoke("stone", deposited, StoredStone, cause);
                return deposited;
            }
            public bool TryConsumeStone(int amount, string cause = "discard")
            {
                if (amount <= 0 || StoredStone < amount) return false;
                StoredStone -= amount;
                Flow?.Invoke("stone", -amount, StoredStone, cause);
                return true;
            }
            // Untyped/debug supplies above change stock without claiming a gathered origin.
            public int DepositStone(int amount, StoneSourceKind kind)
            {
                var deposited = AddStone(amount, kind.ToString());
                if (deposited == 0) return 0;
                if (kind == StoneSourceKind.Pebbles) TotalPebblesDeposited += deposited;
                else if (kind == StoneSourceKind.Rock) TotalExtractedStoneDeposited += deposited;
                ResourcesDelivered?.Invoke();
                return deposited;
            }
            public const int FoodCapacity = 40;
            private readonly FoodPantry pantry = new FoodPantry();
            private int nextFood;
            public int Berries => pantry.Count(0);
            public int Mushrooms => pantry.Count(1);
            public int Eggs => pantry.Count(2);
            public int Bread => pantry.Count(3);
            public int GrainStock => pantry.Count(FoodPantry.Grain);
            public int Supplies => FoodUnits - GrainStock - Berries - Mushrooms - Bread - Eggs;
            public int Spoiled { get; private set; }
            public bool GranaryActive { get => pantry.Protected; internal set => pantry.Protected = value; }
            public int NextExpirySeconds => pantry.NextExpiry(out _, out _);
            public string ExpiryStatus
            {
                get
                {
                    int seconds = pantry.NextExpiry(out int kind, out int units);
                    return kind < 0 ? "Nessuna scorta deperibile" :
                        $"Prima scadenza · {FoodPantry.Names[kind]} ×{units} fra {seconds} s";
                }
            }
            // Return losses in half rations so odd grain batches retain their exact food value.
            internal int AdvanceStorage(double seconds)
            {
                int lostHalfRations = 0;
                pantry.Advance(seconds);
                for (int kind = 0; kind < VillagePopulation.FoodKinds; kind++)
                {
                    int lost = pantry.Expire(kind);
                    if (lost == 0) continue;
                    FoodUnits -= lost;
                    Spoiled += lost;
                    lostHalfRations += kind == FoodPantry.Grain ? lost : 2 * lost;
                    Flow?.Invoke("food", -lost, FoodUnits, "spoilage");
                }
                return lostHalfRations;
            }
            public int FoodUnits { get; private set; } = 15;
            public int StoredFood => MealsAfterProcessing(0);
            public int MealsAfterProcessing(int grain) => FoodUnits - GrainStock + (GrainStock - grain) / 2;
            // Deliveries minus workshop inputs, in half rations. Meals are tracked separately.
            internal int NetHalfRations { get; private set; }
            public int TotalFoodDeposited { get; private set; }
            public int TotalGrainDeposited { get; private set; }
            internal bool ProcessGrain(int amount, string cause)
            {
                if (amount <= 0 || amount > GrainStock) return false;
                pantry.Take(FoodPantry.Grain, amount);
                FoodUnits -= amount;
                NetHalfRations -= amount;
                Flow?.Invoke("food", -amount, FoodUnits, cause);
                return true;
            }
            public int CurrentFoodCapacity { get; private set; } = FoodCapacity;
            public void AddFoodCapacity(int amount) { CurrentFoodCapacity += Mathf.Max(0, amount); }
            public int FreeFoodSpace => CurrentFoodCapacity - FoodUnits;
            // Same order as FoodPantry. -1 follows future capacity upgrades, zero stops deliveries.
            private readonly int[] foodLimits = { -1, -1, -1, -1, -1 };
            internal static readonly string[] FoodSources = { "berries", "mushrooms", "eggs", "bread", "agriculture" };
            public int FoodLimit(string source)
            {
                int kind = Array.IndexOf(FoodSources, source);
                return kind < 0 ? -1 : foodLimits[kind];
            }
            public void SetFoodLimit(string source, int limit)
            {
                int kind = Array.IndexOf(FoodSources, source);
                if (kind < 0) throw new ArgumentException(nameof(source));
                foodLimits[kind] = Mathf.Clamp(limit, -1, CurrentFoodCapacity);
            }
            public int FoodSpaceFor(string source)
            {
                int kind = Array.IndexOf(FoodSources, source);
                return kind < 0 || foodLimits[kind] < 0 ? FreeFoodSpace :
                    Mathf.Clamp(foodLimits[kind] - pantry.Count(kind), 0, FreeFoodSpace);
            }
            internal int FoodCount(int kind) => pantry.Count(kind);
            public int DepositFood(int amount, string cause = "supply")
            {
                var deposited = Mathf.Clamp(amount, 0, FoodSpaceFor(cause));
                FoodUnits += deposited;
                if (deposited > 0)
                {
                    TotalFoodDeposited += deposited;
                    NetHalfRations += cause == "agriculture" ? deposited : deposited * 2;
                    if (cause == "agriculture") TotalGrainDeposited += deposited;
                    int kind = Array.IndexOf(FoodSources, cause);
                    if (kind >= 0) pantry.Deposit(kind, deposited);
                    Flow?.Invoke("food", deposited, FoodUnits, cause);
                    ResourcesDelivered?.Invoke();
                }
                return deposited;
            }
            internal void SellBread(int count)
            {
                if (count < 1 || count > Bread) throw new ArgumentOutOfRangeException(nameof(count));
                pantry.Take(3, count);
                FoodUnits -= count;
                NetHalfRations -= 2 * count;
                Flow?.Invoke("food", -count, FoodUnits, "market");
            }
            public bool ConsumeFood(int amount) => ConsumeFood(amount, null);
            internal bool ConsumeFood(int amount, double[] recentMeals, string cause = "rations")
            {
                if (amount <= 0 || StoredFood < amount) return false;
                var supplies = Supplies;
                var prepared = Mathf.Min(amount, Berries + Mushrooms + Eggs + Bread);
                // Alternate available foods even when a single source can cover every meal.
                for (var served = 0; served < prepared;)
                {
                    if (pantry.Count(nextFood) > 0)
                    {
                        pantry.Take(nextFood, 1);
                        served++;
                        if (recentMeals != null) recentMeals[nextFood] = VillagePopulation.FoodStatisticsWindowSeconds;
                    }
                    nextFood = (nextFood + 1) % 4;
                }
                var grainMeals = Mathf.Max(0, amount - prepared - supplies);
                if (grainMeals > 0 && recentMeals != null) recentMeals[4] = VillagePopulation.FoodStatisticsWindowSeconds;
                pantry.Take(FoodPantry.Grain, grainMeals * 2);
                FoodUnits -= amount + grainMeals;
                Flow?.Invoke("food", -amount - grainMeals, FoodUnits, cause);
                return true;
            }
            public const int InitialWoodCapacity = 8;
            public int StoredWood { get; private set; }
            public int WoodCapacity { get; private set; } = InitialWoodCapacity;
            internal void AddWoodCapacity(int amount) { WoodCapacity += Mathf.Max(0, amount); }
            public int FreeWoodSpace { get { return Mathf.Max(0, WoodCapacity - StoredWood); } }
            public int TotalDeposited { get; private set; }
            public int TotalConsumed { get; private set; }
            public bool TryDeposit(int amount, string cause = "delivery")
            {
                if (amount <= 0 || amount > FreeWoodSpace) return false;
                StoredWood += amount;
                TotalDeposited += amount;
                Flow?.Invoke("wood", amount, StoredWood, cause);
                ResourcesDelivered?.Invoke();
                return true;
            }
            public bool TryConsume(int amount, string cause = "construction")
            {
                if (amount <= 0 || StoredWood < amount) return false;
                StoredWood -= amount;
                TotalConsumed += amount;
                Flow?.Invoke("wood", -amount, StoredWood, cause);
                return true;
            }
        }
}
