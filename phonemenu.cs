using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;

namespace PocketPhone
{
    public class PhoneMenu : IClickableMenu
    {
        private enum PhoneApp
        {
            Home,
            Contacts,
            GiftGuide,
            ShopHours,
            Transit,
            Forecast,
            FarmStats,
            Cheats
        }

        private PhoneApp CurrentApp = PhoneApp.Home;
        private readonly List<ContactEntry> Contacts = new();
        private readonly List<Rectangle> RowActionBounds = new();
        private int ScrollOffset = 0;
        private int SelectedGiftIndex = -1;
        private const int MaxVisibleRows = 6;

        private Rectangle PhoneFrame;
        private Rectangle ScreenArea;
        private Rectangle HomeButton;
        private Rectangle ThemeButton;
        private Rectangle ScrollUpBtn;
        private Rectangle ScrollDownBtn;

        private readonly Rectangle[] AppTileBounds = new Rectangle[8];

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

        private static readonly (string Name, string Hours, int OpenTime, int CloseTime, string ClosedDay)[] Shops =
        {
            ("Pierre's General Store", "9:00 AM - 5:00 PM", 900, 1700, "Wed"),
            ("Carpenter's Shop (Robin)", "9:00 AM - 5:00 PM", 900, 1700, "Tue"),
            ("Marnie's Ranch", "9:00 AM - 4:00 PM", 900, 1600, "Mon/Tue"),
            ("Blacksmith (Clint)", "9:00 AM - 4:00 PM", 900, 1600, "Fri"),
            ("Harvey's Clinic", "9:00 AM - 3:00 PM", 900, 1500, "None"),
            ("Fish Shop (Willy)", "9:00 AM - 5:00 PM", 900, 1700, "Sat"),
            ("The Stardrop Saloon", "12:00 PM - 12:00 AM", 1200, 2400, "None"),
            ("Wizard's Tower", "6:00 AM - 11:00 PM", 600, 2300, "None")
        };

        private static readonly (string Label, string MapName, int X, int Y)[] Destinations =
        {
            ("Farmhouse Porch", "Farm", 64, 15),
            ("Pelican Town Square", "Town", 29, 67),
            ("The Beach (Pier)", "Beach", 20, 4),
            ("Mountain (Mines/Robin)", "Mountain", 31, 20),
            ("Cindersap Forest", "Forest", 90, 16)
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
            HomeButton = new Rectangle(PhoneFrame.X + (PhoneFrame.Width / 2) - 55, PhoneFrame.Bottom - 56, 110, 40);
            ThemeButton = new Rectangle(ScreenArea.Right - 96, ScreenArea.Y + 4, 88, 30);

            // 2 columns x 4 rows grid for 8 home screen apps
            int gap = 12;
            int tileW = (ScreenArea.Width - (gap * 3)) / 2;
            int tileH = 114;
            int startX = ScreenArea.X + gap;
            int startY = ScreenArea.Y + 52;

            for (int i = 0; i < 8; i++)
            {
                int col = i % 2;
                int row = i / 2;
                AppTileBounds[i] = new Rectangle(
                    startX + col * (tileW + gap),
                    startY + row * (tileH + gap),
                    tileW,
                    tileH
                );
            }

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
                if (CurrentApp == PhoneApp.GiftGuide && SelectedGiftIndex >= 0)
                {
                    SelectedGiftIndex = -1;
                }
                else if (CurrentApp != PhoneApp.Home)
                {
                    CurrentApp = PhoneApp.Home;
                    ScrollOffset = 0;
                    SelectedGiftIndex = -1;
                }
                else
                {
                    exitThisMenu();
                }
                return;
            }

            if (CurrentApp == PhoneApp.Home)
            {
                for (int i = 0; i < AppTileBounds.Length; i++)
                {
                    if (AppTileBounds[i].Contains(x, y))
                    {
                        Game1.playSound("bigSelect");
                        ScrollOffset = 0;
                        SelectedGiftIndex = -1;
                        CurrentApp = i switch
                        {
                            0 => PhoneApp.Contacts,
                            1 => PhoneApp.GiftGuide,
                            2 => PhoneApp.ShopHours,
                            3 => PhoneApp.Transit,
                            4 => PhoneApp.Forecast,
                            5 => PhoneApp.FarmStats,
                            6 => PhoneApp.Cheats,
                            _ => PhoneApp.Home
                        };
                        return;
                    }
                }
            }
            else if (CurrentApp == PhoneApp.Contacts)
            {
                HandleScrollClicks(x, y, Contacts.Count);
                for (int i = 0; i < RowActionBounds.Count; i++)
                {
                    int idx = ScrollOffset + i;
                    if (idx < Contacts.Count && RowActionBounds[i].Contains(x, y))
                    {
                        StartPhoneCall(Contacts[idx]);
                        return;
                    }
                }
            }
            else if (CurrentApp == PhoneApp.GiftGuide && SelectedGiftIndex < 0)
            {
                HandleScrollClicks(x, y, Contacts.Count);
                for (int i = 0; i < RowActionBounds.Count; i++)
                {
                    int idx = ScrollOffset + i;
                    if (idx < Contacts.Count && RowActionBounds[i].Contains(x, y))
                    {
                        Game1.playSound("smallSelect");
                        SelectedGiftIndex = idx;
                        return;
                    }
                }
            }
            else if (CurrentApp == PhoneApp.Transit)
            {
                for (int i = 0; i < RowActionBounds.Count; i++)
                {
                    if (i < Destinations.Length && RowActionBounds[i].Contains(x, y))
                    {
                        var dest = Destinations[i];
                        Game1.playSound("wand");
                        exitThisMenuNoSound();
                        Game1.warpFarmer(dest.MapName, dest.X, dest.Y, false);
                        return;
                    }
                }
            }
            else if (CurrentApp == PhoneApp.Cheats)
            {
                HandleCheatClicks(x, y);
            }
        }

        private void HandleCheatClicks(int x, int y)
        {
            for (int i = 0; i < RowActionBounds.Count; i++)
            {
                if (!RowActionBounds[i].Contains(x, y))
                    continue;

                switch (i)
                {
                    case 0: // +50,000g
                        Game1.player.Money += 50000;
                        Game1.playSound("money");
                        Game1.addHUDMessage(new HUDMessage("+50,000g added!", HUDMessage.achievement_type));
                        break;
                    case 1: // Full Heal & Stamina
                        Game1.player.Stamina = Game1.player.MaxStamina;
                        Game1.player.health = Game1.player.maxHealth;
                        Game1.playSound("healSound");
                        Game1.addHUDMessage(new HUDMessage("Stamina & Health restored!", HUDMessage.achievement_type));
                        break;
                    case 2: // Max All Hearts
                        foreach (string npcKey in Game1.player.friendshipData.Keys)
                        {
                            Game1.player.friendshipData[npcKey].Points = 2500;
                        }
                        LoadContacts();
                        Game1.playSound("reward");
                        Game1.addHUDMessage(new HUDMessage("All friendships set to 10 hearts!", HUDMessage.achievement_type));
                        break;
                    case 3: // Water All Farm Crops
                        WaterAllFarmCrops();
                        Game1.playSound("wateringCan");
                        Game1.addHUDMessage(new HUDMessage("All farm crops watered!", HUDMessage.achievement_type));
                        break;
                    case 4: // Toggle Infinite Stamina/Health
                        ModEntry.InfiniteStaminaCheat = !ModEntry.InfiniteStaminaCheat;
                        Game1.playSound("smallSelect");
                        break;
                    case 5: // Toggle Freeze Time
                        ModEntry.FreezeTimeCheat = !ModEntry.FreezeTimeCheat;
                        Game1.playSound("smallSelect");
                        break;
                    case 6: // Toggle Max Daily Luck
                        ModEntry.MaxLuckCheat = !ModEntry.MaxLuckCheat;
                        Game1.playSound("smallSelect");
                        break;
                    case 7: // Toggle Super Speed
                        ModEntry.SuperSpeedCheat = !ModEntry.SuperSpeedCheat;
                        Game1.playSound("smallSelect");
                        break;
                }
                return;
            }
        }

        private static void WaterAllFarmCrops()
        {
            GameLocation farm = Game1.getFarm();
            if (farm == null)
                return;

            foreach (var pair in farm.terrainFeatures.Pairs)
            {
                if (pair.Value is HoeDirt dirt)
                {
                    dirt.state.Value = HoeDirt.watered;
                }
            }
        }

        private void HandleScrollClicks(int x, int y, int totalCount)
        {
            if (ScrollUpBtn.Contains(x, y) && ScrollOffset > 0)
            {
                Game1.playSound("shwip");
                ScrollOffset--;
            }
            else if (ScrollDownBtn.Contains(x, y) && ScrollOffset + MaxVisibleRows < totalCount)
            {
                Game1.playSound("shwip");
                ScrollOffset++;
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
            if (npc.Dialogue != null && npc.Dialogue.TryGetValue("PhoneCall", out string? customLine) && !string.IsNullOrWhiteSpace(customLine))
                return customLine;

            bool isLateNight = Game1.timeOfDay >= 2200;
            bool isRaining = Game1.isRaining;

            if (contact.IsMarried)
            {
                if (isLateNight)
                    return "Hey sweetheart, it's getting late—are you heading back to the farmhouse soon? Our bed feels empty without you.$l";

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

            if (!firstCallToday)
            {
                return contact.InternalName switch
                {
                    "Sebastian" => "...Calling again already? Not that I'm complaining, @.$l",
                    "Haley" => "Missed my voice already, @? Honestly, I don't blame you.$h",
                    "Shane" => "...You really like checking up on me, huh, @?$s",
                    "Harvey" => "Everything alright, @? No medical emergencies, I hope?$s",
                    _ => "Calling back so soon, @? I'm always happy to chat with you.$h"
                };
            }

            if (isLateNight)
            {
                return contact.InternalName switch
                {
                    "Abigail" => "Whoa, calling past ten?! Good thing I'm still up playing Prairie King, @!$h",
                    "Sebastian" => "...You're still awake too? Nighttime is the best time to talk anyway, @.$l",
                    "Harvey" => "@?! It's past ten o'clock—you should be getting into bed so you don't collapse from exhaustion!$s",
                    "Shane" => "...Couldn't sleep either, @? Yeah, me neither.$s",
                    "Penny" => "Oh! Keep your voice down so Pam doesn't wake up... I'm really glad you called, @.$l",
                    _ => "Calling this late at night, @? I was just about to turn in, though I'm glad you reached out.$s"
                };
            }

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
                    ? "Hey, @! I'm really glad you called—let's catch up in person soon.$l"
                    : "Hello, @! Nice hearing from you today. Hope things are going well on the farm.$h"
            };
        }

        public override void receiveScrollWheelAction(int direction)
        {
            base.receiveScrollWheelAction(direction);
            if (CurrentApp != PhoneApp.Contacts && !(CurrentApp == PhoneApp.GiftGuide && SelectedGiftIndex < 0))
                return;

            if (direction > 0 && ScrollOffset > 0)
            {
                ScrollOffset--;
                Game1.playSound("shwip");
            }
            else if (direction < 0 && ScrollOffset + MaxVisibleRows < Contacts.Count)
            {
                ScrollOffset++;
                Game1.playSound("shwip");
            }
        }

        public override void draw(SpriteBatch b)
        {
            var theme = Themes[ModEntry.ThemeIndex % Themes.Length];

            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);
            b.Draw(Game1.staminaRect, PhoneFrame, theme.Frame);
            b.Draw(Game1.staminaRect, ScreenArea, new Color(240, 244, 249));

            Rectangle statusBar = new Rectangle(ScreenArea.X, ScreenArea.Y, ScreenArea.Width, 38);
            b.Draw(Game1.staminaRect, statusBar, theme.Bar);
            string timeText = Game1.getTimeOfDayString(Game1.timeOfDay);
            Utility.drawTextWithShadow(b, $"PocketPhone  {timeText}", Game1.smallFont, new Vector2(statusBar.X + 12, statusBar.Y + 6), Color.White);

            b.Draw(Game1.staminaRect, ThemeButton, theme.Accent);
            Utility.drawTextWithShadow(b, theme.Name, Game1.smallFont, new Vector2(ThemeButton.X + 8, ThemeButton.Y + 2), Color.White);

            b.Draw(Game1.staminaRect, HomeButton, theme.Bar);
            string homeLabel = CurrentApp == PhoneApp.Home ? "Close" : (SelectedGiftIndex >= 0 ? "Back" : "Home");
            Utility.drawTextWithShadow(b, homeLabel, Game1.smallFont, new Vector2(HomeButton.X + 26, HomeButton.Y + 8), Color.White);

            switch (CurrentApp)
            {
                case PhoneApp.Home:
                    DrawHomeScreen(b, theme.Accent);
                    break;
                case PhoneApp.Contacts:
                    DrawContactsApp(b, theme.Accent);
                    break;
                case PhoneApp.GiftGuide:
                    DrawGiftGuideApp(b, theme.Accent);
                    break;
                case PhoneApp.ShopHours:
                    DrawShopHoursApp(b);
                    break;
                case PhoneApp.Transit:
                    DrawTransitApp(b, theme.Accent);
                    break;
                case PhoneApp.Forecast:
                    DrawForecastApp(b);
                    break;
                case PhoneApp.FarmStats:
                    DrawFarmStatsApp(b);
                    break;
                case PhoneApp.Cheats:
                    DrawCheatsApp(b);
                    break;
            }

            base.draw(b);
            drawMouse(b);
        }

        private void DrawHomeScreen(SpriteBatch b, Color accent)
        {
            DrawGridTile(b, AppTileBounds[0], new Color(220, 78, 108), "Contacts", $"{Contacts.Count} Villagers");
            DrawGridTile(b, AppTileBounds[1], new Color(230, 126, 34), "Gift Guide", "Loved Items");
            DrawGridTile(b, AppTileBounds[2], new Color(52, 152, 219), "Shop Hours", "Open / Closed");
            DrawGridTile(b, AppTileBounds[3], new Color(142, 68, 173), "Transit", "Quick Ride");
            DrawGridTile(b, AppTileBounds[4], accent, "Weather", "Luck & Forecast");
            DrawGridTile(b, AppTileBounds[5], new Color(46, 160, 98), "Farm Info", $"{Game1.player.Money:N0}g");
            DrawGridTile(b, AppTileBounds[6], new Color(214, 48, 49), "Cheats", "Gold, Time & Stats");
            DrawGridTile(b, AppTileBounds[7], new Color(99, 110, 114), "Theme", Themes[ModEntry.ThemeIndex % Themes.Length].Name);
        }

        private static void DrawGridTile(SpriteBatch b, Rectangle rect, Color bg, string title, string subtitle)
        {
            b.Draw(Game1.staminaRect, rect, bg);
            Utility.drawTextWithShadow(b, title, Game1.smallFont, new Vector2(rect.X + 14, rect.Y + 22), Color.White);
            Utility.drawTextWithShadow(b, subtitle, Game1.smallFont, new Vector2(rect.X + 14, rect.Y + 58), Color.White * 0.92f);
        }

        private void DrawCheatsApp(SpriteBatch b)
        {
            RowActionBounds.Clear();
            int x = ScreenArea.X + 14;
            int y = ScreenArea.Y + 46;

            Utility.drawTextWithShadow(b, "Pocket Cheats (Tap to Trigger/Toggle)", Game1.smallFont, new Vector2(x, y), Color.Black);
            y += 38;

            (string Label, string Status, bool Active, bool IsToggle)[] cheatItems =
            {
                ("Add +50,000g Gold", "+50k", true, false),
                ("Restore Stamina & Health", "HEAL", true, false),
                ("Max All Villager Hearts", "10H", true, false),
                ("Water All Farm Crops", "WATER", true, false),
                ("Infinite Stamina & Health", ModEntry.InfiniteStaminaCheat ? "ON" : "OFF", ModEntry.InfiniteStaminaCheat, true),
                ("Freeze Time", ModEntry.FreezeTimeCheat ? "ON" : "OFF", ModEntry.FreezeTimeCheat, true),
                ("Max Daily Luck (+0.10)", ModEntry.MaxLuckCheat ? "ON" : "OFF", ModEntry.MaxLuckCheat, true),
                ("Super Speed (+3)", ModEntry.SuperSpeedCheat ? "ON" : "OFF", ModEntry.SuperSpeedCheat, true)
            };

            foreach (var item in cheatItems)
            {
                Rectangle row = new Rectangle(x, y, ScreenArea.Width - 28, 52);
                b.Draw(Game1.staminaRect, row, Color.White);

                Utility.drawTextWithShadow(b, item.Label, Game1.smallFont, new Vector2(row.X + 10, row.Y + 12), Color.Black);

                Rectangle btn = new Rectangle(row.Right - 86, row.Y + 8, 78, 36);
                RowActionBounds.Add(btn);

                Color btnColor = !item.IsToggle
                    ? new Color(52, 152, 219)
                    : (item.Active ? new Color(46, 160, 98) : Color.SlateGray);

                b.Draw(Game1.staminaRect, btn, btnColor);
                Utility.drawTextWithShadow(b, item.Status, Game1.smallFont, new Vector2(btn.X + 14, btn.Y + 4), Color.White);

                y += 58;
            }
        }

        private void DrawContactsApp(SpriteBatch b, Color accent)
        {
            RowActionBounds.Clear();
            Utility.drawTextWithShadow(b, "Tap 'Call' to chat (+20 pts/day)", Game1.smallFont, new Vector2(ScreenArea.X + 14, ScreenArea.Y + 46), Color.Black);

            int startY = ScreenArea.Y + 86;
            int rowHeight = 76;

            for (int i = 0; i < MaxVisibleRows; i++)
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
                RowActionBounds.Add(callBtn);

                b.Draw(Game1.staminaRect, callBtn, alreadyCalled ? Color.SlateGray : new Color(56, 161, 105));
                Utility.drawTextWithShadow(b, "Call", Game1.smallFont, new Vector2(callBtn.X + 16, callBtn.Y + 8), Color.White);
            }

            DrawScrollButtons(b, accent, Contacts.Count);
        }

        private void DrawGiftGuideApp(SpriteBatch b, Color accent)
        {
            RowActionBounds.Clear();

            if (SelectedGiftIndex >= 0 && SelectedGiftIndex < Contacts.Count)
            {
                var c = Contacts[SelectedGiftIndex];
                int x = ScreenArea.X + 16;
                int y = ScreenArea.Y + 52;

                Utility.drawTextWithShadow(b, $"{c.DisplayName}'s Loved Gifts", Game1.smallFont, new Vector2(x, y), Color.Black);
                y += 40;
                Utility.drawTextWithShadow(b, $"Birthday: {c.Birthday}", Game1.smallFont, new Vector2(x, y), Color.DarkSlateGray);
                y += 44;

                List<string> lovedNames = GetLovedItemNames(c.InternalName);
                if (lovedNames.Count == 0)
                {
                    Utility.drawTextWithShadow(b, "Universal Loves:\nPrismatic Shard, Rabbit's Foot,\nGolden Pumpkin, Magic Rock Candy,\nPearl, Stardrop Tea", Game1.smallFont, new Vector2(x, y), Color.DarkGreen);
                }
                else
                {
                    foreach (string itemName in lovedNames)
                    {
                        if (y > ScreenArea.Bottom - 40)
                            break;
                        Utility.drawTextWithShadow(b, $"- {itemName}", Game1.smallFont, new Vector2(x + 6, y), Color.DarkGreen);
                        y += 34;
                    }
                }
                return;
            }

            Utility.drawTextWithShadow(b, "Select a villager to view Loves:", Game1.smallFont, new Vector2(ScreenArea.X + 14, ScreenArea.Y + 46), Color.Black);
            int startY = ScreenArea.Y + 86;
            int rowHeight = 76;

            for (int i = 0; i < MaxVisibleRows; i++)
            {
                int idx = ScrollOffset + i;
                if (idx >= Contacts.Count)
                    break;

                var c = Contacts[idx];
                Rectangle row = new Rectangle(ScreenArea.X + 12, startY + (i * rowHeight), ScreenArea.Width - 76, rowHeight - 8);
                b.Draw(Game1.staminaRect, row, Color.White);
                RowActionBounds.Add(row);

                Utility.drawTextWithShadow(b, c.DisplayName, Game1.smallFont, new Vector2(row.X + 12, row.Y + 8), Color.Black);
                Utility.drawTextWithShadow(b, $"Tap for Loved Gifts | Bday: {c.Birthday}", Game1.smallFont, new Vector2(row.X + 12, row.Y + 36), Color.DarkSlateGray);
            }

            DrawScrollButtons(b, accent, Contacts.Count);
        }

        private static List<string> GetLovedItemNames(string npcName)
        {
            List<string> results = new();
            if (Game1.NPCGiftTastes == null || !Game1.NPCGiftTastes.TryGetValue(npcName, out string? rawData) || string.IsNullOrWhiteSpace(rawData))
                return results;

            string[] sections = rawData.Split('/');
            if (sections.Length < 2)
                return results;

            string[] loveIds = sections[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (string id in loveIds)
            {
                if (id.StartsWith("-"))
                    continue;

                string qualifiedId = id.StartsWith("(") ? id : $"(O){id}";
                var data = ItemRegistry.GetData(qualifiedId);
                if (data != null && !string.IsNullOrWhiteSpace(data.DisplayName))
                {
                    results.Add(data.DisplayName);
                    if (results.Count >= 9)
                        break;
                }
            }
            return results;
        }

        private void DrawShopHoursApp(SpriteBatch b)
        {
            int x = ScreenArea.X + 14;
            int y = ScreenArea.Y + 48;
            string todayShort = Game1.shortDayNameFromDayOfSeason(Game1.dayOfMonth);

            Utility.drawTextWithShadow(b, $"Pelican Town Shops ({todayShort})", Game1.smallFont, new Vector2(x, y), Color.Black);
            y += 40;

            foreach (var shop in Shops)
            {
                Rectangle row = new Rectangle(x, y, ScreenArea.Width - 28, 56);
                b.Draw(Game1.staminaRect, row, Color.White);

                bool isClosedDay = shop.ClosedDay.Contains(todayShort, StringComparison.OrdinalIgnoreCase);
                bool isOpenNow = !isClosedDay && Game1.timeOfDay >= shop.OpenTime && Game1.timeOfDay < shop.CloseTime;

                Utility.drawTextWithShadow(b, shop.Name, Game1.smallFont, new Vector2(row.X + 8, row.Y + 4), Color.Black);
                Utility.drawTextWithShadow(b, $"{shop.Hours} (Off: {shop.ClosedDay})", Game1.smallFont, new Vector2(row.X + 8, row.Y + 28), Color.DarkSlateGray);

                string badge = isOpenNow ? "OPEN" : "CLOSED";
                Color badgeColor = isOpenNow ? new Color(46, 160, 98) : new Color(200, 65, 65);
                Utility.drawTextWithShadow(b, badge, Game1.smallFont, new Vector2(row.Right - 82, row.Y + 14), badgeColor);

                y += 62;
            }
        }

        private void DrawTransitApp(SpriteBatch b, Color accent)
        {
            RowActionBounds.Clear();
            int x = ScreenArea.X + 16;
            int y = ScreenArea.Y + 50;

            Utility.drawTextWithShadow(b, "Valley Transit - Tap to Travel", Game1.smallFont, new Vector2(x, y), Color.Black);
            y += 48;

            foreach (var dest in Destinations)
            {
                Rectangle btn = new Rectangle(x, y, ScreenArea.Width - 32, 74);
                b.Draw(Game1.staminaRect, btn, accent);
                RowActionBounds.Add(btn);

                Utility.drawTextWithShadow(b, dest.Label, Game1.smallFont, new Vector2(btn.X + 16, btn.Y + 12), Color.White);
                Utility.drawTextWithShadow(b, "Tap for instant drop-off", Game1.smallFont, new Vector2(btn.X + 16, btn.Y + 42), Color.White * 0.9f);
                y += 88;
            }
        }

        private void DrawScrollButtons(SpriteBatch b, Color accent, int totalCount)
        {
            b.Draw(Game1.staminaRect, ScrollUpBtn, ScrollOffset > 0 ? accent : Color.LightGray);
            Utility.drawTextWithShadow(b, "^", Game1.smallFont, new Vector2(ScrollUpBtn.X + 16, ScrollUpBtn.Y + 10), Color.White);

            bool canScrollDown = ScrollOffset + MaxVisibleRows < totalCount;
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
