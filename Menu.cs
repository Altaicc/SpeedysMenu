using System;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace MyModMenu
{
    // A MonoBehaviour is a piece of code that Unity keeps running inside the game
    public class Menu : MonoBehaviour
    {
        // IL2CPP needs this line so the game can create our class
        public Menu(IntPtr pointer) : base(pointer) { }

        // Other files read this to know whether to block the game's controls
        internal static bool IsOpen;

        private const float Width = 640;
        private const float Height = 440;

        private bool isOpen = false;                                  // is the menu showing?
        private Rect windowRect = new Rect(80, 80, Width, Height);    // x, y, width, height
        private GUI.WindowFunction drawWindow;
        private int currentTab = 0;                                   // 0 is the first tab

        // What the mouse was doing before we opened the menu
        private CursorLockMode oldLockState;
        private bool oldVisible;

        // The tabs, and the options listed under each one (same order)
        private readonly string[] tabs = { "PLAYER", "WEAPON", "WORLD", "ESP", "LOOT", "COLORS", "KEYS", "SETTINGS" };
        private readonly string[][] options =
        {
            new[] { "Infinite Stamina", "God Mode", "No Weight Limit", "No Fall Damage", "Infinite Energy", "Infinite Hydration" },
            new[] { "Infinite Ammo", "No Recoil", "No Sway", "No Malfunctions" },
            new[] { "Freeze Raid Timer", "Open All Doors" },
            new[] { "Show Bots", "Skeleton", "Boxes", "Names", "Distance" },
            new[] { "Show Loot" },
            new string[0],   // COLORS draws its own rows
            new string[0],   // so does KEYS
            new[] { "Show Mod Version" }
        };

        // LateUpdate runs every frame, after the game's own updates
        public void LateUpdate()
        {
            // Keep the mouse free while the menu is open, in case the game locks it again
            if (isOpen) FreeMouse();

            StaminaFeature.Run();
            FallDamage.Run();
            Weight.Run();
            Survival.Run();
            SwayFeature.Run();
            RaidTimer.Run();
        }

        // Unity calls OnGUI over and over to draw things on screen
        public void OnGUI()
        {
            Esp.Draw();   // draws even when the menu is closed
            LootEsp.Draw();
            Notices.Draw();

            // Hotkeys, including the one that opens the menu
            Event e = Event.current;
            if (e.type == EventType.KeyDown && Hotkeys.Press(e.keyCode))
            {
                SetOpen(!isOpen);   // ! means "the opposite of"
            }

            // If the menu is closed, stop here
            if (!isOpen) return;

            // Set these up once, then reuse them
            if (drawWindow == null) drawWindow = (Action<int>)DrawWindow;
            if (titleStyle == null) CreateStyles();
            ApplyColors();

            // GUIStyle.none hides Unity's grey box so we can draw our own
            windowRect = GUI.Window(12345, windowRect, drawWindow, "", GUIStyle.none);
        }

        // ---------- Colors. Players change these on the COLORS tab ----------
        private Color background, accent, text, onAccent;
        private Color frame, line, dim;             // shades mixed from the background and highlight
        private int selectedColor;                      // which color the sliders are editing

        private GUIStyle titleStyle, headerStyle, headerRightStyle, rowStyle, smallStyle, smallRightStyle,
                         onStyle, tabStyle, activeTabStyle, buttonStyle, tipStyle;

        // What the mouse is resting on, for tooltips
        private string tip = "", lastTip = "";
        private float tipSince;

        // Works out the whole menu's look from the three colors the player picks
        private void ApplyColors()
        {
            background = Colors.Background.Value;
            accent = Colors.Highlight.Value;
            text = Colors.Text.Value;

            line  = Color.Lerp(background, accent, 0.14f);
            frame = Color.Lerp(background, accent, 0.35f);
            dim   = Color.Lerp(background, accent, 0.68f);

            // Text on top of the highlight: black or white, whichever is easier to read
            onAccent = Brightness(accent) > 0.45f ? Color.black : Color.white;

            Paint(titleStyle, text); Paint(rowStyle, text); Paint(tipStyle, text); Paint(tabStyle, dim);
            Paint(headerStyle, dim); Paint(headerRightStyle, dim); Paint(smallStyle, dim);
            Paint(smallRightStyle, dim); Paint(onStyle, accent);
            Paint(activeTabStyle, onAccent); Paint(buttonStyle, onAccent);
        }

        private static float Brightness(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        private static void Paint(GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            style.hover.textColor = color;
        }

        private void CreateStyles()
        {
            titleStyle       = MakeStyle(18, TextAnchor.MiddleLeft);
            headerStyle      = MakeStyle(12, TextAnchor.MiddleLeft);
            headerRightStyle = MakeStyle(12, TextAnchor.MiddleRight);
            rowStyle         = MakeStyle(14, TextAnchor.MiddleLeft);
            smallStyle       = MakeStyle(11, TextAnchor.MiddleLeft);
            smallRightStyle  = MakeStyle(11, TextAnchor.MiddleRight);
            onStyle          = MakeStyle(11, TextAnchor.MiddleRight);
            tabStyle         = MakeStyle(12, TextAnchor.MiddleLeft);
            activeTabStyle   = MakeStyle(12, TextAnchor.MiddleLeft);
            buttonStyle      = MakeStyle(11, TextAnchor.MiddleCenter);
            tipStyle         = MakeStyle(11, TextAnchor.MiddleLeft);
            tipStyle.wordWrap = true;
            activeTabStyle.fontStyle = FontStyle.Bold;
            buttonStyle.fontStyle = FontStyle.Bold;
        }

        private static GUIStyle MakeStyle(int size, TextAnchor anchor)
        {
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = size;
            style.alignment = anchor;
            return style;
        }

        // Draws a flat rectangle in any color
        private static void Box(float x, float y, float w, float h, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        // Just the edges of a rectangle
        private static void Outline(float x, float y, float w, float h, float thick, Color color)
        {
            Box(x, y, w, thick, color);
            Box(x, y + h - thick, w, thick, color);
            Box(x, y + thick, thick, h - thick * 2, color);
            Box(x + w - thick, y + thick, thick, h - thick * 2, color);
        }

        private static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        // A filled button. Returns true when it's clicked
        private bool Button(float x, float y, float w, float h, string label)
        {
            Box(x, y, w, h, accent);
            GUI.Label(new Rect(x, y, w, h), label, buttonStyle);
            return GUI.Button(new Rect(x, y, w, h), "", GUIStyle.none);
        }

        // ---------- The "terminal" look ----------
        private const float Side = 16;                        // window margin
        private const float Left = 172;                       // where the page starts (right of the tabs)
        private const float Inner = Width - Left - 24;        // page width
        private const float RowsTop = 96;                     // first option row
        private const float RowHeight = 40;

        // Everything inside the window goes here. Positions are relative to the window
        private void DrawWindow(int id)
        {
            // How see-through the background is (set on the SETTINGS tab). Text stays solid
            float opacity = Mathf.Clamp(Plugin.MenuOpacity.Value, 0.2f, 1f);
            Box(0, 0, Width, Height, Fade(background, opacity));
            Outline(0, 0, Width, Height, 1, frame);
            DrawCorners(0, 0, Width, Height);
            tip = "";   // filled in again by whatever the mouse is over

            // Header
            GUI.Label(new Rect(Side, 12, 300, 22), "SPEEDY  //  CLASSIFIED LINK", headerStyle);
            if (Updater.Available)
                GUI.Label(new Rect(Width - Side - 260, 12, 260, 22), "UPDATE AVAILABLE (see SETTINGS)", headerRightStyle);
            Box(Side, 42, Width - Side * 2, 1, line);

            DrawTabs();
            Box(154, 56, 1, 330, line);

            GUI.Label(new Rect(Left, 56, 300, 28), tabs[currentTab], titleStyle);
            DrawOptions();

            // Footer
            Box(Side, 400, Width - Side * 2, 1, line);
            GUI.Label(new Rect(Side, 410, 300, 18), Hotkeys.Menu.Key.Value.ToString().ToUpper() + " TO CLOSE", smallStyle);
            string footer = Plugin.ShowVersion.Value ? "UNDER DEVELOPMENT   v" + Plugin.Version : "UNDER DEVELOPMENT";
            GUI.Label(new Rect(Width - Side - 300, 410, 300, 18), footer, smallRightStyle);

            DrawTooltip();   // last, so it sits on top of everything

            // Lets you drag the window by its header
            GUI.DragWindow(new Rect(0, 0, Width, 42));
        }

        // The list of tabs down the left side
        private void DrawTabs()
        {
            // "for" repeats the code once for each tab
            for (int i = 0; i < tabs.Length; i++)
            {
                float y = 56 + i * 36;
                bool active = i == currentTab;
                if (active) Box(Side, y, 126, 30, accent);
                GUI.Label(new Rect(Side + 12, y, 110, 30), tabs[i], active ? activeTabStyle : tabStyle);

                // An invisible button on top makes the tab clickable
                if (GUI.Button(new Rect(Side, y, 126, 30), "", GUIStyle.none))
                {
                    currentTab = i;
                    Hotkeys.Waiting = null;
                }
            }
        }

        // ---------- Tooltips ----------
        // Remembers the text if the mouse is inside this area
        private void Hover(float x, float y, float w, float h, string text)
        {
            if (new Rect(x, y, w, h).Contains(Event.current.mousePosition)) tip = text;
        }

        private void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint) return;

            // Wait a moment before showing, so tips don't flash as you move around
            if (tip != lastTip) { lastTip = tip; tipSince = Time.unscaledTime; }
            if (tip == "" || Time.unscaledTime - tipSince < 0.35f) return;

            const float w = 260, h = 56;
            Vector2 mouse = Event.current.mousePosition;
            float x = Mathf.Min(mouse.x + 14, Width - w - 8);
            float y = mouse.y + 20;
            if (y + h > Height - 8) y = mouse.y - h - 8;   // no room below, so go above

            Box(x, y, w, h, background);
            Outline(x, y, w, h, 1, accent);
            GUI.Label(new Rect(x + 10, y + 4, w - 20, h - 8), tip, tipStyle);
        }

        // What each option does. Add a line here when you add a feature
        private static string Describe(string label)
        {
            switch (label)
            {
                case "Infinite Stamina": return "Your leg and arm stamina stay full.";
                case "God Mode": return "You take no damage, lose no limbs and can't die.";
                case "No Weight Limit": return "Your gear counts as weightless, so you never get overweight.";
                case "No Fall Damage": return "Drop from any height without getting hurt.";
                case "Infinite Energy": return "Your energy bar stays topped up.";
                case "Infinite Hydration": return "Your water bar stays topped up.";
                case "Infinite Ammo": return "Every shot puts a new round back into your gun.";
                case "No Recoil": return "Your gun doesn't kick when you fire.";
                case "No Sway": return "Your aim stays still, with no breathing movement or drift.";
                case "No Malfunctions": return "Your gun never jams or misfires.";
                case "Freeze Raid Timer": return "Adds time as the clock runs, so the time left stays the same.";
                case "Open All Doors": return "Unlocks and opens doors across the map, one time. Use it in a raid.";
                case "Show Bots": return "Turns on bot ESP, so you can see bots through walls.";
                case "Skeleton": return "Draws each bot's bones, so you can see how it's posed.";
                case "Boxes": return "Draws a box around each bot.";
                case "Names": return "Shows each bot's name above it.";
                case "Distance": return "Shows how far away each bot is.";
                case "Show Loot": return "Labels valuable loose items through walls.";
                case "Show Mod Version": return "Shows the version number at the bottom of the menu.";
                default: return "";
            }
        }

        private void DrawOptions()
        {
            if (tabs[currentTab] == "COLORS")
            {
                DrawColors();
                return;
            }

            if (tabs[currentTab] == "KEYS")
            {
                DrawKeys();
                return;
            }

            string[] list = options[currentTab];

            for (int i = 0; i < list.Length; i++)
            {
                float y = RowsTop + i * RowHeight;

                // "Open All Doors" is a one-time action, so it gets a button instead of a status
                if (list[i] == "Open All Doors")
                {
                    DrawButton(y, list[i], "OPEN");
                }
                else
                {
                    var setting = FindSetting(list[i]);
                    if (setting != null) DrawSwitch(y, list[i], setting);
                }
            }

            if (tabs[currentTab] == "ESP") DrawRange(RowsTop + list.Length * RowHeight + 16);

            if (tabs[currentTab] == "LOOT")
            {
                float y = RowsTop + list.Length * RowHeight + 14;
                DrawMinValue(y);
                DrawLootRange(y + 36);
                GUI.Label(new Rect(Left, y + 76, Inner, 20), "Loose items only. Values are base prices in roubles.", smallStyle);
            }

            if (tabs[currentTab] == "SETTINGS")
            {
                float y = RowsTop + list.Length * RowHeight + 14;
                DrawOpacity(y);
                DrawUpdates(y + 40);
            }
        }

        private void DrawCorners(float x, float y, float w, float h)
        {
            const float s = 12, t = 2;
            Box(x, y, s, t, accent);               Box(x, y, t, s, accent);
            Box(x + w - s, y, s, t, accent);       Box(x + w - t, y, t, s, accent);
            Box(x, y + h - t, s, t, accent);       Box(x, y + h - s, t, s, accent);
            Box(x + w - s, y + h - t, s, t, accent);   Box(x + w - t, y + h - s, t, s, accent);
        }

        // The parts every row shares: highlight, name and divider
        private void DrawRowBase(float y, string label, bool lit)
        {
            if (lit) Box(Left, y, 3, RowHeight - 8, accent);
            GUI.Label(new Rect(Left + 14, y, 260, RowHeight - 8), label, rowStyle);
            Box(Left, y + RowHeight - 4, Inner, 1, line);
        }

        private void DrawOpacity(float y)
        {
            float current = Mathf.Clamp(Plugin.MenuOpacity.Value, 0.2f, 1f);
            float position = (current - 0.2f) / 0.8f;
            float moved = Slider(y, "Opacity", position, Mathf.RoundToInt(current * 100) + "%");
            Hover(Left, y, Inner, 20, "How solid the menu background is. Text stays solid.");
            if (moved != position) Plugin.MenuOpacity.Value = 0.2f + moved * 0.8f;
        }

        // Slider for how far away bots are still shown, from 20m to 500m in steps of 10
        private void DrawRange(float y)
        {
            float current = Plugin.EspRange.Value;
            float position = Mathf.Clamp01((current - 20f) / 480f);
            Hover(Left, y, Inner, 20, "Bots farther away than this are hidden.");
            float moved = Slider(y, "Range", position, Mathf.RoundToInt(current) + "m");
            if (moved != position) Plugin.EspRange.Value = Mathf.Round((20f + moved * 480f) / 10f) * 10f;
        }

        // Squared, so the low prices get more room on the slider. 0 to 500k
        private void DrawMinValue(float y)
        {
            int current = Plugin.LootMinValue.Value;
            float position = Mathf.Sqrt(Mathf.Clamp01(current / 500000f));
            Hover(Left, y, Inner, 20, "Items worth less than this are hidden.");
            float moved = Slider(y, "Min value", position, (current / 1000) + "k");
            if (moved != position) Plugin.LootMinValue.Value = Mathf.RoundToInt(moved * moved * 500f) * 1000;
        }

        private void DrawLootRange(float y)
        {
            float current = Plugin.LootRange.Value;
            float position = Mathf.Clamp01((current - 10f) / 490f);
            Hover(Left, y, Inner, 20, "Items farther away than this are hidden.");
            float moved = Slider(y, "Range", position, Mathf.RoundToInt(current) + "m");
            if (moved != position) Plugin.LootRange.Value = Mathf.Round((10f + moved * 490f) / 10f) * 10f;
        }

        // The KEYS tab: click a row, then press the key you want
        private void DrawKeys()
        {
            GUI.Label(new Rect(Left, RowsTop + Hotkeys.All.Length * RowHeight + 8, Inner, 20), "Click a row, then press a key.  DELETE clears it, ESC cancels.", smallStyle);

            for (int i = 0; i < Hotkeys.All.Length; i++)
            {
                var binding = Hotkeys.All[i];
                float y = RowsTop + i * RowHeight;
                bool waiting = Hotkeys.Waiting == binding;
                DrawRowBase(y, binding.Name, waiting);
                Hover(Left, y, Inner, RowHeight - 4, i == 0 ? "The key that opens and closes this menu." : "A key that switches " + binding.Name + " on and off.");

                KeyCode key = binding.Key.Value;
                string shown = waiting ? "PRESS A KEY..." : key == KeyCode.None ? "NOT SET" : key.ToString().ToUpper();
                GUI.Label(new Rect(Left + Inner - 162, y, 150, RowHeight - 8), shown, waiting || key != KeyCode.None ? onStyle : smallRightStyle);

                if (GUI.Button(new Rect(Left, y, Inner, RowHeight - 4), "", GUIStyle.none)) Hotkeys.Waiting = binding;
            }
        }

        private void DrawUpdates(float y)
        {
            GUI.Label(new Rect(Left, y, 70, 32), "Updates", rowStyle);
            GUI.Label(new Rect(Left + 80, y, 260, 32), Updater.Status, smallStyle);
            if (Updater.Available && Button(Left + Inner - 72, y + 4, 72, 24, "UPDATE")) Updater.Install();
        }

        // The COLORS tab: pick a preset, or pick a color and drag the sliders
        private void DrawColors()
        {
            // One button per preset, with a sample of its two main colors underneath
            float w = (Inner - 4 * (Colors.Presets.Length - 1)) / Colors.Presets.Length;
            for (int i = 0; i < Colors.Presets.Length; i++)
            {
                var preset = Colors.Presets[i];
                float x = Left + i * (w + 4);
                bool current = preset.IsInUse;
                Box(x, 96, w, 30, current ? line : background);
                Outline(x, 96, w, 30, 1, current ? accent : frame);
                GUI.Label(new Rect(x, 96, w, 22), preset.Name, smallStyle);
                Box(x + 6, 119, (w - 12) / 2, 4, preset.Highlight);
                Box(x + w / 2, 119, (w - 12) / 2, 4, preset.Background);
                Hover(x, 96, w, 30, "Switch the menu to the " + preset.Name + " colors.");
                if (GUI.Button(new Rect(x, 96, w, 30), "", GUIStyle.none)) preset.Apply();
            }

            // The colors, in two columns
            for (int i = 0; i < Colors.All.Length; i++)
            {
                float x = Left + (i / 4) * (Inner / 2);
                float y = 142 + (i % 4) * 28;
                float w2 = Inner / 2 - 8;
                var entry = Colors.All[i];
                if (i == selectedColor) Box(x, y, w2, 26, line);

                GUI.Label(new Rect(x + 8, y, 140, 26), entry.Name, rowStyle);
                Box(x + w2 - 44, y + 5, 36, 16, frame);
                Box(x + w2 - 43, y + 6, 34, 14, entry.Value);   // preview of the color

                if (GUI.Button(new Rect(x, y, w2, 26), "", GUIStyle.none)) selectedColor = i;
            }

            var selected = Colors.All[selectedColor];
            Color color = selected.Value;
            color.r = Slider(264, "Red", color.r);
            color.g = Slider(290, "Green", color.g);
            color.b = Slider(316, "Blue", color.b);
            if (color != selected.Value) selected.Set(color);

            // Puts every color back to how it started
            if (Button(Left, 356, 160, 24, "RESET ALL COLORS"))
            {
                foreach (var entry in Colors.All) entry.Reset();
            }
        }

        // A slider we draw ourselves. Takes a value from 0 to 1 and returns the new one
        private float Slider(float y, string label, float value, string shown = null)
        {
            const float x = Left + 70, width = Inner - 118;
            GUI.Label(new Rect(Left, y, 55, 20), label, smallStyle);
            Box(x, y + 7, width, 6, frame);
            Box(x, y + 7, width * value, 6, accent);
            Box(x + width * value - 3, y + 2, 6, 16, text);   // the handle
            GUI.Label(new Rect(x + width + 8, y, 40, 20), shown ?? Mathf.RoundToInt(value * 255).ToString(), smallStyle);

            // Clicking or dragging on the bar moves the slider
            Event e = Event.current;
            bool pressing = (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0;
            if (pressing && new Rect(x - 6, y, width + 12, 20).Contains(e.mousePosition))
            {
                value = Mathf.Clamp01((e.mousePosition.x - x) / width);
                e.Use();
            }
            return value;
        }

        // A row with a button that does something once
        [HideFromIl2Cpp]
        private void DrawButton(float y, string label, string buttonText)
        {
            DrawRowBase(y, label, false);
            Hover(Left, y, Inner, RowHeight - 4, Describe(label));
            if (Button(Left + Inner - 72, y + 4, 72, 24, buttonText)) Doors.OpenAll();
        }

        // Which setting belongs to which row? null means it isn't built yet
        [HideFromIl2Cpp]
        private BepInEx.Configuration.ConfigEntry<bool> FindSetting(string label)
        {
            if (label == "Infinite Stamina") return Plugin.InfiniteStamina;
            if (label == "God Mode") return Plugin.GodMode;
            if (label == "No Weight Limit") return Plugin.NoWeight;
            if (label == "No Fall Damage") return Plugin.NoFallDamage;
            if (label == "Infinite Energy") return Plugin.InfiniteEnergy;
            if (label == "Infinite Hydration") return Plugin.InfiniteHydration;
            if (label == "Infinite Ammo") return Plugin.InfiniteAmmo;
            if (label == "No Recoil") return Plugin.NoRecoil;
            if (label == "No Sway") return Plugin.NoSway;
            if (label == "No Malfunctions") return Plugin.NoMalfunctions;
            if (label == "Freeze Raid Timer") return Plugin.FreezeTimer;
            if (label == "Show Mod Version") return Plugin.ShowVersion;
            if (label == "Show Loot") return Plugin.ShowLoot;
            if (label == "Show Bots") return Plugin.ShowBots;
            if (label == "Boxes") return Plugin.ShowBoxes;
            if (label == "Names") return Plugin.ShowNames;
            if (label == "Distance") return Plugin.ShowDistance;
            if (label == "Skeleton") return Plugin.ShowSkeleton;
            return null;
        }

        // One feature row. Reuse this for every new feature.
        // [HideFromIl2Cpp] means only our C# code needs to see this function
        [HideFromIl2Cpp]
        private void DrawSwitch(float y, string label, BepInEx.Configuration.ConfigEntry<bool> setting)
        {
            bool on = setting.Value;
            DrawRowBase(y, label, on);

            // A small on/off switch: the block slides right when the feature is on
            float x = Left + Inner - 40;
            Box(x, y + 7, 40, 18, on ? accent : line);
            Box(on ? x + 24 : x + 2, y + 9, 14, 14, on ? onAccent : dim);

            Hover(Left, y, Inner, RowHeight - 4, Describe(label));

            // Clicking anywhere on the row flips the switch
            if (GUI.Button(new Rect(Left, y, Inner, RowHeight - 4), "", GUIStyle.none)) setting.Value = !on;
        }

        private void SetOpen(bool open)
        {
            isOpen = open;
            Hotkeys.Waiting = null;
            IsOpen = open;

            if (open)
            {
                // Remember how the mouse was, then free it
                oldLockState = Cursor.lockState;
                oldVisible = Cursor.visible;
                FreeMouse();
            }
            else
            {
                // Put the mouse back the way it was
                Cursor.lockState = oldLockState;
                Cursor.visible = oldVisible;
            }
        }

        private void FreeMouse()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
