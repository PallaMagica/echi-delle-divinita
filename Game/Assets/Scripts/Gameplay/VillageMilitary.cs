using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageProduction
    {
        public ConstructionSite Barracks { get; private set; }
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

        internal void DrawMilitary()
        {
            int fit = 0;
            for (int i = Jobs.Workers.Count - Jobs.Unassigned; i < Jobs.Workers.Count; i++)
                if (!Jobs.Workers[i].Routine.Sick) fit++;
            GUILayout.Label($"Difesa del villaggio · {fit} reclutabili", VillageUITheme.Title);
            GUILayout.Label("Ogni recluta occupa un adulto libero. Congedalo per riassegnarlo ai lavori civili.", VillageUITheme.Muted);
            if (village.Economy.WagesActive)
                GUILayout.Label("Le paghe di milizia e guardie si regolano in Stipendi.", VillageUITheme.Muted);
            DrawCompany(Trade.Militia, "Milizia · falò", fit > 0);
            GUILayout.Space(8);
            if (Barracks == null)
                GUILayout.Label(village.Development.Era < 2 ? "Guardie disponibili dalla seconda era con la caserma." :
                    "Costruisci la caserma in Costruzioni → Difesa per reclutare guardie.", VillageUITheme.Muted);
            else if (!Barracks.IsComplete)
                GUILayout.Label($"Caserma in costruzione · {Barracks.Progress:P0}", VillageUITheme.Muted);
            else DrawCompany(Trade.Guard, "Guardie · caserma", fit > 0);

            if (fit == 0) GUILayout.Label("Libera un adulto da un incarico civile o attendi la guarigione dei malati.", VillageUITheme.Muted);
            if (Jobs.Staffed(Trade.Militia) || Jobs.Staffed(Trade.Guard))
            {
                GUILayout.Space(8);
                GUILayout.Label("Organico", VillageUITheme.Title);
                foreach (var worker in Jobs.Workers)
                {
                    var role = Jobs.TradeOf(worker);
                    if (!Military(role)) continue;
                    var person = worker.Routine;
                    string status = person.Sick ? "Malattia" : person.ShouldRest || person.Resting ? "Riposo" :
                        worker.PostBlocked ? "Percorso bloccato" : worker.ActiveTrade == role ? "In posizione" : "In trasferimento";
                    GUILayout.Label($"{person.Name} · {Role(role)} · {status}", VillageUITheme.Body);
                }
            }
        }

        private void DrawCompany(Trade role, string name, bool canRecruit)
        {
            int total = 0, present = 0;
            foreach (var worker in Jobs.Workers)
                if (Jobs.TradeOf(worker) == role)
                {
                    total++;
                    if (worker.ActiveTrade == role && !worker.Routine.ShouldRest) present++;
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
