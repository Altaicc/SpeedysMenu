using System;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Colors the player can change. They're saved between game launches ----------
    internal static class Colors
    {
        // One changeable color
        internal class Entry
        {
            internal string Name;
            internal Color Value;
            private Color original;
            private ConfigEntry<string> saved;   // stored as text like "FF6B00"

            internal Entry(ConfigFile config, string name, int r, int g, int b)
            {
                Name = name;
                original = new Color(r / 255f, g / 255f, b / 255f, 1f);
                saved = config.Bind("Colors", name, ToText(original), "Color as RRGGBB");
                Value = FromText(saved.Value, original);
                saved.SettingChanged += (sender, args) => Value = FromText(saved.Value, original);
            }

            internal void Set(Color color) => saved.Value = ToText(color);
            internal void Reset() => saved.Value = ToText(original);
        }

        // A ready-made set of menu colors. ESP colors are left alone
        internal class Preset
        {
            internal string Name;
            internal Color Highlight, Background, Text;

            internal Preset(string name, int highlight, int background, int text)
            {
                Name = name;
                Highlight = Hex(highlight); Background = Hex(background); Text = Hex(text);
            }

            private static Color Hex(int n) =>
                new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f);

            internal void Apply()
            {
                Colors.Highlight.Set(Highlight);
                Colors.Background.Set(Background);
                Colors.Text.Set(Text);
            }

            internal bool IsInUse => ToText(Colors.Highlight.Value) == ToText(Highlight)
                && ToText(Colors.Background.Value) == ToText(Background)
                && ToText(Colors.Text.Value) == ToText(Text);
        }

        // Add a line here to make another preset
        internal static readonly Preset[] Presets =
        {
            new Preset("AMBER",   0xFFB23F, 0x110B02, 0xF5E2BD),
            new Preset("SPEEDY",  0xFF6B00, 0x0C0054, 0xFFFFFF),
            new Preset("NIGHT",   0x5CE65C, 0x031005, 0xD6F5D6),
            new Preset("ARCTIC",  0x4FC3F7, 0x06121C, 0xE8F6FF),
            new Preset("CRIMSON", 0xE5383B, 0x140405, 0xF7E1E1),
        };

        internal static Entry Highlight, Background, Text, Scav, Pmc, Boss, Loot, Exit;
        internal static Entry[] All;   // the order they're listed in the menu

        internal static void Load(ConfigFile config)
        {
            Highlight  = new Entry(config, "Menu Highlight", 255, 178, 63);
            Background = new Entry(config, "Menu Background", 17, 11, 2);
            Text       = new Entry(config, "Menu Text", 245, 226, 189);
            Scav       = new Entry(config, "ESP Scavs", 255, 230, 50);
            Pmc        = new Entry(config, "ESP PMCs", 255, 64, 50);
            Boss       = new Entry(config, "ESP Bosses", 255, 77, 255);
            Loot       = new Entry(config, "ESP Loot", 80, 230, 255);
            Exit       = new Entry(config, "ESP Extracts", 90, 255, 130);
            All = new[] { Highlight, Background, Text, Scav, Pmc, Boss, Loot, Exit };

            // Switch to the amber look once, even if colors were already saved
            var switched = config.Bind("Menu", "Terminal Look Applied", false, "Leave this alone");
            if (!switched.Value)
            {
                Presets[0].Apply();
                switched.Value = true;
            }
        }

        private static string ToText(Color c) =>
            $"{Mathf.RoundToInt(c.r * 255):X2}{Mathf.RoundToInt(c.g * 255):X2}{Mathf.RoundToInt(c.b * 255):X2}";

        private static Color FromText(string text, Color fallback)
        {
            if (text == null || text.Length != 6 ||
                !int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int n))
                return fallback;
            return new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f);
        }
    }
}
