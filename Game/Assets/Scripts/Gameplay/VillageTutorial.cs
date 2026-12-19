using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum TutorialStage { Campfire, Food, House, NewResident, Tools, Completed }

    /// <summary>A guide over the live village: progress never resets or grants gameplay resources.</summary>
    public sealed class VillageTutorial : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private bool dismissed;
        private readonly Queue<string> celebrations = new Queue<string>();
        private string celebration;
        private float celebrationUntil;
        private GUIStyle echoStyle;
        private Vector2 scroll;
        private SpriteRenderer blessing;
        private Sprite blessingSprite;
        private Texture2D blessingTexture;
        private float blessingStarted;

        public TutorialStage Stage { get; private set; }
        public bool IsCompleted => Stage == TutorialStage.Completed;
        public bool WasSkipped { get; private set; }
        public bool IsActive => village != null && !WasSkipped && !IsCompleted;
        public bool CanShowGuide => village != null && !dismissed;
        public bool IsGuidanceVisible
        {
            get
            {
                if (!CanShowGuide) return false;
                var ui = village.GetComponent<PrototypeUI>();
                var debug = village.GetComponent<DebugToolsUI>();
                return (ui == null || (!ui.IsResearchOpen && ui.ShowTutorialPanel)) &&
                    (debug == null || !debug.IsOpen);
            }
        }

        public static Rect GuideRect
        {
            get
            {
                var width = Mathf.Min(390f, Screen.width - 24f);
                var top = Screen.width < 760 ? 126f : 106f;
                var height = Mathf.Max(1f, Mathf.Min(310f, Screen.height - top - 60f));
                return new Rect(12f, top, width, height);
            }
        }

        public bool BlocksWorldInput(Vector2 guiPoint) => IsGuidanceVisible && GuideRect.Contains(guiPoint);

        public void Initialize(PrototypeBootstrap owner) { village = owner; }

        public event System.Action<TutorialStage, string> StepChanged;

        internal void Capture(VillageSnapshot data)
        {
            data.tutorial = Stage;
            data.skipped = WasSkipped;
            data.dismissed = dismissed;
        }

        internal void Restore(VillageSnapshot data)
        {
            Stage = data.tutorial;
            WasSkipped = data.skipped;
            dismissed = data.dismissed;
        }

        public void Skip()
        {
            if (!IsCompleted && !WasSkipped)
            {
                WasSkipped = true;
                StepChanged?.Invoke(Stage, "skipped");
            }
            dismissed = true;
        }

        private void Update()
        {
            EvaluateProgress();
            UpdateBlessing();
            if (IsGuidanceVisible && Time.unscaledTime >= celebrationUntil && celebrations.Count > 0)
            {
                celebration = celebrations.Dequeue();
                celebrationUntil = Time.unscaledTime + 7f;
            }
        }

        public void EvaluateProgress()
        {
            if (!IsActive) return;
            // Catch up with actions performed early, including discoveries made with the guide hidden.
            while (Stage != TutorialStage.Completed && HasReachedNextMilestone())
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire:
                        celebrations.Enqueue("Tre vite attorno a una scintilla. Il tuo villaggio è nato.");
                        break;
                    case TutorialStage.Food:
                        ShowBlessing();
                        celebrations.Enqueue("Un soffio dorato attraversa il fuoco. La tua presenza li accompagna: il primo cibo è arrivato.");
                        break;
                    case TutorialStage.House:
                        celebrations.Enqueue("I tre fondatori hanno un riparo. Questa radura comincia a sentirsi casa.");
                        break;
                    case TutorialStage.NewResident:
                        celebrations.Enqueue("Qualcuno ha scelto di restare. Una nuova mano può aiutare il villaggio.");
                        break;
                    case TutorialStage.Tools:
                        celebrations.Enqueue("Una prima scoperta! Con gli utensili, anche le rocce diventano una possibilità.");
                        break;
                }
                StepChanged?.Invoke(Stage, "completed");
                Stage++;
                if (!IsCompleted) StepChanged?.Invoke(Stage, "started");
                scroll = Vector2.zero;
            }
        }

        private bool HasReachedNextMilestone()
        {
            switch (Stage)
            {
                case TutorialStage.Campfire: return village.VillageStarted;
                case TutorialStage.Food: return village.Resources != null && village.Resources.TotalFoodDeposited > 0;
                case TutorialStage.House: return village.CompletedHouseCount >= 3;
                case TutorialStage.NewResident: return village.Population != null && village.Population.Current > 3;
                case TutorialStage.Tools: return village.Research != null && village.Research.PrimitiveToolsUnlocked;
                default: return false;
            }
        }

        private void ShowBlessing()
        {
            if (!Application.isPlaying) return;
            blessingTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var pixels = new Color[64 * 64];
            for (var y = 0; y < 64; y++)
            for (var x = 0; x < 64; x++)
            {
                var radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                pixels[y * 64 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(radius - 25f) / 3f));
            }
            blessingTexture.SetPixels(pixels);
            blessingTexture.Apply();
            blessingSprite = Sprite.Create(blessingTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 32f);
            var effect = new GameObject("First food blessing");
            effect.transform.SetParent(transform);
            effect.transform.position = village.VillageCenter;
            blessing = effect.AddComponent<SpriteRenderer>();
            blessing.sprite = blessingSprite;
            blessing.sortingOrder = 45;
            blessingStarted = Time.unscaledTime;
            UpdateBlessing();
        }

        private void UpdateBlessing()
        {
            if (blessing == null) return;
            var progress = (Time.unscaledTime - blessingStarted) / 2.5f;
            if (progress >= 1f)
            {
                Destroy(blessing.gameObject);
                Destroy(blessingSprite);
                Destroy(blessingTexture);
                return;
            }
            blessing.transform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.8f, progress);
            blessing.color = new Color(1f, .8f, .35f, Mathf.Sin(progress * Mathf.PI) * .55f);
        }

        private void OnDestroy()
        {
            if (blessing != null) Destroy(blessing.gameObject);
            if (blessingSprite != null) Destroy(blessingSprite);
            if (blessingTexture != null) Destroy(blessingTexture);
        }

        public string RelevantJob
        {
            get
            {
                if (!IsActive || village.Jobs == null) return null;
                if (village.Population != null && village.Population.Hungry) return "Raccoglitori";
                switch (Stage)
                {
                    case TutorialStage.Food: return "Raccoglitori";
                    case TutorialStage.House:
                        return village.Jobs.Lumberjacks == 0 ? "Boscaioli" : "Costruttori";
                    case TutorialStage.NewResident:
                        if (village.CompletedHouseCount < 4)
                            return village.Jobs.Lumberjacks == 0 ? "Boscaioli" : "Costruttori";
                        return "Raccoglitori";
                    case TutorialStage.Tools:
                        return village.Resources.TotalDeposited < village.Research.RequiredWood && village.Jobs.Lumberjacks == 0
                            ? "Boscaioli" : "Ciottoli";
                    default: return null;
                }
            }
        }

        private string ObjectiveTitle
        {
            get
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire: return "Accendi il primo fuoco";
                    case TutorialStage.Food: return "Prenditi cura di loro";
                    case TutorialStage.House: return "Dai forma al villaggio";
                    case TutorialStage.NewResident: return "Fai spazio a una nuova vita";
                    case TutorialStage.Tools: return "Il villaggio impara facendo";
                    default: return "Questo è soltanto l'inizio";
                }
            }
        }

        private string Guidance
        {
            get
            {
                switch (Stage)
                {
                    case TutorialStage.Campfire:
                        return "Tre viandanti cercano una casa. Esplora la mappa con WASD o le frecce e avvicinati con la rotella.\nClicca sul terreno quando il falò è verde: sarà il cuore del tuo villaggio.";
                    case TutorialStage.Food:
                        return "Premi + accanto a Raccoglitori: gli abitanti portano funghi e bacche al deposito. Ognuno consuma 1 cibo ogni " +
                            village.Population.FoodConsumptionIntervalSeconds.ToString("0.#") +
                            " secondi di gioco, con consumi distribuiti nel tempo; le bacche ricrescono.\nObiettivo: ricevi la prima consegna di cibo.";
                    case TutorialStage.House:
                        return "Assegna almeno un Boscaiolo e un Costruttore. Con 4 legni, gli abitanti preparano da soli una casa e il sentiero.\nLe prime tre case danno riparo ai tre fondatori, senza nuovi arrivi.\nObiettivo: completa tre case (" + Mathf.Min(village.CompletedHouseCount, 3) + "/3).\n" + village.HousingStatus;
                    case TutorialStage.NewResident:
                        return "Dalla quarta casa ci sono posti per nuovi abitanti. Mantieni un Boscaiolo e un Costruttore finché è pronta; con cibo sufficiente, un nuovo abitante arriverà dopo 60 secondi di simulazione.\nObiettivo: accogli il quarto abitante. Puoi usare ×2 o ×3 per accelerare il tempo.";
                    case TutorialStage.Tools:
                        var research = village.Research;
                        return "Assegna un raccoglitore di Ciottoli e continua a raccogliere legno. Le consegne già fatte contano, anche se hai speso il legno.\nLegno: " + Mathf.Min(village.Resources.TotalDeposited, research.RequiredWood) + "/" + research.RequiredWood +
                            "  ·  Ciottoli: " + Mathf.Min(village.Resources.TotalPebblesDeposited, research.RequiredPebbles) + "/" + research.RequiredPebbles +
                            "\nLa scoperta è automatica. Puoi seguirla in Ricerche.";
                    default:
                        return "Hai dato loro un inizio. Gli stessi raccoglitori di pietra ora possono estrarre le rocce.\nProva a ricevere la prima pietra estratta, mentre il tuo villaggio continua a crescere. Quanto lontano arriverà?";
                }
            }
        }

        private string RecoveryHint
        {
            get
            {
                if (!IsActive || village.Jobs == null) return null;
                if (village.Population != null && village.Population.Hungry)
                    return "Mancano razioni: mantieni attivi i Raccoglitori. Gli arrivi riprendono dopo " +
                        village.Population.FoodRecoverySeconds.ToString("0.#") + " secondi di approvvigionamento regolare, conservando il progresso.";
                if (village.Jobs.Unassigned == 0)
                    return "Per cambiare i lavori, usa - su un mestiere e + su quello che ti serve.";
                return null;
            }
        }

        private void OnGUI()
        {
            if (!IsGuidanceVisible) return;
            VillageUITheme.Ensure();
            if (echoStyle == null)
                echoStyle = new GUIStyle(VillageUITheme.Body) { normal = { textColor = VillageUITheme.Gold } };
            var oldDepth = GUI.depth;
            GUI.depth = -20;
            var panel = GuideRect;
            GUILayout.BeginArea(panel, VillageUITheme.Panel);
            GUILayout.Label("LA PRIMA SCINTILLA", VillageUITheme.Eyebrow);
            GUILayout.Label(IsCompleted ? "Cinque passi compiuti" : "Passo " + ((int)Stage + 1) + " di 5",
                VillageUITheme.Muted);
            DrawSteps();
            GUILayout.Space(6f);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(ObjectiveTitle, VillageUITheme.Title);
            GUILayout.Space(5f);
            GUILayout.Label(Guidance, VillageUITheme.Body);
            if (!string.IsNullOrEmpty(celebration) && Time.unscaledTime < celebrationUntil)
            {
                GUILayout.Space(8f);
                GUILayout.Label(celebration, echoStyle);
            }
            var hint = RecoveryHint;
            if (!string.IsNullOrEmpty(hint))
            {
                GUILayout.Space(8f);
                GUILayout.Label(hint, VillageUITheme.Muted);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(6f);
            if (GUILayout.Button(IsCompleted ? "Continua il tuo villaggio" : "Salta tutorial",
                IsCompleted ? VillageUITheme.Button : VillageUITheme.QuietButton)) Skip();
            GUILayout.EndArea();
            GUI.depth = oldDepth;
        }

        private void DrawSteps()
        {
            var rect = GUILayoutUtility.GetRect(1f, 4f, GUILayout.ExpandWidth(true));
            const float gap = 4f;
            var width = Mathf.Max(0f, (rect.width - gap * 4f) / 5f);
            for (var step = 0; step < 5; step++)
            {
                var color = step < (int)Stage ? VillageUITheme.Success :
                    step == (int)Stage ? VillageUITheme.Gold : new Color(.22f, .29f, .24f);
                VillageUITheme.Fill(new Rect(rect.x + step * (width + gap), rect.y, width, rect.height), color);
            }
        }
    }
}
