using System.Collections.Generic;
using UnityEngine;
using Kind = Echi.Gameplay.VillageMessenger.Kind;
using News = Echi.Gameplay.VillageMessenger.Message;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum ChronicleTab { All, Unread, Urgent, Village, Audiences, Commerce, Expeditions }
        private enum ChronicleIcon { Book, Letter, Warning, House, Hall, Market, Ruins, Family, Logs, Granary }
        private static readonly (string title, string icon)[] ChronicleTabs =
        {
            ("Tutte", null), ("Da leggere", null), ("Urgenti", null), ("Villaggio", null),
            ("Udienze", null), ("Commercio", null), ("Spedizioni", null)
        };
        private const int NewsPerPage = 5;
        private readonly VillageGallery.Selection chroniclePage = new();
        private readonly List<News> news = new();
        private Texture2D chronicleArt, newsHighlight, newsRow, newsButton;
        private News selectedMessage;
        private int newsCount = -1, unreadNews, urgentNews;
        private ChronicleTab newsFilter;

        private void ResetMessage() => selectedMessage = null;

        private static ChronicleTab NewsSection(Kind kind) => kind switch
        {
            Kind.Petition or Kind.Woodcutters => ChronicleTab.Audiences,
            Kind.Commerce => ChronicleTab.Commerce,
            Kind.Expedition => ChronicleTab.Expeditions,
            _ => ChronicleTab.Village
        };

        private static ChronicleIcon NewsIcon(Kind kind) => kind switch
        {
            Kind.Birth => ChronicleIcon.Family,
            Kind.FoodShortage => ChronicleIcon.Granary,
            Kind.Woodcutters => ChronicleIcon.Logs,
            Kind.Petition => ChronicleIcon.Hall,
            Kind.Commerce => ChronicleIcon.Market,
            Kind.Expedition => ChronicleIcon.Ruins,
            _ => ChronicleIcon.House
        };

        private void RefreshNews(VillageMessenger messenger)
        {
            var filter = (ChronicleTab)chroniclePage.category;
            if (newsCount == messenger.Messages.Count && unreadNews == messenger.UnreadCount && filter == newsFilter) return;
            newsFilter = filter;
            newsCount = messenger.Messages.Count;
            unreadNews = messenger.UnreadCount;
            urgentNews = 0;
            news.Clear();
            for (int i = newsCount - 1; i >= 0; i--)
            {
                var item = messenger.Messages[i];
                if (item.Urgent) urgentNews++;
                if (filter == ChronicleTab.All || filter == NewsSection(item.EventKind) ||
                    filter == ChronicleTab.Unread && !item.Read || filter == ChronicleTab.Urgent && item.Urgent)
                    news.Add(item);
            }
            // Incoming reports must not replace the story being read.
            if (selectedMessage == null) return;
            int index = news.IndexOf(selectedMessage);
            chroniclePage.entry = Mathf.Max(0, index);
            if (index < 0) selectedMessage = null;
        }

        private void DrawChronicle()
        {
            var messenger = Messenger;
            if (messenger == null) return;
            if (chronicleArt == null) chronicleArt = Resources.Load<Texture2D>("VillageUI/chronicle");
            if (newsHighlight == null) newsHighlight = Resources.Load<Texture2D>("VillageUI/pressed");
            if (newsRow == null) newsRow = Resources.Load<Texture2D>("VillageUI/card");
            if (newsButton == null) newsButton = Resources.Load<Texture2D>("VillageUI/quiet");
            RefreshNews(messenger);
            for (int j = 0; j < ChronicleTabs.Length; j++)
                menu.StripIcon(chronicleArt, j, 64, 191 + j * 78, 52);
            menu.Text(unreadNews.ToString(), 278, 293, 50, 30, true, true, VillageUITheme.Gold);
            menu.Text(urgentNews.ToString(), 278, 371, 50, 30, true, true, VillageUITheme.Warning);
            if (news.Count == 0)
                menu.Text(newsCount == 0 ? "Nessun messaggio ricevuto." : newsFilter == ChronicleTab.Unread ?
                    "Hai letto tutti i messaggi." : "Nessuna notizia in questa categoria.", 425, 425, 962, 36);
            else DrawNewsPage();
            DrawNewsActions(messenger);
        }

        private void DrawNewsPage()
        {
            int index = chroniclePage.entry;
            selectedMessage = news[index];
            menu.Frame(newsHighlight, 425, 128, 962, 210);
            menu.StripIcon(chronicleArt, (int)NewsIcon(selectedMessage.EventKind), 469, 150, 146);
            if (selectedMessage.Urgent)
                menu.StripIcon(chronicleArt, (int)ChronicleIcon.Warning, 575, 229, 64);
            menu.Text(selectedMessage.Title, 665, 182, 420, 42, true, false);
            DrawNewsTime(selectedMessage, 181);
            menu.Paragraph(selectedMessage.Detail, 666, 212, 675, 105, 32);

            int first = index / NewsPerPage * NewsPerPage;
            int y = 394;
            for (int j = first; j < Mathf.Min(first + NewsPerPage, news.Count); j++)
            {
                if (j == index) continue;
                var item = news[j];
                menu.Frame(newsRow, 425, y - 42, 962, 85, 2);
                if (!item.Read) menu.Text("◆", 439, y, 28, 24, true, true, VillageUITheme.Gold);
                menu.StripIcon(chronicleArt, (int)NewsIcon(item.EventKind), 470, y - 34, 68);
                if (item.Urgent) menu.StripIcon(chronicleArt, (int)ChronicleIcon.Warning, 517, y, 34);
                menu.Text(item.Title, 574, y - 3, 510, 34, !item.Read, false);
                DrawNewsTime(item, y - 2);
                if (menu.Click(425, y - 42, 962, 85)) menu.Select(j);
                y += 96;
            }
            menu.PageControls(first, news.Count, NewsPerPage);
        }

        private void DrawNewsTime(News item, int y) =>
            menu.Text(item.Clock ?? $"{Mathf.FloorToInt(item.SimulationTime)} s", 1097, y, 259, 27, false);

        private void DrawNewsActions(VillageMessenger messenger)
        {
            bool paused = messenger.PausedForMessage;
            menu.Text(paused ? "Ⅱ   Partita in pausa" : "Messaggi", 65, 817, 320, 37, true, false);
            menu.Text("◆", 391, 821, 24, 20, true, true, VillageUITheme.Gold);
            menu.Text($"{unreadNews} da leggere", 437, 819, 220, 30, false, false);
            if (unreadNews > 0)
            {
                menu.Frame(newsButton, 677, 782, 384, 79);
                menu.Text("Segna tutti come letti", 690, 818, 358, 32);
                if (menu.Click(677, 782, 384, 79))
                {
                    messenger.MarkAllRead();
                    GUIUtility.ExitGUI();
                }
            }
            if (paused && menu.Action("Riprendi"))
            {
                messenger.ResumeAfterMessage();
                GUIUtility.ExitGUI();
            }
        }
    }
}
