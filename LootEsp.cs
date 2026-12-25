using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Loot ESP: labels valuable items lying around, even through walls ----------
    internal static class LootEsp
    {
        private class Spot
        {
            internal Vector3 Position;
            internal string Text;   // name and value
        }

        private static readonly List<Spot> spots = new List<Spot>();
        private static float nextSearch;
        private static GUIStyle style;

        internal static void Draw()
        {
            if (!Plugin.ShowLoot.Value || Event.current.type != EventType.Repaint) return;

            var me = Me.Player;
            var camera = Camera.main;
            if (me == null || camera == null) { spots.Clear(); return; }   // not in a raid

            // A map can hold thousands of items, so only search once a second
            if (Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                Search(me.Position);
            }

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = 11;
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = Color.white;   // tinted by GUI.color below
            }

            float scaleX = (float)Screen.width / camera.pixelWidth;
            float scaleY = (float)Screen.height / camera.pixelHeight;

            Color old = GUI.color;
            GUI.color = Colors.Loot.Value;
            foreach (var spot in spots)
            {
                if (!Esp.ToScreen(camera, spot.Position, scaleX, scaleY, out Vector2 at)) continue;
                GUI.DrawTexture(new Rect(at.x - 2, at.y - 2, 4, 4), Texture2D.whiteTexture);
                int meters = Mathf.RoundToInt(Vector3.Distance(me.Position, spot.Position));
                GUI.Label(new Rect(at.x + 6, at.y - 10, 300, 20), spot.Text + "  " + meters + "m", style);
            }
            GUI.color = old;
        }

        // Makes the list of items that are close enough and valuable enough
        private static void Search(Vector3 from)
        {
            spots.Clear();
            var loot = RaidStartPatch.World.LootItems;
            for (int i = 0; i < loot.Count; i++)
            {
                var thing = loot.GetByIndex(i);
                if (thing == null || thing.Item == null) continue;

                Vector3 position = thing.transform.position;
                if (Vector3.Distance(from, position) > Plugin.LootRange.Value) continue;

                // The game's base price in roubles (not the flea market price)
                var item = thing.Item;
                long value = (long)item.Template.CreditsPrice * item.StackObjectsCount;
                if (value < Plugin.LootMinValue.Value) continue;

                string price = value >= 1000 ? (value / 1000) + "k" : value.ToString();
                spots.Add(new Spot { Position = position, Text = item.ShortName.Localized(EStringCase.None) + "  " + price });
            }
        }
    }
}
