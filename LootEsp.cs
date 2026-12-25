using System.Collections.Generic;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using UnityEngine;

namespace MyModMenu
{
    // ---------- Loot ESP: labels valuable items lying around, in containers and on bodies ----------
    internal static class LootEsp
    {
        private class Spot
        {
            internal Vector3 Position;
            internal string Text;
            internal Color Color;
        }

        // The best thing found in one place
        private class Find
        {
            internal string Name;
            internal long Value;
            internal bool Wanted;   // on your watchlist
            internal int Others;    // how many more good things are with it
        }

        // Change these to taste
        private const long HighValue = 100000, TopValue = 250000;
        private static readonly Color HighColor = new Color(1f, 0.78f, 0.16f);
        private static readonly Color TopColor = new Color(1f, 0.31f, 0.86f);
        private static readonly Color WantedColor = new Color(0.35f, 1f, 0.35f);

        private static readonly List<Spot> spots = new List<Spot>();
        private static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<LootableContainer> containers;
        private static System.IntPtr containersRaid;
        private static string[] wanted = new string[0];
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
                style.richText = true;                  // lets <b> make words bold
                style.normal.textColor = Color.white;   // tinted by GUI.color below
            }

            float scaleX = (float)Screen.width / camera.pixelWidth;
            float scaleY = (float)Screen.height / camera.pixelHeight;

            Color old = GUI.color;
            foreach (var spot in spots)
            {
                if (!Esp.ToScreen(camera, spot.Position, scaleX, scaleY, out Vector2 at)) continue;
                GUI.color = spot.Color;
                GUI.DrawTexture(new Rect(at.x - 2, at.y - 2, 4, 4), Texture2D.whiteTexture);
                int meters = Mathf.RoundToInt(Vector3.Distance(me.Position, spot.Position));
                GUI.Label(new Rect(at.x + 6, at.y - 10, 420, 20), spot.Text + "  " + meters + "m", style);
            }
            GUI.color = old;
        }

        // Makes the list of places that are close enough and hold something worth showing
        private static void Search(Vector3 from)
        {
            spots.Clear();

            wanted = Plugin.LootWatchlist.Value.ToLowerInvariant()
                .Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);

            var world = RaidStartPatch.World;
            float range = Plugin.LootRange.Value;

            // Loose items and bodies
            var loot = world.LootItems;
            for (int i = 0; i < loot.Count; i++)
            {
                var thing = loot.GetByIndex(i);
                if (thing == null || thing.Item == null) continue;

                Vector3 position = thing.transform.position;
                if (Vector3.Distance(from, position) > range) continue;

                if (thing.TryCast<Corpse>() != null)
                {
                    if (Plugin.LootBodies.Value) Add(position, "Body", SearchBody(thing.Item));
                }
                else
                {
                    Find find = null;
                    Consider(ref find, thing.Item);
                    Add(position, null, find);
                }
            }

            if (!Plugin.LootContainers.Value) return;

            // Containers never move, so find them once per raid
            if (containers == null || containersRaid != world.Pointer)
            {
                containersRaid = world.Pointer;
                containers = Object.FindObjectsOfType<LootableContainer>();
            }

            foreach (var box in containers)
            {
                if (box == null || box.ItemOwner == null) continue;

                Vector3 position = box.transform.position;
                if (Vector3.Distance(from, position) > range) continue;

                Find find = null;
                var root = box.ItemOwner.RootItem;
                if (root != null) SearchInside(ref find, root, false);
                Add(position, "Container", find);
            }
        }

        // Only slots you can actually loot: not their secure container, dogtag or melee
        private static Find SearchBody(Item body)
        {
            var equipment = body.TryCast<InventoryEquipment>();
            if (equipment == null) return null;

            Find find = null;
            EquipmentSlot[] slots =
            {
                EquipmentSlot.FirstPrimaryWeapon, EquipmentSlot.SecondPrimaryWeapon, EquipmentSlot.Holster,
                EquipmentSlot.TacticalVest, EquipmentSlot.Pockets, EquipmentSlot.Backpack, EquipmentSlot.ArmorVest,
                EquipmentSlot.Headwear, EquipmentSlot.Earpiece, EquipmentSlot.FaceCover, EquipmentSlot.Eyewear
            };
            foreach (var slot in slots)
            {
                var item = equipment.GetSlot(slot).ContainedItem;
                if (item != null) SearchInside(ref find, item, slot != EquipmentSlot.Pockets);
            }
            return find;
        }

        // Looks through an item and everything inside it
        private static void SearchInside(ref Find find, Item top, bool includeTop)
        {
            var all = ItemExtensions.GetAllItems(top).GetEnumerator();
            var walker = all.Cast<Il2CppSystem.Collections.IEnumerator>();
            while (walker.MoveNext())
            {
                var item = all.Current;
                if (item == null || (!includeTop && item.Pointer == top.Pointer)) continue;
                Consider(ref find, item);
            }
        }

        // Keeps this item if it's wanted or valuable, and remembers the best one
        private static void Consider(ref Find find, Item item)
        {
            // The game's base price in roubles (not the flea market price)
            long value = (long)item.Template.CreditsPrice * item.StackObjectsCount;
            bool onList = IsWanted(item);
            if (!onList && value < Plugin.LootMinValue.Value) return;

            if (find == null) find = new Find();
            else find.Others++;

            // Watchlist items win over expensive ones
            bool better = find.Name == null || (onList && !find.Wanted) || (onList == find.Wanted && value > find.Value);
            if (!better) return;

            find.Name = item.ShortName.Localized(EStringCase.None);
            find.Value = value;
            find.Wanted = onList;
        }

        private static bool IsWanted(Item item)
        {
            if (wanted.Length == 0) return false;

            string names = (item.ShortName.Localized(EStringCase.None) + "|" + item.Name.Localized(EStringCase.None)).ToLowerInvariant();
            foreach (var word in wanted)
                if (names.Contains(word)) return true;
            return false;
        }

        private static void Add(Vector3 position, string where, Find find)
        {
            if (find == null) return;

            string price = find.Value >= 1000 ? (find.Value / 1000) + "k" : find.Value.ToString();
            string text = "<b>" + find.Name + "</b>  " + price;
            if (where != null) text = where + ": " + text;
            if (find.Others > 0) text += "  +" + find.Others;

            Color color = find.Wanted ? WantedColor
                : find.Value >= TopValue ? TopColor
                : find.Value >= HighValue ? HighColor
                : Colors.Loot.Value;

            spots.Add(new Spot { Position = position, Text = text, Color = color });
        }
    }
}
