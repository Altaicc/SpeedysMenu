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
        private const float Height = 480;

        private bool isOpen = false;                                  // is the menu showing?
        private Rect windowRect = new Rect(80, 80, Width, Height);    // x, y, width, height
        private GUI.WindowFunction drawWindow;
        private int currentTab = 0;                                   // 0 is the first tab

        // What the mouse was doing before we opened the menu
        private CursorLockMode oldLockState;
        private bool oldVisible;

        // The tabs, and the options listed under each one (same order)
        private readonly string[] tabs = { "PLAYER", "WEAPON", "AIM", "WORLD", "ESP", "SETTINGS" };
        private readonly string[][] options =
        {
            new[] { "Infinite Stamina", "God Mode", "No Weight Limit", "No Fall Damage", "Infinite Energy", "Infinite Hydration", "Fast Search" },
            new[] { "Infinite Ammo", "No Recoil", "No Sway", "No Malfunctions" },
            new[] { "Aimbot", "Aim Circle", "Visible Only", "Aim At Head", "Ignore Scavs" },
            new[] { "Freeze Raid Timer", "Open All Doors", "Open Aimed Door", "Night Vision", "Thermal Vision" },
            new string[0],   // ESP has pages, listed below
            new[] { "Show Mod Version", "UI Sounds" }
        };

        // ESP and SETTINGS are split into pages, picked with the buttons across the top
        private readonly string[] espPages = { "BOTS", "LOOT", "EXITS" };
        private readonly string[][] espOptions =
        {
            new[] { "Show Bots", "Skeleton", "Boxes", "Names", "Distance" },
            new[] { "Show Loot", "Containers", "Bodies" },
            new[] { "Extracts", "Exit List" }
        };
        private readonly string[] settingsPages = { "GENERAL", "KEYS", "COLORS", "PROFILES" };
        private int espPage, settingsPage;

        // What the mouse is over, so the hover sound plays once per button
        private float hovered, lastHovered;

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
            Vision.Run();
            Aimbot.Run(isOpen);
        }

        // Unity calls OnGUI over and over to draw things on screen
        public void OnGUI()
        {
            Esp.Draw();   // draws even when the menu is closed
            LootEsp.Draw();
            ExtractEsp.Draw();
            Aimbot.Draw();
            Notices.Draw();

            // Hotkeys, including the one that opens the menu
            Event e = Event.current;
            // The aim key can be a mouse button, which doesn't arrive as a key press
            if (isOpen && e.type == EventType.MouseDown && e.button > 0 && Hotkeys.Waiting == Hotkeys.HoldToAim)
            {
                Hotkeys.Press((KeyCode)((int)KeyCode.Mouse0 + e.button));
                e.Use();
            }
            if (e.type == EventType.KeyDown && !TypeWatchlist(e) && Hotkeys.Press(e.keyCode))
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
            return Click(x, y, w, h);
        }

        // An invisible button that makes whatever is drawn under it clickable
        private bool Click(float x, float y, float w, float h, bool sound = true)
        {
            var area = new Rect(x, y, w, h);
            if (Event.current.type == EventType.Repaint && area.Contains(Event.current.mousePosition))
                hovered = x * 1000f + y;

            bool clicked = GUI.Button(area, "", GUIStyle.none);
            if (clicked && sound) Sounds.Click();
            return clicked;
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
            if (Event.current.type == EventType.Repaint) hovered = 0;

            // Header
            GUI.Label(new Rect(Side, 12, 300, 22), "SPEEDY  //  CLASSIFIED LINK", headerStyle);
            if (Updater.Available)
                GUI.Label(new Rect(Width - Side - 260, 12, 260, 22), "UPDATE AVAILABLE (see SETTINGS)", headerRightStyle);
            Box(Side, 42, Width - Side * 2, 1, line);

            DrawTabs();
            Box(154, 56, 1, 370, line);

            GUI.Label(new Rect(Left, 56, 300, 28), tabs[currentTab], titleStyle);
            DrawOptions();

            // Footer
            Box(Side, 440, Width - Side * 2, 1, line);
            GUI.Label(new Rect(Side, 450, 300, 18), Hotkeys.Menu.Key.Value.ToString().ToUpper() + " TO CLOSE", smallStyle);
            string footer = Plugin.ShowVersion.Value ? "UNDER DEVELOPMENT   v" + Plugin.Version : "UNDER DEVELOPMENT";
            GUI.Label(new Rect(Width - Side - 300, 450, 300, 18), footer, smallRightStyle);

            if (Event.current.type == EventType.Repaint && hovered != lastHovered)
            {
                lastHovered = hovered;
                if (hovered != 0) Sounds.Hover();
            }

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
                if (Click(Side, y, 126, 30))
                {
                    currentTab = i;
                    Hotkeys.Waiting = null;
                    typing = false;
                }
            }
        }

        // ---------- The watchlist text box ----------
        private bool typing;

        // Returns true if the key press was used by the text box
        [HideFromIl2Cpp]
        private bool TypeWatchlist(Event e)
        {
            if (!typing || !isOpen) return false;
            if (e.keyCode == Hotkeys.Menu.Key.Value) { typing = false; return false; }

            string text = Plugin.LootWatchlist.Value;
            char c = e.character;

            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape) typing = false;
            else if (e.keyCode == KeyCode.Backspace && text.Length > 0) Plugin.LootWatchlist.Value = text.Substring(0, text.Length - 1);
            else if (c != '\0' && !char.IsControl(c) && c != '|' && text.Length < 120) Plugin.LootWatchlist.Value = text + c;

            e.Use();
            return true;
        }

        private void DrawWatchlist(float y)
        {
            GUI.Label(new Rect(Left, y, Inner, 18), "Watchlist: names to always show, separated by commas", smallStyle);

            Box(Left, y + 22, Inner, 26, line);
            Outline(Left, y + 22, Inner, 26, 1, typing ? accent : frame);

            string text = Plugin.LootWatchlist.Value;
            if (text.Length > 55) text = "..." + text.Substring(text.Length - 55);   // show the end
            string shown = typing ? text + "_" : text.Length == 0 ? "Click to type, for example: ledx, gpu" : text;
            GUI.Label(new Rect(Left + 8, y + 22, Inner - 16, 26), shown, typing || text.Length > 0 ? rowStyle : smallStyle);

            // Clicking the box starts typing; clicking anywhere else stops
            Event e = Event.current;
            if (e.type == EventType.MouseDown) typing = new Rect(Left, y + 22, Inner, 26).Contains(e.mousePosition);
            Hover(Left, y + 22, Inner, 26, "Matching items show in green at any price. Press Enter when done.");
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
                case "Show Loot": return "Labels valuable items through walls. Gold is 100k+, pink is 250k+.";
                case "Containers": return "Also shows containers holding something worth taking.";
                case "Bodies": return "Also shows bodies carrying something worth taking.";
                case "Extracts": return "Marks your exits in the world. Faded ones aren't ready yet.";
                case "Exit List": return "The panel in the top right with your exits, nearest first.";
                case "Fast Search": return "Containers and bodies reveal their items right away.";
                case "Open Aimed Door": return "Unlocks and opens the door in the middle of your view.";
                case "Night Vision": return "See in the dark without goggles.";
                case "Thermal Vision": return "Heat vision without goggles, so warm bodies stand out.";
                case "Aimbot": return "Hold the aim key to turn toward the bot nearest your crosshair.";
                case "Aim Circle": return "Shows the area the aimbot looks for bots in.";
                case "Visible Only": return "Skips bots behind walls or hills.";
                case "Aim At Head": return "On aims for the head, off aims for the chest.";
                case "Ignore Scavs": return "Never aims at Scavs. Handy when you play as one.";
                case "UI Sounds": return "Clicks and hover sounds for this menu and its hotkeys.";
                case "Show Mod Version": return "Shows the version number at the bottom of the menu.";
                default: return "";
            }
        }

        private void DrawOptions()
        {
            string tab = tabs[currentTab];
            string[] list = options[currentTab];
            float top = RowsTop;

            if (tab == "SETTINGS")
            {
                DrawPages(settingsPages, ref settingsPage);
                top = PageTop;
                if (settingsPage == 1) { DrawKeys(); return; }
                if (settingsPage == 2) { DrawColors(); return; }
                if (settingsPage == 3) { DrawProfiles(); return; }
            }
            else if (tab == "ESP")
            {
                DrawPages(espPages, ref espPage);
                top = PageTop;
                list = espOptions[espPage];
            }

            for (int i = 0; i < list.Length; i++)
            {
                float y = top + i * RowHeight;

                // "Open All Doors" is a one-time action, so it gets a button instead of a status
                if (list[i] == "Open All Doors" || list[i] == "Open Aimed Door")
                {
                    DrawButton(y, list[i], "OPEN");
                }
                else
                {
                    var setting = FindSetting(list[i]);
                    if (setting != null) DrawSwitch(y, list[i], setting);
                }
            }

            float below = top + list.Length * RowHeight + 14;   // for sliders under the switches

            if (tab == "AIM") DrawAimSliders(below + 2);

            if (tab == "ESP" && espPage == 0) DrawRange(below + 2);

            if (tab == "ESP" && espPage == 1)
            {
                DrawMinValue(below);
                DrawLootRange(below + 30);
                DrawWatchlist(below + 62);
            }

            if (tab == "SETTINGS")
            {
                DrawOpacity(below);
                DrawUpdates(below + 40);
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
            float moved = Slider(y, "Bot range", position, Mathf.RoundToInt(current) + "m");
            if (moved != position) Plugin.EspRange.Value = Mathf.Round((20f + moved * 480f) / 10f) * 10f;
        }

        private void DrawAimSliders(float y)
        {
            Hover(Left, y, Inner, 20, "How close to your crosshair a bot has to be.");
            AimSlider(y, "Circle", Plugin.AimRadius, 40f, 500f, 10f, "");
            Hover(Left, y + 30, Inner, 20, "Higher moves your aim more gently.");
            AimSlider(y + 30, "Smooth", Plugin.AimSmooth, 0f, 1f, 0.05f, "%");
            Hover(Left, y + 60, Inner, 20, "Bots farther away than this are skipped.");
            AimSlider(y + 60, "Range", Plugin.AimRange, 20f, 500f, 10f, "m");

            GUI.Label(new Rect(Left, y + 90, Inner, 20), "Hold " + Hotkeys.HoldToAim.Key.Value.ToString().ToUpper() + " to aim. Change it in SETTINGS > KEYS.", smallStyle);
        }

        [HideFromIl2Cpp]
        private void AimSlider(float y, string label, BepInEx.Configuration.ConfigEntry<float> setting, float low, float high, float step, string unit)
        {
            float current = setting.Value;
            float position = Mathf.Clamp01((current - low) / (high - low));
            string shown = unit == "%" ? Mathf.RoundToInt(current * 100) + "%" : Mathf.RoundToInt(current) + unit;
            float moved = Slider(y, label, position, shown);
            if (moved != position) setting.Value = Mathf.Round((low + moved * (high - low)) / step) * step;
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

        private const float PageTop = 128;        // first row under the page buttons
        private const float KeyRow = 34;

        [HideFromIl2Cpp]
        private void DrawPages(string[] pages, ref int page)
        {
            float w = (Inner - 4 * (pages.Length - 1)) / pages.Length;
            for (int i = 0; i < pages.Length; i++)
            {
                float x = Left + i * (w + 4);
                bool active = i == page;
                if (active) Box(x, 90, w, 26, accent);
                else Outline(x, 90, w, 26, 1, frame);
                GUI.Label(new Rect(x + 12, 90, w - 16, 26), pages[i], active ? activeTabStyle : tabStyle);

                if (Click(x, 90, w, 26))
                {
                    page = i;
                    Hotkeys.Waiting = null;
                    typing = false;
                }
            }
        }

        // The PROFILES page: three slots, each with SAVE and LOAD
        private void DrawProfiles()
        {
            for (int i = 0; i < Profiles.Count; i++)
            {
                float y = PageTop + i * RowHeight;
                bool empty = Profiles.IsEmpty(i);
                DrawRowBase(y, "Profile " + (i + 1), false);
                GUI.Label(new Rect(Left + 110, y, 100, RowHeight - 8), empty ? "EMPTY" : "SAVED", smallStyle);

                Hover(Left + Inner - 160, y + 4, 72, 24, "Saves your current features and ESP settings here. Replaces what was saved.");
                if (Button(Left + Inner - 160, y + 4, 72, 24, "SAVE")) Profiles.Save(i);

                Hover(Left + Inner - 72, y + 4, 72, 24, "Switches to the setup saved here.");
                if (Button(Left + Inner - 72, y + 4, 72, 24, "LOAD")) Profiles.Apply(i);
            }

            GUI.Label(new Rect(Left, PageTop + Profiles.Count * RowHeight + 8, Inner, 20), "Set keys to load profiles on the KEYS page.", smallStyle);
        }

        // The KEYS page: click a box, then press the key you want. Two columns
        private void DrawKeys()
        {
            const int perColumn = 8;
            float w = (Inner - 10) / 2;

            for (int i = 0; i < Hotkeys.All.Length; i++)
            {
                var binding = Hotkeys.All[i];
                float x = Left + (i / perColumn) * (w + 10);
                float y = PageTop + (i % perColumn) * KeyRow;
                bool waiting = Hotkeys.Waiting == binding;

                if (waiting) Box(x, y, 3, KeyRow - 8, accent);
                GUI.Label(new Rect(x + 8, y, 130, KeyRow - 8), binding.Name, rowStyle);
                Box(x, y + KeyRow - 4, w, 1, line);

                KeyCode key = binding.Key.Value;
                string shown = waiting ? "PRESS A KEY" : key == KeyCode.None ? "NOT SET" : key.ToString().ToUpper();
                GUI.Label(new Rect(x + w - 90, y, 86, KeyRow - 8), shown, waiting || key != KeyCode.None ? onStyle : smallRightStyle);

                Hover(x, y, w, KeyRow - 4, i == 0 ? "The key that opens and closes this menu." : "Click, then press the key for " + binding.Name + ".");
                if (Click(x, y, w, KeyRow - 4)) Hotkeys.Waiting = binding;
            }

            GUI.Label(new Rect(Left, PageTop + perColumn * KeyRow + 2, Inner, 20), "DELETE clears a key, ESC cancels.", smallStyle);
        }

        private void DrawUpdates(float y)
        {
            GUI.Label(new Rect(Left, y, 70, 32), "Updates", rowStyle);
            GUI.Label(new Rect(Left + 80, y, 260, 32), Updater.Status, smallStyle);
            if (Updater.Available && Button(Left + Inner - 72, y + 4, 72, 24, "UPDATE")) Updater.Install();
        }

        // The COLORS page: pick a preset, or pick a color and drag the sliders
        private void DrawColors()
        {
            // One button per preset, with a sample of its two main colors underneath
            float w = (Inner - 4 * (Colors.Presets.Length - 1)) / Colors.Presets.Length;
            for (int i = 0; i < Colors.Presets.Length; i++)
            {
                var preset = Colors.Presets[i];
                float x = Left + i * (w + 4);
                bool current = preset.IsInUse;
                Box(x, PageTop, w, 30, current ? line : background);
                Outline(x, PageTop, w, 30, 1, current ? accent : frame);
                GUI.Label(new Rect(x, PageTop, w, 22), preset.Name, smallStyle);
                Box(x + 6, PageTop + 23, (w - 12) / 2, 4, preset.Highlight);
                Box(x + w / 2, PageTop + 23, (w - 12) / 2, 4, preset.Background);
                Hover(x, PageTop, w, 30, "Switch the menu to the " + preset.Name + " colors.");
                if (Click(x, PageTop, w, 30)) preset.Apply();
            }

            // The colors, in two columns
            for (int i = 0; i < Colors.All.Length; i++)
            {
                float x = Left + (i / 4) * (Inner / 2);
                float y = PageTop + 46 + (i % 4) * 28;
                float w2 = Inner / 2 - 8;
                var entry = Colors.All[i];
                if (i == selectedColor) Box(x, y, w2, 26, line);

                GUI.Label(new Rect(x + 8, y, 140, 26), entry.Name, rowStyle);
                Box(x + w2 - 44, y + 5, 36, 16, frame);
                Box(x + w2 - 43, y + 6, 34, 14, entry.Value);   // preview of the color

                if (Click(x, y, w2, 26)) selectedColor = i;
            }

            var selected = Colors.All[selectedColor];
            Color color = selected.Value;
            color.r = Slider(PageTop + 168, "Red", color.r);
            color.g = Slider(PageTop + 194, "Green", color.g);
            color.b = Slider(PageTop + 220, "Blue", color.b);
            if (color != selected.Value) selected.Set(color);

            // Puts every color back to how it started
            if (Button(Left, PageTop + 256, 160, 24, "RESET ALL COLORS"))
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
            if (Button(Left + Inner - 72, y + 4, 72, 24, buttonText))
            {
                if (label == "Open All Doors") Doors.OpenAll();
                else AimedDoor.Open();
            }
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
            if (label == "UI Sounds") return Plugin.UiSounds;
            if (label == "Show Loot") return Plugin.ShowLoot;
            if (label == "Containers") return Plugin.LootContainers;
            if (label == "Bodies") return Plugin.LootBodies;
            if (label == "Extracts") return Plugin.ShowExits;
            if (label == "Exit List") return Plugin.ShowExitList;
            if (label == "Fast Search") return Plugin.FastSearch;
            if (label == "Aimbot") return Plugin.Aimbot;
            if (label == "Aim Circle") return Plugin.AimCircle;
            if (label == "Visible Only") return Plugin.AimVisibleOnly;
            if (label == "Aim At Head") return Plugin.AimHead;
            if (label == "Ignore Scavs") return Plugin.AimIgnoreScavs;
            if (label == "Night Vision") return Plugin.NightVision;
            if (label == "Thermal Vision") return Plugin.ThermalVision;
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
            if (Click(Left, y, Inner, RowHeight - 4, false))
            {
                setting.Value = !on;
                Sounds.Switch();   // after flipping, so turning sounds on is heard
            }
        }

        private void SetOpen(bool open)
        {
            isOpen = open;
            if (open) Sounds.Open(); else Sounds.Close();
            Hotkeys.Waiting = null;
            typing = false;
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
