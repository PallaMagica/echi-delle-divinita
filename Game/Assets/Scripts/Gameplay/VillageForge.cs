using UnityEngine;

namespace Echi.Gameplay
{
    public enum ForgedTool { None, Axes, Picks, Sickles }
    public enum ToolMetal { None, Copper, Iron }

    [System.Serializable]
    internal sealed class ForgeState
    {
        public ToolMetal axes, picks, sickles, metal;
        public ForgedTool order;
        public float work;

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
                (uint)metal > 2 || (uint)order > 3 || !(work >= 0 && work < VillageForge.Seconds)) return false;
            if (order == ForgedTool.None) return metal == ToolMetal.None && work == 0;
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
        private static readonly string[] Names = { "", "Asce", "Picconi", "Falci" };
        public float Progress => State.work / Seconds;
        public ForgedTool Order => State.order;
        public bool HasMetalTools => State.axes != 0 || State.picks != 0 || State.sickles != 0;
        public bool Unlocked => village.Development.Era >= 2 && (Stock.CopperIngots > 0 ||
            Stock.IronIngots > 0 || HasMetalTools);
        internal VillageForge(PrototypeBootstrap village) => this.village = village;
        private static string Material(ToolMetal metal) => metal == ToolMetal.Iron ? "ferro" :
            metal == ToolMetal.Copper ? "rame" : "base";
        internal string Inventory => $"Asce · {Material(State.axes)}   Picconi · {Material(State.picks)}   Falci · {Material(State.sickles)}";
        internal string Activity => $"Forgia {Names[(int)Order].ToLowerInvariant()} di {Material(State.metal)}";
        internal string Blocked => Order == ForgedTool.None ? "In attesa di un ordine" :
            Stock.Charcoal == 0 ? "Attende carbone" : null;

        private bool CanOrder(ForgedTool tool, ToolMetal metal) =>
            Order == ForgedTool.None && tool >= ForgedTool.Axes && tool <= ForgedTool.Sickles &&
            metal > State.Equipped(tool) && (metal == ToolMetal.Copper ? Stock.CopperIngots > 0 :
                metal == ToolMetal.Iron && Stock.IronIngots > 0);

        public bool Commission(ForgedTool tool, ToolMetal metal)
        {
            var forge = village.Development.Production.Forge;
            if (forge == null || !forge.IsComplete || !CanOrder(tool, metal)) return false;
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
            if (State.work < Seconds || !Stock.ForgeTools()) return;
            var title = Names[(int)Order] + " di " + Material(State.metal);
            ClearOrder();
            village.GetComponent<VillageMessenger>().Report(title,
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
                GUILayout.Label(Names[(int)Order] + " di " + Material(State.metal) + " · " +
                    (Blocked ?? (village.Jobs.Staffed(Trade.Smith) ? "In lavorazione" : "Serve un fabbro")), VillageUITheme.Body);
                VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale), Progress);
                if (GUILayout.Button("Annulla ordine e azzera il lavoro", VillageUITheme.QuietButton))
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
            }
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
