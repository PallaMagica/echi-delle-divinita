using System.Collections.Generic;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        // A field uses terrain placement, so it has no VillageBuilding value.
        private static readonly (string title, B icon, B?[] entries)[] ConstructionCategories =
        {
            ("Abitazioni", B.House, new B?[] { B.House }),
            ("Alimentazione", B.Granary, new B?[] { B.Granary, B.Mill, B.Bakery, B.Coop, B.Dairy, B.Apiary,
                null, B.Sheepfold, B.OliveGrove, B.OilPress, B.Vineyard, B.Winery }),
            ("Botteghe", B.Carpenter, new B?[] { B.Carpenter, B.Weaver, B.Tailor, B.ClayPit, B.Pottery, B.HerbGarden,
                B.SoapWorks, B.Perfumer, B.Jeweller }),
            ("Metallurgia", B.Forge, new B?[] { B.Kiln, B.Foundry, B.Forge }),
            ("Commercio", B.Market, new B?[] { B.Market }),
            ("Sanità e igiene", B.Fountain, new B?[] { B.Infirmary, B.Apothecary, B.Well, B.Fountain, B.Latrine }),
            ("Sapere", B.ResearchHall, new B?[] { B.ResearchHall })
        };

        private bool ConstructionOpen => ShowWorkPanel && section == VillageSection.Construction;
        private int category = 1, entry = 1, district, fieldIndex;
        private string buildError;
        private bool hasProposal;
        private Vector3 proposedCenter, proposedDoor;
        private ConstructionArt menu;

        private void ResetConstructionSelection()
        {
            buildError = null;
            hasProposal = false;
        }

        private void SelectEntry(int index)
        {
            entry = index;
            ResetConstructionSelection();
            GUIUtility.ExitGUI();
        }

        private void DrawConstruction()
        {
            var dev = village.Development;
            menu ??= new ConstructionArt();
            menu.Begin();
            if (menu.Click(1322, 40, 66, 60)) { CloseOperation(); GUIUtility.ExitGUI(); }
            for (int j = 0; j < ConstructionCategories.Length; j++)
            {
                var tab = ConstructionCategories[j];
                int y = 217 + j * 78;
                if (category == j) menu.Patch(640, 912, 329, 76, 43, y - 38);
                menu.Picture(tab.icon, 90, y, true);
                menu.Text(tab.title, 135, y, 195, 30, category == j, false);
                if (menu.Click(43, y - 38, 329, 76) && category != j)
                {
                    category = j;
                    SelectEntry(j == 1 ? 1 : 0);
                }
            }

            var entries = ConstructionCategories[category].entries;
            int first = entry / 6 * 6;
            for (int j = 0; j < 6 && j + first < entries.Length; j++)
            {
                int x = 425 + j % 3 * 328, y = 128 + j / 3 * 312;
                var kind = entries[first + j];
                bool selected = first + j == entry;
                menu.Patch(selected ? 320 : 0, 912, 306, 290, x, y);
                menu.Picture(kind, x + 153, y + 111, false);
                menu.Text(EntryName(kind), x + 10, y + 250, 286, 37, true, true, selected ? ConstructionArt.Cream : ConstructionArt.CardText);
                if (menu.Click(x, y, 306, 290)) SelectEntry(first + j);
            }
            if (first > 0 && menu.Arrow(396, 428, false)) SelectEntry(first - 6);
            if (first + 6 < entries.Length && menu.Arrow(1387, 428, true)) SelectEntry(first + 6);
            if (entries.Length > 6 && Event.current.type == EventType.ScrollWheel && Event.current.delta.y != 0)
            {
                int start = Event.current.delta.y > 0 ? first + 6 : first - 6;
                Event.current.Use();
                if (start >= 0 && start < entries.Length) SelectEntry(start);
            }

            var selectedKind = entries[entry];
            if (selectedKind == B.House) DrawHousing(dev);
            else if (!selectedKind.HasValue) DrawFields(dev);
            else DrawBuildingOrder(dev, selectedKind.Value);
        }

        private static string EntryName(B? kind) => !kind.HasValue ? "Campo di grano" :
            kind == B.House ? "Casa di pietra" : VillageProduction.Title(kind.Value);

        private void DrawHousing(VillageDevelopment dev)
        {
            menu.Text("Abitazioni", 760, 175, 600, 42);
            menu.Text(village.HousingStatus, 760, 246, 600, 32, false);
            menu.Text("I costruttori preparano le nuove case in autonomia.", 65, 820, 1310, 34, false);
            if (village.Research == null || !village.Research.StoneHousesUnlocked)
            {
                menu.Text("Scopri la muratura per migliorare le case.", 760, 328, 600, 30);
                return;
            }
            menu.Text($"+1 posto per casa · {dev.UpgradeCost} pietre", 760, 320, 600, 31);
            if (menu.Action("−", 760, 381, 80)) dev.StoneReserve = Mathf.Max(0, dev.StoneReserve - 1);
            menu.Text("Riserva di pietra · " + dev.StoneReserve, 845, 422, 430, 32);
            if (menu.Action("+", 1280, 381, 80)) dev.StoneReserve = Mathf.Min(ResourceLedger.StoneCapacity - dev.UpgradeCost, dev.StoneReserve + 1);
            if (menu.Action(dev.WantsUpgradeFirst ? "Priorità ai miglioramenti" : "Priorità alle nuove case", 760, 486, 600))
                dev.WantsUpgradeFirst = !dev.WantsUpgradeFirst;
            if (menu.Action(!dev.CampaignActive ? "Avvia miglioramenti" : dev.CampaignPaused ? "Riprendi campagna" : "Sospendi campagna", 760, 591, 600))
            {
                if (dev.CampaignActive) dev.ToggleCampaign();
                else dev.StartCampaign();
            }
            menu.Text(dev.CampaignStatus + " · Restano " + dev.CampaignRemaining, 760, 710, 600, 29, false);
        }

        private void DrawFields(VillageDevelopment dev)
        {
            if (!dev.AgricultureUnlocked)
            {
                menu.Footer("Campo di grano", dev.Era < 2 ? "Raggiungi la seconda era." : "Scopri l’agricoltura nella casa del sapere.");
                return;
            }
            int count = dev.Fields.Count;
            if (count > 0)
            {
                fieldIndex %= count;
                if (menu.Arrow(49, 818, false)) fieldIndex = (fieldIndex + count - 1) % count;
                if (menu.Arrow(983, 818, true)) fieldIndex = (fieldIndex + 1) % count;
                var field = dev.Fields[fieldIndex];
                string time = field.Stage == CropStage.Growing ? $" · {field.RemainingGrowth:0} s" : "";
                menu.Text($"{field.name} · {field.Status}{time} · Raccolto {field.Stock}", 110, 798, 850, 30);
            }
            menu.Text(dev.FieldDescription, 95, count > 0 ? 845 : 820, 890, 28, false);
            if (menu.Action("Traccia campo"))
            {
                dev.BeginFieldPlacement();
                CloseOperation();
                GUIUtility.ExitGUI();
            }
        }

        private void DrawBuildingOrder(VillageDevelopment dev, B kind)
        {
            string name = EntryName(kind);
            var job = VillageProduction.Job(kind);
            var site = kind == B.Granary ? dev.Granary : kind == B.ResearchHall ? dev.ResearchHall : dev.Production.Site(job);
            if (site != null)
            {
                menu.Footer(name, site.IsComplete ? Purpose(kind, dev) : "In costruzione");
                if (menu.Action("Apri")) { CloseOperation(); dev.Inspect(site); GUIUtility.ExitGUI(); }
                return;
            }
            if (dev.Era < 2 || job != Trade.None && !dev.Production.Available(job))
            {
                string requirement = dev.Era < 2 ? "Raggiungi la seconda era." :
                    kind == B.Forge ? "Produci il primo lingotto." :
                    kind == B.Kiln || kind == B.Foundry ? "Consegna rame o ferro al deposito." :
                    kind == B.Mill || kind == B.Bakery || kind == B.Coop ? "Consegna il primo grano al deposito." :
                    "Raggiungi la terza era.";
                menu.Footer(name, requirement);
                return;
            }
            menu.Cost();
            if (job == Trade.Caretaker) { DrawDistrictOrder(dev, kind); return; }
            menu.Footer(name, buildError ?? Purpose(kind, dev), true);
            if (menu.Action("Costruisci"))
            {
                buildError = dev.Build(kind) ? null : dev.Message;
                GUIUtility.ExitGUI();
            }
        }

        private void DrawDistrictOrder(VillageDevelopment dev, B kind)
        {
            int zones = village.Houses.Count + 1;
            int step = menu.Arrow(54, 815, false) ? -1 : menu.Arrow(395, 815, true) ? 1 : 0;
            if (step != 0 || district >= zones)
            {
                district = (district + step + zones) % zones;
                ResetConstructionSelection();
            }
            Vector3 center = district == 0 ? (Vector3)village.VillageCenter : village.Houses[district - 1].transform.position;
            menu.Text(district == 0 ? "Vicino al falò" : $"Zona casa {district}", 103, 815, 286, 31);
            menu.Text(buildError ?? (hasProposal ? village.Hygiene.Preview(kind, proposedDoor) : "Scegli una zona e valuta il lotto."), 450, 817, 335, 24, false, true, null, true);
            if (!menu.Action(hasProposal ? "Autorizza" : "Valuta")) return;
            if (hasProposal)
            {
                if (!dev.BuildNear(kind, center, proposedCenter)) buildError = "Controlla lotto, materiali e costruttori.";
                else buildError = null;
                hasProposal = false;
            }
            else if (village.PlanBuilding(kind, center, out var plan, out proposedCenter))
            {
                proposedDoor = village.Entrance(plan, proposedCenter);
                hasProposal = true;
                buildError = null;
            }
            else buildError = "Nessun lotto disponibile.";
            GUIUtility.ExitGUI();
        }

        private static string Purpose(B kind, VillageDevelopment dev) => kind switch
        {
            B.Granary => $"+{dev.GranaryBonus} posti. Il grano dura il doppio.",
            B.Mill => "Macina il grano per ottenere farina.",
            B.Bakery => "Cuoci il pane con la farina.",
            B.Coop => "Alleva galline per le uova.",
            B.Dairy => "Trasforma il latte in formaggio.",
            B.Apiary => "Raccoglie miele e cera.",
            B.Sheepfold => "Fornisce lana e latte.",
            B.OliveGrove => "Produce olive.",
            B.OilPress => "Spreme le olive per ricavare olio.",
            B.Vineyard => "Produce uva.",
            B.Winery => "Trasforma l’uva in vino.",
            B.Carpenter => "Lavora il legno per creare tavoli.",
            B.Weaver => "Trasforma la lana in tessuto.",
            B.Tailor => "Confeziona abiti per gli abitanti.",
            B.ClayPit => "Estrae argilla.",
            B.Pottery => "Modella vasi di argilla.",
            B.HerbGarden => "Coltiva erbe aromatiche.",
            B.SoapWorks => "Produce sapone.",
            B.Perfumer => "Prepara profumi e unguenti.",
            B.Jeweller => "Crea bracciali e ornamenti.",
            B.Kiln => "Trasforma il legno in carbone.",
            B.Foundry => "Fonde rame e ferro in lingotti.",
            B.Forge => "Produce utensili metallici.",
            B.Market => "Permette di commerciare con le carovane.",
            B.Infirmary => "Accoglie e cura i malati.",
            B.Apothecary => "Prepara rimedi per i malati.",
            B.ResearchHall => "Ospita i ricercatori del villaggio.",
            _ => ""
        };

        // The approved artwork is laid out at 1440 × 904. Scale the hit areas and
        // textures together, but rasterize Alegreya at the final screen size.
        private sealed class ConstructionArt
        {
            public static readonly Color Cream = new Color32(248, 223, 175, 255);
            public static readonly Color CardText = new Color32(240, 215, 180, 255);
            private static readonly Color Muted = new Color32(201, 185, 172, 255);
            private readonly Texture2D atlas = Resources.Load<Texture2D>("VillageUI/construction_menu");
            private readonly Dictionary<B, Texture2D> pictures = new Dictionary<B, Texture2D>();
            private readonly Texture2D field = Resources.Load<Texture2D>("Farming/field_ready");
            private readonly GUIStyle label = new GUIStyle();
            private readonly GUIContent content = new GUIContent();
            private float scale, left, top;
            private const string SizeKey = "ConstructionMenu.Size";
            private const float DefaultSize = .76f;
            private float size = PlayerPrefs.GetFloat(SizeKey, DefaultSize);
            private Vector2 dragStart;
            private float initialSize;
            private int dragControl;

            public void FinishResize()
            {
                if (dragControl == 0) return;
                if (GUIUtility.hotControl == dragControl) GUIUtility.hotControl = 0;
                dragControl = 0;
                SaveSize(size);
            }

            public void Begin()
            {
                float start = VillageUILayout.Top + 8;
                float height = VillageUILayout.Navigation.y - start - 8;
                float fit = Mathf.Max(.01f, Mathf.Min((Screen.width - 24) / 1440f, height / 904f));
                float minimum = Mathf.Clamp(.47f / fit, .55f, .68f);
                scale = fit * Mathf.Clamp(size, minimum, 1f);
                left = Mathf.Round((Screen.width - 1440 * scale) / 2);
                top = Mathf.Round(start + (height - 904 * scale) / 2);
                Patch(0, 0, 1440, 904, 0, 0);
                Resize(fit, minimum);
                Text("Costruzioni", 520, 66, 400, 64);
                Text("C A T E G O R I E", 66, 145, 300, 22, true, false, VillageUITheme.Gold);
            }

            private void Resize(float fit, float minimum)
            {
                var grip = Area(1386, 850, 54, 54);
                int id = GUIUtility.GetControlID("ConstructionResize".GetHashCode(), FocusType.Passive, grip);
                var e = Event.current;
                bool hover = grip.Contains(e.mousePosition);
                switch (e.GetTypeForControl(id))
                {
                    case EventType.MouseDown when hover && e.button == 0:
                        if (e.clickCount == 2) SaveSize(DefaultSize);
                        else
                        {
                            dragControl = GUIUtility.hotControl = id;
                            dragStart = e.mousePosition;
                            initialSize = scale / fit;
                        }
                        e.Use();
                        break;
                    case EventType.MouseDrag when GUIUtility.hotControl == id:
                        // The centre stays fixed, so the corner moves by half the size delta.
                        var corner = new Vector2(720, 452) * fit;
                        float delta = Vector2.Dot(e.mousePosition - dragStart, corner) / corner.sqrMagnitude;
                        size = Mathf.Clamp(initialSize + delta, minimum, 1f);
                        e.Use();
                        break;
                    case EventType.MouseUp when GUIUtility.hotControl == id:
                        FinishResize();
                        e.Use();
                        break;
                    case EventType.Repaint:
                        var tint = hover || GUIUtility.hotControl == id ? Cream : VillageUITheme.Gold;
                        for (int row = 0; row < 3; row++)
                        for (int col = 0; col <= row; col++)
                            VillageUITheme.Fill(Area(1410 - col * 9, 854 + row * 9, 6, 6), tint);
                        break;
                }
            }

            private void SaveSize(float value)
            {
                size = value;
                PlayerPrefs.SetFloat(SizeKey, size);
                PlayerPrefs.Save();
            }

            private Rect Area(float x, float y, float w, float h) =>
                new Rect(left + x * scale, top + y * scale, w * scale, h * scale);

            public void Patch(int u, int v, int width, int height, int x, int y, int targetWidth = 0)
            {
                if (Event.current.type != EventType.Repaint) return;
                var uv = new Rect(u / 1440f, 1 - (v + height) / 1216f, width / 1440f, height / 1216f);
                GUI.DrawTextureWithTexCoords(Area(x, y, targetWidth == 0 ? width : targetWidth, height), atlas, uv);
            }

            public void Picture(B? kind, int x, int y, bool small)
            {
                if (Event.current.type != EventType.Repaint) return;
                Texture2D image = field;
                if (kind.HasValue && !pictures.TryGetValue(kind.Value, out image))
                {
                    string path = kind == B.House ? "stone_house" : kind == B.ResearchHall ? "research_hall" :
                        kind.Value.ToString().ToLowerInvariant();
                    pictures[kind.Value] = image = Resources.Load<Texture2D>("Buildings/" + path);
                }
                // Centre the painted pixels, excluding transparent sprite padding.
                int pixel = small ? 2 : kind switch
                {
                    null => 10,
                    B.Granary or B.Mill or B.Bakery or B.Coop or B.Apiary or B.House or
                    B.ResearchHall or B.Kiln or B.Foundry or B.OliveGrove or B.Vineyard or
                    B.Forge or B.HerbGarden or B.Sheepfold or B.ClayPit => 8,
                    _ => 7
                };
                if (kind == B.Coop || kind == B.Carpenter) y -= pixel;
                if (kind == B.Dairy || kind == B.Fountain || kind == B.Apiary) y -= pixel / 2;
                if (kind == B.Apiary) x -= pixel / 2;
                if (kind == B.Forge) x += 3 * pixel / 2;
                int size = image.width * pixel;
                GUI.DrawTexture(Area(x - size / 2, y - size / 2, size, size), image);
            }

            public void Text(string value, int x, int y, int width, int size, bool bold = true,
                bool centered = true, Color? color = null, bool wrap = false)
            {
                if (Event.current.type != EventType.Repaint) return;
                label.font = bold ? VillageUITheme.Title.font : VillageUITheme.Body.font;
                label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
                label.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                label.normal.textColor = color ?? (bold ? Cream : Muted);
                label.wordWrap = wrap;
                content.text = value;
                var rect = Area(x, y - 50, width, 100);
                if (!wrap)
                {
                    float needed = label.CalcSize(content).x;
                    if (needed > rect.width) label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * rect.width / needed));
                }
                GUI.Label(rect, content, label);
            }

            public bool Click(int x, int y, int w, int h) =>
                GUI.Button(Area(x, y, w, h), GUIContent.none, GUIStyle.none);

            public bool Arrow(int x, int y, bool forward)
            {
                Text(forward ? "›" : "‹", x, y, 44, 58);
                return Click(x, y - 55, 44, 110);
            }

            public bool Action(string title, int x = 1091, int y = 781, int width = 293)
            {
                Patch(640, 1000, 293, 82, x, y, width);
                Text(title, x + 12, y + 38, width - 24, 40);
                return Click(x, y, width, 82);
            }

            public void Cost()
            {
                Patch(640, 1100, 201, 40, 803, 802);
                Text("6", 863, 820, 50, 38);
                Text("4", 1000, 820, 50, 38);
            }

            public void Footer(string name, string detail, bool cost = false)
            {
                int end = cost ? 780 : 1070;
                int start = name.Length <= 7 ? 229 : 385;
                Text(name, 65, 818, start - 85, 45, true, false);
                Text(detail, start, 822, end - start, detail.Length > 46 ? 25 : 31, false, false, null, true);
            }
        }
    }
}
