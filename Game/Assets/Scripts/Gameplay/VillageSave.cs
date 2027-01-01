using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echi.Gameplay
{
    public sealed class VillageSave : MonoBehaviour
    {
        internal static VillageSnapshot Pending;
        private PrototypeBootstrap village;
        private PlaytestScenario scenario;
        private string path, status, caption;
        private bool confirmLoad, confirmSave;
        private static Rect ResumeRect => new Rect(Screen.width - 12 - 264 * VillageUILayout.Scale, 8,
            264 * VillageUILayout.Scale, 70 * VillageUILayout.Scale);
        internal bool BlocksPlacement(Vector2 point) => caption != null && ResumeRect.Contains(point);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPending() => Pending = null;

        internal void Initialize(PrototypeBootstrap owner)
        {
            village = owner;
            path = Path.Combine(Application.isBatchMode ? Application.temporaryCachePath : Application.persistentDataPath,
                Application.isBatchMode ? "validation-village.save" : "villaggio.save");
            if (owner.TryGetComponent(out scenario)) path += ".playtest-" + gameObject.scene.name;
            else if (owner.TryGetComponent<ExpeditionDemo>(out _)) path += ".spedizioni";
            RefreshCaption();
        }

        private void RefreshCaption()
        {
            var file = File.Exists(path) ? path : path + ".bak";
            caption = File.Exists(file) ? File.GetLastWriteTime(file).ToString("dd/MM/yyyy HH:mm") : null;
        }

        private static string Digest(string json)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }

        private static VillageSnapshot Read(string file) => Decode(File.ReadAllText(file));

        internal static VillageSnapshot Decode(string text)
        {
            var split = text.IndexOf('\n');
            if (split != 44) throw new InvalidDataException();
            var json = text.Substring(split + 1);
            if (Digest(json) != text.Substring(0, split)) throw new InvalidDataException();
            var data = JsonUtility.FromJson<VillageSnapshot>(json);
            if (data != null && data.version == 1)
            {
                // In the five-step guide the value 5 meant Completed.
                if ((int)data.tutorial == 5) data.tutorial = TutorialStage.Completed;
                data.version = 2;
            }
            if (data == null || data.version != 2 || data.era < 1 || data.era > 3 || !VillageTrade.Valid(data) || !VillageEconomy.Valid(data) ||
                !VillageHygiene.ValidSites(data.hygiene, data.sites) || !VillageDispensary.Valid(data.dispensary) ||
                !(data.elapsedDaysSeconds >= 0 && data.elapsedDaysSeconds < (int.MaxValue - 8d) * VillageClimate.PeriodSeconds) ||
                (uint)data.tutorial > (uint)TutorialStage.Completed || data.residents == null ||
                data.deaths < 0 || data.residents.Length + data.deaths < PrototypeBootstrap.InitialResidents || data.sites == null ||
                data.fields == null || data.mandate == null || (uint)data.mandate.profile > (uint)StewardProfile.Mirto || data.campaign == null ||
                data.trees == null || data.cleared == null || data.felled == null ||
                data.stones == null || data.plants == null) throw new InvalidDataException();
            if ((uint)data.alert > (uint)MilitaryAlert.Siege || (uint)data.foodPolicy > (uint)FoodPolicy.Feast || (uint)data.nextFood >= 4 ||
                data.foodLimits != null && data.foodLimits.Length > 0 &&
                (data.foodLimits.Length != VillagePopulation.FoodKinds || data.foodLimits.Any(limit => limit < -1 || limit > data.foodCapacity)) ||
                data.recentMeals != null && data.recentMeals.Length > 0 && (data.recentMeals.Length != VillagePopulation.FoodKinds ||
                data.recentMeals.Any(t => double.IsNaN(t) || t < 0 || t > VillagePopulation.FoodStatisticsWindowSeconds)))
                throw new InvalidDataException();
            if (data.grainStock < 0 || data.berries < 0 || data.mushrooms < 0 || data.bread < 0 || data.eggs < 0 ||
                (long)data.grainStock + data.berries + data.mushrooms + data.bread + data.eggs > data.food ||
                data.food > data.foodCapacity || !FoodPantry.Valid(data) ||
                data.production?.staff != null && (data.production.staff.Length > data.residents.Length ||
                data.production.staff.Where(job => job != Trade.Caretaker && !VillageProduction.Military(job)).GroupBy(job => job).Any(group => group.Count() > 1) ||
                data.production.staff.Any(job => job <= Trade.None || job > Trade.Guard ||
                    !VillageProduction.Military(job) && (job >= Trade.Merchant && data.era < 3 || job >= Trade.Explorer && data.era < 2))) ||
                data.expedition != null && !data.expedition.Valid(data.residents.Length))
                throw new InvalidDataException();
            if (!Fortifications.Valid(data)) throw new InvalidDataException("Fortificazioni non valide");
            if (!MilitaryCompany.Valid(data.production?.companies, data.production?.staff) ||
                data.raid?.troops?.Length is not > 0 && data.production?.companies?.Any(c => c.defendedRaid) == true)
                throw new InvalidDataException("Compagnie non valide");
            if (data.forge != null && !data.forge.Valid(data)) throw new InvalidDataException();
            if (data.charcoal < 0 || data.charcoal > ResourceLedger.CharcoalLimit ||
                data.copperIngots < 0 || data.ironIngots < 0 ||
                data.production != null && (!(data.production.burning >= 0 && data.production.burning < VillageProduction.BurnSeconds) ||
                !(data.production.smelting >= 0 && data.production.smelting < VillageProduction.SmeltSeconds) ||
                data.production.smelting > 0 && (data.production.preferIron ? data.iron : data.copper) < 2))
                throw new InvalidDataException();
            if (data.copper < 0 || data.iron < 0 ||
                (data.discoveries?.Count(s => s != null && s.selected) ?? 0) > 1 ||
                data.production?.staff?.Contains(Trade.Miner) == true &&
                data.discoveries?.Any(s => s != null && s.selected) != true)
                throw new InvalidDataException();
            if (data.discoveries != null && data.discoveries.Length > 0)
            {
                var known = data.explored?.ToHashSet();
                if (known == null || data.discoveries.Any(site => site == null ||
                    (uint)site.kind > (uint)SiteKind.City || !known.Remove(site.cell) ||
                    site.open && (data.era < 2 || !site.IsDeposit || site.pending) ||
                    !site.open && (site.selected || site.work != 0) ||
                    !(site.work >= 0 && site.work < VillageMining.Cycle) ||
                    site.pending && (data.expedition == null || data.expedition.resident == 0)))
                    throw new InvalidDataException();
            }
            if (!VillageCommerce.Valid(data)) throw new InvalidDataException("Rotte o contatti non validi");
            if (data.petitions != null && data.petitions.Length > 0 &&
                (data.petitions.Length != 3 || data.petitions.Any(p => (uint)p > (uint)PetitionOutcome.Sickles)))
                throw new InvalidDataException();
            for (var i = 0; i < data.residents.Length; i++)
            {
                var person = data.residents[i];
                if (person == null || !person.charge.Valid(person.position) ||
                    person.inBarracks && (!person.resting || !person.sleepingInside ||
                        data.production?.staff?.ElementAtOrDefault(person.workOrder - data.lumberjacks - data.builders -
                            data.gatherers - data.miners - data.farmers - data.researchers) != Trade.Guard) ||
                    (person.charge.moving || person.regrouping) && (!person.horse || person.spear == ToolMetal.None) ||
                    (uint)person.spear > 2 || (uint)person.sword > 2 ||
                    person.spear != ToolMetal.None && person.sword != ToolMetal.None ||
                    (uint)person.arrows > WorkerController.QuiverSize || !person.bow && person.arrows != 0 ||
                    person.bow && (person.sword != ToolMetal.None || person.spear != ToolMetal.None) || (uint)person.cuirass > 2 ||
                    !(person.fatigue >= 0 && person.fatigue <= 100) || person.needsSleep && person.fatigue <= 40 ||
                    !(person.melee >= 0 && person.melee <= 3) ||
                    !(person.wounds >= 0 && person.wounds < 100 && person.attackDelay >= 0 && person.attackDelay <= WorkerController.StrikeInterval) ||
                    !(person.drillSeconds >= 0 && person.drillSeconds <= WorkerController.FullTraining) ||
                    (uint)person.ore > (uint)Ore.Iron || (uint)person.freight > (uint)Freight.Eggs || person.parcels < 0 ||
                    (!string.IsNullOrEmpty(person.heldFood) && person.heldFood != "berries" && person.heldFood != "mushrooms") ||
                    (person.freight == Freight.None) != (person.parcels == 0) || person.parentA < 0 || person.parentB < 0 ||
                    (person.parentA == 0) != (person.parentB == 0) ||
                    person.parentA > i || person.parentB > i ||
                    (person.parentA != 0 && person.parentA == person.parentB))
                    throw new InvalidDataException();
            }
            if (data.sites.Any(s => s == null || (uint)s.kind > (uint)VillageBuilding.Stable ||
                (s.kind >= VillageBuilding.Barracks ? data.era < 2 : s.kind >= VillageBuilding.Market && data.era < 3)) ||
                data.sites.Where(s => s.kind >= VillageBuilding.Barracks).GroupBy(s => s.kind).Any(g => g.Count() > 1) ||
                data.production?.staff?.Contains(Trade.Guard) == true &&
                !data.sites.Any(s => s.kind == VillageBuilding.Barracks && s.state == ConstructionState.Complete)) throw new InvalidDataException();
            bool Complete(VillageBuilding kind) => data.sites.Any(s => s.kind == kind && s.state == ConstructionState.Complete);
            var stable = data.production;
            if (stable != null && (stable.horses < 0 || stable.horseOrders < 0 ||
                !(stable.horseWork >= 0 && stable.horseWork < VillageProduction.HorseSeconds) ||
                stable.horseOrders == 0 && stable.horseWork != 0)) throw new InvalidDataException();
            if ((stable?.horses > 0 || stable?.horseOrders > 0 || data.residents.Any(r => r.horse)) &&
                !Complete(VillageBuilding.Stable)) throw new InvalidDataException();
            if ((data.forge?.HasStock == true || data.forge?.order is ForgedTool.Spear or ForgedTool.Cuirass or ForgedTool.Sword or ForgedTool.Bow or ForgedTool.Arrows ||
                data.residents.Any(r => r.bow || r.spear != ToolMetal.None || r.sword != ToolMetal.None || r.cuirass != ToolMetal.None)) &&
                (!Complete(VillageBuilding.Armory) || !Complete(VillageBuilding.Forge))) throw new InvalidDataException();
            if ((data.production?.drillMilitia == true || data.production?.drillGuards == true ||
                data.residents.Any(r => r.drillSeconds > 0)) && !Complete(VillageBuilding.TrainingGround))
                throw new InvalidDataException();
            var houses = data.sites.Count(s => s.kind == VillageBuilding.House);
            if (data.campaign.Any(i => i < 0 || i >= houses) ||
                data.fields.Any(f => f.width < 1 || f.height < 1 || f.width > 15 || f.height > 15 ||
                    f.width * f.height > 15 || f.cells.Length != f.width * f.height || (uint)f.stage > 4))
                throw new InvalidDataException();
            return data;
        }

        private static bool TryRead(string file, out VillageSnapshot data)
        {
            data = null;
            if (!File.Exists(file)) return false;
            try { data = Read(file); return true; }
            catch (Exception error) { Debug.LogWarning("Salvataggio non leggibile: " + error.Message); return false; }
        }

        public bool SaveVillage()
        {
            if (!village.VillageStarted || Pending != null) return false;
            try
            {
                var json = JsonUtility.ToJson(village.CaptureVillage());
                var temp = path + ".tmp";
                File.WriteAllText(temp, Digest(json) + "\n" + json);
                Read(temp);
                if (File.Exists(path))
                    File.Replace(temp, path, TryRead(path, out _) ? path + ".bak" : null);
                else File.Move(temp, path);
                RefreshCaption();
                status = "Villaggio salvato · " + caption;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning(error);
                status = "Salvataggio fallito. Controlla lo spazio disponibile.";
                return false;
            }
        }

        public bool LoadVillage()
        {
            if (Pending != null) return false;
            var backup = !TryRead(path, out var data);
            if (backup && !TryRead(path + ".bak", out data))
            {
                status = "Salvataggio non leggibile";
                return false;
            }
            data.fromBackup = backup;
            return ReloadScene(data);
        }

        public bool RestartPlaytest() => scenario != null && Pending == null && ReloadScene(null);

        private bool ReloadScene(VillageSnapshot data)
        {
            Pending = data;
            try
            {
                if (data?.fromBackup == true) Debug.LogWarning("Ripristino dalla copia di riserva.");
#if UNITY_EDITOR
                if (gameObject.scene.buildIndex < 0)
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                        new LoadSceneParameters(LoadSceneMode.Single));
                else
#endif
                    SceneManager.LoadScene(gameObject.scene.buildIndex);
                return true;
            }
            catch (Exception error)
            {
                Pending = null;
                Debug.LogWarning(error);
                status = "Caricamento fallito";
                return false;
            }
        }

        private void OnGUI()
        {
            if (village == null || village.VillageStarted || caption == null || Pending != null ||
                GetComponent<DebugToolsUI>().IsOpen) return;
            VillageUITheme.Ensure();
            if (GUI.Button(ResumeRect, "Riprendi villaggio\n" + (status ?? caption), VillageUITheme.ScreenButton))
                LoadVillage();
        }

        internal void DrawPanel()
        {
            if (confirmLoad || confirmSave)
            {
                GUILayout.Label(confirmLoad ? "Caricare il villaggio? I progressi non salvati andranno persi." :
                    "Sostituire il salvataggio del " + caption + "?", VillageUITheme.Body);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(confirmLoad ? "Carica" : "Salva", VillageUITheme.Button))
                {
                    if (confirmLoad) LoadVillage(); else SaveVillage();
                    confirmLoad = confirmSave = false;
                    GUIUtility.ExitGUI();
                }
                if (GUILayout.Button("Annulla", VillageUITheme.QuietButton)) confirmLoad = confirmSave = false;
                GUILayout.EndHorizontal();
                return;
            }
            if (scenario != null) scenario.DrawPanel(this);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Salva villaggio", VillageUITheme.Button))
            {
                if (caption == null) SaveVillage(); else confirmSave = true;
                GUIUtility.ExitGUI();
            }
            if (caption != null && GUILayout.Button("Carica", VillageUITheme.QuietButton)) confirmLoad = true;
            GUILayout.EndHorizontal();
            if (status != null || caption != null) GUILayout.Label(status ?? "Salvato il " + caption, VillageUITheme.Muted);
        }
    }
}
