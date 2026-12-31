using UnityEngine;
using UnityEngine.InputSystem;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private FortKind? planning;
        private Fortifications.Section inspectedFort;
        private bool demolish, previewFort;
        private string fortNotice;
        private Vector3Int fortCursor;
        private Rect FortPanel
        {
            get
            {
                float s = VillageUILayout.Scale, width = Mathf.Min(Screen.width - 16, 480 * s);
                return new Rect(Screen.width - width - 8, VillageUILayout.Top + 8, width, 204 * s);
            }
        }

        private void DrawFortCard(FortKind kind)
        {
            int k = (int)kind;
            if (village.Development.Era < 2)
            {
                menu.Footer(Fortifications.Names[k], "Disponibile dalla seconda era.");
                return;
            }
            string detail = kind switch
            {
                FortKind.Gate => "Passano solo gli abitanti.",
                FortKind.Wall => "Blocca il passaggio a tutti.",
                _ => "Schiera entro 2 celle. Tiro fino a 6."
            };
            menu.Footer(Fortifications.Names[k],
                $"Legno {Fortifications.Wood[k]} · Pietra {Fortifications.Stone[k]} · {detail}");
            if (menu.Action("Posa sulla mappa"))
            {
                planning = kind;
                inspectedFort = null;
                fortNotice = null;
                previewFort = false;
                village.Development.ClearSelection();
                tutorial?.Collapse();
                CloseOperation();
                GUIUtility.ExitGUI();
            }
        }

        private bool HandleFortInput(Vector3 world, bool overUI)
        {
            previewFort = false;
            if (!planning.HasValue || operationOpen || Visiting || DebugOpen) return false;
            var mouse = Mouse.current;
            if (mouse.rightButton.wasPressedThisFrame) { planning = null; return true; }
            if (overUI) return true;
            fortCursor = village.Terrain.GroundTilemap.WorldToCell(world);
            previewFort = true;
            if (!mouse.leftButton.wasPressedThisFrame) return true;
            inspectedFort = village.Forts.At(fortCursor);
            demolish = false;
            fortNotice = null;
            if (inspectedFort != null) return true;
            if (!village.Forts.Order(fortCursor, planning.Value))
                fortNotice = "Controlla scorte, distanza e accesso al sito.";
            else fortNotice = coordinator.Builders > 0 ? "Cantiere autorizzato." : "Assegna un costruttore in Lavori.";
            return true;
        }

        private void DrawFortOrders()
        {
            if (!planning.HasValue || operationOpen || Camera.main == null ||
                Camera.main.GetComponent<WorldCameraController>()?.IsMapView == true) return;
            Rect panel = FortPanel;
            float s = VillageUILayout.Scale, width = panel.width - 24 * s;
            Rect Row(float y, float x = 0, float w = 1) => new(panel.x + 12 * s + width * x,
                panel.y + y * s, width * w, 36 * s);
            if (previewFort && Event.current.type == EventType.Repaint)
            {
                var camera = Camera.main;
                var point = camera.WorldToScreenPoint(village.Terrain.GroundTilemap.GetCellCenterWorld(fortCursor));
                float size = Screen.height / (2 * camera.orthographicSize);
                Color color = village.Forts.At(fortCursor) != null ? Gold :
                    village.Forts.CanPlace(fortCursor, planning.Value) ? Success : Warning;
                color.a = .6f;
                Fill(new Rect(point.x - size / 2, Screen.height - point.y - size / 2, size, size), color);
            }
            DrawPanel(panel);
            GUI.Label(Row(5), "Fortificazioni", Title);
            if (GUI.Button(Row(5, .9f, .1f), "×", ScreenQuietButton)) planning = null;
            for (int i = 0; i < 3; i++)
                if (GUI.Button(Row(46, i * .34f, .32f), Fortifications.Names[i],
                    planning == (FortKind)i ? ScreenButton : ScreenQuietButton))
                {
                    planning = (FortKind)i;
                    inspectedFort = null;
                    fortNotice = null;
                }
            if (!planning.HasValue) return;
            if (inspectedFort == null)
            {
                int k = (int)planning.Value;
                GUI.Label(Row(86), $"Costo · legno {Fortifications.Wood[k]} · pietra {Fortifications.Stone[k]}", Body);
                GUI.Label(Row(122), fortNotice ?? "Clic sul terreno o su una difesa.", Body);
                GUI.Label(Row(158), "Entro 24 celle · Esc o clic destro per uscire", Muted);
                return;
            }
            var item = inspectedFort;
            GUI.Label(Row(85), $"{Fortifications.Names[(int)item.kind]} · {item.Status}", Body);
            if (item.work <= 0 && item.health < item.Capacity &&
                GUI.Button(Row(124, 0, .51f), "Ripara · 1 legno, 1 pietra", ScreenButton))
                fortNotice = village.Forts.Repair(item.cell) ? "Riparazione ordinata." : "Scorte insufficienti.";
            if (GUI.Button(Row(124, .53f, .47f), demolish ? "Conferma rimozione" : "Demolisci", ScreenQuietButton))
            {
                if (demolish) { village.Forts.Remove(item.cell); inspectedFort = null; }
                else demolish = true;
            }
            GUI.Label(Row(161), demolish ? "I materiali non saranno restituiti." : fortNotice ?? "Scegli un altro tratto per continuare.", Muted);
        }
    }
}
