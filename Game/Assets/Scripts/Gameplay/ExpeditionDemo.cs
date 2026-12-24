using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    [RequireComponent(typeof(PrototypeBootstrap))]
    public sealed class ExpeditionDemo : MonoBehaviour
    {
        // Seed 1234. Each site is on free land within sight of the first eastbound journey.
        private static readonly (Vector3Int cell, SiteKind kind)[] Route =
        {
            (new(50, 19, 0), SiteKind.Copper), (new(54, 13, 0), SiteKind.Iron),
            (new(59, 21, 0), SiteKind.Ruins), (new(64, 15, 0), SiteKind.Temple),
            (new(74, 16, 0), SiteKind.Monument)
        };

        private PrototypeBootstrap village;
        private WorldCameraController cameraController;
        private bool follow, ready, firstTrip;
        private int nextSite;

        private IEnumerator Start()
        {
            village = GetComponent<PrototypeBootstrap>();
            cameraController = Camera.main.GetComponent<WorldCameraController>();
            var map = village.Exploration;
            map.Sites.PreviewRoute = Route;
            yield return null; // Let the terrain restore a saved expedition first.
            if (!village.VillageStarted)
            {
                if (!map.ChooseRegion(cameraController.transform.position)) yield break;
                while (map.Checking) yield return null;
                if (!map.Arrived || !village.TryFoundVillage(map.Arrival))
                {
                    Debug.LogError("La radura della scena Spedizioni non è disponibile.");
                    yield break;
                }
                GetComponent<VillageTutorial>().Skip();
                var setup = new VillageSnapshot();
                village.Development.Capture(setup);
                setup.era = 2;
                setup.tools = setup.masonry = true;
                village.Research.Restore(setup);
                village.Development.Restore(setup);
                village.Population.SetArrivalsAllowed(false);
                village.Resources.TryDeposit(village.Resources.FreeWoodSpace);
                village.Resources.DepositStone(village.Resources.FreeStoneSpace);
                village.Resources.DepositFood(village.Resources.FreeFoodSpace);
                village.Jobs.TrySetAssignments(0, 0, 0, 0, 0, 0);
                map.Expedition.SetDirection(ScoutDirection.East);
                map.Expedition.Assign(true);
                Time.timeScale = 1;
            }
            village.Reports.MarkDebug("expedition_demo");
            GetComponent<PrototypeUI>().CloseOperation();
            follow = map.Expedition.Traveller != null || village.Jobs.Staffed(Trade.Explorer);
            firstTrip = map.Expedition.Completed == 0;
            ready = true;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            var trip = village.Exploration.Expedition;
            if (firstTrip && trip.Completed > 0 && trip.Traveller == null)
            {
                firstTrip = false;
                trip.Assign(false);
                follow = false;
            }
            if (!follow) return;
            var keys = Keyboard.current;
            if (cameraController.IsMapView || Mouse.current != null && Mouse.current.scroll.ReadValue().y != 0 ||
                keys != null && (keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed ||
                keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed || keys.upArrowKey.isPressed || keys.downArrowKey.isPressed))
                follow = false;
            else if (trip.Traveller != null)
                cameraController.FocusVillage(trip.Traveller.transform.position);
        }

        private void OnGUI()
        {
            if (!ready || GetComponent<DebugToolsUI>().IsOpen || GetComponent<PrototypeUI>().IsResearchOpen) return;
            var map = village.Exploration;
            var trip = map.Expedition;
            float width = Mathf.Min(Screen.width - 20, 430 * VillageUILayout.Scale);
            var rect = new Rect((Screen.width - width) / 2, VillageUILayout.Top + 8, width, 48 * VillageUILayout.Scale);
            VillageUITheme.Ensure();
            bool travelling = trip.Traveller != null || village.Jobs.Staffed(Trade.Explorer);
            string action = travelling ? (follow ? "Visuale libera" : "Segui esploratore") :
                map.DiscoveryCount > 0 ? "Mostra luogo" : "Parti verso est";
            if (!GUI.Button(rect, $"Scoperte {map.DiscoveryCount}/{Route.Length}  ·  {action}", VillageUITheme.ScreenButton)) return;
            if (travelling)
            {
                follow = !follow;
                if (follow && trip.Traveller != null) cameraController.FocusVillage(trip.Traveller.transform.position);
            }
            else if (map.DiscoveryCount > 0)
            {
                for (int i = 0; i < Route.Length; i++)
                {
                    var cell = Route[nextSite].cell;
                    nextSite = (nextSite + 1) % Route.Length;
                    if (!map.Sites.Contains(cell)) continue;
                    cameraController.FocusVillage((Vector2)(Vector2Int)cell + Vector2.one * .5f);
                    break;
                }
            }
            else
            {
                trip.SetDirection(ScoutDirection.East);
                follow = trip.Assign(true);
            }
        }
    }
}
