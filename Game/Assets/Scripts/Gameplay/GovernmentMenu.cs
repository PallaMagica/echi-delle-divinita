using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum PolicyView { Candidates, Mandate, Arrivals }
        private PolicyView policyView;
        private readonly VillageGallery.Selection governmentPage = new();
        private Texture2D governmentArt;

        // Alerts and map contacts can open a particular tab directly.
        private static readonly VillageSection[] GovernmentSections =
        {
            VillageSection.Government, VillageSection.Audiences, VillageSection.Treasury,
            VillageSection.Payroll, VillageSection.Market, VillageSection.Shops, VillageSection.Care
        };

        private static readonly (string title, string icon)[] GovernmentTabs =
        {
            ("Politiche", "research_hall"), ("Udienze", null), ("Tesoreria", "jeweller"),
            ("Stipendi", "storage_cart_3"), ("Mercato", "market"), ("Botteghe", "carpenter"),
            ("Sanità", "infirmary")
        };

        private static readonly (StewardProfile profile, string trait, string priority, string effect)[] Candidates =
        {
            (StewardProfile.Clea, "Prudente", "Se il cibo scarseggia, dà precedenza alla raccolta.",
                "Tiene da parte fino a 30 secondi di razioni in più."),
            (StewardProfile.Doro, "Pratico", "Procura legno e pietra prima di assegnare un costruttore.",
                "Dà precedenza ai cantieri anche se i campi devono attendere."),
            (StewardProfile.Mirto, "Previdente", "Anticipa il raccolto quando il grano sta per maturare.",
                "Può spostare un contadino fino a 10 secondi prima.")
        };

        private void ResetPolicyView()
        {
            policyView = PolicyView.Candidates;
            governmentPage.scroll = Vector2.zero;
        }

        private void SetPolicyView(PolicyView view)
        {
            policyView = view;
            governmentPage.scroll = Vector2.zero;
            GUIUtility.ExitGUI();
        }

        private void DrawGovernment()
        {
            if (governmentArt == null) governmentArt = Resources.Load<Texture2D>("VillageUI/government");
            menu.StripIcon(governmentArt, 3, 65, 268, 50);
            int pending = Petitions?.PendingCount ?? 0;
            if (pending > 0)
            {
                int center = governmentPage.category == 1 ? 311 : 331;
                menu.StripIcon(governmentArt, 4, center - 18, 277, 36);
                menu.Text(pending.ToString(), center - 15, 294, 30, 25, true, true, VillageUITheme.Plum);
            }

            var tab = GovernmentSections[governmentPage.category];
            int era = village.Development.Era;
            if (era < 2 || era < 3 && tab != VillageSection.Government &&
                tab != VillageSection.Audiences && tab != VillageSection.Market)
            {
                menu.Text(era < 2 ? "Il governo si sblocca nella seconda era." : "Raggiungi la terza era.",
                    435, 417, 925, 36);
                return;
            }

            if (tab == VillageSection.Government)
            {
                DrawPolicies();
                return;
            }
            menu.Details(DrawGovernmentDetails);
            string title = tab == VillageSection.Market && era == 2 ? "Città scoperte" : GovernmentTabs[governmentPage.category].title;
            menu.Text(title, 65, 818, 460, 43, true, false);
            if (tab == VillageSection.Audiences)
                menu.Text($"Richieste in attesa · {pending}", 550, 819, 810, 31, false, false);
            else if (era >= 3)
                menu.Text($"Tesoreria · {village.TradeOffer.Treasury.BalanceCents / 100m:0.00} dracme", 865, 819, 505, 31);
        }

        private void DrawGovernmentDetails()
        {
            switch (GovernmentSections[governmentPage.category])
            {
                case VillageSection.Audiences: Petitions?.DrawPanel(); break;
                case VillageSection.Treasury: DrawTreasury(); break;
                case VillageSection.Payroll: DrawPayroll(); break;
                case VillageSection.Market: DrawMarket(); break;
                case VillageSection.Shops: village.Economy.Shopping.Draw(village.Economy, village.Life.Forecast.Season); break;
                case VillageSection.Care:
                    village.Health.DrawPolicy();
                    village.Dispensary.Draw();
                    break;
            }
        }

        private void DrawPolicies()
        {
            var steward = village.GetComponent<VillageSteward>();
            if (policyView == PolicyView.Arrivals || steward == null)
            {
                menu.Details(DrawArrivals);
                menu.Footer("Accoglienza", population.ArrivalsAllowed ? "Arrivi consentiti" : "Arrivi sospesi");
                if (steward != null && menu.Action("Indietro")) SetPolicyView(PolicyView.Candidates);
                return;
            }
            if (policyView == PolicyView.Mandate)
            {
                menu.Details(steward.DrawMandate);
                menu.Footer(steward.Profile.ToString(), !steward.IsNominated ? "Mandato da conferire" :
                    steward.IsPaused ? "Mandato sospeso" : "Mandato attivo");
                if (menu.Action("Indietro")) SetPolicyView(PolicyView.Candidates);
                return;
            }

            menu.Text("Amministratore del villaggio", 427, 159, 660, 43, true, false);
            if (menu.Button("Accoglienza", 1112, 129, 274)) SetPolicyView(PolicyView.Arrivals);
            for (int j = 0; j < Candidates.Length; j++)
            {
                var candidate = Candidates[j];
                if (menu.PortraitCard(governmentArt, j, 425 + j * 328, 221,
                    candidate.profile.ToString(), candidate.trait, candidate.profile == steward.Profile))
                {
                    if (steward.IsNominated)
                    {
                        if (candidate.profile == steward.Profile) SetPolicyView(PolicyView.Mandate);
                        continue;
                    }
                    steward.SelectCandidate(candidate.profile);
                    GUIUtility.ExitGUI();
                }
            }

            var selected = Candidates[steward.Profile - StewardProfile.Clea];
            menu.Text("Priorità di " + selected.profile, 432, 552, 935, 37, true, false, VillageUITheme.Gold);
            menu.Text(selected.priority, 432, 607, 935, 33, true, false);
            menu.Text(selected.effect, 432, 654, 935, 33, true, false);
            menu.Text(steward.Assessment(), 432, 712, 935, 26, false, false, null, true);
            if (steward.IsNominated)
            {
                string status = steward.IsPaused ? "Mandato sospeso" : "Mandato attivo";
                menu.Footer(selected.profile.ToString(), status + " · Revoca il mandato per cambiare amministratore.");
                if (menu.Action("Gestisci")) SetPolicyView(PolicyView.Mandate);
            }
            else
            {
                if (menu.Button("Mandato", 58, 790, 211)) SetPolicyView(PolicyView.Mandate);
                menu.Text("Decidi tu quali lavori affidare a " + selected.profile + ".", 300, 819, 748, 32, false, false);
                if (menu.Action("Nomina " + selected.profile))
                {
                    steward.Nominate();
                    SetPolicyView(PolicyView.Mandate);
                }
            }
        }

        private void DrawArrivals()
        {
            GUILayout.Label("Accoglienza", VillageUITheme.Title);
            GUILayout.Label(population.ArrivalStatus, VillageUITheme.Body);
            if (GUILayout.Button(population.ArrivalsAllowed ? "Sospendi arrivi" : "Consenti arrivi", VillageUITheme.Button))
            {
                village.Development.ToggleArrivals();
                GUIUtility.ExitGUI();
            }
            GUILayout.Label("La sospensione ferma solo gli arrivi dall’esterno. Le nascite richiedono un letto libero.", VillageUITheme.Muted);
            if (Petitions?.Outcome(Petition.Families) != PetitionOutcome.Reserve) return;
            population.RequireArrivalReserve = GUILayout.Toggle(population.RequireArrivalReserve, "Riserva per gli arrivi", VillageUITheme.Toggle);
            if (population.RequireArrivalReserve)
                GUILayout.Label($"Scorta minima per accogliere un abitante · {population.ArrivalReserve} razioni", VillageUITheme.Muted);
        }
    }
}
