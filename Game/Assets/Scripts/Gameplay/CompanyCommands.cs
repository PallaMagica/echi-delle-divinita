using UnityEngine;
using UnityEngine.InputSystem;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum Aim { None, Hold, PatrolStart, PatrolEnd }
        private MilitaryCompany selectedCompany;
        private Formation formation;
        private int turns;
        private static readonly string[] Facing = { "Nord", "Est", "Sud", "Ovest" };
        private Aim aim;
        private Vector3Int firstPoint, cursor;
        private bool preview, confirmFight;
        private string commandError;
        private static readonly string[] Formations = { "Linea", "Colonna", "Cuneo", "Quadrato", "Ordine sparso", "Muro di scudi" };

        private Rect OrdersRect
        {
            get
            {
                float s = VillageUILayout.Scale;
                float width = Mathf.Min(Screen.width - 16, 452 * s);
                return new Rect(Screen.width - width - 8, VillageUILayout.Top + 8, width, (selectedCompany?.Order == CompanyOrder.Hold ? 252 : 206) * s);
            }
        }

        internal void SelectCompany(MilitaryCompany company)
        {
            village.Development.ClearSelection();
            tutorial?.Collapse();
            CloseOperation();
            selectedCompany = company;
            formation = company.Shape;
            turns = company.Turns;
            BeginAim(Aim.None);
        }

        private void BeginAim(Aim next)
        {
            confirmFight = false;
            aim = next;
            preview = false;
            commandError = null;
        }

        private bool CancelCommand()
        {
            if (selectedCompany == null) return false;
            if (aim == Aim.None && !confirmFight) selectedCompany = null;
            BeginAim(Aim.None);
            return true;
        }

        // Called before normal world selection so a single click cannot also open an inspector.
        internal bool HandleCompanyInput(Vector2 point, Vector3 position, bool overUI)
        {
            preview = false;
            if (HandleFortInput(position, overUI)) return true;
            if (operationOpen || Visiting || DebugOpen || village.Development.PlacingField) return false;
            if (selectedCompany?.Count == 0) selectedCompany = null;
            var mouse = Mouse.current;
            if (selectedCompany != null && mouse.rightButton.wasPressedThisFrame) return CancelCommand();
            if (overUI) return true;
            if (selectedCompany != null && aim != Aim.None)
            {
                cursor = village.Terrain.GroundTilemap.WorldToCell(position);
                preview = true;
                if (!mouse.leftButton.wasPressedThisFrame) return true;
                if (!selectedCompany.CanStand(cursor, formation, turns))
                    commandError = "Scegli un’area esplorata e libera.";
                else if (aim == Aim.PatrolStart)
                {
                    firstPoint = cursor;
                    BeginAim(Aim.PatrolEnd);
                }
                else if (selectedCompany.Deploy(formation, aim == Aim.PatrolEnd ? firstPoint : cursor,
                    aim == Aim.PatrolEnd ? cursor : null, turns)) BeginAim(Aim.None);
                else commandError = "Percorso bloccato o troppo lungo. Riprova.";
                return true;
            }
            if (!mouse.leftButton.wasPressedThisFrame) return false;
            WorkerController nearest = null;
            float best = .6f * .6f;
            var companies = coordinator.Companies;
            for (int j = 0; j < companies.Count; j++)
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = companies[j].Member(i);
                    if (soldier == null || !soldier.GetComponent<SpriteRenderer>().enabled) continue;
                    var delta = (Vector2)(soldier.transform.position - position) + Vector2.up * .4f;
                    if (delta.sqrMagnitude >= best) continue;
                    nearest = soldier;
                    best = delta.sqrMagnitude;
                }
            if (nearest != null && nearest.Company != selectedCompany)
            {
                SelectCompany(nearest.Company);
                return true;
            }
            selectedCompany = null;
            return false;
        }

        private void DrawBattle()
        {
            var fight = village?.Battle;
            var raid = village?.Commerce?.Raid;
            bool siege = village?.Commerce?.SiegeActive == true;
            if ((fight?.Company == null && raid == null && !siege) || Event.current.type != EventType.Repaint || operationOpen) return;
            var camera = Camera.main;
            if (camera == null || camera.GetComponent<WorldCameraController>()?.IsMapView == true) return;
            float s = VillageUILayout.Scale;
            int width = Screen.width, height = Screen.height;
            void Bar(Vector2 position, float fraction, Color color)
            {
                var point = camera.WorldToScreenPoint(position + Vector2.up * 1.15f);
                if (point.z <= 0 || point.x < -15 * s || point.x > width + 15 * s ||
                    point.y < 0 || point.y > height + 5 * s) return;
                var rect = new Rect(point.x - 15 * s, height - point.y, 30 * s, 5 * s);
                Fill(rect, Color.black);
                Fill(new Rect(rect.x + s, rect.y + s, 28 * s * fraction, 3 * s), color);
            }
            if (siege || raid != null)
            {
                if (siege)
                    for (int id = 0; id < 3; id++)
                    {
                        if (!village.Commerce.Besieged(id)) continue;
                        var city = village.Commerce.City(id);
                        Bar(village.Commerce.CityCenter(id) + Vector2.up, (float)city.FortHealth / city.FortStrength, Warning);
                    }
                if (raid != null)
                {
                    foreach (var w in raid.Data.troops)
                    {
                        if (w.health <= 0 || w.delay > 0) continue;
                        Bar(w.position, (float)w.health / raid.Health, new Color(1, .27f, .22f));
                        var fort = w.mover.Barrier;
                        if (fort != null && fort.health > 0 && fort.art != null)
                            Bar(fort.art.transform.position + Vector3.up, (float)fort.health / fort.Capacity, Gold);
                    }
                }
                var companies = coordinator.Companies;
                for (int j = 0; j < companies.Count; j++)
                {
                    var group = companies[j];
                    if (group.Order != CompanyOrder.Hold) continue;
                    for (int i = 0; i < MilitaryCompany.Capacity; i++)
                    {
                        var defender = group.Member(i);
                        if (Skirmish.Ready(defender)) Bar(defender.transform.position, defender.Vitality / 100f, Success);
                    }
                }
                return;
            }
            Bar(fight.Position, (float)fight.EnemyHealth / Skirmish.MaxHealth, new Color(1, .27f, .22f));
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                var w = fight.Company.Member(i);
                if (w != null && w.ActiveTrade == fight.Company.Role)
                    Bar(w.transform.position, w.Vitality / 100f, Success);
            }
        }

        private void DrawCommands()
        {
            DrawBattle();
            if (selectedCompany?.Count == 0) selectedCompany = null;
            var group = selectedCompany;
            if (group == null || group.Count == 0 || operationOpen || Camera.main == null ||
                Camera.main.GetComponent<WorldCameraController>()?.IsMapView == true) return;
            float s = VillageUILayout.Scale;
            Rect panel = OrdersRect;
            if (Event.current.type == EventType.Repaint)
            {
                var camera = Camera.main;
                var map = village.Terrain.GroundTilemap;
                void Mark(Vector3 world, Color color, float size)
                {
                    Vector3 pixel = camera.WorldToScreenPoint(world);
                    float r = size * s;
                    Fill(new Rect(pixel.x - r, Screen.height - pixel.y - 2 * s, r * 2, 4 * s), color);
                    Fill(new Rect(pixel.x - 2 * s, Screen.height - pixel.y - r, 4 * s, r * 2), color);
                }
                bool free = preview && group.CanStand(cursor, formation, turns);
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = group.Member(i);
                    if (soldier == null) continue;
                    if (soldier.GetComponent<SpriteRenderer>().enabled)
                        Mark(soldier.transform.position, Gold, 6);
                    if (aim == Aim.None && group.Order != CompanyOrder.Garrison)
                    {
                        Mark(map.GetCellCenterWorld(group.Target(i)), Success, 7);
                        if (group.Order == CompanyOrder.Patrol)
                        {
                            var other = group.Destination == group.First ? group.Second : group.First;
                            Mark(map.GetCellCenterWorld(other + MilitaryCompany.Offset(group.Shape, i, group.Turns)), Bronze, 5);
                        }
                    }
                    if (aim == Aim.PatrolEnd)
                        Mark(map.GetCellCenterWorld(firstPoint + MilitaryCompany.Offset(formation, i, turns)), Gold, 7);
                    if (preview)
                        Mark(map.GetCellCenterWorld(cursor + MilitaryCompany.Offset(formation, i, turns)),
                            free ? Success : Warning, 8);
                }
            }

            DrawPanel(panel);
            float w = panel.width - 32 * s;
            Rect Row(float y, float height, float start = 0, float portion = 1) =>
                new(panel.x + 16 * s + start * w, panel.y + y * s, w * portion, height * s);
            GUI.Label(Row(10, 32, 0, .9f), $"{group.Name} · {group.Count} · {group.Status}", Title);
            if (GUI.Button(Row(8, 34, .91f, .09f), "×", ScreenQuietButton))
            {
                selectedCompany = null;
                BeginAim(Aim.None);
                return;
            }
            if (GUI.Button(Row(47, 39, 0, .66f), Formations[(int)formation] + "   ›", ScreenQuietButton))
            {
                formation = (Formation)(((int)formation + 1) % Formations.Length);
                if (aim == Aim.PatrolEnd) BeginAim(Aim.PatrolStart);
                commandError = null;
            }
            if (GUI.Button(Row(47, 39, .68f, .32f), Facing[turns] + "   ›", ScreenQuietButton))
            {
                turns = (turns + 1) % 4;
                if (aim == Aim.PatrolEnd) BeginAim(Aim.PatrolStart);
                commandError = null;
            }
            if (GUI.Button(Row(93, 42, 0, .32f), "Schiera", aim == Aim.Hold ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.Hold);
            if (GUI.Button(Row(93, 42, .34f, .32f), "Pattuglia", aim is Aim.PatrolStart or Aim.PatrolEnd ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.PatrolStart);
            if (GUI.Button(Row(93, 42, .68f, .32f), "Rientra", ScreenQuietButton))
            {
                group.Recall();
                BeginAim(Aim.None);
            }
            string hint = aim switch
            {
                Aim.Hold => "Indica dove mantenere la posizione.",
                Aim.PatrolStart => "Indica la prima tappa della pattuglia.",
                Aim.PatrolEnd => "Indica la seconda tappa della pattuglia.",
                _ => "Scegli la formazione e impartisci un ordine."
            };
            if (aim == Aim.None && group.Order != CompanyOrder.Garrison)
            {
                int present = 0, resting = 0, blocked = 0;
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = group.Member(i);
                    if (soldier == null) continue;
                    if (soldier.Routine.ShouldRest) resting++;
                    else if (soldier.PostBlocked) blocked++;
                    else if (soldier.ActiveTrade == group.Role) present++;
                }
                hint = $"Arrivati {present}/{group.Count} · A riposo {resting} · Bloccati {blocked}";
            }
            GUI.Label(Row(141, 27), commandError ?? hint, Body);
            if (group.Order != CompanyOrder.Hold || aim != Aim.None)
            {
                GUI.Label(Row(168, 27), "Esc o tasto destro per annullare o chiudere.", Muted);
                return;
            }
            var fight = village.Battle;
            var raid = village.Commerce.Raid;
            int id = village.Commerce.NearbyEnemy(group);
            if (id >= 0 && fight.Company == null)
            {
                var city = village.Commerce.City(id);
                GUI.Label(Row(168, 27), $"{city.Name} · Porta {city.FortHealth}/{city.FortStrength} PV", Body);
                if (GUI.Button(Row(201, 38), city.Besieged ? "Interrompi assedio" : "Assedia · rischio di morte", ScreenButton))
                {
                    BeginAim(Aim.None);
                    if (!village.Commerce.Siege(id, !city.Besieged)) commandError = "Servono almeno due adulti in servizio.";
                }
                return;
            }
            if (raid != null)
            {
                GUI.Label(Row(168, 27), $"{raid.City.Name} · {raid.Count} incursori verso il deposito", Body);
                if (GUI.Button(Row(201, 38), "Mostra incursori", ScreenButton))
                    Camera.main.GetComponent<WorldCameraController>()?.FocusVillage(raid.Position);
                return;
            }
            if (fight.Company != null)
            {
                GUI.Label(Row(168, 27), $"Predone · {fight.EnemyHealth}/{Skirmish.MaxHealth} PV contro {fight.Company.Name}", Body);
                GUI.Label(Row(197, 38), "Un nuovo ordine alla compagnia la ritira.", Muted);
                return;
            }
            if (village.Commerce.SiegeActive)
            {
                GUI.Label(Row(168, 27), "Assedio in corso · Schiera vicino alla città.", Body);
                return;
            }
            if (group.NeedsRecovery)
            {
                GUI.Label(Row(168, 27), "Attendi la guarigione dei feriti gravi.", Muted);
                GUI.Label(Row(197, 38), "Tornano in servizio sopra 50 PV.", Body);
                return;
            }
            GUI.Label(Row(168, 27), confirmFight ? "I caduti sono definitivi. Esc per annullare." :
                "Attendi l’arrivo dei soldati. Rischio di morte.", Muted);
            if (GUI.Button(Row(201, 38), confirmFight ? "Conferma lo scontro" : "Intercetta un predone", ScreenButton))
            {
                commandError = null;
                if (!confirmFight) { confirmFight = true; return; }
                confirmFight = false;
                if (!fight.Intercept(group))
                    commandError = village.Jobs.Workers.Count < 2 ? "Servono almeno due adulti in servizio." :
                        "Attendi lo schieramento o cambia zona.";
            }
        }
    }
}
