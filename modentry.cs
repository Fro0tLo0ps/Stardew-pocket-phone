using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;

namespace PocketPhone
{
    public class ModEntry : Mod
    {
        public const string PhoneItemId = "Fro0tLo0ps.PocketPhone_Phone";
        public const string PhoneTextureAsset = "Mods/Fro0tLo0ps.PocketPhone/PhoneIcon";

        public override void Entry(IModHelper helper)
        {
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.Input.ButtonPressed += OnButtonPressed;
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            // Load the 16x16 phone sprite from assets/phone.png
            if (e.NameWithoutLocale.IsEquivalentTo(PhoneTextureAsset))
            {
                e.LoadFromModFile<Texture2D>("assets/phone.png", AssetLoadPriority.Medium);
            }

            // Register the PocketPhone as a custom object in Stardew 1.6
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, ObjectData>().Data;
                    data[PhoneItemId] = new ObjectData
                    {
                        Name = PhoneItemId,
                        DisplayName = "PocketPhone",
                        Description = "A compact handheld device for checking villager friendship, weather forecasts, and farm stats.",
                        Type = "Basic",
                        Category = -999,
                        Price = 0,
                        Texture = PhoneTextureAsset,
                        SpriteIndex = 0,
                        CanBeGivenAsGift = false,
                        CanBeTrashed = false,
                        ExcludeFromShippingCollection = true
                    };
                });
            }
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            string qualifiedId = $"(O){PhoneItemId}";

            // Automatically give the player a PocketPhone if they don't already own one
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

            // Check if the player is currently holding the PocketPhone in their active toolbar slot
            Item? heldItem = Game1.player.CurrentItem;
            if (heldItem == null || heldItem.ItemId != PhoneItemId)
                return;

            // Trigger on tap/use button (Android tap-to-use, right-click, or action button)
            if (e.Button.IsActionButton() || e.Button.IsUseToolButton())
            {
                Game1.playSound("smallSelect");
                Game1.activeClickableMenu = new PhoneMenu();
                Helper.Input.Suppress(e.Button);
            }
        }
    }
}
