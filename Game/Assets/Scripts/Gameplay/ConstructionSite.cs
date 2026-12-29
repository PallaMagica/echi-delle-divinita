using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Echi.Gameplay
{
    public enum VillageBuilding { House, ResearchHall, Granary, Mill, Bakery, Coop, Kiln, Foundry, Forge, Market,
        Sheepfold, Weaver, Tailor, Dairy, OliveGrove, OilPress, Vineyard, Winery, Apiary, ClayPit,
        HerbGarden, Carpenter, Pottery, SoapWorks, Perfumer, Jeweller, Infirmary, Apothecary, Well, Fountain, Latrine }

    public enum ConstructionState { NotStarted, Building, Complete }

    public sealed class ConstructionSite : MonoBehaviour
        {
            public const int WoodCost = 4;
            private const float BuildDuration = 4f;
            private ResourceLedger ledger;
            private VillagePopulation population;
            private SpriteRenderer visual;
            internal WorkshopVisual Workshop { get; private set; }
            private static Sprite[,] art;
            private Sprite completedSprite;
            private Sprite stoneHouseSprite;
            private Vector2 completedVisualOffset;
            public Vector2 VisualOffset => completedVisualOffset;
            public VillageBuilding Kind { get; private set; }
            public bool IsStone { get; private set; }
            public bool HasBaseHouse { get; private set; }
            public int Beds => IsStone ? 2 : HasBaseHouse ? 1 : 0;
            private bool upgrading;
            private int woodCost = WoodCost;
            private int stoneCost;
            internal int MissingWood => State == ConstructionState.NotStarted ? Mathf.Max(0, woodCost - ledger.StoredWood) : 0;
            internal int MissingStone => State == ConstructionState.NotStarted ? Mathf.Max(0, stoneCost - ledger.StoredStone) : 0;
            public void ConfigureBuilding(VillageBuilding kind, int wood, int stone, Sprite buildingSprite = null)
            {
                Kind = kind;
                woodCost = wood;
                stoneCost = stone;
                if (kind != VillageBuilding.House) completedSprite = buildingSprite;
                ShowConstruction();
            }
            public bool StartUpgrade(int cost, int reserve)
            {
                if (Kind != VillageBuilding.House || !IsComplete || IsStone || ledger.StoredStone - cost < reserve ||
                    !ledger.TryConsumeStone(cost, "house_upgrade")) return false;
                upgrading = true;
                progress = 0;
                builderId = 0;
                State = ConstructionState.Building;
                ShowConstruction();
                return true;
            }
            private float progress;
            private int builderId;
            private readonly List<TreeResource> preparationTrees = new List<TreeResource>();
            private readonly List<Vector3Int> preparationDecorations = new List<Vector3Int>();
            private Tilemap preparationDecorationMap;
            private Action<Vector3Int> removeDecoration;
            private int preparationOwnerId;
            private TreeResource claimedTree;
            private Vector3Int claimedDecoration;
            private bool claimedTile;
            public ConstructionState State { get; private set; }
            public bool IsComplete { get { return State == ConstructionState.Complete; } }
            public bool IsPrepared { get; private set; }
            public int BuilderId { get { return builderId; } }
            public float Progress { get { return IsComplete ? 1f : progress / BuildDuration; } }
            public event Action Completed;
            public event Action Prepared;
            public void Initialize(ResourceLedger owner, SpriteRenderer renderer, VillagePopulation villagePopulation = null,
                Sprite houseSprite = null, Vector2 visualOffset = default, Sprite stoneSprite = null)
            {
                Kind = VillageBuilding.House;
                HasBaseHouse = false;
                IsStone = false;
                upgrading = false;
                woodCost = WoodCost;
                stoneCost = 0;
                ledger = owner;
                population = villagePopulation;
                visual = renderer;
                completedSprite = houseSprite;
                stoneHouseSprite = stoneSprite;
                completedVisualOffset = visualOffset;
                progress = 0;
                builderId = 0;
                State = ConstructionState.NotStarted;
                IsPrepared = true;
                ShowConstruction();
            }

            /// <summary>Registers the objects that must be removed before the site can appear or consume wood.</summary>
            public void ConfigurePreparation(IEnumerable<TreeResource> trees, IEnumerable<Vector3Int> decorationCells,
                Tilemap decorationMap, Action<Vector3Int> decorationRemover)
            {
                preparationTrees.Clear();
                preparationDecorations.Clear();
                if (trees != null)
                    foreach (var tree in trees)
                        if (tree != null && !preparationTrees.Contains(tree)) preparationTrees.Add(tree);
                if (decorationCells != null)
                    foreach (var cell in decorationCells)
                        if (!preparationDecorations.Contains(cell)) preparationDecorations.Add(cell);
                preparationDecorationMap = decorationMap;
                removeDecoration = decorationRemover;
                preparationOwnerId = 0;
                claimedTree = null;
                claimedTile = false;
                IsPrepared = false;
                RefreshPreparation();
            }

            public bool TryClaimPreparation(int ownerId, out TreeResource tree, out Vector3Int decorationCell,
                out Vector2 approachPoint)
            {
                tree = null;
                decorationCell = default;
                approachPoint = Vector2.zero;
                if (ownerId == 0 || IsComplete || State != ConstructionState.NotStarted) return false;
                RefreshPreparation();
                if (IsPrepared || (preparationOwnerId != 0 && preparationOwnerId != ownerId)) return false;

                foreach (var candidate in preparationTrees)
                {
                    if (candidate == null || candidate.AvailableWood <= 0 || !candidate.TryReserveOne(ownerId)) continue;
                    preparationOwnerId = ownerId;
                    claimedTree = candidate;
                    claimedTile = false;
                    tree = candidate;
                    approachPoint = candidate.transform.position + Vector3.down * .7f;
                    return true;
                }

                if (preparationDecorations.Count == 0 || preparationDecorationMap == null) return false;
                preparationOwnerId = ownerId;
                claimedTree = null;
                claimedTile = true;
                claimedDecoration = preparationDecorations[0];
                decorationCell = claimedDecoration;
                approachPoint = preparationDecorationMap.GetCellCenterWorld(decorationCell) + Vector3.down * .45f;
                return true;
            }

            public bool IsPreparationClaimedBy(int ownerId)
            {
                return ownerId != 0 && preparationOwnerId == ownerId;
            }

            public bool TryClearDecoration(int ownerId, Vector3Int cell)
            {
                if (!IsPreparationClaimedBy(ownerId) || !claimedTile || claimedDecoration != cell ||
                    preparationDecorationMap == null || removeDecoration == null) return false;
                removeDecoration(cell);
                var cleared = preparationDecorationMap.GetTile(cell) == null;
                ReleasePreparation(ownerId);
                return cleared;
            }

            public void ReleasePreparation(int ownerId)
            {
                if (!IsPreparationClaimedBy(ownerId)) return;
                if (claimedTree != null) claimedTree.ReleaseReservation(ownerId);
                preparationOwnerId = 0;
                claimedTree = null;
                claimedTile = false;
                RefreshPreparation();
            }

            private void RefreshPreparation()
            {
                preparationTrees.RemoveAll(tree => tree == null || tree.Remaining <= 0);
                preparationDecorations.RemoveAll(cell => preparationDecorationMap != null &&
                    preparationDecorationMap.GetTile(cell) == null);
                if (IsPrepared || preparationTrees.Count > 0 || preparationDecorations.Count > 0) return;
                IsPrepared = true;
                Prepared?.Invoke();
            }

            public bool TryClaimBuilder(int ownerId)
            {
                if (ownerId == 0 || IsComplete || !IsPrepared || (builderId != 0 && builderId != ownerId)) return false;
                if (population != null && population.Current <= 0) return false;
                if (State == ConstructionState.NotStarted && (ledger == null || ledger.StoredWood < woodCost || ledger.StoredStone < stoneCost)) return false;
                builderId = ownerId;
                return true;
            }

            public bool IsClaimedBy(int ownerId) { return ownerId != 0 && builderId == ownerId; }

            public bool TryStart(int ownerId)
            {
                if (!IsPrepared || !IsClaimedBy(ownerId) || State != ConstructionState.NotStarted || ledger == null ||
                    ledger.StoredWood < woodCost || ledger.StoredStone < stoneCost) return false;
                if (woodCost > 0) ledger.TryConsume(woodCost);
                if (stoneCost > 0) ledger.TryConsumeStone(stoneCost, Kind.ToString());
                progress = 0;
                State = ConstructionState.Building;
                ShowConstruction();
                return true;
            }

            public bool AdvanceBuild(int ownerId, float deltaTime)
            {
                if (!IsClaimedBy(ownerId) || State != ConstructionState.Building) return false;
                progress += Mathf.Max(0, deltaTime);
                if (progress >= BuildDuration)
                {
                    State = ConstructionState.Complete;
                    if (Kind == VillageBuilding.House) HasBaseHouse = true;
                    if (upgrading) { IsStone = true; upgrading = false; }
                    builderId = 0;
                    ShowCompletedBuilding();
                    if (Application.isPlaying && visual != null && visual.enabled && completedSprite != null)
                        ConstructionDust.Play(visual);
                    if (Completed != null) Completed();
                }
                else ShowConstruction();
                return true;
            }

            internal AutomaticVillageLayout.Plan Plan { get; set; }

            internal VillageSnapshot.Site Capture(Tilemap ground)
            {
                var trees = new List<Vector3Int>();
                foreach (var tree in preparationTrees)
                    if (tree != null && tree.Remaining > 0) trees.Add(ground.WorldToCell(tree.transform.position));
                return new VillageSnapshot.Site
                {
                    position = transform.position, offset = VisualOffset, kind = Kind, state = State, stone = IsStone,
                    upgrading = upgrading, progress = progress, obstacles = trees.ToArray(),
                    decorations = preparationDecorations.ToArray(),
                    footprint = Plan == null ? new[] { ground.WorldToCell(transform.position) } :
                        new List<Vector3Int>(Plan.FootprintCells).ToArray(),
                    road = Plan == null ? Array.Empty<Vector3Int>() : new List<Vector3Int>(Plan.PathCells).ToArray()
                };
            }

            internal void Restore(VillageSnapshot.Site data)
            {
                State = data.state;
                progress = data.progress;
                upgrading = data.upgrading;
                IsStone = data.stone;
                HasBaseHouse = Kind == VillageBuilding.House && (IsComplete || upgrading);
                if (IsComplete) ShowCompletedBuilding();
                else ShowConstruction();
            }

            internal static Sprite ArtFrame(int row, int column)
            {
                if (art == null || art[0, 0] == null)
                {
                    var sheet = Resources.Load<Texture2D>("Buildings/construction");
                    art = new Sprite[11, 6];
                    for (int y = 0; y < 11; y++)
                    for (int x = 0; x < 6; x++)
                        art[y, x] = Sprite.Create(sheet, new Rect(x * 24, (10 - y) * 24, 24, 24),
                            new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
                }
                return art[row, column];
            }

            private void ShowConstruction()
            {
                if (visual == null || completedSprite == null) return;
                // Stakes before payment, then five equal phases of the actual build timer.
                int column = State == ConstructionState.NotStarted ? 0 : Mathf.Clamp(1 + (int)(Progress * 5), 1, 5);
                var frame = ArtFrame(upgrading ? 9 : Kind >= VillageBuilding.Market ? (int)VillageBuilding.Mill : (int)Kind, column);
                if (visual.sprite == frame) return;
                visual.sprite = frame;
                visual.color = Color.white;
                if (visual.transform != transform)
                {
                    visual.transform.localScale = Vector3.one;
                    visual.transform.localPosition = completedVisualOffset;
                }
            }

            private void ShowCompletedBuilding()
            {
                if (visual == null) return;

                var hasStoneArt = IsStone && stoneHouseSprite != null;
                var sprite = hasStoneArt ? stoneHouseSprite : completedSprite;
                if (sprite != null)
                {
                    visual.sprite = sprite;
                    visual.color = Color.white;
                    if (Kind < VillageBuilding.Market && VillageProduction.Job(Kind) != Trade.None && Workshop == null)
                    {
                        Workshop = visual.gameObject.AddComponent<WorkshopVisual>();
                        Workshop.Initialize(Kind);
                    }
                    if (visual.transform != transform)
                    {
                        visual.transform.localScale = Vector3.one;
                        visual.transform.localPosition = new Vector3(completedVisualOffset.x, completedVisualOffset.y, 0f);
                    }
                }
                else
                {
                    visual.color = Kind == VillageBuilding.Granary
                        ? new Color(.74f, .57f, .25f)
                        : new Color(.49f, .62f, .72f);
                }

                if (IsStone && !hasStoneArt) visual.color = new Color(.70f, .73f, .79f);
            }

            public void ReleaseBuilder(int ownerId)
            {
                if (builderId != 0 && builderId == ownerId) builderId = 0;
            }
        }
}
