using System;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    // One batch at the apothecary, one delivery shared with the workshop porter.
    public sealed class VillageDispensary
    {
        private const int Duration = 12;
        private readonly PrototypeBootstrap village;
        [Serializable]
        private sealed class State
        {
            public int reserve;
            public float work;
            public bool ready, carrying;
        }

        private State state = new State();
        public VillageDispensary(PrototypeBootstrap owner) => village = owner;
        public bool Carrying => state.carrying;
        public bool Ready => state.ready;
        internal int Reserve => village.Health.Emergency ? 60 : state.reserve;

        internal void Work(float seconds)
        {
            if (seconds <= 0 || state.ready || state.carrying || village.Health.Doses >= 12) return;
            var crafts = village.Economy.Crafts;
            if (state.work == 0)
            {
                if (crafts.Count(Good.Herbs) < 2) return;
                crafts.Take(Good.Herbs);
                crafts.Take(Good.Herbs);
            }
            village.Hygiene.Activity(VillageBuilding.Apothecary, Math.Min(seconds, Duration - state.work));
            state.work += seconds;
            if (state.work < Duration) return;
            state.work = 0;
            state.ready = true;
        }

        internal void PickUp()
        {
            if (!state.ready) return;
            state.ready = false;
            state.carrying = true;
        }

        internal void Deliver()
        {
            if (state.carrying && village.Health.AddDose()) state.carrying = false;
        }

        internal string Status => Carrying ? "Dose in viaggio" : Ready ? "Dose da ritirare" :
            state.work > 0 ? $"Preparazione · {Math.Ceiling(Duration - state.work)} s" :
            village.Health.Doses >= 12 ? "Infermeria rifornita" :
            village.Economy.Crafts.Count(Good.Herbs) < 2 ? "Servono 2 erbe" : "In attesa dello speziale";

        internal void Draw()
        {
            GUILayout.Label($"Rimedi in infermeria {village.Health.Doses}/12 · {Status}", Body);
            GUILayout.Label($"2 erbe → 1 dose in {Duration} s · Erbe disponibili {village.Economy.Crafts.Count(Good.Herbs)}", Muted);
            if (village.Health.Emergency) GUILayout.Label("Emergenza · tutte le erbe sono riservate alle cure.", Muted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", QuietButton) && state.reserve > 0) state.reserve--;
            GUILayout.Label($"Riserva ordinaria {state.reserve}", Body);
            if (GUILayout.Button("+", QuietButton) && state.reserve < 60) state.reserve++;
            GUILayout.EndHorizontal();
        }

        public string ExportJson() => JsonUtility.ToJson(state);

        private static State Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return new State();
            try
            {
                var s = JsonUtility.FromJson<State>(json);
                return s != null && (uint)s.reserve <= 60 && s.work >= 0 && s.work < Duration &&
                    !(s.ready && s.carrying) && (s.work == 0 || !s.ready && !s.carrying) &&
                    JsonUtility.ToJson(s) == json ? s : null;
            }
            catch (ArgumentException) { return null; }
        }

        internal static bool Valid(string json) => Decode(json) != null;
        public bool TryRestore(string json)
        {
            var saved = Decode(json);
            if (saved == null) return false;
            state = saved;
            return true;
        }
    }
}
