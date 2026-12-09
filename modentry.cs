using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace PocketPhone
{
    public class ModEntry : Mod
    {
        public const string PhoneItemId = "Fro0tLo0ps.PocketPhone_Phone";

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
            string fullPath = Path.Combine(Helper.DirectoryPath, "assets", "phone.png");
            Monitor.Log($"Checking phone sprite at: {fullPath} (Exists: {File.Exists(fullPath)})", LogLevel.Info);

            Helper.GameContent.InvalidateCache("Data/Objects");
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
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
                                // SMAPI's native internal asset path for assets/phone.png
                                string internalTextureName = Helper.ModContent.GetInternalAssetName("assets/phone.png").BaseName;

                                SetMember(objDataType, entry, "Name", PhoneItemId);
                                SetMember(objDataType, entry, "DisplayName", "PocketPhone");
                                SetMember(objDataType, entry, "Description", "A compact handheld device for checking villager friendship, weather forecasts, and farm stats.");
                                SetMember(objDataType, entry, "Type", "Basic");
                                SetMember(objDataType, entry, "Category", -999);
                                SetMember(objDataType, entry, "Price", 0);
                                SetMember(objDataType, entry, "Texture", internalTextureName);
                                SetMember(objDataType, entry, "SpriteIndex", 0);
                                SetMember(objDataType, entry, "CanBeGivenAsGift", false);
                                SetMember(objDataType, entry, "CanBeTrashed", false);
                                SetMember(objDataType, entry, "ExcludeFromShippingCollection", true);

                                dict[PhoneItemId] = entry;
                                Monitor.Log($"Registered PocketPhone with Texture='{internalTextureName}'", LogLevel.Info);
                            }
                        }
                    }
                }, AssetEditPriority.Late);
            }
        }

        private static void SetMember(Type type, object target, string memberName, object value)
        {
            PropertyInfo? prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, value);
                return;
            }

            FieldInfo? field = type.GetField(memberName, BindingFlags.Public | BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            CalledToday.Clear();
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

            Vector2 uiPos = e.Cursor.GetScaledScreenPixels();
            int uiX = (int)uiPos.X;
            int uiY = (int)uiPos.Y;

            foreach (IClickableMenu hudMenu in Game1.onScreenMenus)
            {
                if (hudMenu.isWithinBounds(uiX, uiY))
                    return;
            }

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
