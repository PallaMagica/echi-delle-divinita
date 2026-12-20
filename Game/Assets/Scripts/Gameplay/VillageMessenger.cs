using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Session-local messages and optional automatic pause for urgent village events.</summary>
    public sealed class VillageMessenger : MonoBehaviour
    {
        public sealed class Message
        {
            public string Title { get; internal set; }
            public string Detail { get; internal set; }
            public Vector2 Location { get; internal set; }
            public float SimulationTime { get; internal set; }
            public bool Urgent { get; internal set; }
            public bool Read { get; internal set; }
        }

        private readonly List<Message> messages = new List<Message>();
        private PrototypeBootstrap village;
        private bool shortageReported;
        private bool ownsPause;
        private float speedBeforePause = 1f;
        private Vector2 scroll;
        public bool AutoPauseUrgent { get; set; } = true;
        public bool PausedForMessage => ownsPause && Mathf.Approximately(Time.timeScale, 0f);
        public IReadOnlyList<Message> Messages => messages;
        public int UnreadCount { get; private set; }

        public void Initialize(PrototypeBootstrap owner)
        {
            village = owner;
            shortageReported = owner != null && owner.Population != null && owner.Population.Hungry;
        }

        private void Update()
        {
            // A speed change through the existing HUD or debug controls takes precedence.
            if (ownsPause && !Mathf.Approximately(Time.timeScale, 0f)) ownsPause = false;
            if (village == null || !village.VillageStarted || village.Population == null) return;
            var hungry = village.Population.Hungry;
            if (hungry && !shortageReported)
            {
                Report("Carenza alimentare", "Le scorte non coprono le razioni dovute. Controlla raccolta e provviste.",
                    village.VillageCenter, true);
                shortageReported = true;
            }
            // Treat brief fluctuations during recovery as one crisis, not repeated alerts.
            if (!hungry && village.Population.RecoverySecondsRemaining <= 0f) shortageReported = false;
        }

        /// <summary>Called by actual game systems when a noteworthy event is known.</summary>
        public void Report(string title, string detail, Vector2 location, bool urgent)
        {
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("A message needs a title.", nameof(title));
            messages.Add(new Message { Title = title, Detail = detail ?? "", Location = location,
                SimulationTime = Time.time, Urgent = urgent });
            UnreadCount++;
            if (!urgent || !AutoPauseUrgent || Mathf.Approximately(Time.timeScale, 0f)) return;
            speedBeforePause = Time.timeScale;
            ownsPause = true;
            Time.timeScale = 0f;
        }

        public void MarkAllRead()
        {
            foreach (var message in messages) message.Read = true;
            UnreadCount = 0;
        }

        /// <summary>Only resumes a pause made by this component, preserving the previous speed.</summary>
        public void ResumeAfterMessage()
        {
            if (!PausedForMessage) { ownsPause = false; return; }
            ownsPause = false;
            Time.timeScale = speedBeforePause;
        }

        /// <summary>Draw the session chronicle inside the host's scrollable panel.</summary>
        public void DrawPanel(bool showSettings = true)
        {
            VillageUITheme.Ensure();
            GUILayout.Label("Messaggi del villaggio", VillageUITheme.Title);
            if (showSettings) AutoPauseUrgent = GUILayout.Toggle(AutoPauseUrgent, "Metti in pausa per notizie urgenti");
            if (PausedForMessage)
            {
                GUILayout.Label("Partita in pausa per una notizia urgente.", VillageUITheme.Body);
                if (GUILayout.Button("Riprendi", VillageUITheme.Button)) ResumeAfterMessage();
            }
            if (messages.Count == 0)
            {
                GUILayout.Label("Nessun messaggio ricevuto.", VillageUITheme.Muted);
                return;
            }
            if (UnreadCount > 0 && GUILayout.Button("Segna tutti come letti", VillageUITheme.QuietButton)) MarkAllRead();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.MaxHeight(260));
            for (var i = messages.Count - 1; i >= 0; i--)
            {
                var message = messages[i];
                GUILayout.Label((message.Urgent ? "URGENTE · " : "") + message.Title + (message.Read ? "" : " · Nuovo"), VillageUITheme.Body);
                GUILayout.Label(message.Detail + "  ·  Tempo di gioco: " + Mathf.FloorToInt(message.SimulationTime) + " s", VillageUITheme.Muted);
            }
            GUILayout.EndScrollView();
        }
    }
}
