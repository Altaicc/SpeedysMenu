using EFT;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Aimbot: while you hold the aim key, turns you toward the bot nearest your crosshair ----------
    internal static class Aimbot
    {
        private static System.IntPtr locked;   // the bot we're following, until you let go of the key

        // Runs every frame
        internal static void Run(bool menuOpen)
        {
            var me = Me.Player;
            var camera = Camera.main;
            KeyCode key = Hotkeys.HoldToAim.Key.Value;

            if (!Plugin.Aimbot.Value || menuOpen || me == null || camera == null || key == KeyCode.None || !Input.GetKey(key))
            {
                locked = System.IntPtr.Zero;
                return;
            }

            if (!FindTarget(me, camera, out Vector3 target)) return;

            // How far off we are, as a left/right angle and an up/down angle
            Vector3 wanted = Quaternion.LookRotation(target - camera.transform.position).eulerAngles;
            Vector3 current = camera.transform.eulerAngles;
            float turn = Mathf.DeltaAngle(current.y, wanted.y);
            float tilt = Mathf.DeltaAngle(current.x, wanted.x);

            // Only move part of the way each frame. More smoothing = smaller part.
            // The maths keeps the speed the same at any frame rate
            float part = Mathf.Lerp(0.5f, 0.04f, Mathf.Clamp01(Plugin.AimSmooth.Value));
            part = 1f - Mathf.Pow(1f - part, Time.deltaTime * 60f);

            me.Rotate(new Vector2(turn * part, tilt * part), false);
        }

        // Keeps the bot we already have if it still counts, otherwise takes the one nearest the crosshair
        private static bool FindTarget(Player me, Camera camera, out Vector3 target)
        {
            target = default;
            float scaleX = (float)Screen.width / camera.pixelWidth;
            float scaleY = (float)Screen.height / camera.pixelHeight;
            var middle = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float best = float.MaxValue;
            var chosen = System.IntPtr.Zero;

            var players = RaidStartPatch.World.AllAlivePlayersList;
            for (int i = 0; i < players.Count; i++)
            {
                var bot = players[i];
                if (bot == null || bot.IsYourPlayer) continue;
                if (Plugin.AimIgnoreScavs.Value && bot.Side == EPlayerSide.Savage) continue;
                if (Vector3.Distance(me.Position, bot.Position) > Plugin.AimRange.Value) continue;
                if (!AimPoint(bot, out Vector3 point)) continue;
                if (!Esp.ToScreen(camera, point, scaleX, scaleY, out Vector2 at)) continue;   // behind you

                bool isLocked = bot.Pointer == locked;
                float off = Vector2.Distance(at, middle);
                // A new bot has to be inside the circle. The one we're following gets some slack
                if (off > Plugin.AimRadius.Value * (isLocked ? 2f : 1f)) continue;
                if (Plugin.AimVisibleOnly.Value && Blocked(camera.transform.position, point)) continue;

                if (isLocked) off = -1f;   // always wins
                if (off < best)
                {
                    best = off;
                    target = point;
                    chosen = bot.Pointer;
                }
            }

            locked = chosen;
            return chosen != System.IntPtr.Zero;
        }

        private static bool AimPoint(Player bot, out Vector3 point)
        {
            point = default;
            var skeleton = Esp.SkeletonOf(bot);
            var bone = skeleton[Plugin.AimHead.Value ? 0 : 2];   // head, or upper chest
            if (bone == null) return false;
            point = bone.position;
            if (Plugin.AimHead.Value) point += Vector3.up * 0.06f;   // the head bone sits at the bottom of the head
            return true;
        }

        // Is there a wall or the ground in the way?
        private static bool Blocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, LayersMaskController.HighPolyWithTerrainMask);

        // The circle showing where the aimbot looks for targets. Called from the menu's OnGUI
        internal static void Draw()
        {
            if (!Plugin.Aimbot.Value || !Plugin.AimCircle.Value || Event.current.type != EventType.Repaint) return;
            if (Me.Player == null) return;

            Color old = GUI.color;
            Color color = Colors.Highlight.Value;
            color.a = 0.6f;
            GUI.color = color;

            float radius = Plugin.AimRadius.Value;
            const int dots = 120;
            for (int i = 0; i < dots; i++)
            {
                float angle = i * Mathf.PI * 2f / dots;
                float x = Screen.width / 2f + Mathf.Cos(angle) * radius;
                float y = Screen.height / 2f + Mathf.Sin(angle) * radius;
                GUI.DrawTexture(new Rect(x - 1f, y - 1f, 2f, 2f), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }
    }
}
