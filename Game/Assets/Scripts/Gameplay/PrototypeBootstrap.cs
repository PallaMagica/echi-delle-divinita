using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        private static readonly Color GroundColor = Hex("63905A");
        private static readonly Color Deep = Hex("282536");
        private static readonly Color Green = Hex("3C654C");
        private static readonly Color Wood = Hex("704B39");
        private static readonly Color Clay = Hex("D38358");
        private static readonly Color Gold = Hex("F2C65D");
        private static Sprite square;
        private PrototypeUI ui;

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
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            Make("Terrain", Vector2.zero, new Vector2(18, 11), GroundColor, -5);
            Make("Clearing", new Vector2(-.2f, -.1f), new Vector2(12, 7), Hex("A7B96A"), -4);

            var ledger = gameObject.AddComponent<ResourceLedger>();
            var storageObject = new GameObject("Storage");
            storageObject.transform.position = new Vector2(3.1f, -1.6f);
            storageObject.AddComponent<SpriteRenderer>().sprite = square;
            storageObject.GetComponent<SpriteRenderer>().color = Wood;
            storageObject.transform.localScale = new Vector3(1.3f, .8f, 1);
            var storage = storageObject.AddComponent<Storage>();
            storage.Initialize(ledger);
            Label("DEPOSITO", new Vector2(3.1f, -2.25f));

            var siteObject = new GameObject("House Construction Site");
            siteObject.transform.position = new Vector2(4, 1.6f);
            var siteVisual = siteObject.AddComponent<SpriteRenderer>(); siteVisual.sprite = square; siteVisual.color = Clay;
            siteObject.transform.localScale = new Vector3(2, 1.5f, 1);
            var construction = siteObject.AddComponent<ConstructionSite>();
            construction.Initialize(ledger, siteVisual);
            Label("CANTIERE / CASA", new Vector2(4, .55f));

            var trees = new TreeResource[2];
            trees[0] = CreateTree("Albero 1", new Vector2(-4, 1.8f), 0f);
            trees[1] = CreateTree("Albero 2", new Vector2(-4, -2f), 2f);

            var coordinator = gameObject.AddComponent<VillageJobCoordinator>();
            coordinator.Initialize(trees, storage, construction);

            var workers = new WorkerController[5];
            for (var i = 0; i < workers.Length; i++)
            {
                var angle = i * (Mathf.PI * 2f / workers.Length);
                var start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .65f + new Vector2(0, -1.6f);
                var villagerObject = new GameObject("Abitante " + (i + 1));
                villagerObject.transform.position = start;
                var renderer = villagerObject.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = i % 2 == 0 ? Gold : Hex("E2BE88");
                renderer.sortingOrder = 3;
                villagerObject.transform.localScale = new Vector3(.35f, .55f, 1);
                workers[i] = villagerObject.AddComponent<WorkerController>();
                workers[i].Initialize(coordinator, storage, construction);
                coordinator.RegisterWorker(workers[i]);
                Label("ABITANTE " + (i + 1), start + new Vector2(0, -.42f));
            }

            ui = gameObject.AddComponent<PrototypeUI>();
            ui.Initialize(workers, ledger, construction, trees, coordinator);
        }

        private TreeResource CreateTree(string title, Vector2 position, float regrowDelay)
        {
            var root = new GameObject(title); root.transform.position = position;
            Make(title + " - Tronco", position + new Vector2(0, -.2f), new Vector2(.25f, .7f), Wood, 0);
            var canopy = Make(title + " - Chioma", position + new Vector2(0, .35f), new Vector2(1.15f, 1.05f), Green, 1);
            var resource = root.AddComponent<TreeResource>(); resource.Initialize(4, 2f + regrowDelay);
            resource.SetVisual(canopy.GetComponent<SpriteRenderer>());
            Label("LEGNO", position + new Vector2(0, -.75f));
            return resource;
        }

        private GameObject Make(string title, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(title); go.transform.position = position; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order; return go;
        }
        private void Label(string text, Vector2 position)
        {
            var go = new GameObject(text + " label"); go.transform.position = position;
            var mesh = go.AddComponent<TextMesh>(); mesh.text = text; mesh.fontSize = 32; mesh.characterSize = .09f; mesh.anchor = TextAnchor.MiddleCenter; mesh.color = Deep;
            var renderer = go.GetComponent<MeshRenderer>(); renderer.sortingOrder = 10;
        }
        private void OnDestroy() { if (square != null) Destroy(square); }
    }
}

