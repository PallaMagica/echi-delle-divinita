using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>One-shot visual cues independent of tutorial progress and the chronicle.</summary>
    public sealed class VillageCelebrations : MonoBehaviour
    {
        private enum Milestone { None, Tools, Masonry, StoneHouse, Era, Agriculture, Harvest, City }
        private static readonly string[] Titles = {
            "", "Utensili primitivi", "Muratura", "Prima casa di pietra",
            "Seconda era · Era del villaggio", "Agricoltura", "Primo raccolto al deposito", "Terza era · Era della città"
        };

        private PrototypeBootstrap village;
        private PrototypeUI hud;
        private Camera view;
        private readonly Queue<Milestone> pending = new Queue<Milestone>();
        private Milestone reached, current;
        private float age;
        private Vector2 origin;
        private bool EraChange => current == Milestone.Era || current == Milestone.City;
        private bool Major => EraChange || current == Milestone.Harvest;
        private float Duration => Major ? 3.6f : 2.6f;

        internal void Initialize(PrototypeBootstrap owner)
        {
            village = owner;
            hud = owner.GetComponent<PrototypeUI>();
            ResetProgress();
        }

        internal void ResetProgress()
        {
            pending.Clear();
            current = Milestone.None;
            reached = Progress();
        }

        // These unlocks form a prerequisite chain. If the first stone house
        // also starts the second era, give the era the spotlight.
        private Milestone Progress()
        {
            var dev = village.Development;
            if (dev.Era >= 3) return Milestone.City;
            if (village.Resources.TotalGrainDeposited > 0) return Milestone.Harvest;
            if (dev.AgricultureUnlocked) return Milestone.Agriculture;
            if (dev.Era >= 2) return Milestone.Era;
            if (!village.Research.PrimitiveToolsUnlocked) return Milestone.None;
            if (!village.Research.StoneHousesUnlocked) return Milestone.Tools;
            return dev.StoneHouseCount > 0 ? Milestone.StoneHouse : Milestone.Masonry;
        }

        private void LateUpdate()
        {
            if (reached != Milestone.City)
            {
                var next = Progress();
                if (next > reached)
                {
                    reached = next;
                    pending.Enqueue(next);
                }
            }
            view = null;
            if (current == Milestone.None && pending.Count == 0) return;
            if (hud.IsResearchOpen || village.Development.PlacingField || GetComponent<DebugToolsUI>()?.IsOpen == true) return;
            var cam = Camera.main;
            if (cam == null || (cam.TryGetComponent<WorldCameraController>(out var controller) && controller.IsMapView)) return;

            view = cam;
            age += Time.unscaledDeltaTime;
            if (age >= Duration) current = Milestone.None;
            if (current != Milestone.None || pending.Count == 0) return;
            current = pending.Dequeue();
            age = 0;
            origin = village.Jobs.SharedStorage.transform.position;
            if (EraChange) origin = village.VillageCenter;
            if (current == Milestone.Agriculture && village.Development.ResearchHall != null)
                origin = village.Development.ResearchHall.transform.position;
            if (Major) VillageReactions.Nearby(village, origin, Gesture.Cheer,
                EraChange ? 5 : 2, EraChange ? 7f : 4f);
            if (current == Milestone.StoneHouse)
                foreach (var house in village.Houses)
                    if (house != null && house.IsStone) { origin = house.transform.position; break; }
        }

        private void OnGUI()
        {
            if (current == Milestone.None || view == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = 50; // Above the sky, beneath interactive panels.
            var accent = current == Milestone.Agriculture ? VillageUITheme.Success : VillageUITheme.Gold;
            var screen = view.WorldToScreenPoint(origin);
            if (screen.z > 0 && age < 2f)
                DrawSpray(new Vector2(screen.x, Screen.height - screen.y),
                    Screen.height / (32f * view.orthographicSize), accent);
            DrawBanner(accent);
        }

        private void DrawSpray(Vector2 center, float pixel, Color accent)
        {
            // Stagger the pairs so the fan opens from the middle outward.
            int pairs = Major ? 10 : 6;
            for (int i = 0; i < pairs; i++)
            {
                float t = (age - i * .055f) / 1.4f;
                if (t <= 0 || t >= 1) continue;
                float spread = (i + 1) * 2.6f * (1 - (1 - t) * (1 - t));
                float rise = 8 + (Major ? 36 : 26) * t * (2 - t) - 12 * t * t + (i % 3) * 2;
                var color = i % 3 == 0 ? VillageUITheme.Text : accent;
                color.a = Mathf.Sin(t * Mathf.PI);
                for (int side = -1; side <= 1; side += 2)
                {
                    var x = center.x + side * Mathf.Round(spread) * pixel;
                    var y = center.y - Mathf.Round(rise) * pixel;
                    VillageUITheme.Fill(new Rect(x, y, pixel, 2 * pixel), color);
                    if (i % 3 == 0 && t > .3f && t < .65f)
                        VillageUITheme.Fill(new Rect(x - pixel, y, 3 * pixel, pixel), color);
                }
            }
        }

        private void DrawBanner(Color accent)
        {
            float s = VillageUILayout.Scale;
            float enter = Mathf.SmoothStep(0, 1, age / .32f);
            float alpha = enter * Mathf.SmoothStep(0, 1, (Duration - age) / .45f);
            float width = 430 * s;
            float y = VillageUILayout.Top + 16 * s;
            float x = (Screen.width - width) / 2;
            if (VillageUILayout.Compact)
            {
                x = Mathf.Max(x, VillageUILayout.Chronicle.xMax + 8 * s);
                width = Mathf.Min(width, Screen.width - x - 10 * s);
                y = VillageUILayout.Chronicle.y;
            }
            if (width < 310 * s) return;
            var rect = new Rect(x, y - (1 - enter) * 10 * s, width, 50 * s);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            VillageUITheme.Ensure();
            VillageUITheme.Panel.Draw(rect, GUIContent.none, false, false, false, false);
            GUI.Label(rect, Titles[(int)current], VillageUITheme.Number);
            GUI.color = old;

            accent.a = alpha;
            float length = (width / 2 - 16 * s) * Mathf.SmoothStep(0, 1, age / .58f);
            VillageUITheme.Fill(new Rect(rect.center.x - length, rect.yMax - 4 * s, length * 2, 2 * s), accent);

            if (!Major || width < 380 * s) return;
            DrawWheat(rect, accent, alpha);
        }

        private void DrawWheat(Rect rect, Color accent, float alpha)
        {
            float s = VillageUILayout.Scale;
            float width = rect.width;
            // A pair of ears of wheat unfolds from the ends of the gold rule.
            float unit = 2 * s;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = rect.center.x + side * (width / 2 - 30 * s);
                float y = rect.center.y + 7 * unit;
                for (int i = 0; i < 5; i++)
                {
                    float growth = Mathf.SmoothStep(0, 1, (age - .42f - .07f * i) / .16f);
                    if (growth <= 0) break;
                    accent.a = alpha * growth;
                    y -= 3 * unit;
                    VillageUITheme.Fill(new Rect(x, y, unit, 3 * unit), accent);
                    for (int leaf = -1; leaf <= 1; leaf += 2)
                    {
                        VillageUITheme.Fill(new Rect(x + leaf * unit, y, unit, unit), accent);
                        VillageUITheme.Fill(new Rect(x + (leaf > 0 ? 2 : -3) * unit, y - 2 * unit, 2 * unit, 2 * unit), accent);
                    }
                }
            }
        }
    }
}
