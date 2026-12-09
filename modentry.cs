using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace PocketPhone
{
    public class ModEntry : Mod
    {
        public const string PhoneItemId = "Fro0tLo0ps.PocketPhone_Phone";
        public const string PhoneTextureAsset = "Mods/Fro0tLo0ps.PocketPhone/PhoneIcon";

        public static HashSet<string> CalledToday { get; } = new HashSet<string>();
        public static int ThemeIndex { get; set; } = 0;

        public override void Entry(IModHelper helper)
        {
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.Input.ButtonPressed += OnButtonPressed;
        }

        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            // Force Stardew 1.6 to load our custom Data/Objects entry and texture at startup
            Helper.GameContent.InvalidateCache(PhoneTextureAsset);
            Helper.GameContent.InvalidateCache("Data/Objects");
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(PhoneTextureAsset))
            {
                string fullPath = Path.Combine(Helper.DirectoryPath, "assets", "phone.png");
                if (File.Exists(fullPath))
                {
                    e.LoadFromModFile<Texture2D>("assets/phone.png", AssetLoadPriority.Exclusive);
                }
                else
                {
                    Monitor.Log($"Missing sprite file at: {fullPath}", LogLevel.Warn);
                }
            }

            if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            {
                e.Edit(asset =>
                {
                    if (asset.Data is IDictionary dict)
                    {
                        Type? objDataType = typeof(Game1).Assembly.GetType("StardewValley.GameData.Objects.ObjectData")
                            ?? AppDomain.CurrentDomain.GetAssemblies()
                                .Select(a => a.GetType("StardewValley.GameData.Objects.ObjectData"))
                                .FirstOrDefault(t => t != null);

                        if (objDataType != null)
                        {
                            object? entry = Activator.CreateInstance(objDataType);
                            if (entry != null)
                            {
                                objDataType.GetProperty("Name")?.SetValue(entry, PhoneItemId);
                                objDataType.GetProperty("DisplayName")?.SetValue(entry, "PocketPhone");
                                objDataType.GetProperty("Description")?.SetValue(entry, "A compact handheld device for checking villager friendship, weather forecasts, and farm stats.");
                                objDataType.GetProperty("Type")?.SetValue(entry, "Basic");
                                objDataType.GetProperty("Category")?.SetValue(entry, -999);
                                objDataType.GetProperty("Price")?.SetValue(entry, 0);
                                objDataType.GetProperty("Texture")?.SetValue(entry, PhoneTextureAsset);
                                objDataType.GetProperty("SpriteIndex")?.SetValue(entry, 0);
                                objDataType.GetProperty("CanBeGivenAsGift")?.SetValue(entry, false);
                                objDataType.GetProperty("CanBeTrashed")?.SetValue(entry, false);
                                objDataType.GetProperty("ExcludeFromShippingCollection")?.SetValue(entry, true);

                                dict[PhoneItemId] = entry;
                            }
                        }
                    }
                }, AssetEditPriority.Late);
            }
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            CalledToday.Clear();
            Helper.GameContent.InvalidateCache(PhoneTextureAsset);
            Helper.GameContent.InvalidateCache("Data/Objects");
            EnsurePlayerHasPhone();
        }

        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            CalledToday.Clear();
            EnsurePlayerHasPhone();
        }

        private void EnsurePlayerHasPhone()
        {
            if (!Context.IsWorldReady)
                return;

            string qualifiedId = $"(O){PhoneItemId}";

            if (!Game1.player.Items.ContainsId(qualifiedId))
            {
                Item phoneItem = ItemRegistry.Create(qualifiedId);
                if (Game1.player.addItemToInventoryBool(phoneItem))
                {
                    Game1.addHUDMessage(new HUDMessage("You received a PocketPhone!", HUDMessage.newQuest_type));
                }
            }
        }

        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.activeClickableMenu != null || Game1.eventUp)
                return;

            Item? heldItem = Game1.player.CurrentItem;
            if (heldItem == null || heldItem.ItemId != PhoneItemId)
                return;

            if (!e.Button.IsActionButton() && !e.Button.IsUseToolButton())
                return;

            // 1. Ignore taps on the toolbar or any on-screen HUD buttons so you can switch items freely
            Vector2 uiPos = e.Cursor.GetScaledScreenPixels();
            int uiX = (int)uiPos.X;
            int uiY = (int)uiPos.Y;

            foreach (IClickableMenu hudMenu in Game1.onScreenMenus)
            {
                if (hudMenu.isWithinBounds(uiX, uiY))
                    return;
            }

            // 2. On touch/mouse, only open the phone when tapping on your farmer (within 1.5 tiles)
            //    so tapping ground tiles to walk around doesn't force the menu open either!
            if (e.Button == SButton.MouseLeft || e.Button == SButton.MouseRight)
            {
                Vector2 worldTap = e.Cursor.AbsolutePixels;
                Vector2 playerCenter = Game1.player.GetBoundingBox().Center.ToVector2();
                if (Vector2.Distance(worldTap, playerCenter) > Game1.tileSize * 1.5f)
                    return;
            }

            Game1.playSound("smallSelect");
            Game1.activeClickableMenu = new PhoneMenu();
            Helper.Input.Suppress(e.Button);
        }
    }
}
