using UnityEngine;
using UnityEngine.InputSystem;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum Aim { None, Hold, Mixed, PatrolStart, PatrolEnd, FlankStart, FlankEnd }
        private MilitaryCompany selectedCompany;
        private Formation formation;
        private int turns;
        private static readonly string[] Facing = { "Nord", "Est", "Sud", "Ovest" };
        private Aim aim;
        private Vector3Int cursor;
        private readonly ArmyCommand command = new();
        private int rosterVersion;
        private bool free, planned;
        private bool SquadOnly => command.Scope == CommandScope.Squad;
        private bool preview, confirmFight;
        private string commandError;
        private static readonly string[] Formations = { "Linea", "Colonna", "Cuneo", "Quadrato", "Ordine sparso", "Muro di scudi" };

        private Rect OrdersRect
        {
            get
            {
                float s = VillageUILayout.Scale;
                float width = Mathf.Min(Screen.width - 16, 452 * s);
                return new Rect(Screen.width - width - 8, VillageUILayout.Top + 8, width, (SquadOnly && selectedCompany?.Order == CompanyOrder.Hold ? 296 : 250) * s);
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
            SelectScope(CommandScope.Squad);
        }

        private void SelectScope(CommandScope scope)
        {
            command.Select(coordinator.Companies, selectedCompany, scope);
            rosterVersion = coordinator.RosterVersion;
            BeginAim(Aim.None);
        }

        private void RefreshSelection()
        {
            if (selectedCompany == null || rosterVersion == coordinator.RosterVersion) return;
            if (selectedCompany.Count == 0)
            {
                selectedCompany = null;
                foreach (var unit in command.Units)
                    if (unit.Count > 0) { selectedCompany = unit; break; }
            }
            if (selectedCompany != null) SelectScope(command.Scope);
        }

        private void BeginAim(Aim next)
        {
            confirmFight = false;
            aim = next;
            planned = false;
            if (next is not (Aim.PatrolEnd or Aim.FlankEnd)) command.Reset();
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
            RefreshSelection();
            var mouse = Mouse.current;
            if (selectedCompany != null && mouse.rightButton.wasPressedThisFrame) return CancelCommand();
            if (overUI) return true;
            if (selectedCompany != null && aim != Aim.None)
            {
                var cell = village.Terrain.GroundTilemap.WorldToCell(position);
                bool clicked = mouse.leftButton.wasPressedThisFrame;
                if (!planned || cursor != cell || clicked)
                {
                    cursor = cell;
                    planned = true;
                    commandError = null;
                    free = village.Exploration.Known(cursor) && (aim == Aim.Mixed
                        ? command.PlanMixed(cursor, turns) : clicked && (aim is Aim.PatrolStart or Aim.FlankStart)
                        ? command.BeginPatrol(cursor, formation, turns) : command.Plan(cursor, formation, turns));
                }
                preview = true;
                if (!clicked) return true;
                if (!free) commandError = "Scegli un’area esplorata con più spazio.";
                else if (aim == Aim.PatrolStart) BeginAim(Aim.PatrolEnd);
                else if (aim == Aim.FlankStart) BeginAim(Aim.FlankEnd);
                else if (command.Commit(aim == Aim.FlankEnd)) BeginAim(Aim.None);
                else
                {
                    commandError = "Percorso bloccato o troppo lungo. Riprova.";
                    foreach (var unit in command.Units)
                        if (unit.Rallying) { commandError = $"{unit.Name} in riordino fino a 40 di morale."; break; }
                }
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
            if (nearest != null && (nearest.Company != selectedCompany || !SquadOnly))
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
            RefreshSelection();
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
                if (preview && !free) Mark(map.GetCellCenterWorld(cursor), Warning, 10);
                for (int index = 0; index < command.Units.Count; index++)
                {
                    var unit = command.Units[index];
                    for (int i = 0; i < MilitaryCompany.Capacity; i++)
                    {
                        var soldier = unit.Member(i);
                        if (soldier == null) continue;
                        if (soldier.GetComponent<SpriteRenderer>().enabled)
                            Mark(soldier.transform.position, Gold, 6);
                        if (aim == Aim.None && unit.Order != CompanyOrder.Garrison)
                        {
                            Mark(map.GetCellCenterWorld(unit.Target(i)), Success, 7);
                            if (unit.Order is CompanyOrder.Patrol or CompanyOrder.Flank)
                            {
                                var other = unit.Destination == unit.First ? unit.Second : unit.First;
                                Mark(map.GetCellCenterWorld(other + MilitaryCompany.Offset(unit.Shape, i, unit.Turns)), Bronze, 5);
                            }
                        }
                        if (aim is Aim.PatrolEnd or Aim.FlankEnd)
                            Mark(map.GetCellCenterWorld(command.Start[index] + MilitaryCompany.Offset(formation, i, turns)), Gold, 7);
                        if (preview && free)
                            Mark(map.GetCellCenterWorld(command.Preview[index] + MilitaryCompany.Offset(command.ShapeFor(index), i, turns)),
                                Success, 8);
                    }
                }
            }

            DrawPanel(panel);
            float w = panel.width - 32 * s;
            Rect Row(float y, float height, float start = 0, float portion = 1) =>
                new(panel.x + 16 * s + start * w, panel.y + (y >= 47 ? y + 44 : y) * s, w * portion, height * s);
            int total = 0, deployed = 0;
            foreach (var unit in command.Units)
            {
                total += unit.Count;
                if (unit.Order != CompanyOrder.Garrison) deployed++;
            }
            string title = command.Scope switch
            {
                CommandScope.Army => "Esercito",
                CommandScope.Battalion => $"Battaglione {group.Battalion}",
                CommandScope.Regiment => $"Reparto {group.Regiment}",
                _ => group.Name
            };
            GUI.Label(Row(10, 32, 0, .9f), SquadOnly ? $"{title} · {group.Status} · Morale {group.Morale}" :
                $"{title} · {total} soldati", Title);
            void ScopeButton(int index, string label)
            {
                var scope = (CommandScope)index;
                if (GUI.Button(Row(46, 37, index * .252f, .244f), label,
                    scope == command.Scope ? ScreenButton : ScreenQuietButton)) SelectScope(scope);
            }
            ScopeButton(0, "Squadra");
            ScopeButton(1, $"Rep. {group.Regiment}");
            ScopeButton(2, $"Batt. {group.Battalion}");
            ScopeButton(3, "Esercito");
            if (GUI.Button(Row(8, 34, .91f, .09f), "×", ScreenQuietButton))
            {
                selectedCompany = null;
                BeginAim(Aim.None);
                return;
            }
            bool chargeControl = SquadOnly && group.Specialty == Infantry.Cavalry && group.Order == CompanyOrder.Hold;
            if (chargeControl && GUI.Button(Row(47, 39, .46f, .25f), group.ChargeEnabled ? "Frena" : "Carica",
                group.ChargeEnabled ? ScreenButton : ScreenQuietButton))
            {
                BeginAim(Aim.None);
                if (!group.SetCharge(!group.ChargeEnabled)) commandError = "Serve un cavaliere con lancia.";
            }
            if (GUI.Button(Row(47, 39, 0, chargeControl ? .44f : .66f), aim == Aim.Mixed ? "Formazione mista" : Formations[(int)formation] + "   ›", ScreenQuietButton))
            {
                if (aim == Aim.Mixed) { BeginAim(Aim.Hold); return; }
                formation = (Formation)(((int)formation + 1) % Formations.Length);
                BeginAim(aim == Aim.PatrolEnd ? Aim.PatrolStart : aim == Aim.FlankEnd ? Aim.FlankStart : aim);
            }
            if (GUI.Button(Row(47, 39, chargeControl ? .73f : .68f, chargeControl ? .27f : .32f), Facing[turns] + "   ›", ScreenQuietButton))
            {
                turns = (turns + 1) % 4;
                BeginAim(aim == Aim.PatrolEnd ? Aim.PatrolStart : aim == Aim.FlankEnd ? Aim.FlankStart : aim);
            }
            bool cavalry = SquadOnly && group.Specialty == Infantry.Cavalry && group.Mounted > 0;
            bool multi = !SquadOnly && command.Units.Count > 1;
            float slot = cavalry || multi ? .252f : .34f;
            float width = cavalry || multi ? .244f : .32f;
            if (GUI.Button(Row(93, 42, 0, width), "Schiera", aim == Aim.Hold ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.Hold);
            if (GUI.Button(Row(93, 42, slot, width), "Pattuglia", aim is Aim.PatrolStart or Aim.PatrolEnd ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.PatrolStart);
            if (multi && GUI.Button(Row(93, 42, 2 * slot, width), "Mista", aim == Aim.Mixed ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.Mixed);
            if (cavalry && GUI.Button(Row(93, 42, 2 * slot, width), "Aggira",
                aim is Aim.FlankStart or Aim.FlankEnd ? ScreenButton : ScreenQuietButton))
                BeginAim(Aim.FlankStart);
            if (GUI.Button(Row(93, 42, 1 - width, width), "Rientra", ScreenQuietButton))
            {
                command.Recall();
                BeginAim(Aim.None);
            }
            string hint = aim switch
            {
                Aim.Mixed => "Fanteria davanti, archi dietro, cavalli ai lati.",
                Aim.FlankStart => "Indica da dove passare per aggirare il nemico.",
                Aim.FlankEnd => "Indica la posizione finale da difendere.",
                Aim.Hold => "Indica dove mantenere la posizione.",
                Aim.PatrolStart => "Indica la prima tappa della pattuglia.",
                Aim.PatrolEnd => "Indica la seconda tappa della pattuglia.",
                _ => SquadOnly && group.Rallying ? "Riordino in corso · Servono 40 punti di morale." :
                    "Scegli la formazione e impartisci un ordine."
            };
            if (aim == Aim.None && deployed > 0)
            {
                int present = 0, resting = 0, blocked = 0, assigned = 0;
                foreach (var unit in command.Units)
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                {
                    var soldier = unit.Member(i);
                    if (soldier == null || unit.Order == CompanyOrder.Garrison) continue;
                    assigned++;
                    if (soldier.Routine.ShouldRest) resting++;
                    else if (soldier.PostBlocked) blocked++;
                    else if (soldier.ActiveTrade == unit.Role) present++;
                }
                hint = $"Arrivati {present}/{assigned} · A riposo {resting} · Bloccati {blocked}";
                if (SquadOnly && group.Specialty == Infantry.Cavalry && group.Order == CompanyOrder.Hold)
                    hint = group.ChargeEnabled ? $"Carica attiva · {group.Equipped} lancieri a cavallo" :
                        $"Arrivati {present}/{assigned} · In sella {group.Mounted} · Bloccati {blocked}";
                if (SquadOnly && group.Specialty == Infantry.Archers && group.Order == CompanyOrder.Hold)
                    hint = $"Arrivati {present}/{assigned} · {group.Arrows} frecce · Pronti {group.Equipped}/{group.Count}";
            }
            GUI.Label(Row(141, 27), commandError ?? hint, Body);
            if (!SquadOnly)
            {
                GUI.Label(Row(168, 27), $"Squadre in missione {deployed}/{command.Units.Count} · {group.Name} selezionata", Muted);
                return;
            }
            if (group.Order != CompanyOrder.Hold || aim != Aim.None)
            {
                GUI.Label(Row(168, 27), aim == Aim.None ? group.Readiness :
                    "Esc o tasto destro per annullare o chiudere.", Muted);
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
                GUI.Label(Row(168, 27), $"{raid.City.Name} · {raid.Count} incursori · {raid.City.SpecialistName} {raid.Specialists}", Body);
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
