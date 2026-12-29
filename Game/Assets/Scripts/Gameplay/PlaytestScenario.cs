using System.Collections;
using UnityEngine;

namespace Echi.Gameplay
{
    // Supply the seed and village before either the world or the bootstrap wakes.
    [DefaultExecutionOrder(-10000), DisallowMultipleComponent, RequireComponent(typeof(PrototypeBootstrap))]
    public sealed class PlaytestScenario : MonoBehaviour
    {
        [SerializeField] private TextAsset checkpoint;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string hint;
        private bool confirmReset;

        private void Awake()
        {
            Time.timeScale = 0f;
            // A manual load already supplied the player's own snapshot for this scene.
            if (VillageSave.Pending == null)
                VillageSave.Pending = VillageSave.Decode(checkpoint.text);
        }

        private IEnumerator Start()
        {
            var village = GetComponent<PrototypeBootstrap>();
            // The first Update still receives the delta sampled before Awake paused the clock.
            village.enabled = false;
            yield return null;
            village.enabled = true;
            village.Reports.MarkDebug("playtest_" + gameObject.scene.name);
            GetComponent<VillageMessenger>().Report("Prova · " + title, hint, village.VillageCenter, false);
        }

        internal void DrawPanel(VillageSave save)
        {
            GUILayout.Label("Prova · " + title, VillageUITheme.Title);
            GUILayout.Label(hint, VillageUITheme.Body);
            GUILayout.Label("Salvataggio separato per questa scena.", VillageUITheme.Muted);
            if (!confirmReset)
            {
                if (GUILayout.Button("Ricomincia prova", VillageUITheme.QuietButton)) confirmReset = true;
                return;
            }
            GUILayout.Label("Ripartire dal punto iniziale? Perderai i progressi non salvati.", VillageUITheme.Body);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ricomincia", VillageUITheme.Button))
            {
                save.RestartPlaytest();
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("Annulla", VillageUITheme.QuietButton)) confirmReset = false;
            GUILayout.EndHorizontal();
        }
    }
}
