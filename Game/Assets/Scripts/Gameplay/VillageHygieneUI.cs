using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using Point = Echi.Gameplay.VillageHygieneNetwork.Point;
using Task = Echi.Gameplay.VillageHygieneMaintenance.Task;
using static Echi.Gameplay.VillageUITheme;
using static Echi.Gameplay.VillageHygieneNetwork;
using static Echi.Gameplay.VillageHygieneMaintenance;

namespace Echi.Gameplay
{
    public sealed partial class VillageHygiene
    {
        private readonly Dictionary<(B, Vector3Int), string> previews = new Dictionary<(B, Vector3Int), string>();

        // The layout planner supplies the entrance, just as it does for existing sites.
        public string Preview(B kind, Vector3 position)
        {
            Ensure();
            var point = new Point { id = Sites.Count + 1, kind = kind, door = Cell(position) };
            var key = (kind, point.door);
            if (previews.TryGetValue(key, out string cached)) return cached;
            bool toilets = kind == B.Latrine;
            int source = point.id;
            VillageHygieneNetwork test;
            if (kind == B.Fountain)
            {
                source = BestSource(point, out test);
                if (source == 0) return "Nessun nuovo abitante servito · costruisci prima un pozzo";
                if (water.Used(source) == WellCapacity && test.Count == water.Count)
                    return previews[key] = "0 nuovi utenti · pozzo pieno, serve una nuova fonte";
            }
            else test = Allocate(toilets, point);
            int gain = test.Count - (toilets ? sanitation : water).Count;
            string detail = toilets ? $"{LatrineCapacity - test.Used(point.id)} posti liberi" :
                $"pozzo {source} · {WellCapacity - test.Used(source)} posti residui";
            return previews[key] = $"{gain:+0;-0;0} abitanti serviti · {detail}";
        }

        public string Describe(int id)
        {
            Ensure();
            var person = data.people.Find(p => p.id == id);
            if (person == null) return "";
            string Access(VillageHygieneNetwork service, string label, int days)
            {
                int point = service.Service(id);
                if (point != 0)
                    return $"{VillageProduction.Title(Sites[point - 1].Kind)} {point} · {service.Steps(id)} passi";
                string cause = service.Steps(id) >= 0 ? "posti esauriti" :
                    $"nessun servizio attivo entro {Reach} passi";
                return label + " · " + cause + (days == 0 ? "" : $" · {days} giorni senza servizio");
            }
            return Access(water, "Acqua", person.water) + "\n" + Access(sanitation, "Latrine", person.sanitation);
        }

        private string WellInfo(int id) =>
            $"Pozzo {id} · {water.Used(id)}/{WellCapacity} assegnati · {WellCapacity - water.Used(id)} liberi";

        private static string Status(Task task)
        {
            if (task.latrine == 0)
                return $"Via ({task.cell.x}, {task.cell.y}) · {task.age / Day:0.0} giorni dall’ultima pulizia · {task.work:0.0} s di lavoro";
            string when = task.Closed ? "servizio sospeso" : task.Due ?
                $"sospensione tra {Math.Ceiling(2 * Day - task.age)} s" :
                $"manutenzione tra {Math.Ceiling(Day - task.age)} s";
            return $"Latrine {task.latrine} · {when}" + (task.active ? $" · {task.work:0.0}/{LatrineWork} s" : "");
        }

        private static void DrawTask(Task task)
        {
            GUILayout.Label(Status(task), Muted);
            if (GUILayout.Button(task.priority ? "Priorità alta · ripristina" : "Dai priorità", QuietButton))
                task.priority = !task.priority;
        }

        public void DrawPanel()
        {
            Ensure();
            int total = data.people.Count;
            GUILayout.Label($"Acqua {water.Count}/{total} · Latrine {sanitation.Count}/{total}", Body);
            GUILayout.Label($"Servizi gratuiti entro {Reach} passi. I posti delle fontane sono inclusi nel pozzo.", Muted);
            foreach (var p in points)
            {
                if (p.kind == B.Well) GUILayout.Label(WellInfo(p.id), Body);
                if (p.kind == B.Fountain) GUILayout.Label(FountainInfo(p.id, p.source), Muted);
            }
            int streets = Crew.tasks.Count(t => t.Due && t.latrine == 0);
            int pending = Crew.tasks.Count(t => t.Due && t.latrine != 0);
            GUILayout.Label($"In attesa · {streets} strade e {pending} latrine", Body);
            GUILayout.Label($"Addetti assegnati · {(village.Jobs.Staffed(Trade.Caretaker) ? 1 : 0)}", Muted);
            GUILayout.Label($"Cammino {Crew.travel:0} s · Pulizia {Crew.cleaning:0} s · Latrine {Crew.repairs:0} s", Muted);
            foreach (var t in Crew.tasks.Where(t => t.Due).OrderByDescending(t => t.active)
                .ThenByDescending(t => t.Urgent).ThenByDescending(t => t.waiting))
                DrawTask(t);
        }

        private string FountainInfo(int id, int well) => $"Fontana {id} · " +
            (well == 0 ? "manca un pozzo" : $"{water.Used(id)}/{FountainCapacity} dal pozzo {well}");

        public void DrawSite(ConstructionSite site)
        {
            Ensure();
            int id = 1;
            while (id <= Sites.Count && Sites[id - 1] != site) id++;
            if (id > Sites.Count || !site.IsComplete) return;
            if (site.Kind == B.Well)
            {
                GUILayout.Label(WellInfo(id), Body);
                foreach (var link in data.links.Where(l => l.well == id))
                    GUILayout.Label(FountainInfo(link.fountain, id), Muted);
            }
            else if (site.Kind == B.Fountain)
            {
                var link = data.links.Find(l => l.fountain == id);
                GUILayout.Label(FountainInfo(id, link?.well ?? 0), Body);
                foreach (var point in points)
                    if (point.kind == B.Well && link != null && link.well != point.id &&
                        GUILayout.Button("Collega · " + WellInfo(point.id), QuietButton))
                    {
                        link.well = point.id;
                        refresh = 0;
                    }
            }
            else if (site.Kind == B.Latrine)
            {
                GUILayout.Label($"{sanitation.Used(id)}/{LatrineCapacity} posti assegnati", Body);
                DrawTask(Crew.Register(Door(site), id));
            }
            else DrawTask(Crew.Register(Door(site)));
        }
    }
}
