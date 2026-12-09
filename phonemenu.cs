using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace PocketPhone
{
    public class PhoneMenu : IClickableMenu
    {
        private enum PhoneApp
        {
            Home,
            Contacts,
            Forecast,
            FarmStats
        }

        private PhoneApp CurrentApp = PhoneApp.Home;
        private readonly List<ContactEntry> Contacts = new();
        private readonly List<Rectangle> CallButtonBounds = new();
        private int ScrollOffset = 0;
        private const int MaxVisibleContacts = 6;

        private Rectangle PhoneFrame;
        private Rectangle ScreenArea;
        private Rectangle HomeButton;
        private Rectangle ThemeButton;
        private Rectangle ContactsAppBtn;
        private Rectangle ForecastAppBtn;
        private Rectangle FarmAppBtn;
        private Rectangle ScrollUpBtn;
        private Rectangle ScrollDownBtn;

        private sealed class ContactEntry
        {
            public string InternalName { get; init; } = "";
            public string DisplayName { get; init; } = "";
            public int Points { get; init; }
            public int Hearts { get; init; }
            public bool IsDating { get; init; }
            public bool IsMarried { get; init; }
            public string Birthday { get; init; } = "Unknown";
        }

        private static readonly (Color Frame, Color Bar, Color Accent, string Name)[] Themes =
        {
            (new Color(28, 32, 38), new Color(45, 55, 72), new Color(66, 153, 225), "Midnight"),
            (new Color(68, 32, 48), new Color(112, 44, 72), new Color(225, 85, 130), "Rose"),
            (new Color(26, 54, 42), new Color(38, 82, 62), new Color(72, 187, 120), "Forest"),
            (new Color(52, 38, 74), new Color(82, 58, 118), new Color(159, 122, 234), "Amethyst")
        };

        public PhoneMenu()
            : base(
                (Game1.uiViewport.Width - 480) / 2,
                (Game1.uiViewport.Height - 740) / 2,
                480,
                740,
                showUpperRightCloseButton: true)
        {
            LoadContacts();
            RecalculateLayout();
        }

        private void RecalculateLayout()
        {
            xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
            yPositionOnScreen = (Game1.uiViewport.Height - height) / 2;

            PhoneFrame = new Rectangle(xPositionOnScreen, yPositionOnScreen, width, height);
            ScreenArea = new Rectangle(PhoneFrame.X + 24, PhoneFrame.Y + 48, PhoneFrame.Width - 48, PhoneFrame.Height - 120);
            HomeButton = new Rectangle(PhoneFrame.X + (PhoneFrame.Width / 2) - 50, PhoneFrame.Bottom - 56, 100, 40);
            ThemeButton = new Rectangle(ScreenArea.Right - 96, ScreenArea.Y + 4, 88, 30);

            int btnWidth = ScreenArea.Width - 40;
            int btnX = ScreenArea.X + 20;
            ContactsAppBtn = new Rectangle(btnX, ScreenArea.Y + 60, btnWidth, 86);
            ForecastAppBtn = new Rectangle(btnX, ScreenArea.Y + 166, btnWidth, 86);
            FarmAppBtn = new Rectangle(btnX, ScreenArea.Y + 272, btnWidth, 86);

            ScrollUpBtn = new Rectangle(ScreenArea.Right - 56, ScreenArea.Y + 86, 44, 48);
            ScrollDownBtn = new Rectangle(ScreenArea.Right - 56, ScreenArea.Bottom - 62, 44, 48);
        }

        private void LoadContacts()
        {
            Contacts.Clear();
            foreach (var pair in Game1.player.friendshipData.Pairs)
            {
                string npcName = pair.Key;
                Friendship data = pair.Value;
                NPC? npc = Game1.getCharacterFromName(npcName);
                if (npc == null)
                    continue;

                string birthday = npc.Birthday_Season != null
                    ? $"{Utility.capitalizeFirstLetter(npc.Birthday_Season)} {npc.Birthday_Day}"
                    : "Unknown";

                Contacts.Add(new ContactEntry
                {
                    InternalName = npcName,
                    DisplayName = npc.displayName ?? npcName,
                    Points = data.Points,
                    Hearts = data.Points / 250,
                    IsDating = data.IsDating(),
                    IsMarried = data.IsMarried(),
                    Birthday = birthday
                });
            }

            Contacts.Sort((a, b) => b.Points.CompareTo(a.Points));
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
        {
            base.gameWindowSizeChanged(oldBounds, newBounds);
            RecalculateLayout();
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            base.receiveLeftClick(x, y, playSound);

            if (ThemeButton.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                ModEntry.ThemeIndex = (ModEntry.ThemeIndex + 1) % Themes.Length;
                return;
            }

            if (HomeButton.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                if (CurrentApp != PhoneApp.Home)
                {
                    CurrentApp = PhoneApp.Home;
                    ScrollOffset = 0;
                }
                else
                {
                    exitThisMenu();
                }
                return;
            }

            if (CurrentApp == PhoneApp.Home)
            {
                if (ContactsAppBtn.Contains(x, y))
                {
                    Game1.playSound("bigSelect");
                    CurrentApp = PhoneApp.Contacts;
                    ScrollOffset = 0;
                }
                else if (ForecastAppBtn.Contains(x, y))
                {
                    Game1.playSound("bigSelect");
                    CurrentApp = PhoneApp.Forecast;
                }
                else if (FarmAppBtn.Contains(x, y))
                {
                    Game1.playSound("bigSelect");
                    CurrentApp = PhoneApp.FarmStats;
                }
            }
            else if (CurrentApp == PhoneApp.Contacts)
            {
                if (ScrollUpBtn.Contains(x, y) && ScrollOffset > 0)
                {
                    Game1.playSound("shwip");
                    ScrollOffset--;
                    return;
                }

                if (ScrollDownBtn.Contains(x, y) && ScrollOffset + MaxVisibleContacts < Contacts.Count)
                {
                    Game1.playSound("shwip");
                    ScrollOffset++;
                    return;
                }

                for (int i = 0; i < CallButtonBounds.Count; i++)
                {
                    int contactIdx = ScrollOffset + i;
                    if (contactIdx < Contacts.Count && CallButtonBounds[i].Contains(x, y))
                    {
                        StartPhoneCall(Contacts[contactIdx]);
                        return;
                    }
                }
            }
        }

        private void StartPhoneCall(ContactEntry contact)
        {
            NPC? npc = Game1.getCharacterFromName(contact.InternalName);
            if (npc == null)
            {
                Game1.playSound("cancel");
                return;
            }

            bool firstCallToday = !ModEntry.CalledToday.Contains(contact.InternalName);
            if (firstCallToday)
            {
                ModEntry.CalledToday.Add(contact.InternalName);
                Game1.player.changeFriendship(20, npc);
            }

            string callText = GetCallDialogue(npc, contact, firstCallToday);

            Game1.playSound("telephone");
            exitThisMenuNoSound();
            Game1.DrawDialogue(new Dialogue(npc, null, callText));
        }

        private static string GetCallDialogue(NPC npc, ContactEntry contact, bool firstCallToday)
        {
            // 1. Allow external Content Patcher mods (e.g. Yandere Valley) to override via "PhoneCall" key
            if (npc.Dialogue != null && npc.Dialogue.TryGetValue("PhoneCall", out string? customLine) && !string.IsNullOrWhiteSpace(customLine))
            {
                return customLine;
            }

            bool isLateNight = Game1.timeOfDay >= 2200;
            bool isRaining = Game1.isRaining;

            // 2. Spouse-specific phone call lines
            if (contact.IsMarried)
            {
                if (isLateNight)
                    return $"Hey sweetheart, it's getting late—are you heading back to the farmhouse soon? Our bed feels empty without you.$l";

                return contact.InternalName switch
                {
                    "Abigail" => "Hey @! I was just sharpening my sword by the fireplace. Bring home something shiny from the mines, okay?$h",
                    "Sebastian" => "Hey. Everything running smoothly out on the farm? Come back inside when you wrap up—I missed having you around.$l",
                    "Haley" => "Hi honey! I was just sorting through our wedding photos. Hurry home so we can spend the evening together!$h",
                    "Alex" => "Hey babe! Just finished my afternoon set. Let me know if you need help hauling anything heavy on the farm!$h",
                    "Sam" => "Yo @! I was literally just writing a riff about you. Swing back by the house whenever you're done working!$h",
                    "Shane" => "Hey... just checking in on you. Don't work yourself into the ground out there today, alright?$l",
                    "Elliott" => "My dearest @! Hearing your voice brightens my writing desk instantly. Return to me when your chores conclude.$l",
                    "Harvey" => "Hi darling! Remember to stay hydrated and take a break if your stamina gets low. I'll have dinner ready!$l",
                    "Leah" => "Hey love! The light on the farm looks gorgeous right now—hurry back so we can relax on the porch.$l",
                    "Maru" => "Hi @! My pocket transceiver picked up your signal right away. Come home safe when you finish your rounds!$h",
                    "Penny" => "Hello love! I tidied up the living room while you were out. Take care of yourself until you get home.$l",
                    "Emily" => "Hi @! Our crystals started glowing the second you dialed! Come home soon so I can recharge your aura.$h",
                    _ => "Hey sweetheart! Just happy to hear your voice. Come home safe when you're done for the day!$l"
                };
            }

            // 3. Repeated same-day call
            if (!firstCallToday)
            {
                return contact.InternalName switch
                {
                    "Sebastian" => "...Calling again already? Not that I'm complaining, @.$l",
                    "Haley" => "Missed my voice already, @? Honestly, I don't blame you.$h",
                    "Shane" => "...You really like checking up on me, huh, @?$s",
                    "Harvey" => "Everything alright, @? No medical emergencies, I hope?$s",
                    _ => $"Calling back so soon, @? I'm always happy to chat with you.$h"
                };
            }

            // 4. Late-night call (10:00 PM or later)
            if (isLateNight)
            {
                return contact.InternalName switch
                {
                    "Abigail" => "Whoa, calling past ten?! Good thing I'm still up playing Prairie King, @!$h",
                    "Sebastian" => "...You're still awake too? Nighttime is the best time to talk anyway, @.$l",
                    "Harvey" => "@?! It's past ten o'clock—you should be getting into bed so you don't collapse from exhaustion!$s",
                    "Shane" => "...Couldn't sleep either, @? Yeah, me neither.$s",
                    "Penny" => "Oh! Keep your voice down so Pam doesn't wake up... I'm really glad you called, @.$l",
                    _ => $"Calling this late at night, @? I was just about to turn in, though I'm glad you reached out.$s"
                };
            }

            // 5. Character-unique everyday calls (scaled by heart level)
            bool highHearts = contact.Hearts >= 6;

            return contact.InternalName switch
            {
                "Abigail" => highHearts
                    ? "Hey @! I was literally just staring out Pierre's window hoping you'd swing by today. Want to hit the mines later?$h"
                    : "Oh, hey @! My quartz signal actually works out here! How's farm life treating you?$h",
                "Sebastian" => highHearts
                    ? "...Hey, @. Glad you called—I needed a break from staring at code, and you're the only person I actually want to talk to.$l"
                    : "...Hello? Oh, it's you, @. Surprised you called instead of knocking on my basement door.$s",
                "Haley" => highHearts
                    ? "Finally! I was wondering when you'd call me, @. Come find me in town so I can take some new photos of you!$h"
                    : "Um, hello? Oh, @! Didn't expect you to have such a cute phone. What's up?$h",
                "Alex" => highHearts
                    ? "Yo, @! Just finished my gridball drills. Swing by my place later so we can hang out!$h"
                    : "Hey @! Good timing—I was just taking a breather between sets. How's the farm going?$h",
                "Sam" => highHearts
                    ? "Yooo, @! Sebastian and I were just messing around with new chords. Come hang out whenever you're free!$h"
                    : "Hey, what's up @! Pretty cool that we can call each other right across the valley now, right?$h",
                "Shane" => highHearts
                    ? "...Hey, @. Honestly, hearing from you makes a long shift at Joja way easier to deal with.$l"
                    : "...Yeah? Oh, it's you, @. You caught me on my break—what do you need?$s",
                "Elliott" => highHearts
                    ? "Ah, @! Your call arrives like sea breeze through my cabin window. You are ever on my mind.$l"
                    : "Greetings, @! I was just sharpening my quill when your ring interrupted my prose. How fares the farm?$h",
                "Harvey" => highHearts
                    ? "@! Hearing your voice always lowers my blood pressure. Please be careful if you head into the mines today!$l"
                    : "Pelican Town Clinic—oh, hello @! Remember to eat a hearty meal if you're working hard in the fields.$h",
                "Leah" => highHearts
                    ? "Hey, @! I was just sketching down by the river and thinking about you. Stop by my cabin anytime!$l"
                    : isRaining
                        ? "Hi @! Rainy days are perfect for staying inside and sculpting. Hope you're staying dry out there!$h"
                        : "Hey @! It's a gorgeous day in Cindersap Forest. How are your crops coming along?$h",
                "Maru" => highHearts
                    ? "Signal clarity is 100%, @! I tuned my receiver specifically to your frequency. Come visit the lab later!$h"
                    : "Hello, @! Impressive reception on this device—whoever built the circuitry did clean work!$h",
                "Penny" => highHearts
                    ? "Oh, hi @! I was just sitting by the river reading, though talking to you makes my whole afternoon brighter.$l"
                    : "Hello, @! I just finished tutoring Jas and Vincent. It's really nice of you to call and check in!$h",
                "Emily" => highHearts
                    ? "Aha! I knew it was you before I even answered, @—your aura was glowing bright pink!$h"
                    : "Hiya, @! The crystal energies around Pelican Town feel super clear today. Thanks for calling!$h",
                "Linus" => highHearts
                    ? "Ah, my good friend @! Even out here by my tent, it warms my heart to hear your voice.$h"
                    : "Hello there, @. I don't get many calls out in the mountains, so this is a pleasant surprise.$h",
                "Wizard" => "Hmm... interesting. Your mundane device pierces even the arcane wards of my tower, @.$s",
                "Krobus" => "...Hello, @. Please keep your voice down—humans aren't supposed to know I have a receiver down in the sewers.$s",
                "Robin" => "Hey @! If you ever need a barn, coop, or house upgrade built, just bring the materials by my shop!$h",
                "Demetrius" => "Hello, @! Fascinating telemetry on this handheld unit. Let me know how the local ecosystem on your farm is thriving.$h",
                "Marnie" => "Hi there, @! My animals are happy and fed—stop by the ranch anytime if you need hay or livestock!$h",
                "Lewis" => "Ah, @! Good to hear from you. Keep up the great work restoring your grandfather's farm!$h",
                "Pierre" => "Hey @! Looking to buy some fresh seeds today? Pierre's General Store has the best prices in the valley!$h",
                "Caroline" => "Hello, @! I was just tending my tea sapling in the sunroom. Hope you're having a peaceful day!$h",
                "Gus" => "Hey there, @! Come swing by the Stardrop Saloon tonight—I've got something delicious simmering on the stove!$h",
                "Clint" => "...Oh, hey @. Just hammering away at the forge. Let me know if you need any geodes cracked open.$s",
                "Pam" => "Heya, kid! Good thing you called before I headed over to the Saloon. How's the farm treatin' ya?$h",
                "Jodi" => "Hi @! It's so thoughtful of you to call. Stop by for dinner sometime if you get tired of cooking!$h",
                "Kent" => "Hello, @. Quiet day around town... appreciate you checking in on us.$s",
                "Evelyn" => "Oh, how lovely! Calling an old woman just to say hello—you're such a sweetheart, @.$h",
                "George" => "Hmph... speak up, this speaker's tiny! Oh, it's you, @. Well, thanks for calling anyway.$s",
                "Willy" => "Ahoy there, @! The fish are bitin' strong down by the pier today if you've got your rod handy.$h",
                "Jas" => "Um, hello @! Marnie says I'm only allowed to talk on the phone for a minute, so bye-bye!$h",
                "Vincent" => "Whoa, you're calling me on a real pocket phone?! That's so cool, @!$h",
                "Leo" => "Squawk—oh, hi @! The parrots get confused when voices come out of a little box!$h",
                "Sandy" => "Hiya, honey! It's sunny and warm out in the Calico Desert—come visit the Oasis soon!$h",
                "Dwarf" => "Greetings, surface dweller! Your shiny talking box is almost as neat as a Dwarf Gadget!$h",
                _ => highHearts
                    ? $"Hey, @! I'm really glad you called—let's catch up in person soon.$l"
                    : $"Hello, @! Nice hearing from you today. Hope things are going well on the farm.$h"
            };
        }

        public override void receiveScrollWheelAction(int direction)
        {
            base.receiveScrollWheelAction(direction);
            if (CurrentApp != PhoneApp.Contacts)
                return;

            if (direction > 0 && ScrollOffset > 0)
            {
                ScrollOffset--;
                Game1.playSound("shwip");
            }
            else if (direction < 0 && ScrollOffset + MaxVisibleContacts < Contacts.Count)
            {
                ScrollOffset++;
                Game1.playSound("shwip");
            }
        }

        public override void draw(SpriteBatch b)
        {
            var theme = Themes[ModEntry.ThemeIndex % Themes.Length];

            // Dim background
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);

            // Phone body & screen
            b.Draw(Game1.staminaRect, PhoneFrame, theme.Frame);
            b.Draw(Game1.staminaRect, ScreenArea, new Color(240, 244, 249));

            // Top status bar
            Rectangle statusBar = new Rectangle(ScreenArea.X, ScreenArea.Y, ScreenArea.Width, 38);
            b.Draw(Game1.staminaRect, statusBar, theme.Bar);
            string timeText = Game1.getTimeOfDayString(Game1.timeOfDay);
            Utility.drawTextWithShadow(b, $"PocketPhone  {timeText}", Game1.smallFont, new Vector2(statusBar.X + 12, statusBar.Y + 6), Color.White);

            // Theme toggle chip in top-right of status bar
            b.Draw(Game1.staminaRect, ThemeButton, theme.Accent);
            Utility.drawTextWithShadow(b, theme.Name, Game1.smallFont, new Vector2(ThemeButton.X + 8, ThemeButton.Y + 2), Color.White);

            // Home / Close button
            b.Draw(Game1.staminaRect, HomeButton, theme.Bar);
            string homeLabel = CurrentApp == PhoneApp.Home ? "Close" : "Home";
            Utility.drawTextWithShadow(b, homeLabel, Game1.smallFont, new Vector2(HomeButton.X + 22, HomeButton.Y + 8), Color.White);

            switch (CurrentApp)
            {
                case PhoneApp.Home:
                    DrawHomeScreen(b, theme.Accent);
                    break;
                case PhoneApp.Contacts:
                    DrawContactsApp(b, theme.Accent);
                    break;
                case PhoneApp.Forecast:
                    DrawForecastApp(b);
                    break;
                case PhoneApp.FarmStats:
                    DrawFarmStatsApp(b);
                    break;
            }

            base.draw(b);
            drawMouse(b);
        }

        private void DrawHomeScreen(SpriteBatch b, Color accent)
        {
            DrawAppTile(b, ContactsAppBtn, new Color(220, 78, 108), "Contacts & Call", $"Call villagers ({Contacts.Count} contacts)");
            DrawAppTile(b, ForecastAppBtn, accent, "Daily Luck & Weather", "Check spirits & tomorrow's forecast");
            DrawAppTile(b, FarmAppBtn, new Color(64, 175, 112), "Farm Overview", $"{Game1.player.Money:N0}g available");
        }

        private static void DrawAppTile(SpriteBatch b, Rectangle rect, Color bg, string title, string subtitle)
        {
            b.Draw(Game1.staminaRect, rect, bg);
            Utility.drawTextWithShadow(b, title, Game1.smallFont, new Vector2(rect.X + 16, rect.Y + 14), Color.White);
            Utility.drawTextWithShadow(b, subtitle, Game1.smallFont, new Vector2(rect.X + 16, rect.Y + 46), Color.White * 0.92f);
        }

        private void DrawContactsApp(SpriteBatch b, Color accent)
        {
            CallButtonBounds.Clear();
            Utility.drawTextWithShadow(b, "Tap 'Call' to chat (+20 pts/day)", Game1.smallFont, new Vector2(ScreenArea.X + 14, ScreenArea.Y + 46), Color.Black);

            int startY = ScreenArea.Y + 86;
            int rowHeight = 76;

            for (int i = 0; i < MaxVisibleContacts; i++)
            {
                int idx = ScrollOffset + i;
                if (idx >= Contacts.Count)
                    break;

                var c = Contacts[idx];
                Rectangle row = new Rectangle(ScreenArea.X + 12, startY + (i * rowHeight), ScreenArea.Width - 76, rowHeight - 8);
                b.Draw(Game1.staminaRect, row, Color.White);

                string statusTag = c.IsMarried ? " [Spouse]" : (c.IsDating ? " [Dating]" : "");
                Utility.drawTextWithShadow(b, $"{c.DisplayName}{statusTag}", Game1.smallFont, new Vector2(row.X + 10, row.Y + 6), Color.Black);
                Utility.drawTextWithShadow(b, $"{c.Hearts}H ({c.Points} pts) | {c.Birthday}", Game1.smallFont, new Vector2(row.X + 10, row.Y + 34), Color.DarkSlateGray);

                bool alreadyCalled = ModEntry.CalledToday.Contains(c.InternalName);
                Rectangle callBtn = new Rectangle(row.Right - 78, row.Y + 14, 70, 40);
                CallButtonBounds.Add(callBtn);

                b.Draw(Game1.staminaRect, callBtn, alreadyCalled ? Color.SlateGray : new Color(56, 161, 105));
                Utility.drawTextWithShadow(b, "Call", Game1.smallFont, new Vector2(callBtn.X + 16, callBtn.Y + 8), Color.White);
            }

            b.Draw(Game1.staminaRect, ScrollUpBtn, ScrollOffset > 0 ? accent : Color.LightGray);
            Utility.drawTextWithShadow(b, "^", Game1.smallFont, new Vector2(ScrollUpBtn.X + 16, ScrollUpBtn.Y + 10), Color.White);

            bool canScrollDown = ScrollOffset + MaxVisibleContacts < Contacts.Count;
            b.Draw(Game1.staminaRect, ScrollDownBtn, canScrollDown ? accent : Color.LightGray);
            Utility.drawTextWithShadow(b, "v", Game1.smallFont, new Vector2(ScrollDownBtn.X + 16, ScrollDownBtn.Y + 10), Color.White);
        }

        private void DrawForecastApp(SpriteBatch b)
        {
            int x = ScreenArea.X + 18;
            int y = ScreenArea.Y + 56;

            Utility.drawTextWithShadow(b, "Weather & Fortune", Game1.smallFont, new Vector2(x, y), Color.Black);
            y += 48;

            string tomorrowWeather = Game1.weatherForTomorrow switch
            {
                "Sun" => "Sunny & Clear",
                "Rain" => "Rain",
                "Storm" => "Thunderstorm",
                "Snow" => "Snow",
                "Wind" => "Windy",
                "GreenRain" => "Green Rain",
                "Festival" => "Sunny (Festival Day)",
                "Wedding" => "Sunny (Wedding Day)",
                _ => Game1.weatherForTomorrow
            };

            double luck = Game1.player.DailyLuck;
            string luckDesc = luck switch
            {
                > 0.07 => "Very Happy Spirits!",
                > 0.02 => "Good Humor",
                >= -0.02 => "Neutral Spirits",
                >= -0.07 => "Somewhat Annoyed",
                _ => "Very Displeased"
            };

            Utility.drawTextWithShadow(b, $"Tomorrow's Weather:\n  {tomorrowWeather}", Game1.smallFont, new Vector2(x, y), Color.DarkBlue);
            y += 84;
            Utility.drawTextWithShadow(b, $"Daily Luck ({luck:+0.000;-0.000}):\n  {luckDesc}", Game1.smallFont, new Vector2(x, y), Color.DarkGreen);
        }

        private void DrawFarmStatsApp(SpriteBatch b)
        {
            int x = ScreenArea.X + 18;
            int y = ScreenArea.Y + 56;

            Utility.drawTextWithShadow(b, $"{Game1.player.farmName.Value} Farm Status", Game1.smallFont, new Vector2(x, y), Color.Black);
            y += 48;

            Utility.drawTextWithShadow(b, $"Current Funds: {Game1.player.Money:N0}g", Game1.smallFont, new Vector2(x, y), Color.DarkGreen);
            y += 42;
            Utility.drawTextWithShadow(b, $"Total Earned: {Game1.player.totalMoneyEarned:N0}g", Game1.smallFont, new Vector2(x, y), Color.DarkSlateGray);
            y += 42;
            Utility.drawTextWithShadow(b, $"Date: {Utility.getSeasonNameFromNumber(Utility.getSeasonNumber(Game1.currentSeason))} {Game1.dayOfMonth}, Year {Game1.year}", Game1.smallFont, new Vector2(x, y), Color.DarkSlateGray);
            y += 42;
            Utility.drawTextWithShadow(b, $"Stamina: {(int)Game1.player.Stamina}/{Game1.player.MaxStamina}", Game1.smallFont, new Vector2(x, y), Color.DarkSlateGray);
            y += 42;
            Utility.drawTextWithShadow(b, $"Health: {Game1.player.health}/{Game1.player.maxHealth}", Game1.smallFont, new Vector2(x, y), Color.DarkSlateGray);
        }
    }
}
