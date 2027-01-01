using System;
using UnityEngine;

namespace Echi.Gameplay
{
    // Save logical state only. Scene references, routes and claims are rebuilt on load.
    [Serializable]
    internal sealed class VillageSnapshot
    {
        public int version = 2;
        public string treasury, caravans;
        public VillageCommerce.Contact[] contacts;
        public ForeignRaid.Column raid;
        public Fortifications.Section[] forts;
        public string households, payroll, market, crafts, shopping, health, hygiene, dispensary;
        public bool wagesActive, marketOpenedToday;
        public int exportedBread, breadReserve, marketReserveSeconds;
        public float serviceSeconds;
        public int woodSold, stoneBought;
        [NonSerialized] public bool fromBackup;
        public int seed;
        public int terrainVersion;
        public VillageRoads.Segment[] roads;
        public Vector2Int[] explored;
        public ExpeditionState expedition;
        public ExpeditionSite[] discoveries;
        public double elapsedDaysSeconds;
        public double familyProgress;
        public int deaths;
        public string[] memorial;
        public Vector2 center;
        public int wood, woodCapacity, stone, copper, iron, charcoal, copperIngots, ironIngots, food, foodCapacity;
        public int deposited, consumed, pebbles, extracted, foodDelivered, grainDelivered;
        public int grainStock, spoiled;
        public int[] foodLimits;
        public double[] shelfLife;
        public int berries, mushrooms, bread, eggs;
        public ForgeState forge;
        public ProductionState production;
        public bool tracksBreadProduction, breadProduced;
        public int capacity, pending;
        public FoodPolicy foodPolicy;
        public MilitaryAlert alert;
        public double[] recentMeals;
        public int nextFood;
        public double foodProgress, arrivals, recovery;
        public bool allowArrivals, tools, masonry, skipped, dismissed, autoPause;
        public TutorialStage tutorial;
        public int beforeTools, lumberjacks, builders, gatherers, miners, farmers, researchers;
        public int era, reserve, nextField;
        public bool upgradeFirst, campaignPaused, agriculture, paid, researchPaused;
        public float researchWork;
        public int[] campaign;
        public Steward mandate;
        public PetitionOutcome[] petitions;
        public bool requireArrivalReserve;
        public bool hasMorale, moraleWarning;
        public double trust, unrest;
        public Resident[] residents;
        public Site[] sites;
        public Plot[] fields;
        public Vector2Int[] cleared, felled;
        public Stock[] trees, stones, plants;

        [Serializable] internal sealed class Steward
        {
            public bool nominated, paused, prudent, food, wood, building, stone, farming;
            public StewardProfile profile;
            public float decisionDelay;
            public int limit, target;
        }

        [Serializable] internal sealed class Resident
        {
            public Ore ore;
            public string citizenName;
            public bool hasAge;
            public double birthTime;
            public int parentA, parentB, workOrder;
            public string parents, partner, child;
            public int identity;
            public ToolMetal spear, sword, cuirass;
            public bool bow, horse, regrouping;
            public CavalryRun charge;
            public int arrows;
            public float drillSeconds, wounds, attackDelay, melee, fatigue;
            public bool needsSleep;
            public bool retired;
            public int houseNumber;
            public bool resting, sleepingInside, inBarracks;
            public Vector2 position;
            public int wood, food, stone, grain;
            public Freight freight;
            public int parcels;
            public StoneSourceKind kind;
            public string source;
            public string heldFood;
        }

        [Serializable] internal sealed class Site
        {
            public Vector3 position;
            public Vector2 offset;
            public VillageBuilding kind;
            public ConstructionState state;
            public bool stone, upgrading;
            public float progress;
            public Vector3Int[] footprint, road, obstacles, decorations;
        }

        [Serializable] internal sealed class Plot
        {
            public string name;
            public Vector2 position;
            public Vector3Int[] cells;
            public int width, height, workers, stock;
            public float progress;
            public bool first;
            public CropStage stage;
        }

        [Serializable] internal struct Stock
        {
            public Vector3Int cell;
            public int amount, capacity;
            public float timer;
            public bool regrows;
            public StoneSourceKind kind;
            public string tile;
        }
    }
}
