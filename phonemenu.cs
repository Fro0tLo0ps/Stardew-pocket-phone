using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;

namespace PocketPhone
{
    public class PhoneMenu : IClickableMenu
    {
        private string CurrentApp = "Home";
        private string StatusBanner = "";
        private int ScrollOffset = 0;

        private readonly List<(string Name, string ItemId, int Price)> ShopCatalog = new()
        {
            ("Parsnip Seeds", "(O)472", 20),
            ("Potato Seeds", "(O)475", 50),
            ("Melon Seeds", "(O)479", 80),
            ("Blueberry Seeds", "(O)481", 80),
            ("Corn Seeds", "(O)487", 150),
            ("Pumpkin Seeds", "(O)490", 100),
            ("Cranberry Seeds", "(O)493", 240),
            ("Wood (x10)", "(O)388", 100),
            ("Stone (x10)", "(O)390", 200),
            ("Coal (x5)", "(O)382", 750)
        };

        public PhoneMenu()
            : base(Game1.uiViewport.Width / 2 - 220, Game1.uiViewport.Height / 2 - 340, 440, 680, true)
        {
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            base.receiveLeftClick(x, y, playSound);

            // Home bar button at bottom of phone
            Rectangle homeBtn = new Rectangle(xPositionOnScreen + width / 2 - 40, yPositionOnScreen + height - 52, 80, 34);
            if (homeBtn.Contains(x, y))
            {
                Game1.playSound("drumkit6");
                CurrentApp = "Home";
                ScrollOffset = 0;
                StatusBanner = "";
                return;
            }

            if (CurrentApp == "Home")
            {
                if (GetAppBox(0).Contains(x, y)) { CurrentApp = "Contacts"; ScrollOffset = 0; Game1.playSound("smallSelect"); }
                else if (GetAppBox(1).Contains(x, y)) { CurrentApp = "Farm"; Game1.playSound("smallSelect"); }
                else if (GetAppBox(2).Contains(x, y)) { CurrentApp = "Shop"; ScrollOffset = 0; Game1.playSound("smallSelect"); }
                else if (GetAppBox(3).Contains(x, y)) { CurrentApp = "Wallet"; Game1.playSound("smallSelect"); }
                return;
            }

            // Scroll buttons for Contacts & Shop
            Rectangle upBtn = new Rectangle(xPositionOnScreen + width - 75, yPositionOnScreen + 85, 45, 36);
            Rectangle downBtn = new Rectangle(xPositionOnScreen + width - 75, yPositionOnScreen + height - 105, 45, 36);
            if (upBtn.Contains(x, y) && ScrollOffset > 0) { ScrollOffset--; Game1.playSound("shwip"); return; }
            if (downBtn.Contains(x, y)) { ScrollOffset++; Game1.playSound("shwip"); return; }

            if (CurrentApp == "Contacts")
            {
                var friends = GetBefriendedVillagers();
                for (int i = 0; i < 6 && i + ScrollOffset < friends.Count; i++)
                {
                    Rectangle rowBtn = new Rectangle(xPositionOnScreen + 40, yPositionOnScreen + 135 + i * 72, width - 80, 60);
                    if (rowBtn.Contains(x, y))
                    {
                        var npc = friends[i + ScrollOffset];
                        if (!ModEntry.CalledToday.Contains(npc.Name))
                        {
                            ModEntry.CalledToday.Add(npc.Name);
                            Game1.player.changeFriendship(10, npc);
                            StatusBanner = $"Called {npc.displayName}! (+10 Friendship)";
                            Game1.playSound("newArtifact");
                        }
                        else
                        {
                            StatusBanner = $"Already talked to {npc.displayName} today.";
                            Game1.playSound("cancel");
                        }
                        return;
                    }
                }
            }
            else if (CurrentApp == "Shop")
            {
                for (int i = 0; i < 6 && i + ScrollOffset < ShopCatalog.Count; i++)
                {
                    Rectangle rowBtn = new Rectangle(xPositionOnScreen + 40, yPositionOnScreen + 135 + i * 72, width - 80, 60);
                    if (rowBtn.Contains(x, y))
                    {
                        var entry = ShopCatalog[i + ScrollOffset];
                        int stack = entry.Name.Contains("x10") ? 10 : entry.Name.Contains("x5") ? 5 : 1;
                        if (Game1.player.Money >= entry.Price)
                        {
                            Item item = ItemRegistry.Create(entry.ItemId, stack);
                            if (Game1.player.addItemToInventoryBool(item))
                            {
                                Game1.player.Money -= entry.Price;
                                StatusBanner = $"Ordered {entry.Name}!";
                                Game1.playSound("purchaseClick");
                            }
                            else
                            {
                                StatusBanner = "Inventory full!";
                                Game1.playSound("cancel");
                            }
                        }
                        else
                        {
                            StatusBanner = "Not enough gold!";
                            Game1.playSound("cancel");
                        }
                        return;
                    }
                }
            }
            else if (CurrentApp == "Wallet")
            {
                Rectangle themeBtn = new Rectangle(xPositionOnScreen + 50, yPositionOnScreen + 390, width - 100, 64);
                if (themeBtn.Contains(x, y))
                {
                    ModEntry.ThemeIndex = (ModEntry.ThemeIndex + 1) % 3;
                    StatusBanner = "Wallpaper updated!";
                    Game1.playSound("smallSelect");
                }
            }
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.55f);

            Color bodyColor = ModEntry.ThemeIndex switch
            {
                1 => new Color(245, 120, 175),
                2 => new Color(45, 115, 200),
                _ => new Color(28, 30, 38)
            };
            Color screenBg = ModEntry.ThemeIndex switch
            {
                1 => new Color(255, 232, 242),
                2 => new Color(225, 240, 255),
                _ => new Color(42, 47, 60)
            };
            Color textColor = ModEntry.ThemeIndex == 0 ? Color.White : new Color(35, 35, 45);

            // Outer bezel & screen
            b.Draw(Game1.staminaRect, new Rectangle(xPositionOnScreen, yPositionOnScreen, width, height), bodyColor);
            b.Draw(Game1.staminaRect, new Rectangle(xPositionOnScreen + 18, yPositionOnScreen + 36, width - 36, height - 100), screenBg);

            // Status bar
            string timeText = Game1.getTimeOfDayString(Game1.timeOfDay);
            Utility.drawTextWithShadow(b, $"{timeText}   {CurrentApp}", Game1.smallFont, new Vector2(xPositionOnScreen + 32, yPositionOnScreen + 48), textColor);

            if (CurrentApp == "Home")
            {
                string[] labels = { "Contacts", "Farm Monitor", "Remote Shop", "Wallet & Theme" };
                Color[] colors = { Color.Coral, Color.MediumSeaGreen, Color.Goldenrod, Color.CornflowerBlue };
                for (int i = 0; i < 4; i++)
                {
                    Rectangle box = GetAppBox(i);
                    b.Draw(Game1.staminaRect, box, colors[i]);
                    Utility.drawTextWithShadow(b, labels[i], Game1.smallFont, new Vector2(box.X + 14, box.Y + box.Height / 2 - 14), Color.White);
                }
            }
            else if (CurrentApp == "Contacts")
            {
                var friends = GetBefriendedVillagers();
                for (int i = 0; i < 6 && i + ScrollOffset < friends.Count; i++)
                {
                    var npc = friends[i + ScrollOffset];
                    int hearts = Game1.player.getFriendshipHeartLevelForNPC(npc.Name);
                    Rectangle row = new Rectangle(xPositionOnScreen + 40, yPositionOnScreen + 135 + i * 72, width - 80, 60);
                    b.Draw(Game1.staminaRect, row, Color.Black * 0.25f);
                    Utility.drawTextWithShadow(b, $"{npc.displayName} ({hearts}♥) - Tap to Call", Game1.smallFont, new Vector2(row.X + 14, row.Y + 16), textColor);
                }
                DrawScrollButtons(b, textColor);
            }
            else if (CurrentApp == "Farm")
            {
                var stats = ScanFarm();
                string[] lines =
                {
                    $"Unwatered Crops: {stats.Unwatered}",
                    $"Animals Needing Pet: {stats.Unpetted}",
                    $"Finished Machines: {stats.ReadyMachines}",
                    $"Silo Hay Pieces: {Game1.getFarm().piecesOfHay.Value}"
                };
                for (int i = 0; i < lines.Length; i++)
                {
                    Rectangle card = new Rectangle(xPositionOnScreen + 40, yPositionOnScreen + 135 + i * 85, width - 80, 68);
                    b.Draw(Game1.staminaRect, card, Color.Black * 0.22f);
                    Utility.drawTextWithShadow(b, lines[i], Game1.smallFont, new Vector2(card.X + 16, card.Y + 20), textColor);
                }
            }
            else if (CurrentApp == "Shop")
            {
                for (int i = 0; i < 6 && i + ScrollOffset < ShopCatalog.Count; i++)
                {
                    var item = ShopCatalog[i + ScrollOffset];
                    Rectangle row = new Rectangle(xPositionOnScreen + 40, yPositionOnScreen + 135 + i * 72, width - 80, 60);
                    b.Draw(Game1.staminaRect, row, Color.Black * 0.25f);
                    Utility.drawTextWithShadow(b, $"{item.Name} - {item.Price}g", Game1.smallFont, new Vector2(row.X + 14, row.Y + 16), textColor);
                }
                DrawScrollButtons(b, textColor);
            }
            else if (CurrentApp == "Wallet")
            {
                Utility.drawTextWithShadow(b, $"Current Gold: {Game1.player.Money:N0}g", Game1.smallFont, new Vector2(xPositionOnScreen + 45, yPositionOnScreen + 150), textColor);
                Utility.drawTextWithShadow(b, $"Total Earned: {Game1.player.totalMoneyEarned:N0}g", Game1.smallFont, new Vector2(xPositionOnScreen + 45, yPositionOnScreen + 210), textColor);

                Rectangle themeBtn = new Rectangle(xPositionOnScreen + 50, yPositionOnScreen + 390, width - 100, 64);
                b.Draw(Game1.staminaRect, themeBtn, Color.MediumPurple);
                Utility.drawTextWithShadow(b, "Switch Phone Theme", Game1.smallFont, new Vector2(themeBtn.X + 45, themeBtn.Y + 18), Color.White);
            }

            if (!string.IsNullOrEmpty(StatusBanner))
                Utility.drawTextWithShadow(b, StatusBanner, Game1.smallFont, new Vector2(xPositionOnScreen + 36, yPositionOnScreen + height - 100), Color.Gold);

            // Home button
            Rectangle homeBtn = new Rectangle(xPositionOnScreen + width / 2 - 40, yPositionOnScreen + height - 52, 80, 34);
            b.Draw(Game1.staminaRect, homeBtn, Color.White * 0.85f);
            Utility.drawTextWithShadow(b, "HOME", Game1.tinyFont, new Vector2(homeBtn.X + 16, homeBtn.Y + 8), Color.Black);

            base.draw(b);
            drawMouse(b);
        }

        private Rectangle GetAppBox(int index)
        {
            int col = index % 2;
            int row = index / 2;
            return new Rectangle(xPositionOnScreen + 45 + col * 185, yPositionOnScreen + 150 + row * 175, 165, 145);
        }

        private void DrawScrollButtons(SpriteBatch b, Color textColor)
        {
            Rectangle upBtn = new Rectangle(xPositionOnScreen + width - 75, yPositionOnScreen + 85, 45, 36);
            Rectangle downBtn = new Rectangle(xPositionOnScreen + width - 75, yPositionOnScreen + height - 105, 45, 36);
            Utility.drawTextWithShadow(b, "▲", Game1.smallFont, new Vector2(upBtn.X + 10, upBtn.Y + 4), textColor);
            Utility.drawTextWithShadow(b, "▼", Game1.smallFont, new Vector2(downBtn.X + 10, downBtn.Y + 4), textColor);
        }

        private List<NPC> GetBefriendedVillagers()
        {
            var list = new List<NPC>();
            foreach (string name in Game1.player.friendshipData.Keys)
            {
                NPC npc = Game1.getCharacterFromName(name);
                if (npc != null && npc.CanSocialize)
                    list.Add(npc);
            }
            return list.OrderByDescending(n => Game1.player.friendshipData.TryGetValue(n.Name, out var f) ? f.Points : 0).ToList();
        }

        private (int Unwatered, int Unpetted, int ReadyMachines) ScanFarm()
        {
            var farm = Game1.getFarm();
            int unwatered = 0;
            foreach (var pair in farm.terrainFeatures.Pairs)
            {
                if (pair.Value is HoeDirt dirt && dirt.crop != null && !dirt.crop.dead.Value && dirt.state.Value == HoeDirt.dry)
                    unwatered++;
            }

            int unpetted = 0;
            foreach (var animal in farm.getAllFarmAnimals())
            {
                if (!animal.wasPet.Value)
                    unpetted++;
            }

            int ready = 0;
            foreach (var obj in farm.Objects.Values)
            {
                if (obj.readyForHarvest.Value)
                    ready++;
            }
            return (unwatered, unpetted, ready);
        }
    }
}
