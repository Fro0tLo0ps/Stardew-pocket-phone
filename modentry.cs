using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PocketPhone
{
    public class ModEntry : Mod
    {
        private Rectangle PhoneIconBounds = new Rectangle(24, 180, 56, 84);
        public static HashSet<string> CalledToday = new();
        public static int ThemeIndex = 0; // 0 = Dark, 1 = Pink, 2 = Blue

        public override void Entry(IModHelper helper)
        {
            helper.Events.Display.RenderedHud += OnRenderedHud;
            helper.Events.Input.ButtonPressed += OnButtonPressed;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
        }

        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            CalledToday.Clear();
        }

        private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.activeClickableMenu != null || Game1.eventUp)
                return;

            SpriteBatch b = e.SpriteBatch;

            // Phone outer casing
            Color frameColor = ThemeIndex switch
            {
                1 => new Color(255, 140, 185),
                2 => new Color(70, 145, 230),
                _ => new Color(35, 38, 46)
            };
            Color screenColor = ThemeIndex switch
            {
                1 => new Color(255, 220, 235),
                2 => new Color(210, 235, 255),
                _ => new Color(65, 85, 115)
            };

            b.Draw(Game1.staminaRect, PhoneIconBounds, frameColor);
            Rectangle inner = new Rectangle(PhoneIconBounds.X + 5, PhoneIconBounds.Y + 8, PhoneIconBounds.Width - 10, PhoneIconBounds.Height - 18);
            b.Draw(Game1.staminaRect, inner, screenColor);

            // Mini app dots on HUD icon
            b.Draw(Game1.staminaRect, new Rectangle(inner.X + 8, inner.Y + 10, 10, 10), Color.Coral);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X + 26, inner.Y + 10, 10, 10), Color.LimeGreen);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X + 8, inner.Y + 28, 10, 10), Color.Gold);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X + 26, inner.Y + 28, 10, 10), Color.DeepSkyBlue);
        }

        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.activeClickableMenu != null || Game1.eventUp)
                return;

            if (e.Button == SButton.MouseLeft || e.Button == SButton.ControllerA)
            {
                Point cursor = Utility.Vector2ToPoint(e.Cursor.GetScaledScreenPixels());
                if (PhoneIconBounds.Contains(cursor))
                {
                    Game1.playSound("smallSelect");
                    Game1.activeClickableMenu = new PhoneMenu();
                    Helper.Input.Suppress(e.Button);
                }
            }
        }
    }
}
