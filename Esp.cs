using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace MyModMenu
{
    // ---------- ESP: draws boxes, skeletons and labels over bots, even through walls ----------
    internal static class Esp
    {
        private static GUIStyle labelStyle;

        // The bones we need, by the names the game gives them
        private static readonly string[] BoneNames =
        {
            "Base HumanHead",      "Base HumanNeck",      "Base HumanSpine3",   "Base HumanPelvis",   // 0-3
            "Base HumanLUpperarm", "Base HumanLForearm1", "Base HumanLPalm",                          // 4-6
            "Base HumanRUpperarm", "Base HumanRForearm1", "Base HumanRPalm",                          // 7-9
            "Base HumanLThigh1",   "Base HumanLCalf",     "Base HumanLFoot",                          // 10-12
            "Base HumanRThigh1",   "Base HumanRCalf",     "Base HumanRFoot"                           // 13-15
        };

        // Which bones get a line between them (numbers are positions in the list above)
        private static readonly int[] Links =
        {
            0,1,  1,2,  2,3,            // head and spine
            1,4,  4,5,  5,6,            // left arm
            1,7,  7,8,  8,9,            // right arm
            3,10, 10,11, 11,12,         // left leg
            3,13, 13,14, 14,15          // right leg
        };

        // Finding bones is slow, so we look once per bot and remember them
        private static readonly Dictionary<System.IntPtr, Transform[]> bones = new Dictionary<System.IntPtr, Transform[]>();
        private static System.IntPtr currentRaid;

        // Called from the menu's OnGUI
        internal static void Draw()
        {
            // "Repaint" is the moment Unity actually draws, so only do the work then
            if (!Plugin.ShowBots.Value || Event.current.type != EventType.Repaint) return;

            var me = Me.Player;
            var camera = Camera.main;
            if (me == null || camera == null) return;   // not in a raid

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.fontSize = 12;
                labelStyle.alignment = TextAnchor.LowerCenter;
                labelStyle.normal.textColor = Color.white;   // tinted by GUI.color below
            }

            // The game may render at a lower resolution than your screen, so scale to match
            float scaleX = (float)Screen.width / camera.pixelWidth;
            float scaleY = (float)Screen.height / camera.pixelHeight;

            var players = RaidStartPatch.World.AllAlivePlayersList;
            for (int i = 0; i < players.Count; i++)
            {
                var bot = players[i];
                if (bot == null || bot.IsYourPlayer) continue;
                if (Vector3.Distance(me.Position, bot.Position) > Plugin.EspRange.Value) continue;

                Transform[] skeleton = SkeletonOf(bot);

                // Use the real head position, so the box shrinks when a bot crouches
                Vector3 feetWorld = bot.Position;
                Vector3 topWorld = skeleton[0] != null
                    ? skeleton[0].position + Vector3.up * 0.2f
                    : feetWorld + Vector3.up * 1.8f;

                if (!ToScreen(camera, feetWorld, scaleX, scaleY, out Vector2 feet)) continue;
                if (!ToScreen(camera, topWorld, scaleX, scaleY, out Vector2 head)) continue;

                float height = Mathf.Abs(feet.y - head.y);
                float top = Mathf.Min(head.y, feet.y);
                float width = height * 0.5f;
                float middle = (head.x + feet.x) / 2f;

                Color color = ColorFor(bot);

                Color old = GUI.color;
                GUI.color = color;

                if (Plugin.ShowSkeleton.Value) DrawSkeleton(camera, skeleton, scaleX, scaleY);

                if (Plugin.ShowBoxes.Value)
                {
                    Line(middle - width / 2f, top, width, 1);
                    Line(middle - width / 2f, top + height, width, 1);
                    Line(middle - width / 2f, top, 1, height);
                    Line(middle + width / 2f, top, 1, height);
                }

                string label = "";
                if (Plugin.ShowNames.Value) label = bot.Profile.Nickname;
                if (Plugin.ShowDistance.Value)
                    label += " " + Mathf.RoundToInt(Vector3.Distance(me.Position, feetWorld)) + "m";

                if (label != "")
                    GUI.Label(new Rect(middle - 150, top - 22, 300, 20), label, labelStyle);

                GUI.color = old;
            }
        }

        internal static Transform[] SkeletonOf(EFT.Player bot)
        {
            // New raid? Forget the old bots
            if (currentRaid != RaidStartPatch.World.Pointer)
            {
                currentRaid = RaidStartPatch.World.Pointer;
                bones.Clear();
            }

            if (bones.TryGetValue(bot.Pointer, out Transform[] found)) return found;

            found = new Transform[BoneNames.Length];
            foreach (var part in bot.gameObject.GetComponentsInChildren<Transform>())
            {
                int index = System.Array.IndexOf(BoneNames, part.name);
                if (index >= 0) found[index] = part;
            }

            bones[bot.Pointer] = found;
            return found;
        }

        // Turns a spot in the world into a spot on your screen. False if it's behind you
        internal static bool ToScreen(Camera camera, Vector3 world, float scaleX, float scaleY, out Vector2 screen)
        {
            Vector3 point = camera.WorldToScreenPoint(world);
            // Unity counts screen height from the bottom, the drawing code counts from the top
            screen = new Vector2(point.x * scaleX, Screen.height - point.y * scaleY);
            return point.z > 0f;
        }

        // Draws with the same method as the boxes, so both always line up
        private static void DrawSkeleton(Camera camera, Transform[] skeleton, float scaleX, float scaleY)
        {
            for (int i = 0; i < Links.Length; i += 2)
            {
                var from = skeleton[Links[i]];
                var to = skeleton[Links[i + 1]];
                if (from == null || to == null) continue;
                if (!ToScreen(camera, from.position, scaleX, scaleY, out Vector2 a)) continue;
                if (!ToScreen(camera, to.position, scaleX, scaleY, out Vector2 b)) continue;

                // A bone is a thin rectangle: move to its start, turn it to face its end, draw it
                float dx = b.x - a.x, dy = b.y - a.y;
                float length = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

                Matrix4x4 old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
                Line(0f, -0.75f, length, 1.5f);
                GUI.matrix = old;
            }
        }

        private static void Line(float x, float y, float width, float height) =>
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);

        private static Color ColorFor(EFT.Player bot)
        {
            string role = bot.Profile.Info.Settings.Role.ToString();
            if (role.StartsWith("boss") || role.StartsWith("follower")) return Colors.Boss.Value;
            return bot.Side == EPlayerSide.Savage ? Colors.Scav.Value : Colors.Pmc.Value;
        }
    }
}
