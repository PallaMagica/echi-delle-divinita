using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        private static readonly Color GroundColor = Hex("63905A");
        private static readonly Color Green = Hex("3C654C");
        private static readonly Color Wood = Hex("704B39");
        private static readonly Color Clay = Hex("D38358");
        private static readonly Color Gold = Hex("F2C65D");
        private static Sprite square;
        private static readonly Vector2[] ForestOffsets =
        {
            new Vector2(-4.45f, 2.55f), new Vector2(-3.55f, 2.85f), new Vector2(-2.65f, 2.45f),
            new Vector2(-4.8f, 1.55f), new Vector2(-3.85f, 1.75f), new Vector2(-2.9f, 1.45f),
            new Vector2(-4.55f, -1.45f), new Vector2(-3.6f, -1.95f), new Vector2(-2.65f, -1.5f),
            new Vector2(-4.85f, -2.55f), new Vector2(-3.75f, -2.85f), new Vector2(-2.75f, -2.45f)
        };
        private PrototypeUI ui;
        private ResourceLedger ledger;
        private VillagePopulation population;
        private VillageJobCoordinator coordinator;
        private WorkerController[] workers;
        private ConstructionSite construction;
        private Vector2 villageCenter;
        private bool preserveExistingTerrain;
        private InfiniteBiomeWorld biomeWorld;

        private static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value, out c); return c; }

        private void Awake()
        {
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Gameplay Camera");
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 6f;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.backgroundColor = Hex("A08A72");
            }
            biomeWorld = FindFirstObjectByType<InfiniteBiomeWorld>();
            villageCenter = Camera.main == null ? Vector2.zero : Camera.main.transform.position;
            if (biomeWorld != null && biomeWorld.TryFindVillageStart(villageCenter, out var startingClearing))
            {
                villageCenter = startingClearing;
                var cameraPosition = Camera.main.transform.position;
                Camera.main.transform.position = new Vector3(villageCenter.x, villageCenter.y, cameraPosition.z);
            }
            preserveExistingTerrain = biomeWorld != null;
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            if (!preserveExistingTerrain)
            {
                Make("Terrain", villageCenter, new Vector2(18, 11), GroundColor, -5);
                Make("Clearing", At(new Vector2(-.2f, -.1f)), new Vector2(12, 7), Hex("A7B96A"), -4);
            }

            ledger = gameObject.AddComponent<ResourceLedger>();
            population = gameObject.AddComponent<VillagePopulation>();
            population.Initialize(5, 5);
            var storageObject = new GameObject("Storage");
            storageObject.transform.position = At(new Vector2(3.1f, -1.6f));
            storageObject.AddComponent<SpriteRenderer>().sprite = square;
            var storageRenderer = storageObject.GetComponent<SpriteRenderer>();
            storageRenderer.color = Wood;
            storageRenderer.sortingOrder = 30;
            storageObject.transform.localScale = new Vector3(1.3f, .8f, 1);
            var storage = storageObject.AddComponent<Storage>();
            storage.Initialize(ledger);

            // The biome world owns its trees and their chunk lifetime. The isolated
            // prototype scene keeps its small stand of trees as a fallback.
            var trees = biomeWorld == null ? CreateForest() : System.Array.Empty<TreeResource>();

            coordinator = gameObject.AddComponent<VillageJobCoordinator>();
            coordinator.Initialize(trees, storage, null);
            if (biomeWorld != null)
            {
                biomeWorld.TreeSpawned += OnWorldTreeSpawned;
                biomeWorld.TreeRemoved += OnWorldTreeRemoved;
                foreach (var tree in biomeWorld.HarvestableTrees) coordinator.RegisterTree(tree);
            }

            workers = new WorkerController[5];
            for (var i = 0; i < workers.Length; i++)
            {
                var angle = i * (Mathf.PI * 2f / workers.Length);
                var start = At(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .65f + new Vector2(0, -1.6f));
                var villagerObject = new GameObject("Abitante " + (i + 1));
                villagerObject.transform.position = start;
                var renderer = villagerObject.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = i % 2 == 0 ? Gold : Hex("E2BE88");
                renderer.sortingOrder = 35;
                villagerObject.transform.localScale = new Vector3(.35f, .55f, 1);
                workers[i] = villagerObject.AddComponent<WorkerController>();
                workers[i].Initialize(coordinator, storage, construction);
                coordinator.RegisterWorker(workers[i]);
            }

            ui = gameObject.AddComponent<PrototypeUI>();
            ui.Initialize(workers, ledger, null, trees, coordinator);
            ui.SetPopulation(population);
        }

        /// <summary>Creates the first house site after the player chooses it in the construction menu.</summary>
        public bool TryStartHouseConstruction()
        {
            if (construction != null || ledger == null || coordinator == null ||
                ledger.StoredWood < ConstructionSite.WoodCost || coordinator.Builders < 1) return false;

            var siteObject = new GameObject("House Construction Site");
            siteObject.transform.position = At(new Vector2(4, 1.6f));
            var siteVisual = siteObject.AddComponent<SpriteRenderer>();
            siteVisual.sprite = square;
            siteVisual.color = Clay;
            siteVisual.sortingOrder = 30;
            siteObject.transform.localScale = new Vector3(2, 1.5f, 1);
            construction = siteObject.AddComponent<ConstructionSite>();
            construction.Initialize(ledger, siteVisual, population);
            construction.Completed += OnHouseCompleted;
            coordinator.SetConstruction(construction);
            for (var i = 0; i < workers.Length; i++)
                if (workers[i] != null) workers[i].SetConstructionSite(construction);
            if (ui != null) ui.SetConstructionSite(construction);
            return true;
        }

        private void OnHouseCompleted()
        {
            // A finished house turns stored materials into room for newcomers.
            population.AddHousingAndResidents(3, 2);
        }

        public ResourceLedger Resources { get { return ledger; } }
        public VillagePopulation Population { get { return population; } }
        public ConstructionSite HouseConstruction { get { return construction; } }

        private void OnWorldTreeSpawned(TreeResource tree)
        {
            if (coordinator != null) coordinator.RegisterTree(tree);
        }

        private void OnWorldTreeRemoved(TreeResource tree)
        {
            if (coordinator != null) coordinator.UnregisterTree(tree);
        }

        private Vector2 At(Vector2 localOffset)
        {
            return villageCenter + localOffset;
        }

        private TreeResource[] CreateForest()
        {
            var trees = new TreeResource[ForestOffsets.Length];
            for (var i = 0; i < ForestOffsets.Length; i++)
            {
                // The uneven layout makes two resource groves with natural clearings for the village.
                trees[i] = CreateTree("Albero " + (i + 1), At(ForestOffsets[i]), i % 3 * .45f);
            }
            return trees;
        }

        private TreeResource CreateTree(string title, Vector2 position, float regrowDelay)
        {
            var root = new GameObject(title); root.transform.position = position;
            var trunk = Make(title + " - Tronco", position + new Vector2(0, -.2f), new Vector2(.25f, .7f), Wood, 30);
            var canopy = Make(title + " - Chioma", position + new Vector2(0, .35f), new Vector2(1.15f, 1.05f), Green, 31);
            trunk.transform.SetParent(root.transform, true);
            canopy.transform.SetParent(root.transform, true);
            var resource = root.AddComponent<TreeResource>(); resource.Initialize(4, 2f + regrowDelay);
            resource.SetVisual(canopy.GetComponent<SpriteRenderer>());
            return resource;
        }

        private GameObject Make(string title, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(title); go.transform.position = position; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order; return go;
        }
        private void OnDestroy()
        {
            if (biomeWorld != null)
            {
                biomeWorld.TreeSpawned -= OnWorldTreeSpawned;
                biomeWorld.TreeRemoved -= OnWorldTreeRemoved;
            }
            if (square != null) Destroy(square);
        }
    }
}

