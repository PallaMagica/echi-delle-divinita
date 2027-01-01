using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageProduction
    {
        public ConstructionSite Barracks { get; private set; }
        public ConstructionSite Armory { get; private set; }
        public ConstructionSite Stable { get; private set; }
        public ConstructionSite TrainingGround { get; private set; }

        internal static bool SupportBuilding(VillageBuilding kind) =>
            kind is VillageBuilding.Armory or VillageBuilding.TrainingGround or VillageBuilding.Stable;
        internal static bool Inspectable(VillageBuilding kind) => SupportBuilding(kind) || Job(kind) != Trade.None;
        internal ConstructionSite Building(VillageBuilding kind) => kind switch
        {
            VillageBuilding.Stable => Stable,
            VillageBuilding.Armory => Armory,
            VillageBuilding.TrainingGround => TrainingGround,
            _ => Site(Job(kind))
        };

        public const int HorseSeconds = 20;
        public int Horses => state.horses;
        public int HorseOrders => state.horseOrders;
        public float HorseProgress => state.horseWork / HorseSeconds;

        public bool PrepareHorses(int count)
        {
            if (Stable?.IsComplete != true || count < 1 || count > MilitaryCompany.Capacity ||
                !Stock.ProcessGrain(count * 2, "stable")) return false;
            state.horseOrders += count;
            village.Reports.Record("player_decision", "stable", count.ToString());
            return true;
        }

        // Work stays with the stable when the rider rests, changes squad or is called away.
        internal bool TakeHorse(float seconds)
        {
            if (state.horses > 0)
            {
                state.horses--;
                return true;
            }
            if (state.horseOrders == 0) return false;
            state.horseWork += seconds;
            if (state.horseWork < HorseSeconds) return false;
            state.horseOrders--;
            state.horseWork = state.horseOrders == 0 ? 0 : state.horseWork - HorseSeconds;
            return true;
        }

        internal void ReturnHorse() => state.horses++;

        private void DrawStable()
        {
            GUILayout.Label($"Scuderia · {Horses} cavalli liberi · {HorseOrders} da preparare", VillageUITheme.Title);
            if (Stable?.IsComplete != true)
            {
                GUILayout.Label("Completa la scuderia in Costruzioni → Difesa.", VillageUITheme.Muted);
                return;
            }
            GUILayout.Label($"Grano disponibile · {Stock.GrainStock} · 2 per cavallo, consumati all’ordine.", VillageUITheme.Body);
            GUILayout.Label("I cavalieri al presidio lavorano insieme in scuderia. Servono 20 secondi di lavoro per cavallo. Il congedo libera la cavalcatura.", VillageUITheme.Muted);
            if (HorseOrders > 0) VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale), HorseProgress);
            GUILayout.BeginHorizontal();
            bool enabled = GUI.enabled;
            void Order(int count)
            {
                GUI.enabled = enabled && Stock.GrainStock >= count * 2;
                if (GUILayout.Button(count == 1 ? "Prepara 1 cavallo" : "Prepara 8 cavalli", VillageUITheme.QuietButton))
                {
                    PrepareHorses(count);
                    GUIUtility.ExitGUI();
                }
            }
            Order(1);
            Order(8);
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
        }

        public bool TrainingEnabled(Trade role) => village.Population.Alert < MilitaryAlert.Mobilization && TrainingGround?.IsComplete == true &&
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
            GUILayout.Label("In linea o muro di scudi, orienta le lance verso i centauri per fermarne la carica.", VillageUITheme.Muted);
            Choice(Infantry.Swordsmen, "Spadaccini · Colpi più rapidi con la spada");
            Choice(Infantry.Heavy, "Fanteria pesante · Spada e corazza");
            Choice(Infantry.Cavalry, "Cavalleria · Cavallo e lancia");
            GUILayout.Label("A cavallo la marcia è più veloce del 60%. Ordina i cavalli in Scuderia. Chi aspetta combatte a piedi. Dopo lo schieramento, attiva Carica per attaccare da 3 a 5 celle.", VillageUITheme.Muted);
            Choice(Infantry.Archers, "Arcieri · Arco e 12 frecce per soldato");
            GUILayout.Label("Gli arcieri tirano fino a 5 celle. Richiamali per rifornirli. Contro le porte serve la fanteria.", VillageUITheme.Muted);
            GUILayout.Label("La fanteria pesante subisce meno danni e abbatte le porte più in fretta. Marcia più lentamente.", VillageUITheme.Muted);
            GUILayout.Label("Al presidio o al campo i soldati restituiscono l’arma precedente anche se manca la nuova. Ordina i pezzi in Armeria.", VillageUITheme.Muted);
        }

        private MilitaryCompany watchPost, watchNext;

        private void DrawWatch(MilitaryCompany group)
        {
            if (group.Watch is { } watch)
            {
                if (group != watch.Duty)
                {
                    int slot = group == watch.Morning ? 0 : group == watch.Afternoon ? 1 : 2;
                    GUILayout.Label($"Turno {GuardWatch.Hours(slot)} · In servizio {watch.Duty.Name}", VillageUITheme.Muted);
                    return;
                }
                GUILayout.Label($"Turni · {watch.Status}", VillageUITheme.Body);
                GUILayout.Label($"06–14 {watch.Morning.Name} · 14–22 {watch.Afternoon.Name} · 22–06 {watch.Night.Name}", VillageUITheme.Muted);
                if (GUILayout.Button("Interrompi turni · mantieni la postazione", VillageUITheme.QuietButton))
                {
                    watch.Stop();
                    GUIUtility.ExitGUI();
                }
                return;
            }
            if (group.Order != CompanyOrder.Hold) return;
            if (GUILayout.Button(group == watchPost ? "Annulla scelta" : "Organizza turni di guardia", VillageUITheme.QuietButton))
            {
                watchPost = group == watchPost ? null : group;
                watchNext = null;
                GUIUtility.ExitGUI();
            }
            if (watchPost != group) return;
            if (!GuardWatch.Compatible(group, watchNext) || !Jobs.Companies.Contains(watchNext)) watchNext = null;
            int shift = GuardWatch.Shift(village.Life.Hour);
            GUILayout.Label($"{GuardWatch.Hours(shift)} · {group.Name} in servizio", VillageUITheme.Body);
            if (watchNext != null)
                GUILayout.Label($"{GuardWatch.Hours((shift + 1) % 3)} · {watchNext.Name}", VillageUITheme.Body);
            string hours = GuardWatch.Hours((shift + (watchNext == null ? 1 : 2)) % 3);
            GUILayout.Label($"Scegli la riserva per il turno {hours}. Il cambio attende l’arrivo di tutti e la fine degli scontri.", VillageUITheme.Muted);
            int options = 0;
            foreach (var reserve in Jobs.Companies)
            {
                if (reserve == watchNext || !GuardWatch.Compatible(group, reserve)) continue;
                options++;
                var action = watchNext == null ? "Scegli" : "Avvia turni con";
                if (!GUILayout.Button($"{action} {reserve.Name} · {reserve.SpecialtyName}", VillageUITheme.QuietButton)) continue;
                if (watchNext == null) watchNext = reserve;
                else if (Jobs.StartWatch(group, watchNext, reserve)) watchPost = watchNext = null;
                GUIUtility.ExitGUI();
            }
            if (options == 0)
                GUILayout.Label("Servono due squadre libere al presidio con gli stessi posti occupati in formazione.", VillageUITheme.Muted);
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
            DrawAlert();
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
                GUILayout.Label("A 15 di morale la squadra si ritira. Al presidio recupera un punto al secondo fino alla base di 70.", VillageUITheme.Muted);
                GUILayout.Label("Seleziona una squadra per comandare anche il reparto, il battaglione o tutto l’esercito. I caduti sono permanenti.", VillageUITheme.Muted);
                GUILayout.Label("Schiera una squadra e scegli due riserve per coprire lo stesso posto giorno e notte. Un nuovo ordine o una perdita interrompe i turni.", VillageUITheme.Muted);
                foreach (var group in Jobs.Companies)
                {
                    if (GUILayout.Button($"Batt. {group.Battalion} · Rep. {group.Regiment} · {group.Name} · {group.Count}/8 · {group.Status}   ›", VillageUITheme.QuietButton))
                    {
                        village.GetComponent<PrototypeUI>().SelectCompany(group);
                        GUIUtility.ExitGUI();
                    }
                    GUILayout.Label($"Morale {group.Morale}/100 · {group.MoraleState}", VillageUITheme.Body);
                    VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale, GUILayout.ExpandWidth(true)), group.Morale / 100f);
                    GUILayout.Label($"Esiti {group.BattleRecord:+0;-0;0} · Equipaggiamento +{group.EquipmentBonus} · Fatica −{group.FatiguePenalty} · Fame e arretrati −{group.SupplyPenalty}", VillageUITheme.Muted);
                    if (group.Rallying)
                        GUILayout.Label("La squadra torna disponibile a 40 di morale.", VillageUITheme.Muted);
                    else if (group.Pressure > 0)
                        GUILayout.Label($"In inferiorità numerica · −{group.Pressure} morale al secondo", VillageUITheme.Muted);
                    DrawInfantry(group);
                    DrawWatch(group);
                }
            }
            DrawStable();
            DrawReadiness();
            if (Jobs.Staffed(Trade.Militia) || Jobs.Staffed(Trade.Guard))
            {
                GUILayout.Space(8);
                GUILayout.Label("Organico", VillageUITheme.Title);
                GUILayout.Label("Con meno di 60 punti di energia la marcia rallenta del 10%. I danni calano del 20% sotto i 40 punti e del 40% sotto i 20. A zero il soldato finisce lo scontro e riposa fino a 60.", VillageUITheme.Muted);
                foreach (var worker in Jobs.Workers)
                {
                    var role = Jobs.TradeOf(worker);
                    if (!Military(role)) continue;
                    var person = worker.Routine;
                    string status = worker.Recovering ? "Convalescenza" : person.Sick ? "Malattia" : worker.NeedsSleep ? "Riposo obbligatorio" : person.ShouldRest || person.Resting ? "Riposo" :
                        worker.PostBlocked ? "Percorso bloccato" : worker.Deployed ? worker.Company.Status : worker.TendingHorse ? "In scuderia" : worker.Drilling ? "In addestramento" : worker.ActiveTrade == role ? "In posizione" : "In trasferimento";
                    GUILayout.Label($"{person.Name} · {worker.Company.Name} · {status} · {worker.Vitality} PV", VillageUITheme.Body);
                    GUILayout.Label($"Energia {worker.Energy}/100 · {worker.EnergyState}", VillageUITheme.Muted);
                    VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale, GUILayout.ExpandWidth(true)), worker.Energy / 100f);
                    string level = worker.TrainingLevel switch { 2 => "Esperto", 1 => "Addestrato", _ => "Recluta" };
                    string weapon = worker.Bow ? $"Arco · {worker.Arrows}/{WorkerController.QuiverSize} frecce" :
                        worker.Weapon == ToolMetal.None ? "Disarmato" :
                        (worker.Sword != ToolMetal.None ? "Spada " : "Lancia ") + Metal(worker.Weapon);
                    GUILayout.Label($"{level} · {worker.DrillSeconds:0}/60 s · {(worker.Mounted ? "A cavallo · " : "")}{weapon} · Corazza {Metal(worker.Cuirass)}", VillageUITheme.Muted);
                }
            }
        }

        private static string Metal(ToolMetal metal) => metal == ToolMetal.Iron ? "ferro" :
            metal == ToolMetal.Copper ? "rame" : "—";

        private void DrawReadiness()
        {
            GUILayout.Space(8);
            GUILayout.Label("Addestramento", VillageUITheme.Title);
            if (village.Population.Alert >= MilitaryAlert.Mobilization)
                GUILayout.Label("Esercitazioni sospese fino al ritorno a Pace o Vigilanza.", VillageUITheme.Muted);
            else if (TrainingGround?.IsComplete != true)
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
                if (Jobs.TradeOf(worker) == role && !worker.Company.Conscripted)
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
