using System.Collections.Generic;
using EFT;
using EFT.Interactive;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Extraction ESP: shows your exits, how far they are and whether they're open ----------
    internal static class ExtractEsp
    {
        private class Exit
        {
            internal Vector3 Position;
            internal string Text;
            internal string Name;
            internal string Tag;      // short status shown in the list
            internal bool Ready;
        }

        private static readonly List<Exit> exits = new List<Exit>();
        private static float nextSearch;
        private static GUIStyle style, title, small, right;

        internal static void Draw()
        {
            bool markers = Plugin.ShowExits.Value, list = Plugin.ShowExitList.Value;
            if ((!markers && !list) || Event.current.type != EventType.Repaint) return;

            var me = Me.Player;
            var camera = Camera.main;
            if (me == null || camera == null) { exits.Clear(); return; }   // not in a raid

            // Exits can open and close, so check again every second
            if (Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                Search(me);
            }

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = 12;
                style.alignment = TextAnchor.MiddleLeft;
                style.richText = true;                  // lets <b> make words bold
                style.normal.textColor = Color.white;   // tinted by GUI.color below

                title = new GUIStyle(style) { fontStyle = FontStyle.Bold, fontSize = 13 };
                small = new GUIStyle(style) { fontSize = 10, clipping = TextClipping.Clip };
                right = new GUIStyle(style) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
                style.clipping = TextClipping.Clip;
            }

            float scaleX = (float)Screen.width / camera.pixelWidth;
            float scaleY = (float)Screen.height / camera.pixelHeight;

            Color old = GUI.color;
            if (list) DrawList(me);
            foreach (var exit in exits)
            {
                if (!markers) break;
                if (!Esp.ToScreen(camera, exit.Position, scaleX, scaleY, out Vector2 at)) continue;
                Color color = Colors.Exit.Value;
                if (!exit.Ready) color.a = 0.55f;   // faded until it can be used
                GUI.color = color;
                GUI.DrawTexture(new Rect(at.x - 3, at.y - 3, 6, 6), Texture2D.whiteTexture);
                int meters = Mathf.RoundToInt(Vector3.Distance(me.Position, exit.Position));
                GUI.Label(new Rect(at.x + 8, at.y - 10, 420, 20), exit.Text + "  " + meters + "m", style);
            }
            GUI.color = old;
        }

        // A panel in the top right corner, in the same style as the menu. Nearest exit first
        private static void DrawList(Player me)
        {
            const float w = 300, head = 34, row = 24;
            float h = head + Mathf.Max(exits.Count, 1) * row + 8;
            float x = Screen.width - w - 20, y = Screen.height * 0.16f;

            Color accent = Colors.Highlight.Value, text = Colors.Text.Value, back = Colors.Background.Value;
            back.a = Mathf.Clamp(Plugin.MenuOpacity.Value, 0.2f, 1f);   // same see-through setting as the menu

            Fill(x, y, w, h, back);
            Color frame = new Color(accent.r, accent.g, accent.b, 0.35f);
            Fill(x, y, w, 1, frame); Fill(x, y + h - 1, w, 1, frame);
            Fill(x, y, 1, h, frame); Fill(x + w - 1, y, 1, h, frame);
            Corners(x, y, w, h, accent);

            Write(new Rect(x + 12, y + 6, 200, 22), "EXTRACTS", title, accent);
            Fill(x + 12, y + head - 4, w - 24, 1, frame);

            float top = y + head;
            if (exits.Count == 0) Write(new Rect(x + 12, top, w - 24, row), "NO EXITS FOUND", style, text);

            exits.Sort((a, b) => Vector3.Distance(me.Position, a.Position).CompareTo(Vector3.Distance(me.Position, b.Position)));

            foreach (var exit in exits)
            {
                float fade = exit.Ready ? 1f : 0.55f;
                Color mark = Colors.Exit.Value;
                mark.a = fade;
                Fill(x + 12, top + row / 2 - 3, 6, 6, mark);

                Color name = new Color(text.r, text.g, text.b, fade);
                Write(new Rect(x + 26, top, 150, row), exit.Name, style, name);
                Write(new Rect(x + 180, top, 62, row), exit.Tag, small, new Color(accent.r, accent.g, accent.b, 0.7f));
                int meters = Mathf.RoundToInt(Vector3.Distance(me.Position, exit.Position));
                Write(new Rect(x + w - 62, top, 50, row), meters + "m", right, accent);
                top += row;
            }
        }

        private static void Corners(float x, float y, float w, float h, Color color)
        {
            const float s = 12, t = 2;
            Fill(x, y, s, t, color);                  Fill(x, y, t, s, color);
            Fill(x + w - s, y, s, t, color);          Fill(x + w - t, y, t, s, color);
            Fill(x, y + h - t, s, t, color);          Fill(x, y + h - s, t, s, color);
            Fill(x + w - s, y + h - t, s, t, color);  Fill(x + w - t, y + h - s, t, s, color);
        }

        private static void Fill(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        private static void Write(Rect where, string what, GUIStyle look, Color color)
        {
            GUI.color = color;
            GUI.Label(where, what, look);
        }

        private static void Search(Player me)
        {
            exits.Clear();

            var controller = RaidStartPatch.World.ExfiltrationController;
            if (controller == null) { Report("the game has no exit controller yet"); return; }

            // Scavs and PMCs have separate lists of exits
            var all = new List<ExfiltrationPoint>();
            var mine = new List<ExfiltrationPoint>();
            if (me.Side == EPlayerSide.Savage)
            {
                foreach (var point in controller.ScavExfiltrationPoints)
                {
                    all.Add(point);
                    if (point.InfiltrationMatch(me)) mine.Add(point);
                }
            }
            else
            {
                foreach (var point in controller.ExfiltrationPoints)
                {
                    all.Add(point);
                    if (point.InfiltrationMatch(me)) mine.Add(point);
                }
            }

            // If the game can't tell which are yours, showing them all beats showing none
            var shown = mine.Count > 0 ? mine : all;
            string statuses = "";

            foreach (var point in shown)
            {
                if (point == null) continue;

                var status = point.Status;
                statuses += " " + point.Settings.Name + "=" + status;
                if (status == EExfiltrationStatus.NotPresent) continue;

                string note = status == EExfiltrationStatus.UncompleteRequirements ? "  (has requirements)"
                    : status == EExfiltrationStatus.AwaitsManualActivation ? "  (needs activating)"
                    : status == EExfiltrationStatus.Pending ? "  (waiting)"
                    : status == EExfiltrationStatus.Hidden ? "  (hidden)"
                    : "";

                string tag = status == EExfiltrationStatus.UncompleteRequirements ? "REQUIRED"
                    : status == EExfiltrationStatus.AwaitsManualActivation ? "ACTIVATE"
                    : status == EExfiltrationStatus.Pending ? "WAITING"
                    : status == EExfiltrationStatus.Hidden ? "HIDDEN"
                    : "";
                string shownName = point.Settings.Name.Localized(EStringCase.None);

                exits.Add(new Exit
                {
                    Name = shownName,
                    Tag = tag,
                    Position = point.transform.position,
                    Text = "<b>" + shownName + "</b>" + note,
                    Ready = note == ""
                });
            }

            Report("map has " + all.Count + ", yours " + mine.Count + ", showing " + exits.Count + ":" + statuses);
        }

        // Writes to the log once per raid, to help if something looks wrong
        private static System.IntPtr reported;

        private static void Report(string message)
        {
            if (reported == RaidStartPatch.World.Pointer) return;
            reported = RaidStartPatch.World.Pointer;
            Plugin.Logger.LogInfo("Exits: " + message);
        }
    }
}
