using System.Collections.Generic;
using BepInEx.Configuration;

namespace MyModMenu
{
    // ---------- Profiles: save your current setup and switch back to it later ----------
    internal static class Profiles
    {
        internal const int Count = 3;
        private static readonly ConfigEntry<string>[] slots = new ConfigEntry<string>[Count];
        private static ConfigEntryBase[] saved;   // which settings a profile remembers

        // Must run after all the settings have been created
        internal static void Load(ConfigFile config)
        {
            // Add new features here too. Colors, keys and menu looks are left out on purpose
            saved = new ConfigEntryBase[]
            {
                Plugin.InfiniteStamina, Plugin.GodMode, Plugin.NoWeight, Plugin.NoFallDamage,
                Plugin.InfiniteEnergy, Plugin.InfiniteHydration, Plugin.FastSearch,
                Plugin.InfiniteAmmo, Plugin.NoRecoil, Plugin.NoSway, Plugin.NoMalfunctions,
                Plugin.FreezeTimer, Plugin.NightVision, Plugin.ThermalVision,
                Plugin.Aimbot, Plugin.AimCircle, Plugin.AimVisibleOnly, Plugin.AimHead, Plugin.AimIgnoreScavs,
                Plugin.AimRadius, Plugin.AimSmooth, Plugin.AimRange,
                Plugin.ShowBots, Plugin.ShowSkeleton, Plugin.ShowBoxes, Plugin.ShowNames, Plugin.ShowDistance,
                Plugin.EspRange, Plugin.ShowExits, Plugin.ShowExitList,
                Plugin.ShowLoot, Plugin.LootContainers, Plugin.LootBodies, Plugin.LootRange,
                Plugin.LootMinValue, Plugin.LootWatchlist
            };

            for (int i = 0; i < Count; i++)
                slots[i] = config.Bind("Profiles", "Slot " + (i + 1), "", "A saved setup");
        }

        internal static bool IsEmpty(int slot) => slots[slot].Value.Length == 0;

        internal static void Save(int slot)
        {
            var parts = new List<string>();
            foreach (var setting in saved)
                parts.Add(Name(setting) + "=" + setting.GetSerializedValue());
            slots[slot].Value = string.Join("|", parts);
            Notices.Show("Profile " + (slot + 1), true, "SAVED");
        }

        internal static void Apply(int slot)
        {
            if (IsEmpty(slot)) { Notices.Show("Profile " + (slot + 1), false, "EMPTY"); return; }

            foreach (var part in slots[slot].Value.Split('|'))
            {
                int equals = part.IndexOf('=');
                if (equals < 0) continue;
                string name = part.Substring(0, equals);
                foreach (var setting in saved)
                    if (Name(setting) == name) setting.SetSerializedValue(part.Substring(equals + 1));
            }
            Notices.Show("Profile " + (slot + 1), true, "LOADED");
        }

        private static string Name(ConfigEntryBase setting) => setting.Definition.Section + "/" + setting.Definition.Key;
    }
}
