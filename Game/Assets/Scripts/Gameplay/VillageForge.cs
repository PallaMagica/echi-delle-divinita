using UnityEngine;

namespace Echi.Gameplay
{
    public enum ForgedTool { None, Axes, Picks, Sickles, Spear, Cuirass, Sword, Bow, Arrows }
    public enum ToolMetal { None, Copper, Iron }

    [System.Serializable]
    internal sealed class ForgeState
    {
        public ToolMetal axes, picks, sickles, metal;
        public ForgedTool order;
        public float work;
        public int bows, arrows;
        public int copperSwords, ironSwords, copperSpears, ironSpears, copperCuirasses, ironCuirasses;

        internal bool HasStock => bows != 0 || arrows != 0 || copperSwords != 0 || ironSwords != 0 || copperSpears != 0 || ironSpears != 0 || copperCuirasses != 0 || ironCuirasses != 0;

        internal void Store(ForgedTool piece, ToolMetal material)
        {
            if (material == ToolMetal.None) return;
            if (piece == ForgedTool.Spear)
            {
                if (material == ToolMetal.Iron) ironSpears++; else copperSpears++;
            }
            else if (piece == ForgedTool.Sword)
            {
                if (material == ToolMetal.Iron) ironSwords++; else copperSwords++;
            }
            else if (piece == ForgedTool.Cuirass)
            {
                if (material == ToolMetal.Iron) ironCuirasses++; else copperCuirasses++;
            }
        }

        // Issue the best available piece and return any replaced copper gear.
        internal static ToolMetal Issue(ToolMetal current, ref int copper, ref int iron)
        {
            if (current != ToolMetal.Iron && iron > 0)
            {
                iron--;
                if (current == ToolMetal.Copper) copper++;
                return ToolMetal.Iron;
            }
            if (current == ToolMetal.None && copper > 0)
            {
                copper--;
                return ToolMetal.Copper;
            }
            return current;
        }

        internal ToolMetal Equipped(ForgedTool tool) => tool switch
        {
            ForgedTool.Axes => axes,
            ForgedTool.Picks => picks,
            ForgedTool.Sickles => sickles,
            _ => ToolMetal.None
        };

        internal bool Valid(VillageSnapshot data)
        {
            if ((uint)axes > 2 || (uint)picks > 2 || (uint)sickles > 2 ||
                (uint)metal > 2 || (uint)order > (uint)ForgedTool.Arrows || bows < 0 || arrows < 0 ||
                copperSwords < 0 || ironSwords < 0 ||
                copperSpears < 0 || ironSpears < 0 || copperCuirasses < 0 || ironCuirasses < 0 || !(work >= 0 && work < VillageForge.Seconds)) return false;
            if (order == ForgedTool.None) return metal == ToolMetal.None && work == 0;
            if (order is ForgedTool.Bow or ForgedTool.Arrows) return data.era >= 2 && metal == ToolMetal.None;
            return data.era >= 2 && metal > Equipped(order) &&
                (metal == ToolMetal.Iron ? data.ironIngots : data.copperIngots) > 0;
        }
    }

    public sealed class VillageForge
    {
        internal const float Seconds = 20;
        private readonly PrototypeBootstrap village;
        private ResourceLedger Stock => village.Resources;
        private ForgeState State => Stock.Tools;
        private static readonly string[] Names = { "", "Asce", "Picconi", "Falci", "Lancia", "Corazza", "Spada", "Arco", "24 frecce" };
        public float Progress => State.work / Seconds;
        public ForgedTool Order => State.order;
        public bool HasMetalTools => State.axes != 0 || State.picks != 0 || State.sickles != 0;
        public bool Unlocked => village.Development.Era >= 2 && (Stock.CopperIngots > 0 ||
            Stock.IronIngots > 0 || HasMetalTools || village.Development.Production.Forge != null);
        internal VillageForge(PrototypeBootstrap village) => this.village = village;
        private static string Material(ToolMetal metal) => metal == ToolMetal.Iron ? "ferro" :
            metal == ToolMetal.Copper ? "rame" : "base";
        internal string Inventory => $"Asce · {Material(State.axes)}   Picconi · {Material(State.picks)}   Falci · {Material(State.sickles)}";
        private bool Woodwork => Order is ForgedTool.Bow or ForgedTool.Arrows;
        private static int WoodCost(ForgedTool tool) => tool == ForgedTool.Bow ? 2 : 1;
        internal string Activity => Woodwork ? "Prepara " + Names[(int)Order].ToLowerInvariant() : $"Forgia {Names[(int)Order].ToLowerInvariant()} di {Material(State.metal)}";
        internal string Blocked => Order == ForgedTool.None ? "In attesa di un ordine" :
            !Woodwork && Stock.Charcoal == 0 ? "Attende carbone" : null;

        private bool CanOrder(ForgedTool tool, ToolMetal metal) =>
            Order == ForgedTool.None && tool >= ForgedTool.Axes && tool <= ForgedTool.Arrows &&
            (tool <= ForgedTool.Sickles || village.Development.Production.Armory?.IsComplete == true) &&
            (tool is ForgedTool.Bow or ForgedTool.Arrows
                ? metal == ToolMetal.None && Stock.StoredWood >= WoodCost(tool)
                : metal > State.Equipped(tool) && (metal == ToolMetal.Copper ? Stock.CopperIngots > 0 :
                metal == ToolMetal.Iron && Stock.IronIngots > 0));

        public bool Commission(ForgedTool tool, ToolMetal metal)
        {
            var forge = village.Development.Production.Forge;
            if (forge == null || !forge.IsComplete || !CanOrder(tool, metal)) return false;
            if (tool is ForgedTool.Bow or ForgedTool.Arrows && !Stock.TryConsume(WoodCost(tool), "archery")) return false;
            State.order = tool;
            State.metal = metal;
            village.Reports.Record("player_decision", "forge", tool + "_" + metal);
            return true;
        }

        private void ClearOrder()
        {
            State.order = ForgedTool.None;
            State.metal = ToolMetal.None;
            State.work = 0;
        }

        internal void Work(float seconds)
        {
            State.work += seconds;
            if (State.work < Seconds) return;
            if (Order == ForgedTool.Bow) State.bows++;
            else if (Order == ForgedTool.Arrows) State.arrows += 24;
            else if (!Stock.ForgeTools()) return;
            var title = Names[(int)Order] + (Woodwork ? "" : " di " + Material(State.metal));
            bool military = Order >= ForgedTool.Spear;
            ClearOrder();
            village.GetComponent<VillageMessenger>().Report(title,
                military ? "Il fabbro ha consegnato il pezzo all’armeria." :
                "Il fabbro ha consegnato i nuovi utensili. Sono già in uso in tutto il villaggio.",
                village.Development.Production.Forge.transform.position, false);
        }

        internal void Draw()
        {
            GUILayout.Label(Inventory, VillageUITheme.Muted);
            GUILayout.Label("Velocità di lavoro · rame +25% · ferro +50%", VillageUITheme.Body);
            GUILayout.Label("Asce per il taglio, picconi per rocce e miniere, falci per la mietitura.", VillageUITheme.Muted);
            if (Order != ForgedTool.None)
            {
                GUILayout.Label(Names[(int)Order] + (Woodwork ? "" : " di " + Material(State.metal)) + " · " +
                    (Blocked ?? (village.Jobs.Staffed(Trade.Smith) ? "In lavorazione" : "Serve un fabbro")), VillageUITheme.Body);
                VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale), Progress);
                if (GUILayout.Button(Woodwork ? "Annulla e perdi il legno impiegato" : "Annulla ordine e azzera il lavoro", VillageUITheme.QuietButton))
                {
                    ClearOrder();
                    GUIUtility.ExitGUI();
                }
            }
            else
            {
                GUILayout.Label("Ordina una dotazione permanente", VillageUITheme.Body);
                DrawOrder(ForgedTool.Axes);
                DrawOrder(ForgedTool.Picks);
                DrawOrder(ForgedTool.Sickles);
                DrawEquipment();
            }
        }

        internal void DrawEquipment()
        {
            if (village.Development.Production.Armory?.IsComplete != true)
            {
                GUILayout.Label("Completa l’armeria per ordinare armi e corazze.", VillageUITheme.Muted);
                return;
            }
            GUILayout.Label("Metallo · 1 lingotto e 1 carbone per pezzo · 20 s", VillageUITheme.Body);
            if (Order != ForgedTool.None)
            {
                GUILayout.Label(Names[(int)Order] + " · " + (Blocked ??
                    (village.Jobs.Staffed(Trade.Smith) ? $"{Progress:P0}" : "Serve un fabbro")), VillageUITheme.Muted);
                return;
            }
            DrawOrder(ForgedTool.Spear);
            DrawOrder(ForgedTool.Sword);
            DrawOrder(ForgedTool.Cuirass);
            GUILayout.Label($"Arcieri · {Stock.StoredWood} legni disponibili · 20 s per ordine", VillageUITheme.Body);
            GUILayout.BeginHorizontal();
            DrawWood(ForgedTool.Bow, "Arco · 2 legni");
            DrawWood(ForgedTool.Arrows, "24 frecce · 1 legno");
            GUILayout.EndHorizontal();
        }

        private void DrawWood(ForgedTool tool, string label)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && CanOrder(tool, ToolMetal.None);
            if (GUILayout.Button(label, VillageUITheme.QuietButton))
            {
                Commission(tool, ToolMetal.None);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = previous;
        }

        private void DrawOrder(ForgedTool tool)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Names[(int)tool], VillageUITheme.Body, GUILayout.Width(85 * VillageUILayout.Scale));
            DrawMetal(tool, ToolMetal.Copper);
            DrawMetal(tool, ToolMetal.Iron);
            GUILayout.EndHorizontal();
        }

        private void DrawMetal(ForgedTool tool, ToolMetal metal)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && CanOrder(tool, metal);
            if (GUILayout.Button(Material(metal), VillageUITheme.QuietButton))
            {
                Commission(tool, metal);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = previous;
        }
    }
}
