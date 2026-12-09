using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PocketPhone
{
    public class ModEntry : Mod
    {
        public const string PhoneItemId = "Fro0tLo0ps.PocketPhone_Phone";
        public const string PhoneTextureAsset = "Mods/Fro0tLo0ps.PocketPhone/PhoneIcon";

        // State fields used by your existing phonemenu.cs
        public static HashSet<string> CalledToday { get; } = new HashSet<string>();
        public static int ThemeIndex { get; set; } = 0;

        public override void Entry(IModHelper helper)
        {
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.Input.ButtonPressed += OnButtonPressed;
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            // Load the 16x16 phone sprite from assets/phone.png
            if (e.NameWithoutLocale.IsEquivalentTo(PhoneTextureAsset))
            {
                e.LoadFromModFile<Texture2D>("assets/phone.png", AssetLoadPriority.Medium);
            }

            // Register the PocketPhone in Data/Objects without needing StardewValley.GameData.dll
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
                });
            }
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            CalledToday.Clear();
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

            if (e.Button.IsActionButton() || e.Button.IsUseToolButton())
            {
                Game1.playSound("smallSelect");
                Game1.activeClickableMenu = new PhoneMenu();
                Helper.Input.Suppress(e.Button);
            }
        }
    }
}
