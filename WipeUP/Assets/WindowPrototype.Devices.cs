using System;
using UnityEngine;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private static readonly Color32 Ink = new Color32(25, 37, 48, 255);
        private static readonly Color32 Muted = new Color32(77, 100, 114, 255);
        private static readonly Color32 Paper = new Color32(244, 248, 249, 255);
        private static readonly Color32 Border = new Color32(214, 227, 230, 255);
        private static readonly Color32 Accent = new Color32(14, 106, 86, 255);
        private static readonly Color32 Shell = new Color32(21, 27, 35, 255);
        private static readonly Color32 Rim = new Color32(62, 75, 87, 255);
        private GUIStyle deviceText;

        private void DrawDevice()
        {
            bool desktop = panel == CareerPanel.Upgrades;
            Vector2 size = desktop ? new Vector2(920, 584) : new Vector2(372, 646);
            float scale = Mathf.Min(1.15f, (Screen.width - 24f) / size.x, (Screen.height - 24f) / size.y);
            if (scale <= 0)
                return;

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, .02f, .04f, desktop ? .68f : .47f));
            float x = desktop || Screen.width < 660 ? (Screen.width - size.x * scale) / 2
                : Screen.width - size.x * scale - 27f;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(x, (Screen.height - size.y * scale) / 2, 0),
                Quaternion.identity, Vector3.one * scale);
            GUI.BeginGroup(new Rect(0, 0, size.x, size.y));
            try
            {
                if (desktop)
                    DrawDesktopDevice();
                else
                    DrawPhoneDevice();
            }
            finally
            {
                GUI.EndGroup();
                GUI.matrix = previous;
            }
        }

        private void DrawDesktopDevice()
        {
            Fill(new Rect(0, 0, 920, 552), Rim, 15);
            Fill(new Rect(3, 3, 914, 546), Shell, 13);
            Fill(new Rect(14, 14, 892, 518), Paper, 5);
            Fill(new Rect(14, 14, 892, 44), Border);
            Fill(new Rect(29, 25, 21, 21), Accent, 5);
            Text(new Rect(29, 25, 21, 21), "W", 12, Color.white, true, TextAnchor.MiddleCenter);
            Text(new Rect(59, 18, 360, 34), "Workshop Supply", 15, Ink, true);
            if (DeviceButton(new Rect(859, 19, 36, 32), "×", false))
            {
                SetPanel(CareerPanel.None);
                return;
            }

            Fill(new Rect(14, 58, 181, 440), new Color32(31, 49, 59, 255));
            Text(new Rect(30, 77, 154, 26), "Workshop account", 15, Color.white, true);
            Text(new Rect(30, 119, 150, 22), "Available balance", 13, Border);
            Text(new Rect(30, 141, 150, 36), Money(progress.money), 25, Color.white, true);
            Text(new Rect(30, 182, 150, 24), $"Reputation  {progress.reputation}", 14, Color.white);

            Text(new Rect(215, 68, 515, 37), "Equipment store", 28, Ink, true);
            Text(new Rect(216, 106, 660, 20), "Purchases replace your equipped tool.", 14, Muted);
            for (int index = 0; index < tools.Length; index++)
                DrawDesktopGear(index, new Rect(213 + (index % 2) * 337, 139 + (index / 2) * 165, 322, 151));

            if (!string.IsNullOrEmpty(upgradeNotice))
                Text(new Rect(218, 467, 665, 24), upgradeNotice, 14, Accent, true);

            Fill(new Rect(14, 498, 892, 34), Border);
            Text(new Rect(31, 499, 440, 30), "Workshop Supply", 13, Muted);
            Text(new Rect(735, 499, 153, 30), DateTime.Now.ToString("HH:mm"), 13, Ink, false, TextAnchor.MiddleRight);
            Fill(new Rect(452, 539, 16, 3), Accent, 2);
            Fill(new Rect(427, 551, 66, 20), Shell, 3);
            Fill(new Rect(353, 568, 214, 14), Rim, 6);
        }

        private void DrawDesktopGear(int index, Rect card)
        {
            int tier = EquippedTier(index);
            bool atMax = tier == MaxUpgradeLevel;
            Gear current = EquippedGear(index);
            Gear next = GearCatalog[index, Mathf.Min(tier + 1, MaxUpgradeLevel)];
            int price = UpgradePrice(tier);
            bool affordable = !atMax && progress.money >= price;
            Card(card);
            Text(new Rect(card.x + 13, card.y + 8, 295, 24), current.Name, 17, Ink, true);
            Text(new Rect(card.x + 13, card.y + 32, 295, 19), $"Equipped · {WidthText(current)}", 12, Muted);
            Fill(new Rect(card.x + 13, card.y + 56, 296, 1), Border);
            Text(new Rect(card.x + 13, card.y + 61, 296, 20), atMax ? "Top-tier equipment" : next.Name, 15, Ink, true);
            Text(new Rect(card.x + 13, card.y + 84, 296, 19),
                atMax ? current.Feature : $"{next.Feature} · {WidthText(next)}", 12, Muted);
            string action = atMax ? "Fully equipped" : affordable ? $"Buy & equip  ·  {Money(price)}"
                : $"{Money(price)}  ·  Insufficient funds";
            if (DeviceButton(new Rect(card.x + 12, card.y + 109, 298, 31), action, true, affordable))
                BuyUpgrade(index);
        }

        private void DrawPhoneDevice()
        {
            Fill(new Rect(0, 0, 372, 646), Rim, 34);
            Fill(new Rect(3, 3, 366, 640), Shell, 32);
            Fill(new Rect(10, 10, 352, 626), Paper, 25);
            Fill(new Rect(143, 17, 84, 19), Shell, 10);
            Fill(new Rect(207, 23, 6, 6), Rim, 3);
            Text(new Rect(27, 16, 92, 25), DateTime.Now.ToString("HH:mm"), 13, Ink, true);
            for (int bar = 0; bar < 4; bar++)
                Fill(new Rect(295 + bar * 4, 31 - bar * 3, 2, 4 + bar * 3), Ink, 1);
            Fill(new Rect(318, 23, 19, 10), Ink, 2);
            Fill(new Rect(320, 25, 14, 6), Paper, 1);
            Fill(new Rect(338, 26, 2, 4), Ink, 1);
            Fill(new Rect(129, 622, 114, 4), Shell, 2);

            bool receipt = panel == CareerPanel.Settlement;
            string title = receipt ? "Payment receipt" : activeJob == null ? "Job board" : "Current job";
            Text(new Rect(25, 48, 245, 36), title, 27, Ink, true);
            if (!receipt && DeviceButton(new Rect(288, 50, 54, 29), "Close", false))
            {
                SetPanel(CareerPanel.None);
                return;
            }

            Text(new Rect(26, 89, 310, 20), $"Balance {Money(progress.money)}   ·   Reputation {progress.reputation}", 13, Muted);
            Fill(new Rect(24, 119, 324, 1), Border);
            if (receipt)
                DrawPhoneReceipt();
            else if (activeJob == null)
                DrawPhoneJobBoard();
            else
                DrawPhoneCurrentJob();
        }

        private void DrawPhoneJobBoard()
        {
            const int rowHeight = 126;
            Job chosen = null;
            jobListScroll = GUI.BeginScrollView(new Rect(22, 129, 328, 476), jobListScroll,
                new Rect(0, 0, 309, Jobs.Length * rowHeight - 7));
            for (int index = 0; index < Jobs.Length; index++)
            {
                Job job = Jobs[index];
                float y = index * rowHeight;
                bool unlocked = progress.reputation >= job.RequiredReputation;
                Card(new Rect(0, y, 308, 119));
                Text(new Rect(12, y + 6, 284, 24), job.Name, 15, Ink, true);
                Text(new Rect(12, y + 30, 284, 22), job.Description, 12, Muted);
                Text(new Rect(12, y + 54, 284, 19), $"{Money(job.Payment)} base  +  {Money(job.BonusPerWindow)} / polished window", 12, Ink);
                string action = unlocked ? "Accept & travel" : $"Unlocks at reputation {job.RequiredReputation}";
                if (DeviceButton(new Rect(12, y + 80, 284, 29), action, true, unlocked))
                    chosen = job;
            }

            GUI.EndScrollView();
            if (chosen != null)
                AcceptJob(chosen);
        }

        private void DrawPhoneCurrentJob()
        {
            CountJobWindows(out int clean, out int polished);
            int total = windows.Count;
            bool ready = total > 0 && clean == total;
            Text(new Rect(26, 138, 320, 28), activeJob.Name, 18, Ink, true);
            DrawProgress(187, "Clean windows", clean, total);
            DrawProgress(252, "Polished windows", polished, total);
            Card(new Rect(26, 326, 320, 111));
            DrawAmount(339, "Base pay", Money(activeJob.Payment));
            DrawAmount(376, "Polish bonus so far", Money(polished * activeJob.BonusPerWindow));
            Text(new Rect(26, 473, 320, 42), ready ? "All windows are ready for inspection." :
                "Clean every window to at least 95% before calling.", 13, Muted);
            if (DeviceButton(new Rect(26, 543, 320, 47), "Call customer", true, ready))
                CallCustomer();
        }

        private void DrawPhoneReceipt()
        {
            int bonus = paidPolishedWindows * activeJob.BonusPerWindow;
            Fill(new Rect(26, 138, 320, 95), new Color32(221, 241, 229, 255), 12);
            Text(new Rect(41, 146, 288, 24), "Payment received", 14, Accent, true);
            Text(new Rect(41, 164, 288, 54), Money(activeJob.Payment + bonus), 33, Accent, true);
            Text(new Rect(26, 253, 320, 27), activeJob.Name, 17, Ink, true);
            DrawAmount(293, "Base pay", Money(activeJob.Payment));
            DrawAmount(328, $"Polished windows  {paidPolishedWindows}/{paidWindowCount}", "+" + Money(bonus));
            DrawAmount(363, "Reputation", $"+{activeJob.ReputationReward}");
            if (DeviceButton(new Rect(26, 543, 320, 47), "Return to workshop", true))
                EnterWorkshop();
        }

        private void DrawProgress(float y, string label, int value, int total)
        {
            Text(new Rect(26, y, 210, 24), label, 14, Ink, true);
            Text(new Rect(246, y, 100, 24), $"{value}/{total}", 14, Ink, true, TextAnchor.MiddleRight);
            Fill(new Rect(26, y + 29, 320, 8), Border, 4);
            if (value > 0 && total > 0)
                Fill(new Rect(26, y + 29, 320f * value / total, 8), Accent, 4);
        }

        private void DrawAmount(float y, string label, string value)
        {
            Text(new Rect(39, y, 205, 27), label, 14, Muted);
            Text(new Rect(244, y, 88, 27), value, 15, Ink, true, TextAnchor.MiddleRight);
        }

        private static string WidthText(Gear gear) => $"{gear.RadiusMeters.x * 200f:0} cm wide";

        private static string Money(int amount) => "$" + amount.ToString("N0");

        private static void Card(Rect bounds)
        {
            Fill(bounds, Border, 10);
            Fill(new Rect(bounds.x + 1, bounds.y + 1, bounds.width - 2, bounds.height - 2), Color.white, 9);
        }

        private bool DeviceButton(Rect bounds, string label, bool primary, bool enabled = true)
        {
            bool hover = enabled && bounds.Contains(Event.current.mousePosition);
            Color fill = !enabled ? Border : primary ? (hover ? new Color32(24, 130, 104, 255) : Accent)
                : (hover ? Border : new Color32(229, 237, 240, 255));
            Fill(bounds, fill, 7);
            Text(bounds, label, 13, enabled && primary ? Color.white : enabled ? Ink : Muted, true, TextAnchor.MiddleCenter);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && enabled;
            bool clicked = GUI.Button(bounds, GUIContent.none, GUIStyle.none);
            GUI.enabled = wasEnabled;
            if (clicked)
                PlaySound(Sound.Click, .24f);
            return clicked;
        }

        private void Text(Rect bounds, string content, int size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            deviceText ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Clip, padding = new RectOffset() };
            deviceText.fontSize = size;
            deviceText.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            deviceText.alignment = align;
            deviceText.normal.textColor = color;
            GUI.Label(bounds, content, deviceText);
        }

        private static void Fill(Rect bounds, Color color, float radius = 0)
        {
            GUI.DrawTexture(bounds, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }
    }
}
