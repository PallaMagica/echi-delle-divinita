using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageProduction
    {
        public ConstructionSite Barracks { get; private set; }
        public ConstructionSite Armory { get; private set; }
        public ConstructionSite TrainingGround { get; private set; }

        internal static bool SupportBuilding(VillageBuilding kind) =>
            kind is VillageBuilding.Armory or VillageBuilding.TrainingGround;
        internal static bool Inspectable(VillageBuilding kind) => SupportBuilding(kind) || Job(kind) != Trade.None;
        internal ConstructionSite Building(VillageBuilding kind) => kind switch
        {
            VillageBuilding.Armory => Armory,
            VillageBuilding.TrainingGround => TrainingGround,
            _ => Site(Job(kind))
        };

        public bool TrainingEnabled(Trade role) => TrainingGround?.IsComplete == true &&
            (role == Trade.Militia ? state.drillMilitia : role == Trade.Guard && state.drillGuards);

        public bool SetTraining(Trade role, bool enabled)
        {
            if (!Military(role) || enabled && TrainingGround?.IsComplete != true) return false;
            if (role == Trade.Guard) state.drillGuards = enabled;
            else state.drillMilitia = enabled;
            return true;
        }

        private readonly Rally drillGround = new();
        internal Vector2 DrillPost(Trade role, int slot) =>
            drillGround.Position(Jobs.Roads, village.Entrance(TrainingGround.Plan, TrainingGround.transform.position),
                slot, village) + Vector2.up * (role == Trade.Guard ? .18f : -.18f);

        internal static bool Military(Trade job) => job is Trade.Militia or Trade.Guard;

        // Reuse connected streets. Only a change to the network or the rally
        // point requires sorting, never a separate search per soldier per frame.
        private sealed class Rally
        {
            private int roadCount = -1;
            private Vector2 origin;
            private readonly List<Vector2> positions = new();

            public Vector2 Position(VillageRoads roads, Vector2 center, int slot, PrototypeBootstrap village)
            {
                if (roads != null && (roadCount != roads.Count || center != origin))
                {
                    origin = center;
                    roadCount = roads.Count;
                    positions.Clear();
                    foreach (var cell in roads.Cells)
                        positions.Add(village.Terrain.GroundTilemap.GetCellCenterWorld(cell));
                    positions.Sort((a, b) =>
                    {
                        int order = (a - center).sqrMagnitude.CompareTo((b - center).sqrMagnitude);
                        if (order != 0) return order;
                        return a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
                    });
                }
                var point = positions.Count == 0 ? center : positions[(slot / 2) % positions.Count];
                return point + new Vector2(slot % 2 == 0 ? -.23f : .23f, 0);
            }
        }

        private readonly Rally militia = new(), guards = new();

        internal Vector2 Post(Trade role, int slot)
        {
            if (role == Trade.Guard && Barracks != null)
                return guards.Position(Jobs.Roads, village.Entrance(Barracks.Plan, Barracks.transform.position), slot, village) + Vector2.up * .18f;
            return militia.Position(Jobs.Roads, village.VillageCenter, slot, village) - Vector2.up * .18f;
        }

        public int RecruitBatch(Trade role, int requested)
        {
            int recruited = 0;
            if (Military(role))
                while (recruited < requested && Assign(role, true)) recruited++;
            return recruited;
        }

        private MilitaryCompany editingInfantry;

        private void DrawInfantry(MilitaryCompany group)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(group.Readiness, VillageUITheme.Body);
            if (group.Order == CompanyOrder.Garrison)
            {
                if (GUILayout.Button(editingInfantry == group ? "Chiudi" : "Specializza", VillageUITheme.QuietButton))
                {
                    editingInfantry = editingInfantry == group ? null : group;
                    GUIUtility.ExitGUI();
                }
            }
            else GUILayout.Label("Richiama per cambiare", VillageUITheme.Muted);
            GUILayout.EndHorizontal();
            if (editingInfantry != group || group.Order != CompanyOrder.Garrison) return;

            void Choice(Infantry type, string label)
            {
                if (GUILayout.Button(label, group.Specialty == type ? VillageUITheme.Button : VillageUITheme.QuietButton))
                {
                    group.Specialize(type);
                    editingInfantry = null;
                    GUIUtility.ExitGUI();
                }
            }
            Choice(Infantry.Spearmen, "Lancieri · Lancia per colpire dalla seconda fila");
            Choice(Infantry.Swordsmen, "Spadaccini · Colpi più rapidi con la spada");
            Choice(Infantry.Heavy, "Fanteria pesante · Spada e corazza");
            Choice(Infantry.Archers, "Arcieri · Arco e 12 frecce per soldato");
            GUILayout.Label("Gli arcieri tirano fino a 5 celle. Richiamali per rifornirli. Contro le porte serve la fanteria.", VillageUITheme.Muted);
            GUILayout.Label("La fanteria pesante subisce meno danni e abbatte le porte più in fretta. Marcia più lentamente.", VillageUITheme.Muted);
            GUILayout.Label("Al presidio o al campo i soldati restituiscono l’arma precedente anche se manca la nuova. Ordina i pezzi in Armeria.", VillageUITheme.Muted);
        }

        internal void DrawMilitary()
        {
            int fit = 0;
            for (int i = Jobs.Workers.Count - Jobs.Unassigned; i < Jobs.Workers.Count; i++)
                if (!Jobs.Workers[i].Routine.Sick) fit++;
            GUILayout.Label($"Difesa del villaggio · {fit} reclutabili", VillageUITheme.Title);
            GUILayout.Label("Ogni recluta occupa un adulto libero. Congedalo per riassegnarlo ai lavori civili.", VillageUITheme.Muted);
            if (village.Economy.WagesActive)
                GUILayout.Label("Le paghe di milizia e guardie si regolano in Stipendi.", VillageUITheme.Muted);
            if (village.Commerce.Raid != null)
            {
                village.GetComponent<PrototypeUI>().DrawIncursion(village.Commerce.Raid);
                GUILayout.Label("Schiera vicino al deposito. I soldati in posizione combattono automaticamente.", VillageUITheme.Muted);
            }
            DrawCompany(Trade.Militia, "Milizia · falò", fit > 0);
            GUILayout.Space(8);
            if (Barracks == null)
                GUILayout.Label(village.Development.Era < 2 ? "Guardie disponibili dalla seconda era con la caserma." :
                    "Costruisci la caserma in Costruzioni → Difesa per reclutare guardie.", VillageUITheme.Muted);
            else if (!Barracks.IsComplete)
                GUILayout.Label($"Caserma in costruzione · {Barracks.Progress:P0}", VillageUITheme.Muted);
            else DrawCompany(Trade.Guard, "Guardie · caserma", fit > 0);

            if (fit == 0) GUILayout.Label("Libera un adulto da un incarico civile o attendi la guarigione dei malati.", VillageUITheme.Muted);
            if (Jobs.Companies.Count > 0)
            {
                GUILayout.Space(8);
                GUILayout.Label("Squadre e reparti", VillageUITheme.Title);
                GUILayout.Label("Seleziona una squadra per comandare anche il reparto, il battaglione o tutto l’esercito. I caduti sono permanenti.", VillageUITheme.Muted);
                foreach (var group in Jobs.Companies)
                {
                    if (GUILayout.Button($"Batt. {group.Battalion} · Rep. {group.Regiment} · {group.Name} · {group.Count}/8 · {group.Status}   ›", VillageUITheme.QuietButton))
                    {
                        village.GetComponent<PrototypeUI>().SelectCompany(group);
                        GUIUtility.ExitGUI();
                    }
                    DrawInfantry(group);
                }
            }
            DrawReadiness();
            if (Jobs.Staffed(Trade.Militia) || Jobs.Staffed(Trade.Guard))
            {
                GUILayout.Space(8);
                GUILayout.Label("Organico", VillageUITheme.Title);
                foreach (var worker in Jobs.Workers)
                {
                    var role = Jobs.TradeOf(worker);
                    if (!Military(role)) continue;
                    var person = worker.Routine;
                    string status = worker.Recovering ? "Convalescenza" : person.Sick ? "Malattia" : person.ShouldRest || person.Resting ? "Riposo" :
                        worker.PostBlocked ? "Percorso bloccato" : worker.Deployed ? worker.Company.Status : worker.Drilling ? "In addestramento" : worker.ActiveTrade == role ? "In posizione" : "In trasferimento";
                    GUILayout.Label($"{person.Name} · {worker.Company.Name} · {status} · {worker.Vitality} PV", VillageUITheme.Body);
                    string level = worker.TrainingLevel switch { 2 => "Esperto", 1 => "Addestrato", _ => "Recluta" };
                    string weapon = worker.Bow ? $"Arco · {worker.Arrows}/{WorkerController.QuiverSize} frecce" :
                        worker.Weapon == ToolMetal.None ? "Disarmato" :
                        (worker.Sword != ToolMetal.None ? "Spada " : "Lancia ") + Metal(worker.Weapon);
                    GUILayout.Label($"{level} · {worker.DrillSeconds:0}/60 s · {weapon} · Corazza {Metal(worker.Cuirass)}", VillageUITheme.Muted);
                }
            }
        }

        private static string Metal(ToolMetal metal) => metal == ToolMetal.Iron ? "ferro" :
            metal == ToolMetal.Copper ? "rame" : "—";

        private void DrawReadiness()
        {
            GUILayout.Space(8);
            GUILayout.Label("Addestramento", VillageUITheme.Title);
            if (TrainingGround?.IsComplete != true)
                GUILayout.Label("Completa il campo di addestramento in Costruzioni → Difesa.", VillageUITheme.Muted);
            else
            {
                GUILayout.Label("Durante le esercitazioni il presidio si riduce. A 20 e 60 s la velocità in servizio aumenta del 5% e del 10%. Gli esperti tornano al posto.", VillageUITheme.Muted);
                TrainingButton(Trade.Militia, "Milizia");
                if (Barracks?.IsComplete == true) TrainingButton(Trade.Guard, "Guardie");
            }
            GUILayout.Space(8);
            GUILayout.Label("Armeria", VillageUITheme.Title);
            if (Armory?.IsComplete != true)
            {
                GUILayout.Label("Completa l’armeria in Costruzioni → Difesa.", VillageUITheme.Muted);
                return;
            }
            var store = Stock.Tools;
            GUILayout.Label($"Lance disponibili · {store.copperSpears} rame · {store.ironSpears} ferro", VillageUITheme.Body);
            GUILayout.Label($"Archi disponibili · {store.bows} · Frecce {store.arrows}", VillageUITheme.Body);
            GUILayout.Label($"Spade disponibili · {store.copperSwords} rame · {store.ironSwords} ferro", VillageUITheme.Body);
            GUILayout.Label($"Corazze disponibili · {store.copperCuirasses} rame · {store.ironCuirasses} ferro", VillageUITheme.Body);
            GUILayout.Label("Consegna automatica al presidio o al campo. Il ferro sostituisce il rame. Il congedo restituisce i pezzi.", VillageUITheme.Muted);
            if (Forge?.IsComplete != true)
                GUILayout.Label("Completa la fucina per produrre equipaggiamento.", VillageUITheme.Muted);
            else
            {
                GUILayout.Label(MetalInventory, VillageUITheme.Muted);
                Smithy.DrawEquipment();
            }
        }

        private void TrainingButton(Trade role, string name)
        {
            bool training = TrainingEnabled(role);
            if (GUILayout.Button(name + (training ? " · Sospendi esercitazioni" : " · Avvia esercitazioni"), VillageUITheme.QuietButton))
            {
                SetTraining(role, !training);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawCompany(Trade role, string name, bool canRecruit)
        {
            int total = 0, present = 0;
            foreach (var worker in Jobs.Workers)
                if (Jobs.TradeOf(worker) == role)
                {
                    total++;
                    if (!worker.Deployed && worker.ActiveTrade == role && !worker.Routine.ShouldRest) present++;
                }
            GUILayout.Label($"{name} · {present} in posizione su {total}", VillageUITheme.Body);
            GUILayout.BeginHorizontal();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && canRecruit;
            if (GUILayout.Button(role == Trade.Militia ? "Mobilita" : "Recluta", VillageUITheme.Button))
            {
                Assign(role, true);
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("+8", VillageUITheme.QuietButton))
            {
                RecruitBatch(role, 8);
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("+32", VillageUITheme.QuietButton))
            {
                RecruitBatch(role, 32);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = enabled && total > 0;
            if (GUILayout.Button("Congeda", VillageUITheme.QuietButton))
            {
                Assign(role, false);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
        }
    }
}
