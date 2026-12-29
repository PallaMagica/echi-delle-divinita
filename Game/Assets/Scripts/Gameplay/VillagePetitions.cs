using UnityEngine;

namespace Echi.Gameplay
{
    public enum Petition { Families, Woodcutters, Farmers }
    public enum PetitionOutcome { Unseen, Pending, Declined, Reserve, Woodshed, Bins, Sickles }

    /// <summary>One audience per milestone. Leaving the register never spends resources.</summary>
    public sealed class VillagePetitions : MonoBehaviour
    {
        private PrototypeBootstrap village;
        private VillageMessenger messenger;
        private readonly PetitionOutcome[] outcomes = new PetitionOutcome[3];
        public PetitionOutcome Outcome(Petition petition) => outcomes[(int)petition];
        public int PendingCount
        {
            get
            {
                var count = 0;
                foreach (var value in outcomes) if (value == PetitionOutcome.Pending) count++;
                return count;
            }
        }

        public void Initialize(PrototypeBootstrap owner)
        {
            village = owner;
            messenger = owner.GetComponent<VillageMessenger>();
        }

        internal void Capture(VillageSnapshot data)
        {
            data.petitions = (PetitionOutcome[])outcomes.Clone();
        }

        internal void Restore(VillageSnapshot data)
        {
            if (data.petitions == null || data.petitions.Length == 0) return;
            data.petitions.CopyTo(outcomes, 0);
            if (Outcome(Petition.Farmers) == PetitionOutcome.Sickles)
                village.Development.EquipSickles();
        }

        private void LateUpdate()
        {
            // An urgent shortage can pause time earlier in the very same frame.
            if (Time.timeScale > 0f || (village != null && village.Population.Hungry)) Evaluate();
        }

        public void Evaluate()
        {
            if (village == null || village.Development.Era < 2) return;
            if (village.Population.Hungry) Open(Petition.Families);
            if (village.Resources.FreeWoodSpace == 0 && village.Jobs.Lumberjacks > 0) Open(Petition.Woodcutters);
            if (village.Resources.TotalGrainDeposited > 0) Open(Petition.Farmers);
        }

        private void Open(Petition petition)
        {
            if (Outcome(petition) != PetitionOutcome.Unseen) return;
            outcomes[(int)petition] = PetitionOutcome.Pending;
            messenger.Report(Title(petition), "Una richiesta ti attende in Udienze.", village.VillageCenter, false,
                petition == Petition.Woodcutters ? VillageMessenger.Kind.Woodcutters : VillageMessenger.Kind.Petition);
            village.Reports?.Record("petition_opened", petition.ToString(), "pending");
        }

        public bool Decide(Petition petition, PetitionOutcome choice)
        {
            if (Outcome(petition) != PetitionOutcome.Pending) return false;
            var ledger = village.Resources;
            switch (choice)
            {
                case PetitionOutcome.Declined: break;
                case PetitionOutcome.Reserve:
                    if (petition != Petition.Families) return false;
                    village.Population.RequireArrivalReserve = true;
                    break;
                case PetitionOutcome.Woodshed:
                    if (petition != Petition.Woodcutters || !ledger.TryConsumeStone(3, "woodshed")) return false;
                    ledger.AddWoodCapacity(4);
                    break;
                case PetitionOutcome.Bins:
                    if (petition != Petition.Farmers || !ledger.TryConsume(4, "grain_bins")) return false;
                    ledger.AddFoodCapacity(20);
                    break;
                case PetitionOutcome.Sickles:
                    if (petition != Petition.Farmers || !ledger.TryConsumeStone(4, "sickles")) return false;
                    village.Development.EquipSickles();
                    break;
                default: return false;
            }
            outcomes[(int)petition] = choice;
            VillageReactions.Nearby(village, village.VillageCenter,
                choice == PetitionOutcome.Declined ? Gesture.Disagree : Gesture.Approve,
                3, float.PositiveInfinity, group: petition);
            village.Population.Morale.Decide(choice != PetitionOutcome.Declined);
            village.Reports?.Record("petition_decided", petition.ToString(), choice.ToString());
            return true;
        }

        private static string Title(Petition petition) => petition switch
        {
            Petition.Families => "Una scorta prima degli arrivi",
            Petition.Woodcutters => "Legna al riparo",
            _ => "I frutti del primo raccolto"
        };

        private static string Result(PetitionOutcome choice) => choice switch
        {
            PetitionOutcome.Reserve => "Riserva approvata. Puoi disattivarla in Governo.",
            PetitionOutcome.Woodshed => "Spese 3 pietre. Il deposito contiene 4 legni in più.",
            PetitionOutcome.Bins => "Spesi 4 legni. Il deposito contiene 20 posti in più.",
            PetitionOutcome.Sickles => "Spese 4 pietre. Falci distribuite a tutti i campi.",
            _ => "Richiesta respinta. Nessuna spesa."
        };

        private void Option(Petition petition, PetitionOutcome choice, string label, bool available = true)
        {
            var enabled = GUI.enabled;
            GUI.enabled = enabled && available;
            var pressed = GUILayout.Button(label, choice == PetitionOutcome.Declined ?
                VillageUITheme.QuietButton : VillageUITheme.Button);
            GUI.enabled = enabled;
            if (pressed && Decide(petition, choice)) GUIUtility.ExitGUI();
        }

        private void DrawRequest(Petition petition)
        {
            var ledger = village.Resources;
            GUILayout.BeginVertical(VillageUITheme.Card);
            GUILayout.Label(Title(petition), VillageUITheme.Title);
            switch (petition)
            {
                case Petition.Families:
                    GUILayout.Label("Le famiglie · «Abbiamo saltato un pasto. Possiamo mettere da parte qualche razione prima di accogliere altri abitanti?»", VillageUITheme.Body);
                    GUILayout.Label("Gli arrivi attenderanno 30 secondi di scorte, fino alla capienza del deposito. Oggi servono " +
                        village.Population.ArrivalReserve + " razioni. Il tempo già trascorso resta valido.", VillageUITheme.Muted);
                    Option(petition, PetitionOutcome.Reserve, "Proteggi le scorte");
                    break;
                case Petition.Woodcutters:
                    GUILayout.Label("I boscaioli · «Abbiamo riempito la legnaia. Con tre pietre possiamo alzare un muretto e allargarla.»", VillageUITheme.Body);
                    GUILayout.Label("Capienza del legno da " + ledger.WoodCapacity + " a " + (ledger.WoodCapacity + 4) + ". Pietra disponibile " + ledger.StoredStone + "/3.", VillageUITheme.Muted);
                    Option(petition, PetitionOutcome.Woodshed, "Amplia · 3 pietre", ledger.StoredStone >= 3);
                    break;
                case Petition.Farmers:
                    GUILayout.Label("I contadini · «Il primo grano è al sicuro. Prepariamo nuove casse o affiliamo le falci per il prossimo raccolto?»", VillageUITheme.Body);
                    GUILayout.Label("Scegli un solo investimento. Hai " + ledger.StoredWood + " legni e " + ledger.StoredStone + " pietre.", VillageUITheme.Muted);
                    GUILayout.Label("Casse per altre 20 posti.", VillageUITheme.Body);
                    Option(petition, PetitionOutcome.Bins, "Casse · 4 legni", ledger.StoredWood >= 4);
                    GUILayout.Label("Falci per tutti i campi, anche futuri. Ogni raccolto rende 1 grano in più ogni 3 celle o frazione.", VillageUITheme.Body);
                    Option(petition, PetitionOutcome.Sickles, "Falci · 4 pietre", ledger.StoredStone >= 4);
                    break;
            }
            Option(petition, PetitionOutcome.Declined, "Respingi definitivamente");
            GUILayout.EndVertical();
        }

        internal void DrawPanel()
        {
            GUILayout.Label("Udienze del villaggio", VillageUITheme.Title);
            GUILayout.Label(PendingCount == 0 ? "Nessuna richiesta in attesa." :
                "Puoi decidere ora o tornare più tardi. Ogni risposta è definitiva.", VillageUITheme.Muted);
            if (PendingCount > 0)
            {
                GUILayout.BeginVertical(VillageUITheme.Card);
                GUILayout.Label("Effetti sulla comunità", VillageUITheme.Eyebrow);
                GUILayout.Label("Accogli · +8 fiducia, −6 malcontento\nRespingi · −8 fiducia, +12 malcontento", VillageUITheme.Body);
                GUILayout.Label("Rimandare non ha costi. I valori restano tra 0 e 100.", VillageUITheme.Muted);
                GUILayout.EndVertical();
            }
            for (var i = 0; i < outcomes.Length; i++)
                if (outcomes[i] == PetitionOutcome.Pending) DrawRequest((Petition)i);
            var heading = false;
            for (var i = 0; i < outcomes.Length; i++)
            {
                if (outcomes[i] <= PetitionOutcome.Pending) continue;
                if (!heading) GUILayout.Label("Decisioni del sovrano", VillageUITheme.Title);
                heading = true;
                GUILayout.Label(Title((Petition)i), VillageUITheme.Body);
                GUILayout.Label(Result(outcomes[i]), VillageUITheme.Muted);
            }
        }
    }
}
